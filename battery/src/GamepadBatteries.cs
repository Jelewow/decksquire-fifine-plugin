using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Windows.Devices.Power;
using Windows.Foundation.Metadata;
using Windows.Gaming.Input;
using Windows.System.Power;

namespace FifineTools.Battery
{
    internal sealed class GamepadBatteries
    {
        private const string SlotPrefix = "xinput-";
        private const uint SlotCount = 4;
        private readonly KeyLinkerBattery keyLinker = new KeyLinkerBattery();
        private bool gamingInputStarted;

        internal async Task<List<WindowsBatteryDevice>> ReadAsync()
        {
            var devices = WindowsDevices.ReadInputBatteries(BatteryDevice.Gamepad);
            const string controllerType = "Windows.Gaming.Input.RawGameController";
            if (ApiInformation.IsPropertyPresent(controllerType, "NonRoamableId"))
            {
                try { await AddGamingInputAsync(devices); }
                catch (COMException) { }
            }

            for (uint slot = 0; slot < SlotCount; slot++)
            {
                BatteryReading? reading = ReadXInput(slot);
                if (!reading.HasValue) continue;

                string number = (slot + 1).ToString(CultureInfo.InvariantCulture);
                devices.Add(new WindowsBatteryDevice(SlotPrefix + number, "XInput Controller " + number, reading.Value));
            }
            return devices;
        }

        internal static bool IsSlotId(string id)
        {
            return id != null && id.Length == SlotPrefix.Length + 1 &&
                id.StartsWith(SlotPrefix, StringComparison.Ordinal) && id[SlotPrefix.Length] >= '1' &&
                id[SlotPrefix.Length] <= '4';
        }

        private async Task AddGamingInputAsync(List<WindowsBatteryDevice> devices)
        {
            var controllers = RawGameController.RawGameControllers;
            if (!gamingInputStarted)
            {
                gamingInputStarted = true;
                if (controllers.Count == 0)
                {
                    // Windows populates the controller list asynchronously on first access.
                    await Task.Delay(TimeSpan.FromSeconds(2));
                    controllers = RawGameController.RawGameControllers;
                }
            }

            ulong? keyLinkerAddress = controllers.Count(IsLegacyXboxBluetooth) == 1
                ? WindowsDevices.ReadKeyLinkerAddress() : null;
            using (var hash = SHA256.Create())
            {
                foreach (RawGameController controller in controllers)
                {
                    try
                    {
                        string identity = (controller.NonRoamableId ?? string.Empty).TrimEnd('\0');
                        if (identity.Length == 0) continue;

                        bool useKeyLinker = keyLinkerAddress.HasValue && IsLegacyXboxBluetooth(controller);
                        string name = useKeyLinker ? "KeyLinker Gamepad" : controller.DisplayName;
                        BatteryReading? reading = useKeyLinker ? await keyLinker.ReadAsync(keyLinkerAddress.Value) :
                            FromReport(controller.TryGetBatteryReport(), controller.IsWireless);
                        if (!reading.HasValue && !useKeyLinker) continue;

                        byte[] digest = hash.ComputeHash(Encoding.UTF8.GetBytes(identity));
                        string id = new Guid(digest.Take(16).ToArray()).ToString("N");
                        devices.Add(new WindowsBatteryDevice(id,
                            string.IsNullOrWhiteSpace(name) ? "Gamepad" : name, reading, keyLinker: useKeyLinker));
                    }
                    catch (COMException) { } // The controller can disconnect while being read.
                }
            }
        }

        private static bool IsLegacyXboxBluetooth(RawGameController controller)
        {
            return controller.IsWireless && controller.HardwareVendorId == 0x045e && controller.HardwareProductId == 0x02fd;
        }

        private static BatteryReading? FromReport(BatteryReport report, bool wireless)
        {
            if (report == null) return null;
            BatteryStatus status = report.Status;
            if (status == BatteryStatus.NotPresent) return null;

            int? remaining = report.RemainingCapacityInMilliwattHours;
            int? full = report.FullChargeCapacityInMilliwattHours;
            if (!remaining.HasValue || remaining < 0 || !full.HasValue || full <= 0) return null;

            int percent = (int)Math.Round(100.0 * Math.Min(remaining.Value, full.Value) / full.Value);
            bool charging = status == BatteryStatus.Charging;
            if (!report.DesignCapacityInMilliwattHours.HasValue && !report.ChargeRateInMilliwatts.HasValue)
            {
                // Windows Gaming Input represents its four battery levels as these percentages.
                switch (percent)
                {
                    case 10: return new BatteryReading(BatteryLevel.Critical, charging);
                    case 40: return new BatteryReading(BatteryLevel.Low, charging);
                    case 70: return new BatteryReading(BatteryLevel.Medium, charging);
                    case 100:
                        // Wired XInput devices can also report this placeholder value.
                        return wireless || charging ? new BatteryReading(BatteryLevel.Full, charging) : (BatteryReading?)null;
                }
            }
            return new BatteryReading(percent, charging);
        }

        private static BatteryReading? ReadXInput(uint slot)
        {
            const byte gamepad = 0;
            const byte disconnected = 0;
            const byte wired = 1;
            XInputBatteryInformation report;
            if (XInputGetBatteryInformation(slot, gamepad, out report) != 0 ||
                report.Type == disconnected || report.Type == wired)
            {
                return null;
            }

            switch (report.Level)
            {
                case 0: return new BatteryReading(BatteryLevel.Empty, false);
                case 1: return new BatteryReading(BatteryLevel.Low, false);
                case 2: return new BatteryReading(BatteryLevel.Medium, false);
                case 3: return new BatteryReading(BatteryLevel.Full, false);
                default: return null;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputBatteryInformation
        {
            internal byte Type;
            internal byte Level;
        }

        [DllImport("xinput1_4.dll", ExactSpelling = true)]
        private static extern uint XInputGetBatteryInformation(uint slot, byte deviceType, out XInputBatteryInformation report);
    }
}
