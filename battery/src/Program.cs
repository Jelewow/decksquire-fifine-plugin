using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FifineTools;

namespace FifineTools.Battery
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return StreamDockConnection.Run(args, connection => new BatteryPlugin(connection).RunAsync());
        }
    }

    internal sealed class BatteryPlugin
    {
        private const string MouseAction = "local.fifine.battery.aurora";
        private const string KeyboardAction = "local.fifine.battery.keychron";
        private const string Automatic = "auto";
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(60);

        private readonly StreamDockConnection connection;
        private readonly BatteryCache cache;
        private readonly Dictionary<string, int?> lastKnown = new Dictionary<string, int?>();
        private readonly Dictionary<string, VisibleKey> keys = new Dictionary<string, VisibleKey>();

        internal BatteryPlugin(StreamDockConnection connection)
        {
            this.connection = connection;
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            cache = new BatteryCache(Path.Combine(local, "FifineTools", "Battery"));
        }

        internal async Task RunAsync()
        {
            Task<DockEvent> message = connection.ReceiveAsync();
            Task timer = null;
            while (true)
            {
                if (keys.Count > 0)
                {
                    timer = timer ?? Task.Delay(RefreshInterval);
                    if (await Task.WhenAny(message, timer) == timer)
                    {
                        await RefreshAsync(BatteryDevice.Keyboard);
                        await RefreshAsync(BatteryDevice.Mouse);
                        timer = null;
                        continue;
                    }
                }

                DockEvent received = await message;
                if (received == null)
                {
                    return;
                }
                await HandleAsync(received);
                message = connection.ReceiveAsync();
                if (keys.Count == 0)
                {
                    timer = null;
                }
            }
        }

        private async Task HandleAsync(DockEvent message)
        {
            if (string.IsNullOrEmpty(message.Context))
            {
                return;
            }
            BatteryDevice device;
            switch (message.Action)
            {
                case MouseAction: device = BatteryDevice.Mouse; break;
                case KeyboardAction: device = BatteryDevice.Keyboard; break;
                default: return;
            }

            switch (message.Name)
            {
                case "willAppear":
                    keys[message.Context] = new VisibleKey(device, message);
                    await RefreshAsync(device);
                    break;
                case "didReceiveSettings":
                    VisibleKey key;
                    if (keys.TryGetValue(message.Context, out key) && key.Device == device &&
                        key.ApplySettings(message))
                    {
                        await RefreshAsync(device);
                    }
                    break;
                case "sendToPlugin":
                    if (message.Data("request") == "devices")
                    {
                        var devices = WindowsDevices.ReadInputBatteries(device)
                            .Select(item => new { id = item.Id, name = item.Name }).ToList();
                        devices.Add(new
                        {
                            id = LegacyId(device),
                            name = device == BatteryDevice.Mouse
                                ? "I/O Aurora (USB / 2,4 ГГц)"
                                : "Keychron Q1 HE (USB / 2,4 ГГц / Bluetooth)"
                        });
                        await connection.SendToInspectorAsync(message, new { devices });
                    }
                    break;
                case "keyDown":
                    if (keys.ContainsKey(message.Context))
                    {
                        await RefreshAsync(device);
                    }
                    break;
                case "willDisappear":
                    keys.Remove(message.Context);
                    break;
            }
        }

        private async Task RefreshAsync(BatteryDevice device)
        {
            var visible = keys.Where(key => key.Value.Device == device).ToArray();
            if (visible.Length == 0)
            {
                return;
            }

            string legacyId = LegacyId(device);
            List<WindowsBatteryDevice> windows = visible.Any(key => key.Value.Selection != legacyId)
                ? WindowsDevices.ReadInputBatteries(device) : new List<WindowsBatteryDevice>();
            BatteryReading? legacy = null;
            if (visible.Any(key => key.Value.Selection == Automatic || key.Value.Selection == legacyId))
            {
                legacy = device == BatteryDevice.Mouse ? await AuroraBattery.ReadAsync() : await ReadKeyboardAsync();
            }
            WindowsBatteryDevice automatic = windows.FirstOrDefault(item => !item.SharedInput);
            string automaticSource = legacy.HasValue ? legacyId : automatic == null ? null : automatic.Id;
            var images = new Dictionary<BatteryDisplay, string>();
            foreach (var key in visible)
            {
                string source = key.Value.Selection;
                if (source == Automatic)
                {
                    source = automaticSource ?? key.Value.LastSource ?? legacyId;
                }
                WindowsBatteryDevice item = windows.FirstOrDefault(candidate => candidate.Id == source);
                BatteryReading? reading = source == legacyId ? legacy :
                    item != null ? new BatteryReading(item.Percent, false) : (BatteryReading?)null;
                var display = new BatteryDisplay(reading, RememberReading(source, reading));
                key.Value.LastSource = source;
                if (Nullable.Equals(key.Value.Displayed, (BatteryDisplay?)display))
                {
                    continue;
                }
                string image;
                if (!images.TryGetValue(display, out image))
                {
                    image = "data:image/png;base64," + Convert.ToBase64String(BatteryIcon.Render(device, display));
                    images.Add(display, image);
                }
                await connection.SendAsync(new { @event = "setImage", context = key.Key, payload = new { image, target = 0 } });
                key.Value.Displayed = display;
            }
        }

        private int? RememberReading(string source, BatteryReading? reading)
        {
            int? saved;
            if (!lastKnown.TryGetValue(source, out saved))
            {
                saved = cache.Read(source);
                lastKnown[source] = saved;
            }
            if (reading.HasValue && reading.Value.Percent != saved)
            {
                saved = reading.Value.Percent;
                cache.Save(source, saved.Value);
                lastKnown[source] = saved;
            }
            return saved;
        }

        private static string LegacyId(BatteryDevice device)
        {
            return device == BatteryDevice.Mouse ? "aurora" : "keychron-q1-he";
        }

        private static async Task<BatteryReading?> ReadKeyboardAsync()
        {
            BatteryReading? reading = await KeychronBattery.ReadAsync();
            if (reading.HasValue)
            {
                return reading;
            }
            int? percent = WindowsDevices.ReadKeychronBattery();
            return percent.HasValue ? new BatteryReading(percent.Value, false) : (BatteryReading?)null;
        }

        private sealed class VisibleKey
        {
            internal readonly BatteryDevice Device;
            internal string Selection;
            internal string LastSource;
            internal BatteryDisplay? Displayed;

            internal VisibleKey(BatteryDevice device, DockEvent message)
            {
                Device = device;
                ApplySettings(message);
            }

            internal bool ApplySettings(DockEvent message)
            {
                string id = message.Setting("batteryDeviceId");
                Guid container;
                string selected = id == LegacyId(Device) ? id :
                    Guid.TryParseExact(id, "N", out container) ? container.ToString("N") : Automatic;
                if (Selection == selected) return false;
                Selection = selected;
                LastSource = null;
                return true;
            }
        }
    }
}
