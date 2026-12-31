using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// Parses HWiNFO's shared memory (only exists while HWiNFO runs with "Shared Memory Support" on).
    /// Layout is reverse-engineered, 1-byte packed: header {magic, version, version2, int64 time, sensor offset/size/count,
    /// entry offset/size/count}; sensor {id, instance, char name[128], char user[128]}; entry {type, sensorIndex, id,
    /// char name[128], char user[128], char unit[16], double value, ...}. Newer versions only append, so sizes are minimums.
    /// </summary>
    public static class HwInfoParser
    {
        public const string MapName = @"Global\HWiNFO_SENS_SM2";
        private const uint Magic = 0x53695748, TemperatureType = 1, VoltageType = 2, PowerType = 5;
        private const long StaleSeconds = 120;
        private const int HeaderSize = 44, MinSensorSize = 264, MinEntrySize = 316, NameBytes = 128, ValueAt = 284;

        public const int HeaderBytes = HeaderSize;

        /// <summary>How many bytes the header says are in use (end of the later section); 0 for a block that isn't HWiNFO's.</summary>
        public static long UsedLength(byte[] header)
        {
            if (header.Length < HeaderSize || U32(header, 0) != Magic) return 0;
            long sensorEnd = U32(header, 20) + (long)U32(header, 24) * U32(header, 28);
            long entryEnd = U32(header, 32) + (long)U32(header, 36) * U32(header, 40);
            return Math.Max(HeaderSize, Math.Max(sensorEnd, entryEnd));
        }

        /// <summary>False once HWiNFO has stopped updating, as it may when the free edition's sharing runs out.</summary>
        /// <param name="now">Seconds since 1970.</param>
        public static bool IsCurrent(ReadOnlySpan<byte> block, long now) =>
            block.Length >= HeaderSize && now - BinaryPrimitives.ReadInt64LittleEndian(block.Slice(12, 8)) < StaleSeconds;

        /// <summary>The CPU package temperature, by the name HWiNFO gives it on Intel or on AMD.</summary>
        public static bool TryGetCpuTemp(ReadOnlySpan<byte> block, long now, out double value)
        {
            value = double.NaN;
            return IsCurrent(block, now) && (TryFind(block, TemperatureType, "CPU Package", HotSpotValue.IsPlausible, out value)
                || TryFind(block, TemperatureType, "CPU (Tctl/Tdie)", HotSpotValue.IsPlausible, out value));
        }

        public static bool TryGetHotSpot(ReadOnlySpan<byte> block, out double value)
            => TryFind(block, TemperatureType, "GPU Hot Spot Temperature", HotSpotValue.IsPlausible, out value);

        /// <summary>The 16-pin power and voltage; either may be NaN. False when neither is there.</summary>
        public static bool TryGetConnector(ReadOnlySpan<byte> block, out double watts, out double volts)
        {
            bool power = TryFind(block, PowerType, "GPU 12VHPWR Power", w => w >= 0 && w <= ConnectorMath.MaxWatts, out watts);
            bool voltage = TryFind(block, VoltageType, "GPU 12VHPWR Voltage", v => v >= 0 && v <= ConnectorMath.MaxVolts, out volts);
            return power || voltage;
        }

        /// <summary>The first plausible entry with this type and name, the NVIDIA card's before any other.</summary>
        private static bool TryFind(ReadOnlySpan<byte> block, uint type, string name, Func<double, bool> plausible, out double value)
        {
            value = double.NaN;
            if (block.Length < HeaderSize || U32(block, 0) != Magic) return false;
            long sensorAt = U32(block, 20), sensorSize = U32(block, 24), sensorCount = U32(block, 28);
            long entryAt = U32(block, 32), entrySize = U32(block, 36), entryCount = U32(block, 40);
            if (sensorSize < MinSensorSize || entrySize < MinEntrySize || sensorSize > 4096 || entrySize > 4096) return false;
            if (sensorCount > 4096 || entryCount > 65536) return false;
            if (sensorAt + sensorSize * sensorCount > block.Length || entryAt + entrySize * entryCount > block.Length) return false;

            double first = double.NaN;
            for (long i = 0; i < entryCount; i++)
            {
                int o = (int)(entryAt + i * entrySize);
                if (U32(block, o) != type) continue;
                if (!Text(block.Slice(o + 12, NameBytes)).Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                double v = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(block.Slice(o + ValueAt, 8)));
                if (!plausible(v)) continue;
                uint sensor = U32(block, o + 4);
                string owner = sensor < sensorCount ? Text(block.Slice((int)(sensorAt + sensor * sensorSize) + 8, NameBytes)) : "";
                if (owner.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)) { value = v; return true; }
                if (double.IsNaN(first)) first = v;
            }
            value = first;
            return !double.IsNaN(first);
        }

        private static uint U32(ReadOnlySpan<byte> b, int at) => BinaryPrimitives.ReadUInt32LittleEndian(b.Slice(at, 4));

        private static string Text(ReadOnlySpan<byte> field)
        {
            int end = field.IndexOf((byte)0);
            return Encoding.Latin1.GetString(end < 0 ? field : field.Slice(0, end));
        }
    }

    public sealed class HwInfoHotSpotSource : IGpuSensorSource
    {
        private readonly string _mapName;

        private readonly Func<long> _now;

        public HwInfoHotSpotSource(string mapName = HwInfoParser.MapName, Func<long>? now = null)
        {
            _mapName = mapName;
            _now = now ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        }

        public GpuSensorReading Read()
        {
            if (!SharedMemory.TryRead(_mapName, out var bytes, HwInfoParser.HeaderBytes, HwInfoParser.UsedLength)) return GpuSensorReading.Unavailable;
            if (!HwInfoParser.IsCurrent(bytes, _now())) return GpuSensorReading.Unavailable;
            HwInfoParser.TryGetHotSpot(bytes, out double hot);
            HwInfoParser.TryGetConnector(bytes, out double watts, out double volts);
            return new GpuSensorReading(double.NaN, hot, double.NaN, ConnectorW: watts, ConnectorV: volts, ConnectorA: ConnectorMath.Amps(watts, volts));
        }
    }
}
