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
    /// Core and memory temperature straight from the NVIDIA driver (nvapi64.dll). Verified on an RTX 5090 only. A missing file or
    /// function turns it off for good; a failed call opens the connection to the driver again, as after a driver restart or sleep.
    /// </summary>
    public sealed class NvapiThermalSource : NativeGpuSource
    {
        public const uint IdInitialize = 0x0150E828, IdUnload = 0xD22BDD7E, IdEnumPhysicalGpus = 0xE5AC921F, IdGetThermalSensors = 0x65FE3AAD;

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        public struct NvThermalSensors
        {
            public uint Version;
            public uint Mask;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public int[] Reserved;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public int[] Temperatures;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int PlainFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int EnumGpusFn([Out, MarshalAs(UnmanagedType.LPArray, SizeConst = 64)] IntPtr[] handles, out int count);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int GetSensorsFn(IntPtr handle, ref NvThermalSensors sensors);

        [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern IntPtr QueryInterface(uint id);

        private readonly Func<uint, Delegate?> _find;
        private bool _open;
        private IntPtr _gpu;
        private uint _mask;
        private GetSensorsFn? _getSensors;

        public NvapiThermalSource() : this(InDriver) { }

        /// <param name="find">The driver's function for an id, as one of the delegates above; null when it has none.</param>
        public NvapiThermalSource(Func<uint, Delegate?> find) => _find = find;

        /// <summary>The function in the installed driver, as one of another source's delegates.</summary>
        internal static Delegate? InDriver<T>(uint id) where T : Delegate
        {
            IntPtr p = QueryInterface(id);
            return p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer<T>(p);
        }

        /// <summary>The function in the installed driver.</summary>
        public static Delegate? InDriver(uint id)
        {
            IntPtr p = QueryInterface(id);
            if (p == IntPtr.Zero) return null;
            return id switch
            {
                IdEnumPhysicalGpus => Marshal.GetDelegateForFunctionPointer<EnumGpusFn>(p),
                IdGetThermalSensors => Marshal.GetDelegateForFunctionPointer<GetSensorsFn>(p),
                _ => Marshal.GetDelegateForFunctionPointer<PlainFn>(p),
            };
        }

        /// <summary>A driver that just restarted has given the card another handle, so one failed answer asks again with a new one.</summary>
        protected override GpuSensorReading? Ask() => AskOnce() ?? (SetUp() ? AskOnce() : null);

        private GpuSensorReading? AskOnce()
        {
            var s = NewStruct(_mask);
            if (_getSensors!(_gpu, ref s) != 0) return null;
            var (core, mem) = NvapiThermalDecoder.Decode(s.Temperatures);
            return new GpuSensorReading(core, double.NaN, mem);
        }

        private static NvThermalSensors NewStruct(uint mask) => new NvThermalSensors
        {
            Version = (uint)(Marshal.SizeOf<NvThermalSensors>() | (2 << 16)),
            Mask = mask,
            Reserved = new int[8],
            Temperatures = new int[32],
        };

        protected override bool SetUp()
        {
            Close();
            var init = Function<PlainFn>(IdInitialize);
            var enumGpus = Function<EnumGpusFn>(IdEnumPhysicalGpus);
            var get = Function<GetSensorsFn>(IdGetThermalSensors);
            if (init() != 0) return false;
            _open = true;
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
            _mask = good;
            return good != 0;
        }

        /// <summary>
        /// Closes the connection, once for each time it was opened: while it is open, opening it again does nothing. A card's handle must
        /// not be used after this, as that crashes the app, so it is forgotten first.
        /// </summary>
        private void Close()
        {
            _gpu = IntPtr.Zero;
            _getSensors = null;
            if (!_open) return;
            _open = false;
            (_find(IdUnload) as PlainFn)?.Invoke();
        }

        private T Function<T>(uint id) where T : Delegate =>
            _find(id) as T ?? throw new EntryPointNotFoundException($"nvapi64.dll has no function 0x{id:X8}");
    }
}
