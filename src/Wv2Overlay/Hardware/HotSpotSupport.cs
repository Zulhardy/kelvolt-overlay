using System;
using System.Collections.Generic;
using System.IO;
using System.IO.MemoryMappedFiles;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Hardware
{
    internal static class HotSpotValue
    {
        public static bool IsPlausible(double v) => !double.IsNaN(v) && v > -40 && v < 150;
    }

    /// <summary>The 16-pin connector readings of the monitoring tools: limits that reject nonsense, and current where a tool has none.</summary>
    public static class ConnectorMath
    {
        public const double MaxWatts = 1000, MaxVolts = 20, MaxAmps = 100;

        public static double Amps(double watts, double volts) => volts > 1 ? watts / volts : double.NaN;   // NaN stays NaN
    }

    internal static class SharedMemory
    {
        private const long MaxBytes = 16 * 1024 * 1024;

        /// <summary>
        /// Copies another program's named shared memory; false when it isn't there or can't be read. A program may reserve far
        /// more than it uses (HWiNFO maps ~47 MB), so <paramref name="usedLength"/> can say from the first
        /// <paramref name="headerBytes"/> how much to copy; without it the whole block is copied.
        /// </summary>
        public static bool TryRead(string name, out byte[] bytes, int headerBytes = 0, Func<byte[], long>? usedLength = null)
        {
            bytes = Array.Empty<byte>();
            try
            {
                using var map = MemoryMappedFile.OpenExisting(name, MemoryMappedFileRights.Read);
                using var view = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
                long length = view.Capacity;
                if (usedLength != null)
                {
                    if (headerBytes > view.Capacity) return false;
                    var header = new byte[headerBytes];
                    view.ReadArray(0, header, 0, header.Length);
                    length = Math.Min(usedLength(header), view.Capacity);
                }
                if (length <= 0 || length > MaxBytes) return false;
                bytes = new byte[length];
                view.ReadArray(0, bytes, 0, bytes.Length);
                return true;
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is UnauthorizedAccessException || ex is IOException
                                       || ex is ArgumentException || ex is NotSupportedException)
            {
                return false;
            }
        }
    }

    /// <summary>Reads only the tool the user picked; the choice can change while the poller runs.</summary>
    public sealed class SelectableHotSpotSource : IGpuSensorSource
    {
        private readonly IReadOnlyDictionary<HotSpotProvider, IGpuSensorSource> _sources;
        private volatile int _selected;

        public SelectableHotSpotSource(IReadOnlyDictionary<HotSpotProvider, IGpuSensorSource> sources, HotSpotProvider selected)
        {
            _sources = sources;
            _selected = (int)selected;
        }

        public HotSpotProvider Selected { get => (HotSpotProvider)_selected; set => _selected = (int)value; }

        public GpuSensorReading Read() => _sources.TryGetValue(Selected, out var s) ? s.Read() : GpuSensorReading.Unavailable;

        public static SelectableHotSpotSource CreateDefault(HotSpotProvider selected) => new SelectableHotSpotSource(new Dictionary<HotSpotProvider, IGpuSensorSource>
        {
            [HotSpotProvider.GpuZ] = new GpuZHotSpotSource(),
            [HotSpotProvider.HwInfo] = new HwInfoHotSpotSource(),
            [HotSpotProvider.Aida64] = new Aida64HotSpotSource(),
        }, selected);
    }
}
