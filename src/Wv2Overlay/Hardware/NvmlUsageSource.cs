using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// VRAM used and GPU load straight from the NVIDIA driver (nvml.dll). A failed read gives NaN and re-initialises on the
    /// next poll (driver update, sleep/resume); a missing DLL or entry point marks the source unavailable for good.
    /// </summary>
    public sealed class NvmlUsageSource : IGpuSensorSource
    {
        private readonly Func<(double UsedMiB, double TotalMiB, double GpuLoadPct)?> _read;
        private bool _initialised, _unavailable;
        private IntPtr _device;

        public NvmlUsageSource() => _read = ReadFromDriver;

        /// <param name="read">Used and total VRAM in MiB and the GPU load in percent; null when the read failed.</param>
        public NvmlUsageSource(Func<(double UsedMiB, double TotalMiB, double GpuLoadPct)?> read) => _read = read;

        [StructLayout(LayoutKind.Sequential)] private struct NvmlMemory { public ulong Total, Free, Used; }
        [StructLayout(LayoutKind.Sequential)] private struct NvmlUtilization { public uint Gpu, Memory; }

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlInit_v2();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out NvmlMemory memory);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out NvmlUtilization utilization);

        public GpuSensorReading Read()
        {
            if (_unavailable) return GpuSensorReading.Unavailable;
            try
            {
                if (_read() is not { } u) return GpuSensorReading.Unavailable;
                return GpuSensorReading.Unavailable with { VramUsedMiB = u.UsedMiB, VramTotalMiB = u.TotalMiB, GpuLoadPct = u.GpuLoadPct };
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException
                                       || ex is MarshalDirectiveException || ex is AccessViolationException || ex is SEHException)
            {
                _unavailable = true;
                System.Diagnostics.Trace.TraceWarning("GPU usage unavailable: " + ex.Message);
                return GpuSensorReading.Unavailable;
            }
        }

        private (double, double, double)? ReadFromDriver()
        {
            if (!_initialised)
            {
                if (nvmlInit_v2() != 0 || nvmlDeviceGetHandleByIndex_v2(0, out _device) != 0) return null;
                _initialised = true;
            }
            if (nvmlDeviceGetMemoryInfo(_device, out var memory) == 0 && nvmlDeviceGetUtilizationRates(_device, out var load) == 0)
                return (memory.Used / 1048576.0, memory.Total / 1048576.0, load.Gpu);
            _initialised = false;
            return null;
        }
    }
}
