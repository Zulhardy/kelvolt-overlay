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
            Assert.Equal("Connected", vm.StatusText);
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
    
        [Fact]
        public void Layout_flags_follow_the_selected_layout()
        {
            var vm = new OverlayViewModel();
            Assert.False(vm.ShowMetrics); Assert.False(vm.ShowTemps); Assert.False(vm.ShowFaults);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.Power;
            Assert.True(vm.ShowMetrics); Assert.False(vm.ShowTemps); Assert.False(vm.ShowFaults);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.All;
            Assert.True(vm.ShowMetrics); Assert.True(vm.ShowTemps); Assert.True(vm.ShowFaults);
        }

        [Fact]
        public void Totals_temperatures_and_faults_are_rendered()
        {
            var vm = new OverlayViewModel();
            var frame = new SensorFrame(new double[6], new double[6], 5.21, 12.044, 62.747,
                new[] { 37.9, 40.1, double.NaN, 35.0 }, FaultStatus: 0b00100, FaultLog: 0b00010);
            vm.Apply(LinkState.Connected, frame);
            Assert.Equal("Total I: 5.21 A   Total P: 62.747 W   Avg V: 12.044 V", vm.TotalsText);
            Assert.Equal("5.2 A", vm.Metrics[0].ValueText);
            Assert.Equal("62.7 W", vm.Metrics[1].ValueText);
            Assert.Equal("12.044 V", vm.Metrics[2].ValueText);
            Assert.Equal("37.9 °C", vm.Temps[0].ValueText);
            Assert.Equal("—", vm.Temps[2].ValueText);
            Assert.Equal("OK", vm.Faults[0].StateText);
            Assert.Equal("LOGGED", vm.Faults[1].StateText);
            Assert.Equal("FAULT", vm.Faults[2].StateText);
            vm.Apply(LinkState.Disconnected, null);
            Assert.Equal("—", vm.Metrics[0].ValueText);
            Assert.Equal("—", vm.Faults[2].StateText);
        }

        [Fact]
        public void Header_totals_only_in_basic()
        {
            var vm = new OverlayViewModel();
            Assert.True(vm.ShowTotalsLine);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.Power;
            Assert.False(vm.ShowTotalsLine);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.All;
            Assert.False(vm.ShowTotalsLine);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.Basic;
            Assert.True(vm.ShowTotalsLine);
        }

        [Fact]
        public void Gpu_tiles_show_values_and_dashes()
        {
            var vm = new OverlayViewModel();
            Assert.Equal(new[] { "GPU Core", "Hot Spot", "Memory" }, vm.GpuTemps.Select(t => t.PinLabel));
            Assert.Equal("via GPU-Z", vm.GpuTemps[1].SubText);
            Assert.All(vm.GpuTemps, t => Assert.Equal("\u2014", t.ValueText));
            vm.ApplyGpu(new Wv2Overlay.Hardware.GpuSensorReading(63, double.NaN, 69));
            Assert.Equal("63.0 \u00b0C", vm.GpuTemps[0].ValueText);
            Assert.Equal("\u2014", vm.GpuTemps[1].ValueText);
            Assert.Equal("69.0 \u00b0C", vm.GpuTemps[2].ValueText);
            Assert.Equal(63 / 110.0, vm.GpuTemps[0].Fill, 6);
            Assert.Equal(0.0, vm.GpuTemps[1].Fill, 6);
        }

        [Fact]
        public void Decimals_change_rerenders_gpu_tiles()
        {
            var vm = new OverlayViewModel();
            vm.ApplyGpu(new Wv2Overlay.Hardware.GpuSensorReading(63.456, 70, 69));
            vm.Decimals = 2;
            Assert.Equal("63.46 \u00b0C", vm.GpuTemps[0].ValueText);
        }

        [Fact]
        public void ShowGpuTemps_only_in_all()
        {
            var vm = new OverlayViewModel();
            Assert.False(vm.ShowGpuTemps);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.Power;
            Assert.False(vm.ShowGpuTemps);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.All;
            Assert.True(vm.ShowGpuTemps);
        }

        [Fact]
        public void Custom_layout_hides_the_fixed_blocks_and_faults_follow_the_tick()
        {
            var vm = new OverlayViewModel { Layout = Wv2Overlay.Settings.OverlayLayout.Custom };
            Assert.False(vm.ShowMetrics); Assert.False(vm.ShowTemps); Assert.False(vm.ShowGpuTemps);
            Assert.False(vm.ShowFixedPins);
            Assert.False(vm.ShowFaults);
            vm.Custom.SetEnabled("faultLine", true);
            Assert.True(vm.ShowFaults);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.Power;
            Assert.False(vm.ShowFaults);
            Assert.True(vm.ShowFixedPins);
        }

        [Fact]
        public void IsLocked_defaults_to_false_and_notifies()
        {
            var vm = new OverlayViewModel();
            var seen = new System.Collections.Generic.List<string?>();
            vm.PropertyChanged += (_, e) => seen.Add(e.PropertyName);
            Assert.False(vm.IsLocked);
            vm.IsLocked = true;
            Assert.True(vm.IsLocked);
            Assert.Contains(nameof(OverlayViewModel.IsLocked), seen);
        }

        [Fact]
        public void Clocks_show_whole_MHz_even_when_disconnected()
        {
            var vm = new OverlayViewModel();
            vm.ApplyGpu(new Wv2Overlay.Hardware.GpuSensorReading(double.NaN, double.NaN, double.NaN, 3600, 1750.125));
            vm.Apply(Wv2Overlay.Device.LinkState.Disconnected, null);
            Assert.Equal("3600", vm.Clocks[0].ValueText);
            Assert.Equal(3600, vm.Clocks[0].MHz);
            Assert.Equal("1750", vm.Clocks[1].ValueText);
            vm.ApplyGpu(Wv2Overlay.Hardware.GpuSensorReading.Unavailable);
            Assert.Equal("\u2014", vm.Clocks[0].ValueText);
            Assert.True(double.IsNaN(vm.Clocks[0].MHz));
        }

        [Fact]
        public void Clock_boxes_follow_box_opacity_and_overrides()
        {
            var vm = new OverlayViewModel(new Wv2Overlay.Settings.CustomLayoutSettings(new[] { new Wv2Overlay.Settings.LayoutItem("gpuCoreClock", 4, 0.25) }, "a", "b")) { TileOpacity = 0.5 };
            Assert.Equal(0.5, vm.Clocks[0].BoxOpacity);
            vm.Layout = Wv2Overlay.Settings.OverlayLayout.Custom;
            Assert.Equal(0.25, vm.Clocks[0].BoxOpacity);
            Assert.Equal(0.5, vm.Clocks[1].BoxOpacity);
            Assert.Same(vm.Clocks[0], vm.Custom.Tiles[0].Tile);
        }
    }
}
