using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using Wv2Overlay.Settings;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class CustomLayoutSettingsTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "wv2ov-custom-" + Guid.NewGuid().ToString("N"));
        private string FilePath => Path.Combine(_dir, "settings.json");
        private static readonly IReadOnlyList<Rect> OneScreen = new[] { new Rect(0, 0, 1920, 1080) };
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        private static CustomLayoutSettings Layout(string[] ids, int span = 4, string e1 = "External 1", string e2 = "External 2") =>
            new CustomLayoutSettings(ids.Select(i => new LayoutItem(i, span)).ToArray(), e1, e2);

        [Fact]
        public void Catalog_has_15_unique_ids_and_exact_group_titles()
        {
            Assert.Equal(15, ComponentCatalog.All.Count);
            Assert.Equal(15, ComponentCatalog.All.Select(c => c.Id).Distinct().Count());
            Assert.Equal("Power connector (WVP2)", ComponentCatalog.GroupTitle(ComponentGroup.WvpPower));
            Assert.Equal("Onboard / external temps (WVP2)", ComponentCatalog.GroupTitle(ComponentGroup.WvpTemps));
            Assert.Equal("GPU temps and clocks (NVIDIA driver)", ComponentCatalog.GroupTitle(ComponentGroup.GpuTemps));
            Assert.Equal("GPU Readings (external tool required)", ComponentCatalog.GroupTitle(ComponentGroup.GpuZReadings));
            Assert.Equal("Info lines", ComponentCatalog.GroupTitle(ComponentGroup.InfoLines));
            Assert.Equal(new[] { "gpuHotSpot" }, ComponentCatalog.All.Where(c => c.Group == ComponentGroup.GpuZReadings).Select(c => c.Id));
            Assert.Equal(12, ComponentCatalog.Find("pins")!.DefaultSpan);
            Assert.Null(ComponentCatalog.Find("nope"));
        }

        [Fact]
        public void Default_layout_matches_the_spec()
        {
            var d = ComponentCatalog.Default;
            Assert.Equal(new[] { "pins", "totalCurrent", "totalPower", "avgVoltage", "gpuCore", "gpuMemory" }, d.Items.Select(i => i.Id));
            Assert.Equal(new[] { 12, 4, 4, 4, 4, 4 }, d.Items.Select(i => i.Span));
            Assert.Equal("External 1", d.External1Name);
            Assert.Equal("External 2", d.External2Name);
        }

        [Fact]
        public void Sanitize_drops_unknown_and_duplicate_ids_keeping_first()
        {
            var s = ComponentCatalog.Sanitize(new CustomLayoutSettings(new[]
            {
                new LayoutItem("pins", 12), new LayoutItem("bogus", 4), new LayoutItem("totalPower", 6), new LayoutItem("pins", 3),
            }, "a", "b"));
            Assert.Equal(new[] { "pins", "totalPower" }, s.Items.Select(i => i.Id));
            Assert.Equal(new[] { 12, 6 }, s.Items.Select(i => i.Span));
        }

        [Fact]
        public void Sanitize_clamps_span_to_1_12()
        {
            var s = ComponentCatalog.Sanitize(new CustomLayoutSettings(new[] { new LayoutItem("pins", 0), new LayoutItem("totalPower", 99) }, "a", "b"));
            Assert.Equal(new[] { 1, 12 }, s.Items.Select(i => i.Span));
        }

        [Fact]
        public void Sanitize_keeps_empty_list_empty_and_null_gives_default()
        {
            Assert.Empty(ComponentCatalog.Sanitize(Layout(new string[0])).Items);
            Assert.Equal(ComponentCatalog.Default.Items.Select(i => i.Id), ComponentCatalog.Sanitize(null).Items.Select(i => i.Id));
            Assert.Equal(ComponentCatalog.Default.Items.Select(i => i.Id),
                ComponentCatalog.Sanitize(new CustomLayoutSettings(null!, "a", "b")).Items.Select(i => i.Id));
        }

        [Fact]
        public void Sanitize_names()
        {
            var s = ComponentCatalog.Sanitize(Layout(new[] { "pins" }, 12, "   ", ""));
            Assert.Equal("External 1", s.External1Name);
            Assert.Equal("External 2", s.External2Name);
            s = ComponentCatalog.Sanitize(Layout(new[] { "pins" }, 12, "  Cooler  ", new string('x', 200)));
            Assert.Equal("Cooler", s.External1Name);
            Assert.Equal(new string('x', 16), s.External2Name);
            s = ComponentCatalog.Sanitize(new CustomLayoutSettings(new LayoutItem[0], null!, null!));
            Assert.Equal("External 1", s.External1Name);
        }

        [Fact]
        public void Custom_round_trips()
        {
            var store = new SettingsStore(FilePath);
            var custom = new CustomLayoutSettings(new[] { new LayoutItem("totalPower", 6), new LayoutItem("gpuHotSpot", 3) }, "Cooler", "Case");
            store.Save(OverlaySettings.Default with { Layout = OverlayLayout.Custom, Custom = custom });
            var loaded = store.Load(OneScreen);
            Assert.Equal(OverlayLayout.Custom, loaded.Layout);
            Assert.Equal(new[] { "totalPower", "gpuHotSpot" }, loaded.Custom!.Items.Select(i => i.Id));
            Assert.Equal(new[] { 6, 3 }, loaded.Custom.Items.Select(i => i.Span));
            Assert.Equal("Cooler", loaded.Custom.External1Name);
            Assert.Equal("Case", loaded.Custom.External2Name);
        }

        [Fact]
        public void Old_file_without_custom_loads()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath,
                "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":true,\"Decimals\":2,\"ShowGpuName\":false,\"Layout\":2}");
            var loaded = new SettingsStore(FilePath).Load(OneScreen);
            Assert.Null(loaded.Custom);
            Assert.Equal(OverlayLayout.All, loaded.Layout);
            Assert.Equal(640, loaded.Width);
        }

        [Fact]
        public void Hostile_custom_section_is_sanitised_on_load()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath,
                "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":true,\"Decimals\":2,\"ShowGpuName\":false,\"Layout\":3," +
                "\"Custom\":{\"Items\":[{\"Id\":\"zzz\",\"Span\":5},{\"Id\":\"pins\",\"Span\":500}],\"External1Name\":\"\",\"External2Name\":null}}");
            var loaded = new SettingsStore(FilePath).Load(OneScreen);
            Assert.Equal(OverlayLayout.Custom, loaded.Layout);
            Assert.Equal(new[] { "pins" }, loaded.Custom!.Items.Select(i => i.Id));
            Assert.Equal(12, loaded.Custom.Items[0].Span);
            Assert.Equal("External 1", loaded.Custom.External1Name);
            Assert.Equal("External 2", loaded.Custom.External2Name);
        }
    }
}
