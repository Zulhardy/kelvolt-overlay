using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Wv2Overlay.Device;
using Wv2Overlay.Hardware;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class BoxReviewFixTests
    {
        [Fact]
        public void A_box_at_the_default_window_size_shows_the_graph_grid()
        {
            Assert.True(BoxArt.ShowsGrid(70, editing: false));
            Assert.False(BoxArt.ShowsGrid(40, editing: false));
            Assert.False(BoxArt.ShowsGrid(70, editing: true));
        }

        [Fact]
        public void WireView_graphs_keep_moving_while_disconnected()
        {
            double now = 0;
            var vm = new OverlayViewModel { Now = () => TimeSpan.FromSeconds(now) };
            vm.Apply(LinkState.Connected, new SensorFrame(new double[6], new double[6], 30, 12, 360));
            now = 1;
            vm.Apply(LinkState.Disconnected, null);
            now = 70;
            vm.ApplyGpu(GpuSensorReading.Unavailable);

            Assert.All(vm.Metrics[0].Trend!.History.Samples, s => Assert.True(double.IsNaN(s.Value)));
        }

        [Theory]
        [InlineData("V", 1, 11.9114, "11.911")]
        [InlineData("MHz", 2, 2715.4, "2715")]
        [InlineData("W", 2, 463.0, "463.00")]
        public void Painted_numbers_match_the_plain_boxes(string unit, int decimals, double value, string expected) =>
            Assert.Equal(expected, BoxArt.Format(unit, decimals, value));

        [Fact]
        public void The_source_tool_stays_in_the_title_of_painted_boxes()
        {
            var vm = new OverlayViewModel();
            Assert.Equal("Hot Spot (via GPU-Z)", BoxArt.Title(vm.GpuTemps[1]));
            Assert.Equal("GPU Core", BoxArt.Title(vm.GpuTemps[0]));
        }

        [Fact]
        public void Switching_the_hot_spot_tool_forgets_the_old_extremes()
        {
            var vm = new OverlayViewModel();
            vm.ApplyGpu(new GpuSensorReading(60, 90, 70));
            vm.HotSpotProvider = Wv2Overlay.Settings.HotSpotProvider.HwInfo;

            Assert.True(double.IsNaN(vm.GpuTemps[1].Trend!.History.Max));
            Assert.True(double.IsNaN(vm.HotSpotGap.Max));
        }

        [Theory]
        [InlineData(typeof(NvmlClockSource))]
        [InlineData(typeof(NvapiThermalSource))]
        public void Driver_libraries_load_only_from_System32(Type source)
        {
            var imports = source.GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                .Where(m => (m.Attributes & MethodAttributes.PinvokeImpl) != 0).ToList();

            Assert.NotEmpty(imports);
            Assert.All(imports, m => Assert.Equal(DllImportSearchPath.System32,
                m.GetCustomAttribute<DefaultDllImportSearchPathsAttribute>()?.Paths));
        }
    }
}
