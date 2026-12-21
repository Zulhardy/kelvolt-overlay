using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    public static class NvapiThermalDecoder
    {
        private const double MinPlausibleC = -40, MaxPlausibleC = 150;

        /// <summary>Raw NVAPI thermal sensor array (1/256 °C): index 1 = core, index 2 = memory on RTX 50. Invalid values are NaN.</summary>
        public static (double CoreC, double MemoryC) Decode(int[] raw)
        {
            static double One(int[] a, int i)
            {
                if (a.Length <= i) return double.NaN;
                double c = a[i] / 256.0;
                return c >= MinPlausibleC && c <= MaxPlausibleC && a[i] != 0 && c != 255.0 ? c : double.NaN;
            }
            return (One(raw, 1), One(raw, 2));
        }
    }

    /// <summary>
    /// Core and memory temperature straight from the NVIDIA driver (nvapi64.dll). Verified on an RTX 5090 only; any failure
    /// (no DLL, no NVIDIA GPU, non-OK status) marks the source unavailable for good and returns NaNs.
    /// </summary>
    public sealed class NvapiThermalSource : IGpuSensorSource
    {
        private const uint IdInitialize = 0x0150E828, IdEnumPhysicalGpus = 0xE5AC921F, IdGetThermalSensors = 0x65FE3AAD;

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct NvThermalSensors
        {
            public uint Version;
            public uint Mask;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public int[] Reserved;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public int[] Temperatures;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int InitializeFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int EnumGpusFn([Out, MarshalAs(UnmanagedType.LPArray, SizeConst = 64)] IntPtr[] handles, out int count);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetSensorsFn(IntPtr handle, ref NvThermalSensors sensors);

        [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr QueryInterface(uint id);

        private bool _initialised, _unavailable;
        private IntPtr _gpu;
        private uint _mask;
        private GetSensorsFn? _getSensors;

        public GpuSensorReading Read()
        {
            if (_unavailable) return GpuSensorReading.Unavailable;
            try
            {
                if (!_initialised && !Initialise()) { _unavailable = true; return GpuSensorReading.Unavailable; }
                var s = NewStruct(_mask);
                if (_getSensors!(_gpu, ref s) != 0) return GpuSensorReading.Unavailable;
                var (core, mem) = NvapiThermalDecoder.Decode(s.Temperatures);
                return new GpuSensorReading(core, double.NaN, mem);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException
                                       || ex is MarshalDirectiveException || ex is AccessViolationException || ex is SEHException)
            {
                _unavailable = true;
                return GpuSensorReading.Unavailable;
            }
        }

        private static NvThermalSensors NewStruct(uint mask) => new NvThermalSensors
        {
            Version = (uint)(Marshal.SizeOf<NvThermalSensors>() | (2 << 16)),
            Mask = mask,
            Reserved = new int[8],
            Temperatures = new int[32],
        };

        private bool Initialise()
        {
            var init = Bind<InitializeFn>(IdInitialize);
            var enumGpus = Bind<EnumGpusFn>(IdEnumPhysicalGpus);
            var get = Bind<GetSensorsFn>(IdGetThermalSensors);
            if (init == null || enumGpus == null || get == null) return false;
            if (init() != 0) return false;
            var handles = new IntPtr[64];
            if (enumGpus(handles, out int count) != 0 || count < 1) return false;
            _gpu = handles[0];
            _getSensors = get;

            // Find the widest sensor mask the driver accepts (as other NVAPI users do).
            uint good = 0;
            for (int bit = 0; bit < 32; bit++)
            {
                var probe = NewStruct(1u << bit);
                if (get(_gpu, ref probe) != 0) break;
                good = bit == 31 ? uint.MaxValue : (1u << (bit + 1)) - 1;
            }
            if (good == 0) return false;
            _mask = good;
            _initialised = true;
            return true;
        }

        private static T? Bind<T>(uint id) where T : Delegate
        {
            IntPtr p = QueryInterface(id);
            return p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(p);
        }
    }
}
