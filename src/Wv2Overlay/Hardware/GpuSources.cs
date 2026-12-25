using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Wv2Overlay.Hardware
{
    /// <summary>Where a card's readings come from, by its brand. The first source to give a value wins (see <see cref="GpuSensorPoller.Merge"/>).</summary>
    public static class GpuSources
    {
        /// <param name="noteFolder">Where the note about a driver that crashed the app is kept.</param>
        public static IReadOnlyList<IGpuSensorSource> For(GpuCard? card, string noteFolder) => card?.Brand switch
        {
            GpuBrand.Nvidia when PinSensorCards.Find(card) != null => Nvidia().Append(Guarded(new NvapiPinSource(card), NvapiPinSource.Dll, noteFolder, "nvidia-pins.txt")).ToArray(),
            null or GpuBrand.Nvidia => Nvidia(),
            GpuBrand.Amd => new IGpuSensorSource[] { Guarded(new AmdGpuSource(card), AmdGpuSource.Dll, noteFolder, "amd-driver.txt"), new WindowsGpuSource(card) },
            GpuBrand.Intel => new IGpuSensorSource[] { Guarded(new IntelGpuSource(card), IntelGpuSource.Dll, noteFolder, "intel-driver.txt"), new WindowsGpuSource(card) },
            _ => new IGpuSensorSource[] { new WindowsGpuSource(card) },
        };

        private static IGpuSensorSource[] Nvidia() =>
            new IGpuSensorSource[] { new NvapiThermalSource(), new NvmlClockSource(), new NvmlUsageSource(), new NvmlPowerSource(), new NvmlFanSource() };

        /// <summary>What the Readings menu names as the source until a driver has answered.</summary>
        public static string FirstLabel(GpuCard? card) => card?.Brand is null or GpuBrand.Nvidia ? "NVIDIA driver" : "Windows";

        /// <summary>The note holds this app's version too, so a newer KelVolt also tries a driver again.</summary>
        private static GuardedGpuSource Guarded(IDriverSource driver, string dll, string noteFolder, string note)
        {
            string version = DriverGuard.VersionOf(dll);
            if (version.Length > 0) version += " with KelVolt " + typeof(GpuSources).Assembly.GetName().Version;
            return new GuardedGpuSource(driver, Path.Combine(noteFolder, note), version);
        }
    }
}
