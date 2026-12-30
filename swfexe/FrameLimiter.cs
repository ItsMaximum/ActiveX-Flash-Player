using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using static swfexe.WindowsApi;

namespace swfexe
{
    // Makes Flash start its frames at even intervals. Flash waits for the next frame in whole milliseconds and Windows ends
    // the wait up to 1 ms late, so its frames vary. This takes over the Windows function that Flash waits with, and makes
    // it wait for the exact time instead. If the frame rate can't be found, Flash waits as usual.
    internal static class FrameLimiter
    {
        private delegate uint WaitFunction(IntPtr handle, uint milliseconds);

        // All in milliseconds
        private const uint SHORTEST_WAIT = 5; // Shorter waits aren't worth evening out
        private const double SHORTEST_FRAME = 1000.0 / 60; // Flash never runs faster than 60 fps, even if a game asks for more
        private const double TOLERANCE = 3; // How far Flash's times can be from the expected ones
        private const double CHECK_TIME = 1; // How long before the frame to stop sleeping, since a sleep can end late

        private static readonly WaitFunction wait = Wait; // Flash keeps using this, so it can't be garbage collected
        private static readonly Stopwatch clock = Stopwatch.StartNew();
        private static IntPtr control; // The Flash control of the current game
        [ThreadStatic] private static double lastFrame; // Each of Flash's threads has its own

        // Flash looks up the addresses of Windows' functions in a table that is part of the plugin.
        // This replaces the address of WaitForSingleObject there, in memory only.
        public static void Attach(object flash)
        {
            // The first function of any COM object is part of the plugin, which tells us where the plugin is.
            const uint FROM_ADDRESS = 4, UNCHANGED_REFCOUNT = 2;
            IntPtr unknown = Marshal.GetIUnknownForObject(flash);
            IntPtr firstFunction = Marshal.ReadIntPtr(Marshal.ReadIntPtr(unknown));
            Marshal.Release(unknown);
            control = unknown;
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
            double frameTime = GetFrameTime();
            if (milliseconds < SHORTEST_WAIT || milliseconds > frameTime + TOLERANCE)
            {
                return WaitForSingleObject(handle, milliseconds); // Not for a frame, or the frame rate is unknown
            }

            // Count in exact frame times, but move slightly toward the time Flash asked for, so the two can't drift apart.
            double now = clock.Elapsed.TotalMilliseconds;
            double end = lastFrame + frameTime;
            double error = now + milliseconds - end;
            // If the error is too large, the frame rate changed or the game lagged, so start over from Flash's time.
            end += Math.Abs(error) > TOLERANCE ? error : error * 0.05;
            lastFrame = end;

            // Sleep for most of the time, then keep checking the clock until it is time.
            uint result = WaitForSingleObject(handle, (uint)Math.Max(0, end - now - CHECK_TIME));
            while (result == WAIT_TIMEOUT && clock.Elapsed.TotalMilliseconds < end)
            {
                Thread.SpinWait(20);
                result = WaitForSingleObject(handle, 0);
            }
            return result;
        }

        // The time between two frames in milliseconds, or 0 if it can't be found.
        private static double GetFrameTime()
        {
            // Flash has no function for this, so it is read from Flash's memory. The positions aren't documented.
            // They were found by searching for the frame rate in Flash 11.5.502.149, and can differ in other versions.
            long player = ReadMemory(control.ToInt64() + 0x188);
            long timing = ReadMemory(player + 0xE8);
            double frameRate = BitConverter.Int64BitsToDouble(ReadMemory(timing + 0x2D0));
            double frameTime = BitConverter.Int64BitsToDouble(ReadMemory(timing + 0x2D8));

            // If the two don't belong together, they are something else.
            bool valid = Math.Abs(frameRate * frameTime - 1000) < 0.001;
            return valid ? Math.Max(frameTime, SHORTEST_FRAME) : 0;
        }

        // Returns 0 if there is nothing at the address. Reading it directly would crash the player then.
        private static long ReadMemory(long address)
        {
            ReadProcessMemory(GetCurrentProcess(), new IntPtr(address), out long value, new IntPtr(sizeof(long)), IntPtr.Zero);
            return value;
        }
    }
}
