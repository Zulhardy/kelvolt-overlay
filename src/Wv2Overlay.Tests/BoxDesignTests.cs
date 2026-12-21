using System;
using Wv2Overlay.Device;
using Wv2Overlay.Display;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class BoxDesignTests
    {
        private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
        private static readonly double N = double.NaN;

        [Theory]
        [InlineData("gpuCore", 4, false, BoxDesign.Standard)]
        [InlineData("gpuCore", 4, true, BoxDesign.Standard)]
        [InlineData("gpuCore", 6, false, BoxDesign.HighLow)]
        [InlineData("gpuCore", 6, true, BoxDesign.Graph)]
        [InlineData("gpuHotSpot", 6, true, BoxDesign.Gap)]
        [InlineData("totalPower", 12, false, BoxDesign.Graph)]
        [InlineData("totalPower", 12, true, BoxDesign.VuValue)]
        [InlineData("gpuCoreClock", 3, false, BoxDesign.Dial)]
        [InlineData("gpuCoreClock", 3, true, BoxDesign.Vu)]
        [InlineData("gpuMemoryClock", 6, false, BoxDesign.DialPeak)]
        [InlineData("gpuMemoryClock", 6, true, BoxDesign.VuPeak)]
        [InlineData("gpuMemoryClock", 12, false, BoxDesign.DialGraph)]
        [InlineData("gpuMemoryClock", 12, true, BoxDesign.VuGraph)]
        [InlineData("pins", 3, false, BoxDesign.Standard)]
        [InlineData("pins", 3, true, BoxDesign.PinsBars)]
        [InlineData("pins", 6, true, BoxDesign.PinsColumns)]
        [InlineData("pins", 12, true, BoxDesign.PinsVolts)]
        public void Size_and_choice_pick_the_design(string id, int span, bool alt, BoxDesign expected)
            => Assert.Equal(expected, BoxDesigns.For(id, span, alt));

        [Theory]
        [InlineData("gpuCore", 4, false)]
        [InlineData("gpuCore", 6, true)]
        [InlineData("pins", 3, true)]
        [InlineData("gpuCoreClock", 3, true)]
        public void The_switch_only_shows_where_there_are_two_designs(string id, int span, bool expected)
            => Assert.Equal(expected, BoxDesigns.HasChoice(id, span));

        [Fact]
        public void History_keeps_one_minute_but_highest_and_lowest_since_reset()
        {
            var h = new ReadingHistory();
            h.Add(S(0), 90); h.Add(S(1), 10); h.Add(S(2), N);
            h.Add(S(100), 50);
            Assert.Equal(90, h.Max);
            Assert.Equal(10, h.Min);
            Assert.Single(h.Samples);
            h.Reset();
            Assert.Equal(50, h.Max);
            Assert.Equal(50, h.Min);
        }

        [Fact]
        public void Empty_history_has_no_highest()
        {
            var h = new ReadingHistory();
            h.Add(S(0), N);
            Assert.True(double.IsNaN(h.Max) && double.IsNaN(h.Min));
            h.Reset();
            Assert.True(double.IsNaN(h.Max));
        }

        [Fact]
        public void Scale_widens_only_when_data_leaves_it()
        {
            Assert.Equal((20, 100), BoxArt.Range(20, 100, 40, 90));
            Assert.Equal((10, 105), BoxArt.Range(20, 100, 10, 105));
            Assert.Equal((20, 100), BoxArt.Range(20, 100, N, N));
        }

        [Fact]
        public void Readings_are_recorded_once_per_update()
        {
            double now = 0;
            var vm = new OverlayViewModel { Now = () => S(now) };
            vm.ApplyGpu(new GpuSensorReading(60, 70, 65, 2500, 1750));
            vm.Decimals = 2;                                   // redraws, but is not a new reading
            now = 1;
            vm.ApplyGpu(new GpuSensorReading(64, 71, 65, 2600, 1750));
            var core = vm.GpuTemps[0].Trend!;
            Assert.Equal(2, core.History.Samples.Count);
            Assert.Equal(64, core.History.Max);
            Assert.Equal(2600, vm.Clocks[0].Trend!.History.Max);
            Assert.Equal(7, vm.HotSpotGap.Samples[^1].Value);
            Assert.Equal(10, vm.HotSpotGap.Max);
            vm.Apply(LinkState.Connected, new SensorFrame(new[] { 1.0, 2, 3, 4, 9.7, 6 }, new[] { 12.0, 12, 12, 12, 11.82, 12 }, 25.7, 11.97, 300, new[] { 39.0, 46, 33, 32 }));
            Assert.Equal(300, vm.Metrics[1].Trend!.History.Max);
            Assert.Equal(46, vm.Temps[1].Trend!.History.Max);
            Assert.Equal(9.7, vm.Tiles[4].Value);
            Assert.Equal("11.82 V", vm.Tiles[4].SubText);
        }

        [Fact]
        public void Hidden_overlay_records_but_does_not_redraw()
        {
            double now = 0;
            var vm = new OverlayViewModel { Now = () => S(now) };
            vm.IsOverlayVisible = false;
            int before = vm.Revision;
            vm.ApplyGpu(new GpuSensorReading(60, N, N));
            Assert.Equal(before, vm.Revision);
            Assert.Equal(60, vm.GpuTemps[0].Trend!.History.Max);
            vm.IsOverlayVisible = true;
            Assert.True(vm.Revision > before);
        }
    }
}
