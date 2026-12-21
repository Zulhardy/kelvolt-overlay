using System.Linq;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class CustomLayoutViewModelTests
    {
        private static string[] Ids(CustomLayoutViewModel c) => c.Tiles.Select(t => t.Id).ToArray();

        [Fact]
        public void Starts_with_the_default_layout_and_no_info_lines()
        {
            var c = new OverlayViewModel().Custom;
            Assert.Equal(new[] { "pins", "totalCurrent", "totalPower", "avgVoltage", "gpuCore", "gpuMemory" }, Ids(c));
            Assert.False(c.ShowTotalsLine);
            Assert.False(c.ShowFaultLine);
            Assert.Null(c.Tiles[0].Tile);          // pins render from OverlayViewModel.Tiles
            Assert.NotNull(c.Tiles[1].Tile);
        }

        [Fact]
        public void Enabling_appends_and_disabling_removes_and_both_raise_changed()
        {
            var c = new OverlayViewModel().Custom;
            int changed = 0; c.Changed += () => changed++;
            c.SetEnabled("onboardIn", true);
            Assert.Equal("onboardIn", Ids(c).Last());
            Assert.Equal(3, c.Tiles.Last().Span);
            Assert.True(c.IsEnabled("onboardIn"));
            c.SetEnabled("onboardIn", false);
            Assert.False(c.IsEnabled("onboardIn"));
            Assert.Equal(2, changed);
            c.SetEnabled("onboardIn", false);    // already off: no event
            c.SetEnabled("nope", true);            // unknown id: ignored
            Assert.Equal(2, changed);
        }

        [Fact]
        public void Info_lines_are_not_tiles()
        {
            var c = new OverlayViewModel().Custom;
            c.SetEnabled("totalsLine", true);
            c.SetEnabled("faultLine", true);
            Assert.True(c.ShowTotalsLine); Assert.True(c.ShowFaultLine);
            Assert.True(c.IsEnabled("totalsLine"));
            Assert.DoesNotContain("totalsLine", Ids(c));
            Assert.Contains("totalsLine", c.ToSettings().Items.Select(i => i.Id));
            c.SetEnabled("totalsLine", false);
            Assert.False(c.ShowTotalsLine);
        }

        [Fact]
        public void Move_reorders_and_ignores_bad_indices()
        {
            var c = new OverlayViewModel().Custom;
            c.Move(0, 2);
            Assert.Equal(new[] { "totalCurrent", "totalPower", "pins", "avgVoltage", "gpuCore", "gpuMemory" }, Ids(c));
            c.Move(-1, 2); c.Move(0, 99); c.Move(3, 3);
            Assert.Equal(new[] { "totalCurrent", "totalPower", "pins", "avgVoltage", "gpuCore", "gpuMemory" }, Ids(c));
        }

        [Fact]
        public void SetSpan_changes_and_clamps()
        {
            var c = new OverlayViewModel().Custom;
            c.SetSpan("pins", 6);
            Assert.Equal(6, c.Tiles[0].Span);
            c.SetSpan("pins", 50);
            Assert.Equal(12, c.Tiles[0].Span);
            c.SetSpan("pins", 0);
            Assert.Equal(1, c.Tiles[0].Span);
        }

        [Fact]
        public void RowCount_follows_the_spans()
        {
            var c = new OverlayViewModel().Custom;      // 12 + 4+4+4 + 4+4 -> 3 rows
            Assert.Equal(3, c.RowCount);
        }

        [Fact]
        public void Rename_updates_the_tile_label_everywhere_and_empty_restores_default()
        {
            var vm = new OverlayViewModel();
            vm.Custom.External1Name = " Cooler ";
            Assert.Equal("Cooler", vm.Custom.External1Name);
            Assert.Equal("Cooler", vm.Temps[2].PinLabel);
            vm.Custom.External1Name = "";
            Assert.Equal("External 1", vm.Temps[2].PinLabel);
            vm.Custom.External2Name = new string('y', 40);
            Assert.Equal(new string('y', 16), vm.Temps[3].PinLabel);
        }

        [Fact]
        public void Saved_names_are_applied_at_start()
        {
            var vm = new OverlayViewModel(new CustomLayoutSettings(new[] { new LayoutItem("external2", 3) }, "A", "Case"));
            Assert.Equal("A", vm.Temps[2].PinLabel);
            Assert.Equal("Case", vm.Temps[3].PinLabel);
            Assert.Equal(new[] { "external2" }, Ids(vm.Custom));
        }

        [Fact]
        public void Reset_restores_default_layout_names_and_info_lines()
        {
            var vm = new OverlayViewModel();
            vm.Custom.SetEnabled("faultLine", true);
            vm.Custom.External1Name = "X";
            vm.Custom.Move(0, 3);
            vm.Custom.Reset();
            Assert.Equal(new[] { "pins", "totalCurrent", "totalPower", "avgVoltage", "gpuCore", "gpuMemory" }, Ids(vm.Custom));
            Assert.False(vm.Custom.ShowFaultLine);
            Assert.Equal("External 1", vm.Temps[2].PinLabel);
        }

        [Fact]
        public void ToSettings_survives_sanitize_unchanged()
        {
            var c = new OverlayViewModel().Custom;
            c.SetEnabled("faultLine", true);
            c.SetSpan("pins", 6);
            var s = c.ToSettings();
            var again = ComponentCatalog.Sanitize(s);
            Assert.Equal(s.Items.Select(i => (i.Id, i.Span)), again.Items.Select(i => (i.Id, i.Span)));
            Assert.Equal(s.External1Name, again.External1Name);
        }

        [Fact]
        public void Totals_line_follows_layout_and_ticks()
        {
            var vm = new OverlayViewModel { Layout = OverlayLayout.Custom };
            Assert.False(vm.ShowTotalsLine);
            vm.Custom.SetEnabled("totalsLine", true);
            Assert.True(vm.ShowTotalsLine);
            vm.Layout = OverlayLayout.Power;
            Assert.False(vm.ShowTotalsLine);
        }
    
        [Fact]
        public void Editing_flag_raises_property_changed()
        {
            var vm = new OverlayViewModel();
            var seen = new System.Collections.Generic.List<string?>();
            vm.PropertyChanged += (_, e) => seen.Add(e.PropertyName);
            Assert.False(vm.IsEditing);
            vm.IsEditing = true;
            Assert.True(vm.IsEditing);
            Assert.Contains(nameof(OverlayViewModel.IsEditing), seen);
        }

        [Fact]
        public void Clock_boxes_switch_style_and_keep_it()
        {
            var vm = new CustomLayoutViewModel(new CustomLayoutSettings(new[] { new LayoutItem("gpuCoreClock", 4), new LayoutItem("gpuCore", 4) }, "a", "b"), _ => null);
            int changes = 0; vm.Changed += () => changes++;
            Assert.False(vm.Tiles[0].IsAlt);
            vm.ToggleStyle("gpuCoreClock");
            vm.ToggleStyle("gpuCore");                       // a small box has one design: ignored
            Assert.True(vm.Tiles[0].IsAlt);
            Assert.False(vm.Tiles[1].IsAlt);
            Assert.Equal(1, changes);
            Assert.Equal(new[] { true, false }, vm.ToSettings().Items.Select(i => i.Alt));
            vm.Duplicate();
            Assert.True(vm.Tiles[0].IsAlt);
            vm.ToggleStyle("gpuCoreClock");
            Assert.False(vm.Tiles[0].IsAlt);
        }

        [Fact]
        public void Sanitize_keeps_the_choice_on_boxes_but_not_info_lines()
        {
            var s = ComponentCatalog.Sanitize(new CustomLayoutSettings(new[] { new LayoutItem("gpuMemoryClock", 4, null, true), new LayoutItem("faultLine", 12, null, true) }, "a", "b"));
            Assert.Equal(new[] { true, false }, s.Items.Select(i => i.Alt));
        }

        [Fact]
        public void Grouped_catalogue_lists_groups_in_order_with_hot_spot_alone()
        {
            var groups = ComponentCatalog.Groups();
            Assert.Equal(new[] { ComponentGroup.WvpPower, ComponentGroup.WvpTemps, ComponentGroup.GpuTemps, ComponentGroup.GpuZReadings, ComponentGroup.InfoLines },
                groups.Select(g => g.Group));
            Assert.Equal(new[] { "gpuCore", "gpuMemory", "gpuCoreClock", "gpuMemoryClock" }, groups[2].Items.Select(i => i.Id));
            Assert.Equal(new[] { "gpuHotSpot" }, groups[3].Items.Select(i => i.Id));
            Assert.Equal(15, groups.Sum(g => g.Items.Count));
        }
}
}
