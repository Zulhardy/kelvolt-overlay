using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>What this app itself uses, in the units of Task Manager's Processes page: a share of the whole processor, and memory no other program shares.</summary>
    public sealed class AppUsage
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryCounters   // PROCESS_MEMORY_COUNTERS_EX2
        {
            public uint Size, PageFaults;
            public nuint PeakWorkingSet, WorkingSet, PeakPagedPool, PagedPool, PeakNonPagedPool, NonPagedPool, PageFile, PeakPageFile, PrivateUsage, PrivateWorkingSet;
            public ulong SharedCommit;
        }

        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", EntryPoint = "K32GetProcessMemoryInfo")] private static extern bool GetProcessMemoryInfo(IntPtr process, ref MemoryCounters counters, uint size);

        private TimeSpan _busy = Environment.CpuUsage.TotalTime;
        private long _at = Stopwatch.GetTimestamp();

        /// <summary>The processor share since the last call (or since this was made).</summary>
        public double ProcessorPercent()
        {
            var busy = Environment.CpuUsage.TotalTime;
            long at = Stopwatch.GetTimestamp();
            double percent = Percent(busy - _busy, Stopwatch.GetElapsedTime(_at, at), Environment.ProcessorCount);
            (_busy, _at) = (busy, at);
            return percent;
        }

        /// <summary>Processor time used in this much real time, as a share of all the processor's threads together.</summary>
        public static double Percent(TimeSpan busy, TimeSpan elapsed, int threads) =>
            elapsed <= TimeSpan.Zero ? 0 : Math.Clamp(100 * (busy / elapsed) / threads, 0, 100);

        /// <summary>Memory in MB. Older Windows versions cannot tell the shared part apart, so there it is included.</summary>
        public static double MemoryMB()
        {
            var c = new MemoryCounters { Size = (uint)Marshal.SizeOf<MemoryCounters>() };
            double bytes = GetProcessMemoryInfo(GetCurrentProcess(), ref c, c.Size) && c.PrivateWorkingSet > 0 ? c.PrivateWorkingSet : Environment.WorkingSet;
            return bytes / (1024 * 1024);
        }

        public static string PercentText(double percent) => percent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
        public static string MemoryText(double mb) => mb.ToString("0", CultureInfo.InvariantCulture) + " MB";
    }
}
