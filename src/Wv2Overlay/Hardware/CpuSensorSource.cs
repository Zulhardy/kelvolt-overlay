using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// CPU load (from the system's busy and idle times) and CPU clock (the "Processor Frequency" counter scaled by "% Processor Performance", so boost shows).
    /// Neither needs administrator rights. A clock counter that fails is opened again some polls later (see <see cref="Retry"/>); where it
    /// does not exist (for example on a Windows with a different display language) the clock stays NaN and the load keeps working.
    /// </summary>
    public sealed class CpuSensorSource : IGpuSensorSource
    {
        private readonly Func<(ulong Idle, ulong Kernel, ulong User)?> _times;
        private readonly Func<double> _readMHz;
        private readonly CpuLoadCalculator _load = new CpuLoadCalculator();
        private readonly Retry _clock = new Retry();
        private PerformanceCounter? _frequency, _performance;

        public CpuSensorSource()
        {
            _times = ReadSystemTimes;
            _readMHz = ReadCounter;
        }

        public CpuSensorSource(Func<(ulong Idle, ulong Kernel, ulong User)?> times, Func<double> readMHz)
        {
            _times = times;
            _readMHz = readMHz;
        }

        [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

        private static (ulong, ulong, ulong)? ReadSystemTimes() =>
            GetSystemTimes(out long idle, out long kernel, out long user) ? ((ulong)idle, (ulong)kernel, (ulong)user) : null;

        /// <summary>"Processor Frequency" is the nominal clock; "% Processor Performance" says how far above or below it the CPU is running.</summary>
        public static double EffectiveMHz(double nominalMHz, double performancePct) =>
            nominalMHz > 0 && performancePct > 0 ? nominalMHz * performancePct / 100 : double.NaN;

        private double ReadCounter()
        {
            _frequency ??= new PerformanceCounter("Processor Information", "Processor Frequency", "_Total", true);
            _performance ??= new PerformanceCounter("Processor Information", "% Processor Performance", "_Total", true);
            return EffectiveMHz(_frequency.NextValue(), _performance.NextValue());
        }

        public GpuSensorReading Read()
        {
            double load = double.NaN, mhz = double.NaN;
            try { if (_times() is { } t) load = _load.Next(t.Idle, t.Kernel, t.User); }
            catch (Exception ex) { Trace.TraceWarning("CPU load unavailable: " + ex.Message); }
            if (_clock.Due())
            {
                try
                {
                    double v = _readMHz();
                    if (v > 0) mhz = v;
                    _clock.Worked();
                }
                catch (Exception ex)
                {
                    _clock.Failed();
                    _frequency?.Dispose();
                    _performance?.Dispose();
                    _frequency = _performance = null;
                    Trace.TraceWarning("CPU clock unavailable: " + ex.Message);
                }
            }
            return GpuSensorReading.Unavailable with { CpuLoadPct = load, CpuMHz = mhz };
        }
    }
}
