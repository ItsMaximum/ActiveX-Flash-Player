using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace swfexe
{
    // The parts of Windows that .NET has no equivalent for. The names and values are from Windows' own documentation.
    internal static class WindowsApi
    {
        // Messages
        public const int WM_SETFOCUS = 0x7, WM_KILLFOCUS = 0x8, WM_GETMINMAXINFO = 0x24, WM_WINDOWPOSCHANGED = 0x47;
        public const int WM_KEYFIRST = 0x100, WM_DEADCHAR = 0x103;
        public const int WM_MOUSEFIRST = 0x200, WM_MOUSEWHEEL = 0x20A, WM_XBUTTONDBLCLK = 0x20D;
        public const int WM_DPICHANGED = 0x2E0, WM_GETDPISCALEDSIZE = 0x2E4;

        // Window styles
        public const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
        public const long WS_CHILD = 0x40000000, WS_POPUP = 0x80000000;
        public const long WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000;
        public const uint LWA_ALPHA = 2;

        // Options for SetWindowPos
        public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10;
        public const uint SWP_SHOWWINDOW = 0x40, SWP_HIDEWINDOW = 0x80;

        // Options for SetProcessInformation
        public const int ProcessPowerThrottling = 4;
        public const uint PROCESS_POWER_THROTTLING_CURRENT_VERSION = 1, PROCESS_POWER_THROTTLING_IGNORE_TIMER_RESOLUTION = 0x4;

        // Waiting and memory
        public const uint WAIT_TIMEOUT = 0x102, PAGE_READWRITE = 4;

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left, Top, Right, Bottom;
        }

        // The limits Windows asks for when a window is resized. The order has to match Windows' MINMAXINFO.
        [StructLayout(LayoutKind.Sequential)]
        public struct MinMaxInfo
        {
            public Point Reserved;
            public Size MaxSize;
            public Point MaxPosition;
            public Size MinTrackSize;
            public Size MaxTrackSize;
        }

        // Where a window is in each state. The order has to match Windows' WINDOWPLACEMENT.
        [StructLayout(LayoutKind.Sequential)]
        public struct WindowPlacement
        {
            public int Length, Flags, State;
            public Point MinimizedPosition, MaximizedPosition;
            public Rect NormalPosition;
        }

        // Which kinds of power saving apply to a process. The order has to match Windows' PROCESS_POWER_THROTTLING_STATE.
        [StructLayout(LayoutKind.Sequential)]
        public struct PowerThrottlingState
        {
            public uint Version, ControlMask, StateMask;
        }

        public static void ChangeStyle(IntPtr window, int index, long style, bool enabled)
        {
            long current = GetWindowLongPtr(window, index).ToInt64();
            SetWindowLongPtr(window, index, new IntPtr(enabled ? current | style : current & ~style));
        }

        public static void SetOwner(IntPtr window, IntPtr owner)
        {
            const int GWLP_HWNDPARENT = -8;
            SetWindowLongPtr(window, GWLP_HWNDPARENT, owner);
        }

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint period);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        public static extern bool SetProcessInformation(IntPtr process, int informationClass, ref PowerThrottlingState information, int size);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool AdjustWindowRectExForDpi(ref Rect rect, int style, bool menu, int exStyle, int dpi);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr window, out Rect rect);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        public static extern bool GetWindowPlacement(IntPtr window, ref WindowPlacement placement);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPlacement(IntPtr window, ref WindowPlacement placement);

        [DllImport("user32.dll")]
        public static extern IntPtr SetParent(IntPtr window, IntPtr parent);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetLayeredWindowAttributes(IntPtr window, uint colorKey, byte alpha, uint flags);

        [DllImport("kernel32.dll")]
        public static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string name);

        [DllImport("kernel32.dll")]
        public static extern bool GetModuleHandleEx(uint flags, IntPtr address, out IntPtr module);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        public static extern IntPtr GetProcAddress(IntPtr module, string name);

        [DllImport("kernel32.dll")]
        public static extern bool ReadProcessMemory(IntPtr process, IntPtr address, out long value, IntPtr size, IntPtr bytesRead);

        [DllImport("kernel32.dll")]
        public static extern bool VirtualProtect(IntPtr address, IntPtr size, uint protection, out uint oldProtection);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr(IntPtr window, int index, IntPtr value);
    }
}
