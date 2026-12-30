using System;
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
            DisableWindowsScaling();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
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
