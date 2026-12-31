using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace FifineMicMute
{
    internal sealed class PlaybackEndpoint
    {
        public string Id { get; private set; }
        public string Name { get; private set; }

        internal PlaybackEndpoint(string id, string name)
        {
            Id = id;
            Name = name;
        }
    }

    internal sealed class WindowsPlayback
    {
        private const uint ActiveEndpoints = 1;
        private const ushort StringProperty = 31;
        private const string UnknownOutputName = "Audio output";
        private static readonly Role[] PlaybackRoles = { Role.Multimedia, Role.Console, Role.Communications };
        private static readonly PropertyKey FriendlyName = new PropertyKey
        {
            Format = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),
            Id = 14
        };

        internal PlaybackEndpoint Read()
        {
            return WithEnumerator<PlaybackEndpoint>(ReadDefault);
        }

        internal PlaybackEndpoint Toggle(PlaybackEndpoint first, PlaybackEndpoint second)
        {
            return WithEnumerator(enumerator =>
            {
                PlaybackEndpoint current = ReadDefault(enumerator);
                List<PlaybackEndpoint> endpoints = ReadEndpoints(enumerator);
                string firstId;
                string secondId;
                if (first == null && second == null)
                {
                    // Older profiles saved no settings for their SIMGOT/Redmi switch.
                    firstId = LegacyId(endpoints, "SIMGOT");
                    secondId = LegacyId(endpoints, "Redmi 电脑音箱");
                }
                else
                {
                    firstId = ResolveId(endpoints, first, second == null ? null : second.Id);
                    secondId = ResolveId(endpoints, second, first == null ? null : first.Id);
                }

                string currentId = current == null ? null : current.Id;
                string targetId = SelectTarget(endpoints, currentId, firstId, secondId);
                if (!string.IsNullOrEmpty(targetId) && !SameId(currentId, targetId))
                {
                    SetDefault(enumerator, targetId);
                    return ReadDefault(enumerator);
                }
                return current;
            });
        }

        internal static string ResolveId(IEnumerable<PlaybackEndpoint> endpoints, PlaybackEndpoint saved, string otherId = null)
        {
            if (saved == null) return null;

            PlaybackEndpoint current = endpoints.FirstOrDefault(endpoint => SameId(endpoint.Id, saved.Id));
            if (current != null) return current.Id;
            if (string.IsNullOrWhiteSpace(saved.Name) ||
                string.Equals(saved.Name, UnknownOutputName, StringComparison.OrdinalIgnoreCase)) return null;

            // Reconnecting a USB device can give it a new ID. Recover only a unique name match.
            PlaybackEndpoint[] matches = endpoints.Where(endpoint =>
                string.Equals(endpoint.Name, saved.Name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            return matches.Length == 1 && !SameId(matches[0].Id, otherId) ? matches[0].Id : null;
        }

        internal List<PlaybackEndpoint> List()
        {
            return WithEnumerator<List<PlaybackEndpoint>>(ReadEndpoints) ?? new List<PlaybackEndpoint>();
        }

        internal static string LegacyId(IEnumerable<PlaybackEndpoint> endpoints, string model)
        {
            PlaybackEndpoint match = endpoints.FirstOrDefault(device =>
                device.Name.IndexOf(model, StringComparison.OrdinalIgnoreCase) >= 0);
            return match == null ? null : match.Id;
        }

        internal static string SelectTarget(IEnumerable<PlaybackEndpoint> endpoints, string currentId,
            string firstId, string secondId)
        {
            if (SameId(firstId, secondId))
            {
                return null;
            }

            var available = new HashSet<string>(endpoints.Select(device => device.Id), StringComparer.OrdinalIgnoreCase);
            if (currentId != null && SameId(currentId, firstId))
            {
                return available.Contains(secondId) ? secondId : null;
            }
            if (currentId != null && SameId(currentId, secondId))
            {
                return available.Contains(firstId) ? firstId : null;
            }

            return available.Contains(firstId) ? firstId : available.Contains(secondId) ? secondId : null;
        }

        private static bool SameId(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static T WithEnumerator<T>(Func<IMMDeviceEnumerator, T> action) where T : class
        {
            IMMDeviceEnumerator enumerator = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                return action(enumerator);
            }
            catch (COMException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
            finally
            {
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }

        private static PlaybackEndpoint ReadDefault(IMMDeviceEnumerator enumerator)
        {
            IMMDevice endpoint = null;
            try
            {
                return enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia, out endpoint) >= 0
                    ? ReadEndpoint(endpoint) : null;
            }
            finally
            {
                if (endpoint != null) Marshal.ReleaseComObject(endpoint);
            }
        }

        private static List<PlaybackEndpoint> ReadEndpoints(IMMDeviceEnumerator enumerator)
        {
            var devices = new List<PlaybackEndpoint>();
            IMMDeviceCollection endpoints = null;
            try
            {
                uint count;
                if (enumerator.EnumAudioEndpoints(DataFlow.Render, ActiveEndpoints, out endpoints) < 0 ||
                    endpoints.GetCount(out count) < 0)
                {
                    return devices;
                }
                for (uint index = 0; index < count; index++)
                {
                    IMMDevice endpoint = null;
                    try
                    {
                        if (endpoints.Item(index, out endpoint) >= 0)
                        {
                            PlaybackEndpoint device = ReadEndpoint(endpoint);
                            if (device != null) devices.Add(device);
                        }
                    }
                    finally
                    {
                        if (endpoint != null) Marshal.ReleaseComObject(endpoint);
                    }
                }
            }
            finally
            {
                if (endpoints != null) Marshal.ReleaseComObject(endpoints);
            }
            return devices;
        }

        private static PlaybackEndpoint ReadEndpoint(IMMDevice endpoint)
        {
            string id = DeviceId(endpoint);
            string name = DeviceName(endpoint);
            return string.IsNullOrEmpty(id) ? null : new PlaybackEndpoint(id,
                string.IsNullOrWhiteSpace(name) ? UnknownOutputName : name);
        }


        private static string DeviceId(IMMDevice endpoint)
        {
            string id;
            return endpoint.GetId(out id) >= 0 ? id : null;
        }

        private static string DeviceName(IMMDevice endpoint)
        {
            IPropertyStore properties = null;
            try
            {
                if (endpoint.OpenPropertyStore(0, out properties) < 0)
                {
                    return null;
                }

                PropertyKey key = FriendlyName;
                PropertyValue value;
                if (properties.GetValue(ref key, out value) < 0)
                {
                    return null;
                }
                try
                {
                    return value.Type == StringProperty ? Marshal.PtrToStringUni(value.Pointer) : null;
                }
                finally
                {
                    PropVariantClear(ref value);
                }
            }
            finally
            {
                if (properties != null) Marshal.ReleaseComObject(properties);
            }
        }

        private static string DefaultId(IMMDeviceEnumerator enumerator, Role role)
        {
            IMMDevice endpoint = null;
            try
            {
                return enumerator.GetDefaultAudioEndpoint(DataFlow.Render, role, out endpoint) >= 0
                    ? DeviceId(endpoint)
                    : null;
            }
            finally
            {
                if (endpoint != null) Marshal.ReleaseComObject(endpoint);
            }
        }

        private static void SetDefault(IMMDeviceEnumerator enumerator, string targetId)
        {
            var previous = new string[PlaybackRoles.Length];
            for (int index = 0; index < PlaybackRoles.Length; index++)
            {
                previous[index] = DefaultId(enumerator, PlaybackRoles[index]);
            }

            var policy = (IPolicyConfig)new PolicyConfigClient();
            int applied = 0;
            try
            {
                for (; applied < PlaybackRoles.Length; applied++)
                {
                    if (!string.Equals(previous[applied], targetId, StringComparison.OrdinalIgnoreCase) &&
                        policy.SetDefaultEndpoint(targetId, PlaybackRoles[applied]) < 0)
                    {
                        break;
                    }
                }
            }
            finally
            {
                try
                {
                    if (applied < PlaybackRoles.Length)
                    {
                        RestoreDefaults(enumerator, policy, previous, targetId, applied);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(policy);
                }
            }
        }

        private static void RestoreDefaults(IMMDeviceEnumerator enumerator, IPolicyConfig policy,
            string[] previous, string targetId, int applied)
        {
            for (int index = applied - 1; index >= 0; index--)
            {
                string oldId = previous[index];
                Role role = PlaybackRoles[index];
                // Restore roles that still point to the requested endpoint.
                if (oldId != null && !string.Equals(oldId, targetId, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(DefaultId(enumerator, role), targetId, StringComparison.OrdinalIgnoreCase))
                {
                    policy.SetDefaultEndpoint(oldId, role);
                }
            }
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PropertyValue value);

        [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
        private class PolicyConfigClient { }

        [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            // Preserve the COM slots before SetDefaultEndpoint. The plugin calls only that method.
            [PreserveSig] int GetMixFormat();
            [PreserveSig] int GetDeviceFormat();
            [PreserveSig] int ResetDeviceFormat();
            [PreserveSig] int SetDeviceFormat();
            [PreserveSig] int GetProcessingPeriod();
            [PreserveSig] int SetProcessingPeriod();
            [PreserveSig] int GetShareMode();
            [PreserveSig] int SetShareMode();
            [PreserveSig] int GetPropertyValue();
            [PreserveSig] int SetPropertyValue();
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string endpointId, Role role);
        }
    }
}
