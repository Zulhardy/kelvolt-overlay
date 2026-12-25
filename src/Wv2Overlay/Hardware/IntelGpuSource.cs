using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    public static class IntelDecoder
    {
        // Places in ctl_power_telemetry_t, version 1, from Intel's igcl_api.h
        private const int Time = 8, Temperature = 104, MemoryTemperature = 352, CardEnergy = 384, Fans = 688;
        private const int TypeAt = 8, ValueAt = 16, ItemSize = 24, FanCount = 5;

        /// <summary>
        /// Power is the energy used between two readings. Only the whole card's energy counts: a processor's own graphics give
        /// theirs as "chip" energy, which on a UHD 770 looked like the whole processor's.
        /// </summary>
        public static GpuSensorReading Decode(byte[] now, byte[]? before)
        {
            double core = GpuLimits.Celsius(Item(now, Temperature)), memory = GpuLimits.Celsius(Item(now, MemoryTemperature)), watts = double.NaN;
            if (before != null)
            {
                double seconds = Item(now, Time) - Item(before, Time);
                if (seconds > 0) watts = GpuLimits.Watts((Item(now, CardEnergy) - Item(before, CardEnergy)) / seconds);
            }
            var fans = GpuFans.Reading(Enumerable.Range(0, FanCount).Select(i => (Item(now, Fans + i * ItemSize), double.NaN)).ToArray());
            bool any = !(double.IsNaN(core) && double.IsNaN(memory) && double.IsNaN(watts));
            return new GpuSensorReading(core, double.NaN, memory, GpuPowerW: watts, GpuDriver: any ? "Intel driver" : "", FanRpms: fans.FanRpms);
        }

        private static double Item(byte[] data, int at)
        {
            if (data[at] == 0) return double.NaN;      // the chip does not have it
            return BitConverter.ToInt32(data, at + TypeAt) switch
            {
                4 => BitConverter.ToInt32(data, at + ValueAt),
                5 => BitConverter.ToUInt32(data, at + ValueAt),
                6 => BitConverter.ToInt64(data, at + ValueAt),
                7 => BitConverter.ToUInt64(data, at + ValueAt),
                8 => BitConverter.ToSingle(data, at + ValueAt),
                9 => BitConverter.ToDouble(data, at + ValueAt),
                _ => double.NaN,
            };
        }
    }

    /// <summary>
    /// Temperatures, power and fan speeds straight from the Intel driver (ControlLib.dll, Intel's IGCL library, installed with the driver).
    /// Tried on a UHD 770, which gives none of them; never tried on an Arc card.
    /// </summary>
    public sealed class IntelGpuSource : NativeGpuSource
    {
        public const string Dll = "ControlLib.dll";

        private const int InitSize = 36, PropertiesSize = 320, TelemetrySize = 1024, ApiVersion = 0x00010001, UseLevelZero = 1;

        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ctlInit([In, Out] byte[] args, out IntPtr api);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ctlClose(IntPtr api);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ctlEnumerateDevices(IntPtr api, ref uint count, [In, Out] IntPtr[]? devices);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ctlGetDeviceProperties(IntPtr device, IntPtr properties);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int ctlPowerTelemetryGet(IntPtr device, [In, Out] byte[] telemetry);

        private readonly GpuCard _card;
        private IntPtr _api, _device;
        private byte[]? _before;

        public IntelGpuSource(GpuCard card) => _card = card;

        protected override bool SetUp()
        {
            if (_api != IntPtr.Zero) ctlClose(_api);
            _api = IntPtr.Zero;
            _before = null;
            var args = new byte[InitSize];
            BitConverter.GetBytes(InitSize).CopyTo(args, 0);
            BitConverter.GetBytes(ApiVersion).CopyTo(args, 8);
            BitConverter.GetBytes(UseLevelZero).CopyTo(args, 12);
            if (ctlInit(args, out _api) != 0) { _api = IntPtr.Zero; return false; }

            uint count = 0;
            if (ctlEnumerateDevices(_api, ref count, null) != 0 || count == 0 || count > 64) return false;
            var devices = new IntPtr[count];
            if (ctlEnumerateDevices(_api, ref count, devices) != 0) return false;
            long luid = (GpuCards.FindAgain(_card) ?? _card).Luid;
            foreach (var device in devices)
                if (device != IntPtr.Zero && LuidOf(device) == luid) { _device = device; return true; }
            return false;
        }

        private static long? LuidOf(IntPtr device)
        {
            IntPtr properties = Marshal.AllocHGlobal(PropertiesSize + 8), luid = properties + PropertiesSize;
            try
            {
                Marshal.Copy(new byte[PropertiesSize + 8], 0, properties, PropertiesSize + 8);
                Marshal.WriteInt32(properties, 0, PropertiesSize);
                Marshal.WriteByte(properties, 4, 2);
                Marshal.WriteIntPtr(properties, 8, luid);
                Marshal.WriteInt32(properties, 16, 8);
                return ctlGetDeviceProperties(device, properties) == 0 ? Marshal.ReadInt64(luid) : null;
            }
            finally { Marshal.FreeHGlobal(properties); }
        }

        protected override GpuSensorReading? Ask()
        {
            var now = new byte[TelemetrySize];
            BitConverter.GetBytes(TelemetrySize).CopyTo(now, 0);
            now[4] = 1;
            if (ctlPowerTelemetryGet(_device, now) != 0) return null;
            var reading = IntelDecoder.Decode(now, _before);
            _before = now;
            return reading;
        }
    }
}
