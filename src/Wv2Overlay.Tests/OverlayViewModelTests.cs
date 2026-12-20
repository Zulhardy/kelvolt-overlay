using System.ComponentModel;
using System.Linq;
using Wv2Overlay.Device;
using Wv2Overlay.Display;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class OverlayViewModelTests
    {
        private static SensorFrame Frame(params double[] amps) =>
            new SensorFrame(amps, new double[6], amps.Sum(), 12.0);

        [Fact]
        public void Has_six_labelled_tiles_showing_dashes_before_any_data()
        {
            var vm = new OverlayViewModel();
            Assert.Equal(new[] { "Pin 1", "Pin 2", "Pin 3", "Pin 4", "Pin 5", "Pin 6" }, vm.Tiles.Select(t => t.PinLabel));
            Assert.All(vm.Tiles, t => Assert.Equal("—", t.ValueText));
            Assert.Equal("Disconnected", vm.StatusText);
            Assert.False(vm.StatusOk);
        }

        [Fact]
        public void Connected_shows_values_status_and_levels()
        {
            var vm = new OverlayViewModel();
            vm.Apply(LinkState.Connected, Frame(0.755, 0.84, 9.6, 10.2, 9.5, 0.0));
            Assert.Equal("Connected · WireView Pro II", vm.StatusText);
            Assert.True(vm.StatusOk);
            Assert.Equal("0.8 A", vm.Tiles[0].ValueText);
            Assert.Equal(TileLevel.Blue, vm.Tiles[0].Level);
            Assert.Equal(TileLevel.Yellow, vm.Tiles[2].Level);
            Assert.Equal(TileLevel.Red, vm.Tiles[3].Level);
            Assert.Equal(TileLevel.Blue, vm.Tiles[4].Level); // exactly 9.5
            Assert.Equal(0.0755, vm.Tiles[0].Fill, 6);       // 0.755 A / 10 A
            Assert.Equal(0.96, vm.Tiles[2].Fill, 6);
            Assert.Equal(1.0, vm.Tiles[3].Fill, 6);          // over 10 A stays full
            Assert.Equal(0.95, vm.Tiles[4].Fill, 6);
            Assert.Equal(0.0, vm.Tiles[5].Fill, 6);
        }

        [Fact]
        public void Decimals_change_reformats_the_last_frame()
        {
            var vm = new OverlayViewModel();
            vm.Apply(LinkState.Connected, Frame(0.755, 0, 0, 0, 0, 0));
            vm.Decimals = 3;
            Assert.Equal("0.755 A", vm.Tiles[0].ValueText);
            vm.Decimals = 2;
            Assert.Equal("0.76 A", vm.Tiles[0].ValueText);
        }

        [Fact]
        public void Disconnected_clears_values_and_colours()
        {
            var vm = new OverlayViewModel();
            vm.Apply(LinkState.Connected, Frame(10.5, 1, 1, 1, 1, 1));
            vm.Apply(LinkState.Disconnected, null);
            Assert.Equal("Disconnected", vm.StatusText);
            Assert.False(vm.StatusOk);
            Assert.All(vm.Tiles, t => { Assert.Equal("—", t.ValueText); Assert.Equal(TileLevel.Blue, t.Level); Assert.Equal(0.0, t.Fill, 6); });
        }

        [Fact]
        public void Unsupported_device_is_reported()
        {
            var vm = new OverlayViewModel();
            vm.Apply(LinkState.Unsupported, null);
            Assert.Contains("nsupported", vm.StatusText);
            Assert.False(vm.StatusOk);
            Assert.All(vm.Tiles, t => Assert.Equal("—", t.ValueText));
        }

        [Fact]
        public void Gpu_header_needs_both_a_name_and_the_setting()
        {
            var vm = new OverlayViewModel { GpuName = "NVIDIA GeForce RTX 5090", ShowGpuName = true };
            Assert.True(vm.GpuHeaderVisible);
            vm.ShowGpuName = false;
            Assert.False(vm.GpuHeaderVisible);
            vm.ShowGpuName = true; vm.GpuName = null;
            Assert.False(vm.GpuHeaderVisible);
        }

        [Fact]
        public void Raises_property_changed_for_tile_values()
        {
            var vm = new OverlayViewModel();
            string? changed = null;
            vm.Tiles[1].PropertyChanged += (s, e) => { if (e.PropertyName == nameof(TileViewModel.ValueText)) changed = e.PropertyName; };
            vm.Apply(LinkState.Connected, Frame(1, 2, 3, 4, 5, 6));
            Assert.Equal(nameof(TileViewModel.ValueText), changed);
        }
    }
}
