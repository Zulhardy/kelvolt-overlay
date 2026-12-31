using System;
using System.Text;

namespace Wv2Overlay.Hardware
{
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
