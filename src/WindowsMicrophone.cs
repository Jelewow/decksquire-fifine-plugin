using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace FifineMicMute
{
    internal enum MicrophoneState
    {
        Unavailable,
        Unmuted,
        Muted
    }

    internal interface IMicrophone
    {
        MicrophoneState Read();
        MicrophoneState Toggle();
    }

    internal sealed class WindowsMicrophone : IMicrophone
    {
        private const int EndpointNotFound = unchecked((int)0x80070490);
        private static readonly Role[] CaptureRoles = { Role.Console, Role.Multimedia, Role.Communications };
        private readonly HashSet<string> mutedByButton = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public MicrophoneState Read()
        {
            return AccessMicrophones(false);
        }

        public MicrophoneState Toggle()
        {
            return AccessMicrophones(true);
        }

        private MicrophoneState AccessMicrophones(bool toggle)
        {
            IMMDeviceEnumerator enumerator = null;
            var inputs = new List<CaptureInput>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                foreach (Role role in CaptureRoles)
                {
                    if (!AddDefaultInput(enumerator, role, seen, inputs)) return MicrophoneState.Unavailable;
                }
                if (inputs.Count == 0) return MicrophoneState.Unavailable;

                bool allMuted = inputs.All(input => input.Muted);
                return toggle ? ToggleInputs(inputs, !allMuted) : State(allMuted);
            }
            catch (COMException)
            {
                // The audio service can be unavailable during startup or after resume.
                return MicrophoneState.Unavailable;
            }
            catch (UnauthorizedAccessException)
            {
                return MicrophoneState.Unavailable;
            }
            finally
            {
                foreach (CaptureInput input in inputs) Marshal.ReleaseComObject(input.Volume);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }

        private static bool AddDefaultInput(IMMDeviceEnumerator enumerator, Role role, HashSet<string> seen,
            List<CaptureInput> inputs)
        {
            IMMDevice device = null;
            object endpoint = null;
            try
            {
                int result = enumerator.GetDefaultAudioEndpoint(DataFlow.Capture, role, out device);
                if (result == EndpointNotFound) return true;

                string id;
                if (result < 0 || device == null || device.GetId(out id) < 0 || string.IsNullOrEmpty(id)) return false;
                if (!seen.Add(id)) return true;

                Guid volumeId = typeof(IAudioEndpointVolume).GUID;
                if (device.Activate(ref volumeId, ClassContext.InProcessServer, IntPtr.Zero, out endpoint) < 0) return false;

                var volume = endpoint as IAudioEndpointVolume;
                bool muted;
                if (volume == null || volume.GetMute(out muted) < 0) return false;

                inputs.Add(new CaptureInput(id, volume, muted));
                endpoint = null;
                return true;
            }
            finally
            {
                if (endpoint != null) Marshal.ReleaseComObject(endpoint);
                if (device != null) Marshal.ReleaseComObject(device);
            }
        }

        private MicrophoneState ToggleInputs(List<CaptureInput> inputs, bool mute)
        {
            mutedByButton.IntersectWith(inputs.Where(input => input.Muted).Select(input => input.Id));
            bool restorePrevious = !mute && mutedByButton.Count > 0;
            var changed = new List<CaptureInput>();
            bool completed = false;
            try
            {
                foreach (CaptureInput input in inputs)
                {
                    if (input.Muted == mute || (restorePrevious && !mutedByButton.Contains(input.Id))) continue;

                    if (input.Volume.SetMute(mute, IntPtr.Zero) < 0) return MicrophoneState.Unavailable;
                    changed.Add(input);
                }
                foreach (CaptureInput input in inputs)
                {
                    bool expected = mute || (restorePrevious && !mutedByButton.Contains(input.Id));
                    bool muted;
                    if (input.Volume.GetMute(out muted) < 0 || muted != expected) return MicrophoneState.Unavailable;
                }
                completed = true;
            }
            finally
            {
                if (!completed) RestoreInputs(changed, mute);
            }

            if (mute) mutedByButton.UnionWith(changed.Select(input => input.Id));
            else mutedByButton.Clear();
            return State(mute);
        }

        private static void RestoreInputs(List<CaptureInput> changed, bool requestedMute)
        {
            for (int i = changed.Count - 1; i >= 0; i--)
            {
                CaptureInput input = changed[i];
                try
                {
                    bool muted;
                    if (input.Volume.GetMute(out muted) >= 0 && muted == requestedMute)
                        input.Volume.SetMute(input.Muted, IntPtr.Zero);
                }
                catch (COMException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static MicrophoneState State(bool muted)
        {
            return muted ? MicrophoneState.Muted : MicrophoneState.Unmuted;
        }

        private sealed class CaptureInput
        {
            internal readonly string Id;
            internal readonly IAudioEndpointVolume Volume;
            internal readonly bool Muted;

            internal CaptureInput(string id, IAudioEndpointVolume volume, bool muted)
            {
                Id = id;
                Volume = volume;
                Muted = muted;
            }
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            // Keep the order defined in endpointvolume.h, including the slots before SetMute.
            [PreserveSig] int RegisterControlChangeNotify(IntPtr callback);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr callback);
            [PreserveSig] int GetChannelCount(out uint count);
            [PreserveSig] int SetMasterVolumeLevel(float level, IntPtr context);
            [PreserveSig] int SetMasterVolumeLevelScalar(float level, IntPtr context);
            [PreserveSig] int GetMasterVolumeLevel(out float level);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
            [PreserveSig] int SetChannelVolumeLevel(uint channel, float level, IntPtr context);
            [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, IntPtr context);
            [PreserveSig] int GetChannelVolumeLevel(uint channel, out float level);
            [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool muted, IntPtr context);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool muted);
        }
    }
}
