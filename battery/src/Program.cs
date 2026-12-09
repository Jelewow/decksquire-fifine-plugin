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
            return StreamDockConnection.Run(args, connection =>
                new BatteryPlugin(connection, "local.fifine.battery.").RunAsync(connection.ReceiveAsync));
        }
    }

    internal sealed class BatteryPlugin
    {
        private const string Automatic = "auto";
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(60);

        private readonly StreamDockConnection connection;
        private readonly string actionPrefix;
        private readonly BatteryCache cache;
        private readonly GamepadBatteries gamepads = new GamepadBatteries();
        private readonly Dictionary<string, BatteryReading?> lastKnown = new Dictionary<string, BatteryReading?>();
        private readonly Dictionary<string, VisibleKey> keys = new Dictionary<string, VisibleKey>();

        internal BatteryPlugin(StreamDockConnection connection, string actionPrefix)
        {
            this.connection = connection;
            this.actionPrefix = actionPrefix;
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            cache = new BatteryCache(Path.Combine(local, "FifineTools", "Battery"));
        }

        internal async Task RunAsync(Func<Task<DockEvent>> receiveAsync)
        {
            Task<DockEvent> message = receiveAsync();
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
                        await RefreshAsync(BatteryDevice.Gamepad);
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
                message = receiveAsync();
                if (keys.Count == 0)
                {
                    timer = null;
                }
            }
        }

        private async Task HandleAsync(DockEvent message)
        {
            if (string.IsNullOrEmpty(message.Context) || message.Action == null ||
                !message.Action.StartsWith(actionPrefix, StringComparison.Ordinal))
            {
                return;
            }
            BatteryDevice device;
            switch (message.Action.Substring(actionPrefix.Length))
            {
                case "aurora": device = BatteryDevice.Mouse; break;
                case "keychron": device = BatteryDevice.Keyboard; break;
                case "gamepad": device = BatteryDevice.Gamepad; break;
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
                        var devices = (await ReadSourcesAsync(device))
                            .Select(item => new { id = item.Id, name = item.Name }).ToList();
                        if (device != BatteryDevice.Gamepad)
                        {
                            devices.Add(new
                            {
                                id = LegacyId(device),
                                name = device == BatteryDevice.Mouse
                                    ? "I/O Aurora (USB / 2.4 GHz)"
                                    : "Keychron Q1 HE (USB / 2.4 GHz / Bluetooth)"
                            });
                        }
                        await connection.SendToInspectorAsync(message, new { devices });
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
                ? await ReadSourcesAsync(device) : new List<WindowsBatteryDevice>();
            BatteryReading? legacy = null;
            if (legacyId != null && visible.Any(key => key.Value.Selection == Automatic || key.Value.Selection == legacyId))
            {
                legacy = device == BatteryDevice.Mouse ? await AuroraBattery.ReadAsync() : await ReadKeyboardAsync();
            }
            WindowsBatteryDevice automatic = windows.FirstOrDefault(item => !item.SharedInput && item.Reading.HasValue);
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
                    item != null ? item.Reading : null;
                var display = new BatteryDisplay(reading, RememberReading(source, reading, item != null && item.KeyLinker));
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

        private Task<List<WindowsBatteryDevice>> ReadSourcesAsync(BatteryDevice device)
        {
            return device == BatteryDevice.Gamepad ? gamepads.ReadAsync() :
                Task.FromResult(WindowsDevices.ReadInputBatteries(device));
        }

        private BatteryReading? RememberReading(string source, BatteryReading? reading, bool keyLinker)
        {
            // An XInput slot can be reused by an entirely different controller.
            if (source == null || GamepadBatteries.IsSlotId(source)) return null;

            BatteryReading? saved;
            if (!lastKnown.TryGetValue(source, out saved))
            {
                saved = cache.Read(source);
                lastKnown[source] = saved;
            }
            if (keyLinker && !reading.HasValue && saved.HasValue && saved.Value.Level < BatteryLevel.OneBar)
            {
                // Discard the Windows estimate cached before direct KeyLinker readings were available.
                cache.Remove(source);
                lastKnown[source] = null;
                return null;
            }
            if (reading.HasValue && (!saved.HasValue || reading.Value.Percent != saved.Value.Percent ||
                reading.Value.Level != saved.Value.Level))
            {
                saved = reading;
                cache.Save(source, saved.Value);
                lastKnown[source] = saved;
            }
            return saved;
        }

        private static string LegacyId(BatteryDevice device)
        {
            switch (device)
            {
                case BatteryDevice.Mouse: return "aurora";
                case BatteryDevice.Keyboard: return "keychron-q1-he";
                default: return null;
            }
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
                string selected = id != null && id == LegacyId(Device) ? id :
                    Device == BatteryDevice.Gamepad && GamepadBatteries.IsSlotId(id) ? id :
                    Guid.TryParseExact(id, "N", out container) ? container.ToString("N") : Automatic;
                if (Selection == selected) return false;
                Selection = selected;
                LastSource = null;
                return true;
            }
        }
    }
}
