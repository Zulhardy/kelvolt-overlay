using System;
using System.IO;
using System.Linq;
using System.Windows;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class PerBoxOpacityTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "wv2ov-pbo-" + Guid.NewGuid().ToString("N"));
        private string FilePath => Path.Combine(_dir, "settings.json");
        private static readonly System.Collections.Generic.IReadOnlyList<Rect> OneScreen = new[] { new Rect(0, 0, 1920, 1080) };
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        [Fact]
        public void Items_default_to_following_the_global_setting()
        {
            var c = new OverlayViewModel().Custom;
            Assert.All(c.Tiles, t => Assert.Null(t.Opacity));
        }

        [Fact]
        public void Cycle_goes_auto_25_50_75_100_auto()
        {
            var c = new OverlayViewModel().Custom;
            var seen = new System.Collections.Generic.List<double?>();
            for (int i = 0; i < 5; i++) { c.CycleOpacity("totalPower"); seen.Add(c.Tiles.First(t => t.Id == "totalPower").Opacity); }
            Assert.Equal(new double?[] { 0.25, 0.5, 0.75, 1.0, null }, seen);
        }

        [Fact]
        public void SetOpacity_clamps_raises_Changed_and_ignores_unknown_ids()
        {
            var c = new OverlayViewModel().Custom;
            int changed = 0; c.Changed += () => changed++;
            c.SetOpacity("totalPower", 7);
            Assert.Equal(1.0, c.Tiles.First(t => t.Id == "totalPower").Opacity);
            c.SetOpacity("totalPower", -2);
            Assert.Equal(0.25, c.Tiles.First(t => t.Id == "totalPower").Opacity);   // the minimum: boxes never vanish
            c.SetOpacity("nope", 0.5);
            Assert.Equal(2, changed);
        }

        [Fact]
        public void Label_shows_Auto_or_the_percentage_and_notifies()
        {
            var c = new OverlayViewModel().Custom;
            var item = c.Tiles.First(t => t.Id == "totalPower");
            var seen = new System.Collections.Generic.List<string?>();
            item.PropertyChanged += (_, e) => seen.Add(e.PropertyName);
            Assert.Equal("Auto", item.OpacityText);
            c.SetOpacity("totalPower", 0.5);
            Assert.Equal("50%", item.OpacityText);
            c.SetOpacity("totalPower", 0.0);
            Assert.Equal("25%", item.OpacityText);
            c.SetOpacity("totalPower", 1.0);
            Assert.Equal("100%", item.OpacityText);
            Assert.Contains(nameof(CustomItemViewModel.OpacityText), seen);
        }

        [Fact]
        public void Tip_text_names_the_value()
        {
            var c = new OverlayViewModel().Custom;
            var item = c.Tiles.First(t => t.Id == "totalPower");
            Assert.Contains("Auto", item.OpacityTip);
            c.SetOpacity("totalPower", 0.5);
            Assert.Contains("50%", item.OpacityTip);
        }

        [Fact]
        public void Opacity_is_saved_per_layout_and_survives_switching_and_the_settings_file()
        {
            var vm = new OverlayViewModel();
            vm.Custom.SetOpacity("totalPower", 0.25);
            vm.Custom.New();
            Assert.All(vm.Custom.Tiles, t => Assert.Null(t.Opacity));
            vm.Custom.SwitchTo(0);
            Assert.Equal(0.25, vm.Custom.Tiles.First(t => t.Id == "totalPower").Opacity);

            var store = new SettingsStore(FilePath);
            var (layouts, active) = vm.Custom.ToLibrary();
            store.Save(OverlaySettings.Default with { CustomLayouts = layouts, ActiveCustom = active });
            var loaded = store.Load(OneScreen);
            Assert.Equal(0.25, loaded.CustomLayouts![0].Layout.Items.First(i => i.Id == "totalPower").Opacity);
            Assert.Null(loaded.CustomLayouts![0].Layout.Items.First(i => i.Id == "pins").Opacity);
        }

        [Fact]
        public void Hostile_opacity_values_in_the_file_are_clamped()
        {
            var s = ComponentCatalog.Sanitize(new CustomLayoutSettings(new[]
            {
                new LayoutItem("pins", 12, 9.0), new LayoutItem("totalPower", 4, -1.0), new LayoutItem("totalCurrent", 4, double.NaN),
            }, "a", "b"));
            Assert.Equal(new double?[] { 1.0, 0.25, null }, s.Items.Select(i => i.Opacity));
        }

        // ---- how it reaches the boxes ----------------------------------------------------------------------

        [Fact]
        public void Global_box_opacity_applies_to_every_tile()
        {
            var vm = new OverlayViewModel { TileOpacity = 0.5 };
            Assert.All(vm.Tiles, t => Assert.Equal(0.5, t.BoxOpacity));
            Assert.All(vm.Metrics, t => Assert.Equal(0.5, t.BoxOpacity));
            Assert.All(vm.Temps, t => Assert.Equal(0.5, t.BoxOpacity));
            Assert.All(vm.GpuTemps, t => Assert.Equal(0.5, t.BoxOpacity));
        }

        [Fact]
        public void A_box_override_wins_only_while_the_Custom_layout_is_showing()
        {
            var vm = new OverlayViewModel { TileOpacity = 0.8, Layout = OverlayLayout.Custom };
            vm.Custom.SetOpacity("totalPower", 0.3);
            Assert.Equal(0.3, vm.Metrics[1].BoxOpacity);
            Assert.Equal(0.8, vm.Metrics[0].BoxOpacity);            // Auto follows the global value
            vm.Layout = OverlayLayout.Power;
            Assert.Equal(0.8, vm.Metrics[1].BoxOpacity);            // other layouts ignore overrides
            vm.Layout = OverlayLayout.Custom;
            Assert.Equal(0.3, vm.Metrics[1].BoxOpacity);
        }

        [Fact]
        public void The_pins_block_override_applies_to_all_six_pin_tiles()
        {
            var vm = new OverlayViewModel { Layout = OverlayLayout.Custom };
            vm.Custom.SetOpacity("pins", 0.25);
            Assert.All(vm.Tiles, t => Assert.Equal(0.25, t.BoxOpacity));
            vm.Custom.SetOpacity("pins", null);
            Assert.All(vm.Tiles, t => Assert.Equal(1.0, t.BoxOpacity));
        }

        [Fact]
        public void Changing_the_global_value_keeps_overrides()
        {
            var vm = new OverlayViewModel { Layout = OverlayLayout.Custom };
            vm.Custom.SetOpacity("totalPower", 0.3);
            vm.TileOpacity = 0.6;
            Assert.Equal(0.3, vm.Metrics[1].BoxOpacity);
            Assert.Equal(0.6, vm.Metrics[0].BoxOpacity);
        }

        [Fact]
        public void Switching_saved_layouts_updates_the_boxes()
        {
            var vm = new OverlayViewModel { Layout = OverlayLayout.Custom };
            vm.Custom.SetOpacity("totalPower", 0.3);
            vm.Custom.New();
            vm.Custom.SetEnabled("totalPower", true);               // not in the default arrangement? make sure it is
            Assert.Equal(1.0, vm.Metrics[1].BoxOpacity);
            vm.Custom.SwitchTo(0);
            Assert.Equal(0.3, vm.Metrics[1].BoxOpacity);
        }
    
        [Fact]
        public void Text_and_bars_stay_solid_by_default()
        {
            var vm = new OverlayViewModel { TileOpacity = 0.5 };
            Assert.False(vm.FadeBoxContent);
            Assert.All(vm.Metrics, t => Assert.Equal(1.0, t.ContentOpacity));
            Assert.All(vm.Tiles, t => Assert.Equal(1.0, t.ContentOpacity));
        }

        [Fact]
        public void With_the_option_on_text_and_bars_follow_the_box_opacity()
        {
            var vm = new OverlayViewModel { TileOpacity = 0.5, FadeBoxContent = true };
            Assert.All(vm.Metrics, t => Assert.Equal(0.5, t.ContentOpacity));
            Assert.All(vm.Temps, t => Assert.Equal(0.5, t.ContentOpacity));
            Assert.All(vm.GpuTemps, t => Assert.Equal(0.5, t.ContentOpacity));
            Assert.All(vm.Tiles, t => Assert.Equal(0.5, t.ContentOpacity));
            vm.FadeBoxContent = false;
            Assert.All(vm.Metrics, t => Assert.Equal(1.0, t.ContentOpacity));
        }

        [Fact]
        public void A_per_box_override_fades_that_boxes_content_when_the_option_is_on()
        {
            var vm = new OverlayViewModel { TileOpacity = 1.0, FadeBoxContent = true, Layout = OverlayLayout.Custom };
            vm.Custom.SetOpacity("totalPower", 0.5);
            Assert.Equal(0.5, vm.Metrics[1].BoxOpacity);
            Assert.Equal(0.5, vm.Metrics[1].ContentOpacity);
            Assert.Equal(1.0, vm.Metrics[0].ContentOpacity);
        }

        [Fact]
        public void The_option_defaults_off_and_round_trips()
        {
            Assert.False(OverlaySettings.Default.FadeBoxContent);
            var store = new SettingsStore(FilePath);
            store.Save(OverlaySettings.Default with { FadeBoxContent = true });
            Assert.True(store.Load(OneScreen).FadeBoxContent);
        }
}
}
