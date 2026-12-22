using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>Decides whose frames the FPS boxes show.</summary>
    public static class FpsTargetPicker
    {
        private const double RecentSeconds = 2;

        /// <param name="processes">Per program: when it last presented, and how many presents it made in the last 2 s.</param>
        /// <returns>The foreground program if it presented recently, else the busiest recent one (lower id on a tie); -1 for none. Ignored ids are never chosen.</returns>
        public static int Pick(IReadOnlyDictionary<int, (double LastSeconds, int RecentCount)> processes, int foregroundPid, IReadOnlySet<int> ignored, double nowSeconds)
        {
            if (processes.TryGetValue(foregroundPid, out var fg) && !ignored.Contains(foregroundPid) && nowSeconds - fg.LastSeconds <= RecentSeconds)
                return foregroundPid;
            int best = -1, bestCount = -1;
            foreach (var (pid, p) in processes)
            {
                if (ignored.Contains(pid) || nowSeconds - p.LastSeconds > RecentSeconds) continue;
                if (p.RecentCount > bestCount || (p.RecentCount == bestCount && pid < best)) { best = pid; bestCount = p.RecentCount; }
            }
            return best;
        }

        [DllImport("user32.dll")] private static extern System.IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(System.IntPtr window, out uint processId);

        /// <summary>The process that owns the foreground window; 0 when there is none.</summary>
        public static int ForegroundProcessId()
        {
            var window = GetForegroundWindow();
            if (window == System.IntPtr.Zero) return 0;
            GetWindowThreadProcessId(window, out uint pid);
            return (int)pid;
        }
    }
}
