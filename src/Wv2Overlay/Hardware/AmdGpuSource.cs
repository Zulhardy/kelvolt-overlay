using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    public static class AmdDecoder
    {
        // ADL_PMLOG_SENSORS in AMD's adl_defines.h
        private const int Edge = 8, Memory = 9, ChipPower = 23, HotSpot = 27, BoardPower = 73;

        /// <param name="sensor">The value of one of the driver's sensors; null when the card does not have it.</param>
        public static GpuSensorReading Decode(Func<int, int?> sensor)
        {
            double Of(int id) => sensor(id) ?? double.NaN;
            double core = GpuLimits.Celsius(Of(Edge)), memory = GpuLimits.Celsius(Of(Memory)), hot = GpuLimits.Celsius(Of(HotSpot));
            double watts = GpuLimits.Watts(Of(BoardPower));
            if (double.IsNaN(watts)) watts = GpuLimits.Watts(Of(ChipPower));      // older cards only know the chip's own
            bool any = !(double.IsNaN(core) && double.IsNaN(memory) && double.IsNaN(hot) && double.IsNaN(watts));
            return new GpuSensorReading(core, hot, memory, GpuPowerW: watts, GpuDriver: any ? "AMD driver" : "", HotSpotFromDriver: !double.IsNaN(hot));
        }
    }

    /// <summary>
    /// Temperatures and power straight from the AMD driver (atiadlxx.dll, AMD's ADL library, installed with the driver).
    /// Written from AMD's published header files; never tried on an AMD card.
    /// </summary>
    public sealed class AmdGpuSource : NativeGpuSource
    {
        public const string Dll = "atiadlxx.dll";

        private const int AdapterInfoSize = 1572, IndexAt = 4, BusAt = 264, PresentAt = 792;
        private const int SensorCount = 256, SensorDataSize = 4 + SensorCount * 8;

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate IntPtr Allocate(int bytes);

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Main_Control_Create(Allocate allocate, int onlyConnected, out IntPtr context);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Main_Control_Destroy(IntPtr context);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr context, out int count);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr context, [In, Out] byte[] adapters, int size);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ADL2_New_QueryPMLogData_Get(IntPtr context, int adapter, [In, Out] byte[] sensors);

        private static readonly Allocate Allocator = Marshal.AllocCoTaskMem;      // held here so it outlives the calls the driver makes to it

        private readonly int _bus;
        private IntPtr _context;
        private int _adapter;

        public AmdGpuSource(GpuCard card) => _bus = card.Bus;

        protected override bool SetUp()
        {
            if (_context != IntPtr.Zero) ADL2_Main_Control_Destroy(_context);
            _context = IntPtr.Zero;
            if (ADL2_Main_Control_Create(Allocator, 1, out _context) != 0) { _context = IntPtr.Zero; return false; }
            if (ADL2_Adapter_NumberOfAdapters_Get(_context, out int count) != 0 || count < 1 || count > 256) return false;
            var adapters = new byte[count * AdapterInfoSize];
            if (ADL2_Adapter_AdapterInfo_Get(_context, adapters, adapters.Length) != 0) return false;
            for (int at = 0; at < adapters.Length; at += AdapterInfoSize)      // one card has an entry per display output
            {
                if (BitConverter.ToInt32(adapters, at + BusAt) != _bus || BitConverter.ToInt32(adapters, at + PresentAt) == 0) continue;
                _adapter = BitConverter.ToInt32(adapters, at + IndexAt);
                return true;
            }
            return false;
        }

        protected override GpuSensorReading? Ask()
        {
            var data = new byte[SensorDataSize];
            BitConverter.GetBytes(SensorDataSize).CopyTo(data, 0);
            if (ADL2_New_QueryPMLogData_Get(_context, _adapter, data) != 0) return null;
            return AmdDecoder.Decode(id => BitConverter.ToInt32(data, 4 + id * 8) != 0 ? BitConverter.ToInt32(data, 8 + id * 8) : null);
        }
    }
}
