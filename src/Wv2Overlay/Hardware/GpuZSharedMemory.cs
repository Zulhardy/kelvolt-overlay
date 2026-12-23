using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Text;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// Reads sensors from GPU-Z's shared-memory block (only exists while GPU-Z runs; the layout is unofficial).
    /// Layout (GPU-Z 2.72.0): 12-byte header {uint32 version, uint32 busy, uint32 lastUpdate}, 128 key/value records of
    /// 1024 bytes, then 128 sensor records of 540 bytes {256 UTF-16 chars name, 8 UTF-16 chars unit, uint32 digits, double value}.
    /// </summary>
    public static class GpuZSharedMemoryParser
    {
        public const string MapName = "GPUZShMem";
        private const int HeaderSize = 12, KeyValueBytes = 128 * 1024, RecordSize = 540, SensorCount = 128;
        private const int NameBytes = 512, ValueOffset = 532;
        private const double MinPlausibleC = -40, MaxPlausibleC = 150;

        public static bool TryGetSensor(ReadOnlySpan<byte> block, string name, out double value, double min = MinPlausibleC, double max = MaxPlausibleC)
        {
            value = double.NaN;
            if (block.Length < HeaderSize) return false;
            if (BinaryPrimitives.ReadUInt32LittleEndian(block.Slice(4, 4)) != 0) return false; // GPU-Z is mid-update

            for (int i = 0; i < SensorCount; i++)
            {
                int o = HeaderSize + KeyValueBytes + i * RecordSize;
                if (o + RecordSize > block.Length) return false;
                if (!NameEquals(block.Slice(o, NameBytes), name)) continue;
                double v = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(block.Slice(o + ValueOffset, 8)));
                if (double.IsNaN(v) || double.IsInfinity(v) || v < min || v > max) return false;
                value = v;
                return true;
            }
            return false;
        }

        private static bool NameEquals(ReadOnlySpan<byte> nameField, string name)
        {
            int end = 0;
            while (end + 1 < nameField.Length && (nameField[end] != 0 || nameField[end + 1] != 0)) end += 2;
            return Encoding.Unicode.GetString(nameField.Slice(0, end)) == name;
        }
    }

    /// <summary>Hot Spot temperature and the 16-pin readings from GPU-Z (NaN unless GPU-Z is running and reports them).</summary>
    public sealed class GpuZHotSpotSource : IGpuSensorSource
    {
        public GpuSensorReading Read()
        {
            try
            {
                using var map = MemoryMappedFile.OpenExisting(GpuZSharedMemoryParser.MapName, MemoryMappedFileRights.Read);
                using var view = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
                var bytes = new byte[view.Capacity];
                view.ReadArray(0, bytes, 0, bytes.Length);
                // each on its own: a card without one must not blank the others
                GpuZSharedMemoryParser.TryGetSensor(bytes, "Hot Spot", out double hot);
                GpuZSharedMemoryParser.TryGetSensor(bytes, "16-Pin Power", out double watts, 0, ConnectorMath.MaxWatts);
                GpuZSharedMemoryParser.TryGetSensor(bytes, "16-Pin Voltage", out double volts, 0, ConnectorMath.MaxVolts);
                return new GpuSensorReading(double.NaN, hot, double.NaN, ConnectorW: watts, ConnectorV: volts, ConnectorA: ConnectorMath.Amps(watts, volts));
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is UnauthorizedAccessException || ex is IOException
                                       || ex is ArgumentException || ex is NotSupportedException)
            {
                return GpuSensorReading.Unavailable;
            }
        }
    }
}
