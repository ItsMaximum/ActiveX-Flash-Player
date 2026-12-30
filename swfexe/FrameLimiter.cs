using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using static swfexe.WindowsApi;

namespace swfexe
{
    // Makes Flash start its frames at even intervals. Flash waits for the next frame in whole milliseconds and Windows ends
    // the wait up to 1 ms late, so its frames vary. This takes over the Windows function that Flash waits with.
    // It only evens out the times Flash asks for, so the speed of a game stays the same.
    internal static class FrameLimiter
    {
        private delegate uint WaitFunction(IntPtr handle, uint milliseconds);

        private const uint SHORTEST_WAIT = 5, LONGEST_WAIT = 100; // Other waits aren't for frames
        private const double CHECK_TIME = 2; // How long before the frame to stop sleeping, since a sleep can end late

        private static readonly WaitFunction wait = Wait; // Flash keeps using this, so it can't be garbage collected
        private static readonly Stopwatch clock = Stopwatch.StartNew();
        [ThreadStatic] private static FrameSchedule schedule;

        // Flash looks up the addresses of Windows' functions in a table that is part of the plugin.
        // This replaces the address of WaitForSingleObject there, in memory only.
        public static void Attach(object flash)
        {
            // The first function of any COM object is part of the plugin, which tells us where the plugin is.
            const uint FROM_ADDRESS = 4, UNCHANGED_REFCOUNT = 2;
            IntPtr unknown = Marshal.GetIUnknownForObject(flash);
            IntPtr firstFunction = Marshal.ReadIntPtr(Marshal.ReadIntPtr(unknown));
            Marshal.Release(unknown);
            if (!GetModuleHandleEx(FROM_ADDRESS | UNCHANGED_REFCOUNT, firstFunction, out IntPtr plugin))
            {
                return;
            }

            // The positions are from Windows' PE format for 64-bit files.
            int header = Marshal.ReadInt32(plugin, 0x3C);
            int table = Marshal.ReadInt32(plugin, header + 232);
            int tableSize = Marshal.ReadInt32(plugin, header + 236);
            IntPtr original = GetProcAddress(GetModuleHandle("kernel32.dll"), "WaitForSingleObject");
            for (int i = 0; i < tableSize; i += IntPtr.Size)
            {
                IntPtr entry = plugin + table + i;
                if (Marshal.ReadIntPtr(entry) == original && VirtualProtect(entry, new IntPtr(IntPtr.Size), PAGE_READWRITE, out uint protection))
                {
                    Marshal.WriteIntPtr(entry, Marshal.GetFunctionPointerForDelegate(wait));
                    VirtualProtect(entry, new IntPtr(IntPtr.Size), protection, out _);
                }
            }
        }

        // Flash calls this instead of WaitForSingleObject. The wait also has to end when the handle is signaled.
        private static uint Wait(IntPtr handle, uint milliseconds)
        {
            if (milliseconds < SHORTEST_WAIT || milliseconds > LONGEST_WAIT)
            {
                return WaitForSingleObject(handle, milliseconds);
            }

            schedule = schedule ?? new FrameSchedule(); // Each of Flash's threads has its own
            double now = clock.Elapsed.TotalMilliseconds;
            double end = schedule.GetNext(now + milliseconds);

            // Sleep for most of the time, then keep checking the clock until it is time.
            uint result = WaitForSingleObject(handle, (uint)Math.Max(0, end - now - CHECK_TIME));
            while (result == WAIT_TIMEOUT && clock.Elapsed.TotalMilliseconds < end)
            {
                Thread.SpinWait(20);
                result = WaitForSingleObject(handle, 0);
            }
            return result;
        }

        // Finds the even schedule behind the uneven times Flash asks for, by fitting a straight line through the recent ones.
        private class FrameSchedule
        {
            private const int MAX_FRAMES = 40; // How many frames the line is roughly based on
            private const double TOLERANCE = 3; // In milliseconds

            private int frames = 0;
            private double time, interval;

            public double GetNext(double requested)
            {
                double expected = time + interval;
                double error = requested - expected;
                if (frames >= 2 && Math.Abs(error) > TOLERANCE)
                {
                    frames = 0; // The frame rate changed or the game lagged, so start over
                }
                frames = Math.Min(frames + 1, MAX_FRAMES);

                // The usual weights for updating a fitted line with one more point.
                double n = frames;
                time = expected + error * 2 * (2 * n - 1) / (n * (n + 1));
                interval += error * 6 / (n * (n + 1));
                return time;
            }
        }
    }
}
