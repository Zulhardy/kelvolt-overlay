using System;
using System.Collections.Generic;
using System.Threading;

namespace Wv2Overlay.Hardware
{
    /// <summary>Polls the GPU sensor sources on a background thread and publishes one merged reading per cycle.</summary>
    public sealed class GpuSensorPoller : IDisposable
    {
        private readonly IReadOnlyList<IGpuSensorSource> _sources;
        private readonly TimeSpan _interval;
        private readonly ManualResetEventSlim _stop = new ManualResetEventSlim();
        private Thread? _thread;

        public GpuSensorPoller(IReadOnlyList<IGpuSensorSource> sources, TimeSpan interval)
        {
            _sources = sources;
            _interval = interval;
        }

        /// <summary>Raised on the polling thread after every cycle.</summary>
        public event Action<GpuSensorReading>? Updated;

        /// <summary>First non-NaN value per field, in source order.</summary>
        public static GpuSensorReading Merge(IEnumerable<GpuSensorReading> readings)
        {
            double core = double.NaN, hot = double.NaN, mem = double.NaN, coreMHz = double.NaN, memMHz = double.NaN;
            foreach (var r in readings)
            {
                if (double.IsNaN(core)) core = r.CoreC;
                if (double.IsNaN(hot)) hot = r.HotSpotC;
                if (double.IsNaN(mem)) mem = r.MemoryC;
                if (double.IsNaN(coreMHz)) coreMHz = r.CoreMHz;
                if (double.IsNaN(memMHz)) memMHz = r.MemoryMHz;
            }
            return new GpuSensorReading(core, hot, mem, coreMHz, memMHz);
        }

        public void PollOnce()
        {
            var readings = new List<GpuSensorReading>(_sources.Count);
            foreach (var source in _sources)
            {
                try { readings.Add(source.Read()); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError("GPU sensor source failed: " + ex); }
            }
            Updated?.Invoke(Merge(readings));
        }

        public void Start()
        {
            if (_thread != null) return;
            _thread = new Thread(() =>
            {
                do { PollOnce(); } while (!_stop.Wait(_interval));
            }) { IsBackground = true, Name = "GPU sensor poller" };
            _thread.Start();
        }

        public void Dispose()
        {
            _stop.Set();
            if (_thread == null || _thread.Join(2000)) _stop.Dispose();
        }
    }
}
