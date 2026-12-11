using System;
using System.Runtime.InteropServices;
using System.Text;

namespace JondoFix
{
    // Unity can retain a stale isFocused after a launcher/reconnect transition.
    // On Windows the OS foreground owner is the input authority, except when Windows
    // positively identifies our desktop as inactive. Unknown observations stay focused.
    internal static class QaFocusState
    {
        private const int UserObjectName = 2;
        private const int UserObjectReceivesInput = 6;
        private const uint DesktopReadObjects = 0x0001;

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint threadId);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr OpenInputDesktop(uint flags, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint desiredAccess);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseDesktop(IntPtr desktop);
        [DllImport("user32.dll", EntryPoint = "GetUserObjectInformationW", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDesktopInputState(IntPtr desktop, int index, out int receivesInput, uint size, out uint needed);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetUserObjectInformationW(IntPtr desktop, int index, StringBuilder name, uint size, out uint needed);

        internal static bool IsKnownInactiveDesktop(bool? currentReceivesInput, bool? inputReceivesInput,
                                                   string currentDesktop, string inputDesktop)
            => currentReceivesInput == false && inputReceivesInput == true
               && !string.IsNullOrWhiteSpace(currentDesktop) && !string.IsNullOrWhiteSpace(inputDesktop)
               && !string.Equals(currentDesktop, inputDesktop, StringComparison.OrdinalIgnoreCase);

        internal static bool Evaluate(bool windows, bool unityFocused, uint ownProcess, uint foregroundProcess,
                                      bool inactiveDesktopProven = false)
            => windows
                ? !inactiveDesktopProven && (ownProcess == 0 || foregroundProcess == 0 || ownProcess == foregroundProcess)
                : unityFocused;

        private static bool TryReceivesInput(IntPtr desktop, out bool receivesInput)
        {
            receivesInput = true;
            if (desktop == IntPtr.Zero
                || !GetDesktopInputState(desktop, UserObjectReceivesInput, out int value, sizeof(int), out uint needed)
                || needed != sizeof(int) || (value != 0 && value != 1))
                return false;
            receivesInput = value != 0;
            return true;
        }

        private static bool TryDesktopName(IntPtr desktop, out string name)
        {
            name = null;
            var buffer = new StringBuilder(256);
            uint bytes = (uint)(buffer.Capacity * sizeof(char));
            if (desktop == IntPtr.Zero
                || !GetUserObjectInformationW(desktop, UserObjectName, buffer, bytes, out uint needed)
                || needed == 0 || needed > bytes)
                return false;
            name = buffer.ToString();
            return !string.IsNullOrWhiteSpace(name);
        }

        private static bool HasInactiveDesktopProof()
        {
            IntPtr current = GetThreadDesktop(GetCurrentThreadId());
            if (!TryReceivesInput(current, out bool currentReceivesInput) || currentReceivesInput)
                return false;

            IntPtr input = OpenInputDesktop(0, false, DesktopReadObjects);
            if (input == IntPtr.Zero) return false;
            try
            {
                if (!TryReceivesInput(input, out bool inputReceivesInput) || !inputReceivesInput
                    || !TryDesktopName(current, out string currentName)
                    || !TryDesktopName(input, out string inputName))
                    return false;

                // Check our desktop again after reading the input desktop: an activation
                // during the observations must not be mistaken for an inactive client.
                if (!TryReceivesInput(current, out currentReceivesInput)) return false;
                return IsKnownInactiveDesktop(currentReceivesInput, inputReceivesInput, currentName, inputName);
            }
            finally
            {
                // GetThreadDesktop's handle belongs to the thread; only our opened handle is closed.
                CloseDesktop(input);
            }
        }

        internal static bool IsFocused(bool unityFocused)
        {
            if (!OperatingSystem.IsWindows()) return Evaluate(false, unityFocused, 0, 0);
            try
            {
                if (HasInactiveDesktopProof())
                    return Evaluate(true, unityFocused, (uint)Environment.ProcessId, 0, inactiveDesktopProven: true);

                var window = GetForegroundWindow();
                uint owner = 0;
                if (window != IntPtr.Zero) GetWindowThreadProcessId(window, out owner);
                return Evaluate(true, unityFocused, (uint)Environment.ProcessId, owner);
            }
            catch { return true; }
        }
    }
}
