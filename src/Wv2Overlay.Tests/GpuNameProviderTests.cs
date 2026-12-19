using System.Linq;
using Wv2Overlay.Hardware;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class GpuNameProviderTests
    {
        private static GpuAdapter Nvidia = new GpuAdapter("NVIDIA GeForce RTX 5090", @"PCI\VEN_10DE&DEV_2B85&SUBSYS_F3181569&REV_A1");
        private static GpuAdapter Intel = new GpuAdapter("Intel(R) UHD Graphics 770", @"PCI\VEN_8086&DEV_A780&SUBSYS_D0001458&REV_04");
        private static GpuAdapter Amd = new GpuAdapter("AMD Radeon RX 9070", @"PCI\VEN_1002&DEV_1234&SUBSYS_00000000&REV_C0");
        private static GpuAdapter Basic = new GpuAdapter("Microsoft Basic Display Adapter", @"ROOT\BASICDISPLAY");

        [Fact] public void Discrete_beats_integrated() =>
            Assert.Equal("NVIDIA GeForce RTX 5090", GpuNameProvider.Pick(new[] { Nvidia, Intel }));

        [Fact] public void Order_does_not_matter() =>
            Assert.Equal("NVIDIA GeForce RTX 5090", GpuNameProvider.Pick(new[] { Intel, Nvidia }));

        [Fact] public void Only_integrated_is_used() =>
            Assert.Equal("Intel(R) UHD Graphics 770", GpuNameProvider.Pick(new[] { Intel }));

        [Fact] public void Amd_beats_intel() =>
            Assert.Equal("AMD Radeon RX 9070", GpuNameProvider.Pick(new[] { Intel, Amd }));

        [Fact] public void Empty_gives_null() =>
            Assert.Null(GpuNameProvider.Pick(Enumerable.Empty<GpuAdapter>()));

        [Fact] public void Basic_display_adapter_is_last_resort()
        {
            Assert.Equal("Intel(R) UHD Graphics 770", GpuNameProvider.Pick(new[] { Basic, Intel }));
            Assert.Equal("Microsoft Basic Display Adapter", GpuNameProvider.Pick(new[] { Basic }));
        }

        [Fact] public void Blank_names_are_ignored() =>
            Assert.Equal("NVIDIA GeForce RTX 5090", GpuNameProvider.Pick(new[] { new GpuAdapter("  ", @"PCI\VEN_10DE&DEV_0001"), Nvidia }));
    }
}
