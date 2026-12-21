using System;

namespace Wv2Overlay.Hardware
{
    /// <summary>Turns successive <c>GetSystemTimes</c> totals into a CPU load percentage.</summary>
    public sealed class CpuLoadCalculator
    {
        private ulong _idle, _kernel, _user;
        private bool _seen;
        private double _last = double.NaN;

        /// <param name="kernel">Kernel time including idle time, as GetSystemTimes reports it.</param>
        /// <returns>Percent busy since the previous call; NaN on the first call; the previous value when no time has passed.</returns>
        public double Next(ulong idle, ulong kernel, ulong user)
        {
            if (!_seen)
            {
                (_idle, _kernel, _user, _seen) = (idle, kernel, user, true);
                return double.NaN;
            }
            double idleDelta = idle - _idle, total = (kernel - _kernel) + (double)(user - _user);
            (_idle, _kernel, _user) = (idle, kernel, user);
            if (total <= 0) return _last;
            return _last = Math.Min(100, Math.Max(0, 100 * (1 - idleDelta / total)));
        }
    }
}
