using System;
using System.Runtime.InteropServices;

namespace JondoFix
{
    // Unity can retain a stale isFocused after a launcher/reconnect transition.
    // On Windows the OS foreground owner is the input authority. Unknown ownership
    // is deliberately treated as focused: never seize the physical input devices.
    internal static class QaFocusState
    {
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        internal static bool Evaluate(bool windows, bool unityFocused, uint ownProcess, uint foregroundProcess)
            => windows ? ownProcess == 0 || foregroundProcess == 0 || ownProcess == foregroundProcess : unityFocused;

        internal static bool IsFocused(bool unityFocused)
        {
            if (!OperatingSystem.IsWindows()) return Evaluate(false, unityFocused, 0, 0);
            try
            {
                var window = GetForegroundWindow();
                uint owner = 0;
                if (window != IntPtr.Zero) GetWindowThreadProcessId(window, out owner);
                return Evaluate(true, unityFocused, (uint)Environment.ProcessId, owner);
            }
            catch { return true; }
        }
    }
}
