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
            double vramUsed = double.NaN, vramTotal = double.NaN, gpuLoad = double.NaN, cpuLoad = double.NaN, cpuMHz = double.NaN;
            double fps = double.NaN, frameMs = double.NaN, frameAvg = double.NaN, low1 = double.NaN, low01 = double.NaN;
            double ramUsed = double.NaN, ramTotal = double.NaN, ramSpeed = double.NaN;
            double watts = double.NaN, volts = double.NaN, amps = double.NaN, gpuWatts = double.NaN;
            IReadOnlyList<double>? fans = null;
            double fanPct = double.NaN, cpuTemp = double.NaN;
            Device.SensorFrame? pins = null;
            string driver = "", cpuTempFrom = "", hotFrom = "", connectorFrom = "";
            bool hotFromDriver = false;
            foreach (var r in readings)
            {
                if (double.IsNaN(core)) core = r.CoreC;
                if (double.IsNaN(hot)) (hot, hotFromDriver, hotFrom) = (r.HotSpotC, r.HotSpotFromDriver, r.HotSpotFrom);
                if (double.IsNaN(mem)) mem = r.MemoryC;
                if (double.IsNaN(coreMHz)) coreMHz = r.CoreMHz;
                if (double.IsNaN(memMHz)) memMHz = r.MemoryMHz;
                if (double.IsNaN(vramUsed)) vramUsed = r.VramUsedMiB;
                if (double.IsNaN(vramTotal)) vramTotal = r.VramTotalMiB;
                if (double.IsNaN(gpuLoad)) gpuLoad = r.GpuLoadPct;
                if (double.IsNaN(cpuLoad)) cpuLoad = r.CpuLoadPct;
                if (double.IsNaN(cpuMHz)) cpuMHz = r.CpuMHz;
                if (double.IsNaN(fps)) fps = r.Fps;
                if (double.IsNaN(frameMs)) frameMs = r.FrameTimeMs;
                if (double.IsNaN(frameAvg)) frameAvg = r.FrameAvgMs;
                if (double.IsNaN(low1)) low1 = r.FpsLow1;
                if (double.IsNaN(low01)) low01 = r.FpsLow01;
                if (double.IsNaN(ramUsed)) ramUsed = r.RamUsedMiB;
                if (double.IsNaN(ramTotal)) ramTotal = r.RamTotalMiB;
                if (double.IsNaN(ramSpeed)) ramSpeed = r.RamSpeedMTs;
                if (connectorFrom.Length == 0) connectorFrom = r.ConnectorFrom;
                if (double.IsNaN(watts)) watts = r.ConnectorW;
                if (double.IsNaN(volts)) volts = r.ConnectorV;
                if (double.IsNaN(amps)) amps = r.ConnectorA;
                if (double.IsNaN(gpuWatts)) gpuWatts = r.GpuPowerW;
                fans ??= r.FanRpms;
                pins ??= r.CardPins;
                if (double.IsNaN(fanPct)) fanPct = r.FanPct;
                if (double.IsNaN(cpuTemp)) (cpuTemp, cpuTempFrom) = (r.CpuTempC, r.CpuTempFrom);
                if (driver.Length == 0) driver = r.GpuDriver;
            }
            return new GpuSensorReading(core, hot, mem, coreMHz, memMHz, vramUsed, vramTotal, gpuLoad, cpuLoad, cpuMHz, fps, frameMs, frameAvg, low1, low01, ramUsed, ramTotal, ramSpeed, watts, volts, amps, gpuWatts, driver, hotFromDriver, fans, fanPct, pins, cpuTemp, cpuTempFrom, hotFrom, connectorFrom);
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
