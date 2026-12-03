using System.Runtime.InteropServices;

namespace FifineMicMute
{
    internal static class WindowsCapsLock
    {
        private const int VirtualKeyCapsLock = 0x14;

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern short GetKeyState(int virtualKey);

        internal static bool IsEnabled()
        {
            return (GetKeyState(VirtualKeyCapsLock) & 1) != 0;
        }
    }
}
