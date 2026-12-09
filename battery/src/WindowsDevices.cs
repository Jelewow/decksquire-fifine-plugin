using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace FifineTools.Battery
{
    internal sealed class WindowsBatteryDevice
    {
        internal readonly string Id;
        internal readonly string Name;
        internal readonly BatteryReading? Reading;
        internal readonly bool SharedInput;
        internal readonly bool KeyLinker;

        internal WindowsBatteryDevice(string id, string name, BatteryReading? reading,
            bool sharedInput = false, bool keyLinker = false)
        {
            Id = id;
            Name = name;
            Reading = reading;
            SharedInput = sharedInput;
            KeyLinker = keyLinker;
        }
    }

    internal static class WindowsDevices
    {
        private const uint BufferTooSmall = 0x1a;
        private const uint Present = 0x100;
        private const uint EnumeratorFilter = 0x01;
        private const uint ClassFilter = 0x200;
        private const uint PresentInterfaces = 0;
        private const uint Disconnected = 0x02000000;
        private const uint ByteProperty = 0x03;
        private const uint UInt32Property = 0x07;
        private const uint GuidProperty = 0x0d;
        private const uint StringProperty = 0x12;
        private const uint StringListProperty = 0x2012;
        private const string MouseClass = "{4D36E96F-E325-11CE-BFC1-08002BE10318}";
        private const string KeyboardClass = "{4D36E96B-E325-11CE-BFC1-08002BE10318}";
        private static readonly Guid SystemContainer = new Guid("00000000-0000-0000-ffff-ffffffffffff");

        private static readonly DevicePropertyKey BluetoothBattery =
            new DevicePropertyKey("104ea319-6ee2-4701-bd47-8ddbf425bbe5", 2);
        private static readonly DevicePropertyKey? BatteryLife = PropertyKey("System.Devices.BatteryLife");
        private static readonly DevicePropertyKey ContainerId =
            new DevicePropertyKey("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2);
        private static readonly DevicePropertyKey BusName =
            new DevicePropertyKey("540b947e-8b40-45bc-a8a2-6a0b894cbda2", 4);
        private static readonly DevicePropertyKey FriendlyName =
            new DevicePropertyKey("a45c254e-df1c-4efd-8020-67d146a850e0", 14);
        private static readonly DevicePropertyKey DisplayName =
            new DevicePropertyKey("b725f130-47ef-101a-a5f1-02608c9eebac", 10);
        private static readonly DevicePropertyKey HardwareIds =
            new DevicePropertyKey("a45c254e-df1c-4efd-8020-67d146a850e0", 3);

        internal static IEnumerable<string> HidInterfaces(Guid hidClass)
        {
            // The device list can grow between querying its size and reading it.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                uint length;
                if (CM_Get_Device_Interface_List_SizeW(out length, ref hidClass, null, PresentInterfaces) != 0 ||
                    length <= 1)
                {
                    break;
                }
                var list = new char[length];
                uint result = CM_Get_Device_Interface_ListW(ref hidClass, null, list, length, PresentInterfaces);
                if (result == 0)
                {
                    return ReadMultiString(list);
                }
                if (result != BufferTooSmall)
                {
                    break;
                }
            }
            return new string[0];
        }

        internal static int? ReadKeychronBattery()
        {
            foreach (string enumerator in new[] { "BTHLE", "BTHENUM" })
            {
                foreach (string id in DeviceIds(enumerator, Present | EnumeratorFilter))
                {
                    uint device;
                    if (!TryConnectedDevice(id, out device))
                    {
                        continue;
                    }

                    string name = ReadName(device, FriendlyName) ?? ReadName(device, DisplayName);
                    if (!string.Equals(name, "Keychron Q1 HE", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    int? level = ReadPercent(device, BluetoothBattery);
                    if (level.HasValue) return level;
                }
            }
            return null;
        }

        internal static List<WindowsBatteryDevice> ReadInputBatteries(BatteryDevice kind)
        {
            bool gamepad = kind == BatteryDevice.Gamepad;
            bool mouse = kind == BatteryDevice.Mouse;
            HashSet<Guid> containers = gamepad ? GamepadContainers() : InputContainers(mouse ? MouseClass : KeyboardClass);
            if (containers.Count == 0) return new List<WindowsBatteryDevice>();

            HashSet<Guid> shared = InputContainers(mouse ? KeyboardClass : MouseClass);
            if (gamepad) shared.UnionWith(InputContainers(KeyboardClass));
            var readings = new Dictionary<Guid, WindowsBatteryDevice>();
            foreach (string id in DeviceIds(null, Present))
            {
                uint device;
                Guid container;
                if (!TryConnectedDevice(id, out device) || !TryContainer(device, out container) ||
                    !containers.Contains(container))
                {
                    continue;
                }

                int? percent = BatteryLife.HasValue ? ReadPercent(device, BatteryLife.Value) : null;
                percent = percent ?? ReadPercent(device, BluetoothBattery);
                if (!percent.HasValue) continue;

                string name = ReadName(device, FriendlyName) ?? ReadName(device, BusName) ??
                    ReadName(device, DisplayName);
                if (!readings.ContainsKey(container) || !string.IsNullOrWhiteSpace(name))
                {
                    readings[container] = new WindowsBatteryDevice(container.ToString("N"),
                        string.IsNullOrWhiteSpace(name) ? kind.ToString() : name,
                        new BatteryReading(percent.Value, false), shared.Contains(container));
                }
            }
            return readings.Values.OrderBy(device => device.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(device => device.Id, StringComparer.Ordinal).ToList();
        }

        internal static ulong? ReadKeyLinkerAddress()
        {
            // The G70 exposes the legacy Xbox controller identity in Bluetooth XInput mode.
            // Match through the Windows device container so a second controller cannot lend its battery reading.
            var containers = GamepadContainers("VID_045E&PID_02FD");
            if (containers.Count != 1) return null;

            const string root = "BTHENUM\\DEV_";
            const int addressLength = 12;
            foreach (string id in DeviceIds("BTHENUM", Present | EnumeratorFilter))
            {
                if (!id.StartsWith(root + "98B6EA", StringComparison.OrdinalIgnoreCase) ||
                    id.Length <= root.Length + addressLength || id[root.Length + addressLength] != '\\')
                {
                    continue;
                }

                uint device;
                Guid container;
                ulong address;
                if (TryConnectedDevice(id, out device) && TryContainer(device, out container) &&
                    containers.Contains(container) && ulong.TryParse(id.Substring(root.Length, addressLength),
                        NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out address))
                {
                    return address;
                }
            }
            return null;
        }

        private static HashSet<Guid> GamepadContainers(string hardwareId = null)
        {
            var containers = new HashSet<Guid>();
            var buffer = new byte[4096];
            foreach (string id in DeviceIds("HID", Present | EnumeratorFilter))
            {
                if (hardwareId != null && id.IndexOf(hardwareId, StringComparison.OrdinalIgnoreCase) < 0) continue;

                uint device;
                if (!TryConnectedDevice(id, out device)) continue;

                uint size = (uint)buffer.Length;
                uint type;
                var key = HardwareIds;
                if (CM_Get_DevNode_PropertyW(device, ref key, out type, buffer, ref size, 0) != 0 ||
                    type != StringListProperty)
                {
                    continue;
                }

                // Windows assigns this hardware ID to joystick and gamepad HID collections.
                string[] hardwareIds = Encoding.Unicode.GetString(buffer, 0, (int)size).Split('\0');
                Guid container;
                if (hardwareIds.Contains("HID_DEVICE_SYSTEM_GAME", StringComparer.OrdinalIgnoreCase) &&
                    TryContainer(device, out container))
                {
                    containers.Add(container);
                }
            }
            return containers;
        }

        private static HashSet<Guid> InputContainers(string classId)
        {
            var containers = new HashSet<Guid>();
            foreach (string id in DeviceIds(classId, Present | ClassFilter))
            {
                uint device;
                Guid container;
                if (TryConnectedDevice(id, out device) && TryContainer(device, out container))
                {
                    containers.Add(container);
                }
            }
            return containers;
        }

        private static bool TryContainer(uint device, out Guid container)
        {
            var bytes = new byte[16];
            uint size = (uint)bytes.Length;
            uint type;
            var key = ContainerId;
            container = Guid.Empty;
            if (CM_Get_DevNode_PropertyW(device, ref key, out type, bytes, ref size, 0) != 0 ||
                type != GuidProperty || size != bytes.Length)
            {
                return false;
            }
            container = new Guid(bytes);
            return container != Guid.Empty && container != SystemContainer;
        }

        private static int? ReadPercent(uint device, DevicePropertyKey key)
        {
            var bytes = new byte[4];
            uint size = (uint)bytes.Length;
            uint type;
            if (CM_Get_DevNode_PropertyW(device, ref key, out type, bytes, ref size, 0) != 0)
            {
                return null;
            }
            uint value = type == ByteProperty && size == 1 ? bytes[0] :
                type == UInt32Property && size == 4 ? BitConverter.ToUInt32(bytes, 0) : uint.MaxValue;
            return value <= 100 ? (int)value : (int?)null;
        }

        private static DevicePropertyKey? PropertyKey(string name)
        {
            DevicePropertyKey key;
            return PSGetPropertyKeyFromName(name, out key) >= 0 ? key : (DevicePropertyKey?)null;
        }

        private static bool TryConnectedDevice(string id, out uint device)
        {
            uint status;
            uint problem;
            return CM_Locate_DevNodeW(out device, id, 0) == 0 &&
                CM_Get_DevNode_Status(out status, out problem, device, 0) == 0 &&
                problem == 0 && (status & Disconnected) == 0;
        }

        private static IEnumerable<string> DeviceIds(string filter, uint flags)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                uint length;
                if (CM_Get_Device_ID_List_SizeW(out length, filter, flags) != 0 || length <= 1)
                {
                    break;
                }
                var list = new char[length];
                uint result = CM_Get_Device_ID_ListW(filter, list, length, flags);
                if (result == 0)
                {
                    return ReadMultiString(list);
                }
                if (result != BufferTooSmall)
                {
                    break;
                }
            }
            return new string[0];
        }

        private static IEnumerable<string> ReadMultiString(char[] buffer)
        {
            return new string(buffer).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static string ReadName(uint device, DevicePropertyKey property)
        {
            var buffer = new byte[512];
            uint size = (uint)buffer.Length;
            uint type;
            if (CM_Get_DevNode_PropertyW(device, ref property, out type, buffer, ref size, 0) != 0 ||
                type != StringProperty)
            {
                return null;
            }
            return Encoding.Unicode.GetString(buffer, 0, (int)size).TrimEnd('\0').Trim();
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DevicePropertyKey
        {
            private Guid format;
            private uint id;

            internal DevicePropertyKey(string format, uint id)
            {
                this.format = new Guid(format);
                this.id = id;
            }
        }

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint CM_Get_Device_Interface_List_SizeW(out uint length, ref Guid type, string id, uint flags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint CM_Get_Device_Interface_ListW(ref Guid type, string id, [Out] char[] buffer,
            uint length, uint flags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint CM_Get_Device_ID_List_SizeW(out uint length, string enumerator, uint flags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint CM_Get_Device_ID_ListW(string enumerator, [Out] char[] buffer, uint length, uint flags);

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern uint CM_Locate_DevNodeW(out uint device, string id, uint flags);

        [DllImport("cfgmgr32.dll", ExactSpelling = true)]
        private static extern uint CM_Get_DevNode_Status(out uint status, out uint problem, uint device, uint flags);

        [DllImport("cfgmgr32.dll", ExactSpelling = true)]
        private static extern uint CM_Get_DevNode_PropertyW(uint device, ref DevicePropertyKey property, out uint type,
            [Out] byte[] buffer, ref uint bytes, uint flags);

        [DllImport("propsys.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int PSGetPropertyKeyFromName(string name, out DevicePropertyKey key);
    }
}
