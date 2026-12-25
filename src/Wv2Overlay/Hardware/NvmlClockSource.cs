using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// Core and memory clock straight from the NVIDIA driver (nvml.dll). A failed read gives NaN, and
    /// <see cref="NvmlSession"/> finds the driver again after an update or sleep; a missing DLL or entry point marks the source unavailable for good.
    /// </summary>
    public sealed class NvmlClockSource : IGpuSensorSource
    {
        private const int Graphics = 0, Memory = 2;

        // NVML reports the memory data rate; GPU-Z shows 1/8 of it on GDDR6X and GDDR7 (plain GDDR6 would be 1/4).
        private const double MemoryDivisor = 8;

        private readonly Func<int, double> _readRawMHz;
        private bool _unavailable;

        public NvmlClockSource() => _readRawMHz = ReadFromDriver;

        /// <param name="readRawMHz">NVML clock type (0 graphics, 2 memory) to MHz; NaN when the read failed.</param>
        public NvmlClockSource(Func<int, double> readRawMHz) => _readRawMHz = readRawMHz;

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetClockInfo(IntPtr device, int type, out uint mhz);

        public GpuSensorReading Read()
        {
            if (_unavailable) return GpuSensorReading.Unavailable;
            try
            {
                return GpuSensorReading.Unavailable with { CoreMHz = _readRawMHz(Graphics), MemoryMHz = _readRawMHz(Memory) / MemoryDivisor };
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException
                                       || ex is MarshalDirectiveException || ex is AccessViolationException || ex is SEHException)
            {
                _unavailable = true;
                System.Diagnostics.Trace.TraceWarning("GPU clocks unavailable: " + ex.Message);
                return GpuSensorReading.Unavailable;
            }
        }

        private static double ReadFromDriver(int type)
        {
            uint mhz = 0;
            return NvmlSession.Shared.Ask(device => nvmlDeviceGetClockInfo(device, type, out mhz)) ? mhz : double.NaN;
        }
    }
}
