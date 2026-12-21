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

    internal static class SharedMemory
    {
        private const long MaxBytes = 16 * 1024 * 1024;

        /// <summary>Copies another program's named shared memory; false when it isn't there or can't be read.</summary>
        public static bool TryRead(string name, out byte[] bytes)
        {
            bytes = Array.Empty<byte>();
            try
            {
                using var map = MemoryMappedFile.OpenExisting(name, MemoryMappedFileRights.Read);
                using var view = map.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
                if (view.Capacity <= 0 || view.Capacity > MaxBytes) return false;
                bytes = new byte[view.Capacity];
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
            [HotSpotProvider.LibreHardwareMonitor] = new LhmHotSpotSource(),
        }, selected);
    }
}
