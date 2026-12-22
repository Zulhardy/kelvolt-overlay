using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>The speed the memory modules are set to, in MT/s (NaN when unknown), and their kind, such as "DDR5" (empty when unknown).</summary>
    public readonly record struct RamModules(double SpeedMTs, string Kind);

    /// <summary>The PC's own memory, from Windows: how much is in use, and what the BIOS says about the modules. No administrator rights or driver needed.</summary>
    public static class SystemMemory
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Status
        {
            public uint Length, Load;
            public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
        }

        private const uint Smbios = 0x52534D42;   // 'RSMB'

        [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref Status status);
        [DllImport("kernel32.dll")] private static extern uint GetSystemFirmwareTable(uint provider, uint table, byte[]? buffer, uint size);

        private static readonly Lazy<RamModules> LazyModules = new Lazy<RamModules>(ReadModules);
        private static readonly Lazy<double> LazyTotal = new Lazy<double>(() => ReadUsage().TotalMiB / 1024);

        /// <summary>Set when the PC starts and fixed until it restarts, so read once.</summary>
        public static RamModules Modules => LazyModules.Value;

        /// <summary>The memory Windows can use; NaN if it will not say.</summary>
        public static double TotalGB => LazyTotal.Value;

        public static (double UsedMiB, double TotalMiB) ReadUsage()
        {
            var s = new Status { Length = (uint)Marshal.SizeOf<Status>() };
            const double MiB = 1024 * 1024;
            return GlobalMemoryStatusEx(ref s) ? ((s.TotalPhys - s.AvailPhys) / MiB, s.TotalPhys / MiB) : (double.NaN, double.NaN);
        }

        private static RamModules ReadModules()
        {
            try
            {
                uint size = GetSystemFirmwareTable(Smbios, 0, null, 0);
                if (size == 0) return new RamModules(double.NaN, "");
                var table = new byte[size];
                return GetSystemFirmwareTable(Smbios, 0, table, size) == size ? Parse(table) : new RamModules(double.NaN, "");
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Memory modules unavailable: " + ex.Message);
                return new RamModules(double.NaN, "");
            }
        }

        /// <summary>Finds the first filled memory slot (SMBIOS structure type 17) in the raw table Windows returns; all modules run at one speed.</summary>
        public static RamModules Parse(ReadOnlySpan<byte> raw)
        {
            const int Header = 8;
            for (int at = Header; at + 4 <= raw.Length;)
            {
                int type = raw[at], length = raw[at + 1];
                if (length < 4 || at + length > raw.Length) break;
                var item = raw.Slice(at, length);
                if (type == 17 && length >= 0x17 && Word(item, 0x0C) != 0)      // 0 is an empty slot
                {
                    double speed = Speed(item, 0x20, 0x58);                      // what it is set to...
                    if (double.IsNaN(speed)) speed = Speed(item, 0x15, 0x54);    // ...or, on an old BIOS, what it is rated for
                    return new RamModules(speed, Kind(item[0x12]));
                }
                at += length;
                while (at + 1 < raw.Length && (raw[at] != 0 || raw[at + 1] != 0)) at++;   // the structure's texts end with two zeros
                at += 2;
            }
            return new RamModules(double.NaN, "");
        }

        private static int Word(ReadOnlySpan<byte> item, int offset) => item[offset] | item[offset + 1] << 8;

        private static double Speed(ReadOnlySpan<byte> item, int offset, int extended)
        {
            if (offset + 2 > item.Length) return double.NaN;
            int speed = Word(item, offset);
            if (speed == 0xFFFF) speed = extended + 4 <= item.Length ? Word(item, extended) | (Word(item, extended + 2) & 0x7FFF) << 16 : 0;
            return speed > 0 ? speed : double.NaN;
        }

        private static string Kind(byte type) => type switch
        {
            0x18 => "DDR3", 0x1A => "DDR4", 0x1D => "LPDDR3", 0x1E => "LPDDR4", 0x22 => "DDR5", 0x23 => "LPDDR5", _ => "",
        };
    }

    /// <summary>System RAM in use, and the speed it is set to.</summary>
    public sealed class SystemMemorySource : IGpuSensorSource
    {
        public GpuSensorReading Read()
        {
            var (used, total) = SystemMemory.ReadUsage();
            return GpuSensorReading.Unavailable with { RamUsedMiB = used, RamTotalMiB = total, RamSpeedMTs = SystemMemory.Modules.SpeedMTs };
        }
    }
}
