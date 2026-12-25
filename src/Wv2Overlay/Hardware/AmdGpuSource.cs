using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    public static class AmdDecoder
    {
        // ADL_PMLOG_SENSORS in AMD's adl_defines.h
        private const int Edge = 8, Memory = 9, FanRpm = 14, FanPercent = 15, ChipPower = 23, HotSpot = 27, BoardPower = 73;

        // Places in AdapterInfo, from AMD's adl_structures.h
        internal const int AdapterInfoSize = 1572;
        private const int IndexAt = 4, BusAt = 264, PresentAt = 792;

        /// <summary>The driver's number for the card in this place; null when it is not listed. An entry with a screen comes first; a laptop's second card may have none.</summary>
        public static int? FindAdapter(byte[] adapters, int bus)
        {
            int? withoutScreen = null;
            for (int at = 0; at < adapters.Length; at += AdapterInfoSize)      // one card has an entry per display output
            {
                if (BitConverter.ToInt32(adapters, at + BusAt) != bus) continue;
                int index = BitConverter.ToInt32(adapters, at + IndexAt);
                if (BitConverter.ToInt32(adapters, at + PresentAt) != 0) return index;
                withoutScreen ??= index;
            }
            return withoutScreen;
        }

        /// <param name="sensor">The value of one of the driver's sensors; null when the card does not have it.</param>
        /// <param name="builtIn">True for a processor's own graphics.</param>
        public static GpuSensorReading Decode(Func<int, int?> sensor, bool builtIn = false)
        {
            double Of(int id) => sensor(id) ?? double.NaN;
            double core = GpuLimits.Celsius(Of(Edge)), memory = GpuLimits.Celsius(Of(Memory)), hot = GpuLimits.Celsius(Of(HotSpot));
            double watts = GpuLimits.Watts(Of(BoardPower));
            // older cards only know the chip's own; for built-in graphics the chip is the whole processor
            if (double.IsNaN(watts) && !builtIn) watts = GpuLimits.Watts(Of(ChipPower));
            bool any = !(double.IsNaN(core) && double.IsNaN(memory) && double.IsNaN(hot) && double.IsNaN(watts));
            var fan = GpuFans.Reading(new[] { (Of(FanRpm), Of(FanPercent)) });      // one speed for the whole card
            return new GpuSensorReading(core, hot, memory, GpuPowerW: watts, GpuDriver: any ? "AMD driver" : "", HotSpotFromDriver: !double.IsNaN(hot), FanRpms: fan.FanRpms, FanPct: fan.FanPct);
        }
    }

    /// <summary>
    /// Temperatures, power and fan speed straight from the AMD driver (atiadlxx.dll, AMD's ADL library, installed with the driver).
    /// Written from AMD's published header files; never tried on an AMD card.
    /// </summary>
    public sealed class AmdGpuSource : NativeGpuSource
    {
        public const string Dll = "atiadlxx.dll";

        private const int SensorCount = 256, SensorDataSize = 4 + SensorCount * 8;

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate IntPtr Allocate(int bytes);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Main_Control_Create(Allocate allocate, int onlyConnected, out IntPtr context);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Main_Control_Destroy(IntPtr context);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, out int count);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr context, [In, Out] byte[] adapters, int size);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_New_QueryPMLogData_Get(IntPtr context, int adapter, [In, Out] byte[] sensors);

        private static readonly Allocate Allocator = Marshal.AllocCoTaskMem;      // held here so it outlives the calls the driver makes to it

        private readonly GpuCard _card;
        private IntPtr _context;
        private int _adapter;

        public AmdGpuSource(GpuCard card) => _card = card;

        protected override bool SetUp()
        {
            if (_context != IntPtr.Zero) ADL2_Main_Control_Destroy(_context);
            _context = IntPtr.Zero;
            if (ADL2_Main_Control_Create(Allocator, 1, out _context) != 0) { _context = IntPtr.Zero; return false; }
            if (ADL2_Adapter_NumberOfAdapters_Get(_context, out int count) != 0 || count < 1 || count > 256) return false;
            var adapters = new byte[count * AmdDecoder.AdapterInfoSize];
            if (ADL2_Adapter_AdapterInfo_Get(_context, adapters, adapters.Length) != 0) return false;
            if (AmdDecoder.FindAdapter(adapters, _card.Bus) is not { } found) return false;
            _adapter = found;
            return true;
        }

        protected override GpuSensorReading? Ask()
        {
            var data = new byte[SensorDataSize];
            BitConverter.GetBytes(SensorDataSize).CopyTo(data, 0);
            if (ADL2_New_QueryPMLogData_Get(_context, _adapter, data) != 0) return null;
            return AmdDecoder.Decode(id => BitConverter.ToInt32(data, 4 + id * 8) != 0 ? BitConverter.ToInt32(data, 8 + id * 8) : null, _card.BuiltIn);
        }
    }
}
