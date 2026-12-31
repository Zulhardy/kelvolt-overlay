using System;
using System.Buffers.Binary;
using System.Text;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// Parses MSI Afterburner's shared memory: a header {signature 'MAHM', version, header size, entry count, entry size, time of the
    /// last update}, then one entry per graph that is switched on in Afterburner: its name and unit (260 bytes each) first, and its
    /// value as a float after five such strings. A graph without data holds the largest float.
    /// </summary>
    public static class AfterburnerParser
    {
        public const string MapName = "MAHMSharedMemory";
        public const int HeaderBytes = 24;
        private const uint Signature = 0x4D41484D;            // Afterburner overwrites it when it closes
        private const int TextBytes = 260, ValueOffset = 5 * TextBytes;
        private const long StaleSeconds = 120;                // its polling period can be set to many seconds

        /// <summary>How many bytes the header says are in use; 0 for a block that isn't Afterburner's.</summary>
        public static long UsedLength(byte[] header) =>
            header.Length >= HeaderBytes && Read(header, 0) == Signature ? Read(header, 8) + (long)Read(header, 12) * Read(header, 16) : 0;

        /// <summary>The CPU package temperature, the graph Afterburner calls "CPU temperature"; NaN when it has none.</summary>
        /// <param name="now">Seconds since 1970, to tell a value that no longer updates.</param>
        public static double CpuTemp(byte[] block, long now)
        {
            long used = UsedLength(block);
            if (used == 0 || used > block.Length || now - Read(block, 20) >= StaleSeconds) return double.NaN;
            long start = Read(block, 8), size = Read(block, 16), count = Read(block, 12);
            if (size < ValueOffset + 4) return double.NaN;
            for (long i = 0; i < count; i++)
            {
                int o = (int)(start + i * size);
                if (Text(block, o) != "CPU temperature" || Text(block, o + TextBytes) != "\u00B0C") continue;
                double v = BinaryPrimitives.ReadSingleLittleEndian(block.AsSpan(o + ValueOffset));
                return HotSpotValue.IsPlausible(v) ? v : double.NaN;
            }
            return double.NaN;
        }

        private static uint Read(byte[] block, int at) => BinaryPrimitives.ReadUInt32LittleEndian(block.AsSpan(at));

        private static string Text(byte[] block, int at)
        {
            var field = block.AsSpan(at, TextBytes);
            int end = field.IndexOf((byte)0);
            return Encoding.Latin1.GetString(end < 0 ? field : field.Slice(0, end));
        }
    }

    /// <summary>The CPU temperature from MSI Afterburner, read only; Windows has none without a kernel driver.</summary>
    public sealed class AfterburnerSource : IGpuSensorSource
    {
        private readonly string _mapName;
        private readonly Func<long> _now;

        public AfterburnerSource(string mapName = AfterburnerParser.MapName, Func<long>? now = null)
        {
            _mapName = mapName;
            _now = now ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        public GpuSensorReading Read() =>
            SharedMemory.TryRead(_mapName, out var bytes, AfterburnerParser.HeaderBytes, AfterburnerParser.UsedLength)
                ? GpuSensorReading.Unavailable with { CpuTempC = AfterburnerParser.CpuTemp(bytes, _now()) }
                : GpuSensorReading.Unavailable;
    }
}
