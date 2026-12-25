using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// Load and memory use of a graphics card from Windows' own counters, the ones Task Manager shows. Asked for by their
    /// English names, which work whatever language Windows is in. A counter that cannot be read is NaN,
    /// and is asked for again some polls later (see <see cref="Retry"/>).
    /// </summary>
    public sealed class GpuCounters : IDisposable
    {
        private const uint AsDouble = 0x200, MoreData = 0x800007D2;
        private const int ItemSize = 24, StatusAt = 8, ValueAt = 16;

        private static readonly Regex EngineNumber = new Regex(@"_eng_(\d+)_", RegexOptions.CultureInvariant);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern uint PdhOpenQueryW(string? source, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern uint PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint size, ref uint count, IntPtr items);
        [DllImport("pdh.dll"), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern uint PdhCloseQuery(IntPtr query);

        private const int LostAfter = 10;      // polls in a row that Windows gave nothing for the whole query

        private readonly Retry _counters = new Retry();
        private IntPtr _query, _engines, _own, _shared;
        private int _failures;

        public (double LoadPct, double OwnUsedBytes, double SharedUsedBytes) Read(long luid)
        {
            if (_query == IntPtr.Zero && PdhOpenQueryW(null, IntPtr.Zero, out _query) != 0) { _query = IntPtr.Zero; return (double.NaN, double.NaN, double.NaN); }
            if ((_engines == IntPtr.Zero || _own == IntPtr.Zero || _shared == IntPtr.Zero) && _counters.Due())
            {
                if (_engines == IntPtr.Zero) _engines = Add(@"\GPU Engine(*)\Utilization Percentage");
                if (_own == IntPtr.Zero) _own = Add(@"\GPU Adapter Memory(*)\Dedicated Usage");
                if (_shared == IntPtr.Zero) _shared = Add(@"\GPU Adapter Memory(*)\Shared Usage");
                if (_engines != IntPtr.Zero && _own != IntPtr.Zero && _shared != IntPtr.Zero) _counters.Worked();
                else _counters.Failed();
            }
            if (PdhCollectQueryData(_query) != 0)
            {
                if (++_failures >= LostAfter) Dispose();      // opened again at the next poll
                return (double.NaN, double.NaN, double.NaN);
            }
            _failures = 0;
            return (Load(Items(_engines), luid), Sum(Items(_own), luid), Sum(Items(_shared), luid));
        }

        /// <summary>How busy the busiest part of the card is, adding up every program that uses it: the figure Task Manager gives.</summary>
        public static double Load(IEnumerable<(string Name, double Value)> items, long luid)
        {
            var engines = Of(items, luid).GroupBy(i => EngineNumber.Match(i.Name).Groups[1].Value).Select(g => g.Sum(i => i.Value)).ToList();
            return engines.Count == 0 ? double.NaN : Math.Min(100, engines.Max());
        }

        private static double Sum(IEnumerable<(string Name, double Value)> items, long luid)
        {
            var mine = Of(items, luid).ToList();
            return mine.Count == 0 ? double.NaN : mine.Sum(i => i.Value);
        }

        private static IEnumerable<(string Name, double Value)> Of(IEnumerable<(string Name, double Value)> items, long luid)
        {
            string id = string.Format(CultureInfo.InvariantCulture, "luid_0x{0:X8}_0x{1:X8}_", (int)(luid >> 32), (uint)luid);
            return items.Where(i => i.Name.Contains(id, StringComparison.OrdinalIgnoreCase));
        }

        private IntPtr Add(string path) => PdhAddEnglishCounterW(_query, path, IntPtr.Zero, out IntPtr counter) == 0 ? counter : IntPtr.Zero;

        private static List<(string Name, double Value)> Items(IntPtr counter)
        {
            var result = new List<(string, double)>();
            uint size = 0, count = 0;
            if (counter == IntPtr.Zero || PdhGetFormattedCounterArrayW(counter, AsDouble, ref size, ref count, IntPtr.Zero) != MoreData) return result;
            IntPtr items = Marshal.AllocHGlobal((int)size);
            try
            {
                if (PdhGetFormattedCounterArrayW(counter, AsDouble, ref size, ref count, items) != 0) return result;
                for (int i = 0; i < count; i++)
                {
                    IntPtr item = items + i * ItemSize;
                    if (Marshal.ReadInt32(item, StatusAt) is not (0 or 1)) continue;      // a program that has only just started has no rate yet
                    result.Add((Marshal.PtrToStringUni(Marshal.ReadIntPtr(item)) ?? "", BitConverter.Int64BitsToDouble(Marshal.ReadInt64(item, ValueAt))));
                }
                return result;
            }
            finally { Marshal.FreeHGlobal(items); }
        }

        public void Dispose()
        {
            if (_query != IntPtr.Zero) PdhCloseQuery(_query);
            _query = _engines = _own = _shared = IntPtr.Zero;
            _failures = 0;
        }
    }
}
