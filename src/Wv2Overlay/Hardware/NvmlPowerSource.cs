using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// The whole card's power straight from the NVIDIA driver (nvml.dll). A failed read gives NaN, and
    /// <see cref="NvmlSession"/> finds the driver again after an update or sleep; a missing DLL or entry point marks the source unavailable for good.
    /// </summary>
    public sealed class NvmlPowerSource : IGpuSensorSource
    {
        private readonly Func<double> _readMilliwatts;
        private bool _unavailable;

        public NvmlPowerSource() => _readMilliwatts = ReadFromDriver;

        /// <param name="readMilliwatts">The card's power in milliwatts; NaN when the read failed.</param>
        public NvmlPowerSource(Func<double> readMilliwatts) => _readMilliwatts = readMilliwatts;

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint milliwatts);

        public GpuSensorReading Read()
        {
            if (_unavailable) return GpuSensorReading.Unavailable;
            try { return GpuSensorReading.Unavailable with { GpuPowerW = GpuLimits.Watts(_readMilliwatts() / 1000) }; }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException
                                       || ex is MarshalDirectiveException || ex is SEHException)
            {
                _unavailable = true;
                System.Diagnostics.Trace.TraceWarning("GPU power unavailable: " + ex.Message);
                return GpuSensorReading.Unavailable;
            }
        }

        private static double ReadFromDriver()
        {
            uint milliwatts = 0;
            return NvmlSession.Shared.Ask(device => nvmlDeviceGetPowerUsage(device, out milliwatts)) ? milliwatts : double.NaN;
        }
    }
}
