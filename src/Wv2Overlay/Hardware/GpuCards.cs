using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Wv2Overlay.Hardware
{
    public enum GpuBrand { Other, Nvidia, Amd, Intel }

    /// <summary>One graphics chip of this PC. Luid is the id Windows knows it by, Integrated the processor's own graphics, Software an adapter that is no chip.
    /// Subsystem says which maker's card it is: the maker in the low half, the model in the high half.</summary>
    public sealed record GpuCard(string Name, GpuBrand Brand, long Luid, int Bus, double OwnMemoryMiB, double SharedMemoryMiB, bool Integrated, bool Software, uint Subsystem = 0)
    {
        /// <summary>Below this a chip is taken to have no memory of its own, only a small reserved part, and to work in the PC's memory.</summary>
        private const double OwnMemoryNeededMiB = 1024;

        public bool SharesMemory => OwnMemoryMiB < OwnMemoryNeededMiB;

        /// <summary>
        /// The processor's own graphics. Windows only marks them where there is a card too, and handhelds set gigabytes aside
        /// for them, so AMD's are also told by their name: "Radeon 780M Graphics", where a card is "Radeon RX 7900 XT".
        /// </summary>
        public bool BuiltIn => Integrated || SharesMemory || (Brand == GpuBrand.Amd && Name.EndsWith("Graphics", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The graphics chips of this PC, and the one whose readings the overlay shows.</summary>
    public static class GpuCards
    {
        private const int MemorySizes = 3, Address = 6, Names = 8, Kind = 15, DeviceIds = 31;
        private const int DrawsFlag = 0x1, SoftwareFlag = 0x4, IntegratedFlag = 0x20, VirtualDisplayFlag = 0x40;
        private const double MiB = 1048576;

        private static readonly Lazy<GpuCard?> Picked = new Lazy<GpuCard?>(() => Pick(List()));

        /// <summary>The card to show, chosen once per run; null when Windows lists none.</summary>
        public static GpuCard? Current => Picked.Value;

        /// <summary>False for Windows' software renderer and for virtual displays, such as remote desktop programs add.</summary>
        public static bool IsReal(int flags) => (flags & DrawsFlag) != 0 && (flags & (SoftwareFlag | VirtualDisplayFlag)) == 0;

        public static GpuBrand BrandOf(uint vendorId) => vendorId switch
        {
            0x10DE => GpuBrand.Nvidia,
            0x1002 => GpuBrand.Amd,
            0x8086 => GpuBrand.Intel,
            _ => GpuBrand.Other,
        };

        /// <summary>A graphics card before the processor's own graphics, then the one with the most memory of its own.</summary>
        public static GpuCard? Pick(IEnumerable<GpuCard> cards) =>
            cards.Where(c => !c.Software).OrderBy(c => c.Integrated).ThenByDescending(c => c.OwnMemoryMiB).FirstOrDefault();

        /// <summary>The same card under the id it has now, which changes when its driver restarts; null when it is not there.</summary>
        public static GpuCard? FindAgain(GpuCard card) => List().FirstOrDefault(c => c.Name == card.Name && c.Bus == card.Bus);

        public static IReadOnlyList<GpuCard> List()
        {
            try { return Kmt.Adapters().Select(Describe).OfType<GpuCard>().ToList(); }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                System.Diagnostics.Trace.TraceWarning("Graphics chips unavailable: " + ex.Message);
                return Array.Empty<GpuCard>();
            }
        }

        private static GpuCard? Describe(long luid)
        {
            byte[] names = new byte[2080], kind = new byte[4], sizes = new byte[24], address = new byte[12], ids = new byte[28];
            if (!Kmt.Query(luid, Names, names) || !Kmt.Query(luid, Kind, kind) || !Kmt.Query(luid, DeviceIds, ids)) return null;
            string name = Encoding.Unicode.GetString(names, 0, 520).Split('\0')[0].Trim();
            if (name.Length == 0) return null;
            Kmt.Query(luid, MemorySizes, sizes);
            int bus = Kmt.Query(luid, Address, address) ? BitConverter.ToInt32(address, 0) : -1;
            int flags = BitConverter.ToInt32(kind, 0);
            return new GpuCard(name, BrandOf(BitConverter.ToUInt32(ids, 4)), luid, bus, BitConverter.ToInt64(sizes, 0) / MiB, BitConverter.ToInt64(sizes, 16) / MiB,
                (flags & IntegratedFlag) != 0, !IsReal(flags),
                BitConverter.ToUInt32(ids, 16) << 16 | BitConverter.ToUInt32(ids, 12) & 0xFFFF);
        }
    }
}
