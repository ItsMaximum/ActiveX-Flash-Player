using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static swfexe.WindowsApi;

namespace swfexe
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // When the CPU is busy, other programs could otherwise delay frames by several milliseconds.
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
            RequestPreciseTimer();
            DisableWindowsScaling();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }

        // Flash waits for each frame on the Windows timer, which only ticks about every 15.6 ms by default, so frames
        // often start late. This asks for 1 ms until the player closes.
        private static void RequestPreciseTimer()
        {
            timeBeginPeriod(1);

            try
            {
                // Windows 11 can ignore the request while the window is minimized or covered, unless told not to.
                PowerThrottlingState state = new PowerThrottlingState
                {
                    Version = PROCESS_POWER_THROTTLING_CURRENT_VERSION,
                    ControlMask = PROCESS_POWER_THROTTLING_IGNORE_TIMER_RESOLUTION,
                    StateMask = 0
                };
                SetProcessInformation(GetCurrentProcess(), ProcessPowerThrottling, ref state, Marshal.SizeOf(state));
            }
            catch (EntryPointNotFoundException)
            {
                // Before Windows 8
            }
        }

        // Tells Windows the app handles display scaling itself, so games open at their real pixel size
        // instead of being enlarged (and blurred) by the scaling percentage.
        private static void DisableWindowsScaling()
        {
            try
            {
                IntPtr perMonitorV2 = new IntPtr(-4);
                if (!SetProcessDpiAwarenessContext(perMonitorV2))
                {
                    // The high DPI setting in the exe's compatibility options forces an older mode on the process,
                    // where the title bar isn't scaled. It doesn't apply to threads.
                    SetThreadDpiAwarenessContext(perMonitorV2);
                }
            }
            catch (EntryPointNotFoundException)
            {
                SetProcessDPIAware(); // Before Windows 10 version 1703
            }
        }
    }
}
