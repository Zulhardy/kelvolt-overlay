using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// The whole card's power straight from the NVIDIA driver (nvml.dll). A failed read gives NaN and re-initialises on the
    /// next poll (driver update, sleep/resume); a missing DLL or entry point marks the source unavailable for good.
    /// </summary>
    public sealed class NvmlPowerSource : IGpuSensorSource
    {
        private readonly Func<double> _readMilliwatts;
        private bool _initialised, _unavailable;
        private IntPtr _device;

        public NvmlPowerSource() => _readMilliwatts = ReadFromDriver;

        /// <param name="readMilliwatts">The card's power in milliwatts; NaN when the read failed.</param>
        public NvmlPowerSource(Func<double> readMilliwatts) => _readMilliwatts = readMilliwatts;

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlInit_v2();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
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

        private double ReadFromDriver()
        {
            if (!_initialised)
            {
                if (nvmlInit_v2() != 0 || nvmlDeviceGetHandleByIndex_v2(0, out _device) != 0) return double.NaN;
                _initialised = true;
            }
            if (nvmlDeviceGetPowerUsage(_device, out uint milliwatts) == 0) return milliwatts;
            _initialised = false;
            return double.NaN;
        }
    }
}
