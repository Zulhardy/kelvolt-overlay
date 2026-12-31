using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// One temperature that several monitoring tools have: it comes from the first of them, in the given order, that has a value
    /// right now, and says which. So closing a tool, or its sharing running out, moves on to the next without any setting.
    /// </summary>
    public sealed class FirstToolSource : IGpuSensorSource
    {
        private readonly Func<GpuSensorReading, double> _value;
        private readonly Func<double, string, GpuSensorReading> _reading;
        private readonly (string Name, IGpuSensorSource Source)[] _tools;

        private FirstToolSource(Func<GpuSensorReading, double> value, Func<double, string, GpuSensorReading> reading, (string, IGpuSensorSource)[] tools)
            => (_value, _reading, _tools) = (value, reading, tools);

        public static FirstToolSource CpuTemp(params (string, IGpuSensorSource)[] tools) =>
            new(r => r.CpuTempC, (v, from) => GpuSensorReading.Unavailable with { CpuTempC = v, CpuTempFrom = from }, tools);

        public static FirstToolSource HotSpot(params (string, IGpuSensorSource)[] tools) =>
            new(r => r.HotSpotC, (v, from) => GpuSensorReading.Unavailable with { HotSpotC = v, HotSpotFrom = from }, tools);

        public static FirstToolSource DefaultCpuTemp() => CpuTemp(("HWiNFO", new HwInfoCpuTempSource()), ("AIDA64", new Aida64CpuTempSource()),
            ("Afterburner", new AfterburnerSource()), ("GPU-Z", new GpuZCpuTempSource()));

        /// <summary>Afterburner has no hot spot.</summary>
        public static FirstToolSource DefaultHotSpot() => HotSpot(("HWiNFO", new HwInfoHotSpotSource()), ("AIDA64", new Aida64HotSpotSource()),
            ("GPU-Z", new GpuZHotSpotSource()));

        public IEnumerable<string> Order => _tools.Select(t => t.Name);

        public GpuSensorReading Read()
        {
            foreach (var (name, source) in _tools)
            {
                double v = _value(source.Read());
                if (!double.IsNaN(v)) return _reading(v, name);
            }
            return GpuSensorReading.Unavailable;
        }
    }
}
