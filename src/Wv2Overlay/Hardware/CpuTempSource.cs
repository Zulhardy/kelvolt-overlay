using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// The CPU temperature from the first monitoring tool, in the given order, that has one right now, and which it was. So closing
    /// a tool, or its sharing running out, moves on to the next without any setting.
    /// </summary>
    public sealed class CpuTempSource : IGpuSensorSource
    {
        private readonly (string Name, IGpuSensorSource Source)[] _tools;

        public CpuTempSource(params (string, IGpuSensorSource)[] tools) => _tools = tools;

        public static CpuTempSource CreateDefault() => new(("HWiNFO", new HwInfoCpuTempSource()), ("AIDA64", new Aida64CpuTempSource()),
            ("Afterburner", new AfterburnerSource()), ("GPU-Z", new GpuZCpuTempSource()));

        public IEnumerable<string> Order => _tools.Select(t => t.Name);

        public GpuSensorReading Read()
        {
            foreach (var (name, source) in _tools)
            {
                double v = source.Read().CpuTempC;
                if (!double.IsNaN(v)) return GpuSensorReading.Unavailable with { CpuTempC = v, CpuTempFrom = name };
            }
            return GpuSensorReading.Unavailable;
        }
    }

    /// <summary>The CPU package temperature from HWiNFO, read only.</summary>
    public sealed class HwInfoCpuTempSource : IGpuSensorSource
    {
        private readonly string _mapName;

        public HwInfoCpuTempSource(string mapName = HwInfoParser.MapName) => _mapName = mapName;

        public GpuSensorReading Read() =>
            SharedMemory.TryRead(_mapName, out var bytes, HwInfoParser.HeaderBytes, HwInfoParser.UsedLength)
            && HwInfoParser.TryGetCpuTemp(bytes, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), out double v)
                ? GpuSensorReading.Unavailable with { CpuTempC = v }
                : GpuSensorReading.Unavailable;
    }

    /// <summary>The CPU package temperature from AIDA64 ("CPU Package", not the board's "CPU"), read only.</summary>
    public sealed class Aida64CpuTempSource : IGpuSensorSource
    {
        private readonly string _mapName;

        public Aida64CpuTempSource(string mapName = Aida64Parser.MapName) => _mapName = mapName;

        public GpuSensorReading Read()
        {
            if (!SharedMemory.TryRead(_mapName, out var bytes)) return GpuSensorReading.Unavailable;
            int end = Array.IndexOf(bytes, (byte)0);
            string text = Encoding.Latin1.GetString(bytes, 0, end < 0 ? bytes.Length : end);
            return Aida64Parser.TryGetValue(text, "TCPUPKG", 150, out double v) ? GpuSensorReading.Unavailable with { CpuTempC = v } : GpuSensorReading.Unavailable;
        }
    }

    /// <summary>GPU-Z's "CPU Temperature", read only.</summary>
    public sealed class GpuZCpuTempSource : IGpuSensorSource
    {
        private readonly string _mapName;

        public GpuZCpuTempSource(string mapName = GpuZSharedMemoryParser.MapName) => _mapName = mapName;

        public GpuSensorReading Read() =>
            SharedMemory.TryRead(_mapName, out var bytes) && GpuZSharedMemoryParser.TryGetSensor(bytes, "CPU Temperature", out double v)
                ? GpuSensorReading.Unavailable with { CpuTempC = v }
                : GpuSensorReading.Unavailable;
    }
}
