using System;
using System.IO;
using System.Linq;
using System.Windows;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class CustomLayoutLibraryTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "wv2ov-lib-" + Guid.NewGuid().ToString("N"));
        private string FilePath => Path.Combine(_dir, "settings.json");
        private static readonly System.Collections.Generic.IReadOnlyList<Rect> OneScreen = new[] { new Rect(0, 0, 1920, 1080) };
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        private static string[] Ids(CustomLayoutViewModel c) => c.Tiles.Select(t => t.Id).ToArray();

        [Fact]
        public void Starts_with_one_layout_named_Custom_1()
        {
            var c = new OverlayViewModel().Custom;
            Assert.Equal(new[] { "Custom 1" }, c.LayoutNames);
            Assert.Equal(0, c.ActiveIndex);
            Assert.Equal("Custom 1", c.ActiveName);
        }

        [Fact]
        public void New_adds_a_default_layout_and_keeps_the_old_one_intact()
        {
            var c = new OverlayViewModel().Custom;
            c.SetEnabled("onboardIn", true);
            c.New();
            Assert.Equal(new[] { "Custom 1", "Custom 2" }, c.LayoutNames);
            Assert.Equal(1, c.ActiveIndex);
            Assert.DoesNotContain("onboardIn", Ids(c));          // fresh default arrangement
            c.SetEnabled("gpuHotSpot", true);
            c.SwitchTo(0);
            Assert.Contains("onboardIn", Ids(c));
            Assert.DoesNotContain("gpuHotSpot", Ids(c));
            c.SwitchTo(1);
            Assert.Contains("gpuHotSpot", Ids(c));
        }

        [Fact]
        public void Switching_restores_spans_info_lines_and_external_names()
        {
            var vm = new OverlayViewModel();
            var c = vm.Custom;
            c.SetSpan("pins", 6); c.SetEnabled("faultLine", true); c.External1Name = "Cooler";
            c.New();
            Assert.Equal("External 1", vm.Temps[2].PinLabel);
            Assert.False(c.ShowFaultLine);
            c.SwitchTo(0);
            Assert.Equal(6, c.Tiles[0].Span);
            Assert.True(c.ShowFaultLine);
            Assert.Equal("Cooler", vm.Temps[2].PinLabel);
        }

        [Fact]
        public void Duplicate_copies_the_active_layout_with_a_unique_name()
        {
            var c = new OverlayViewModel().Custom;
            c.SetSpan("pins", 6);
            c.Duplicate();
            Assert.Equal(new[] { "Custom 1", "Custom 1 copy" }, c.LayoutNames);
            Assert.Equal(1, c.ActiveIndex);
            Assert.Equal(6, c.Tiles[0].Span);
            c.SwitchTo(0);
            c.Duplicate();
            Assert.Equal("Custom 1 copy 2", c.ActiveName);
            Assert.Equal(new[] { "Custom 1", "Custom 1 copy 2", "Custom 1 copy" }, c.LayoutNames);
        }

        [Fact]
        public void Rename_trims_limits_length_keeps_names_unique_and_ignores_empty()
        {
            var c = new OverlayViewModel().Custom;
            c.New();
            c.Rename("  Gaming  ");
            Assert.Equal("Gaming", c.ActiveName);
            c.Rename("   ");
            Assert.Equal("Gaming", c.ActiveName);
            c.Rename(new string('x', 80));
            Assert.Equal(24, c.ActiveName.Length);
            c.Rename("custom 1");                                  // clashes with layout 0 (case-insensitive)
            Assert.Equal("custom 1 2", c.ActiveName);
            c.Rename("custom 1 2");                                // renaming to its own name is fine
            Assert.Equal("custom 1 2", c.ActiveName);
        }

        [Fact]
        public void Delete_refuses_the_last_layout_and_otherwise_activates_a_neighbour()
        {
            var c = new OverlayViewModel().Custom;
            Assert.False(c.DeleteActive());
            Assert.Single(c.LayoutNames);
            c.New(); c.New();                                       // Custom 1,2,3 ; active = 2
            c.SwitchTo(1);
            Assert.True(c.DeleteActive());
            Assert.Equal(new[] { "Custom 1", "Custom 3" }, c.LayoutNames);
            Assert.Equal(1, c.ActiveIndex);
            Assert.Equal("Custom 3", c.ActiveName);
            Assert.True(c.DeleteActive());                          // delete the last-in-list active
            Assert.Equal(0, c.ActiveIndex);
            Assert.False(c.DeleteActive());
        }

        [Fact]
        public void SwitchTo_ignores_bad_indices_and_raises_Changed_otherwise()
        {
            var c = new OverlayViewModel().Custom;
            c.New();
            int changed = 0; c.Changed += () => changed++;
            c.SwitchTo(-1); c.SwitchTo(9); c.SwitchTo(1);          // same as active: no-op
            Assert.Equal(0, changed);
            c.SwitchTo(0);
            Assert.Equal(1, changed);
        }

        [Fact]
        public void Library_snapshot_includes_unsaved_edits_of_the_active_layout()
        {
            var c = new OverlayViewModel().Custom;
            c.New();
            c.SetEnabled("gpuHotSpot", true);
            var (layouts, active) = c.ToLibrary();
            Assert.Equal(1, active);
            Assert.Equal(new[] { "Custom 1", "Custom 2" }, layouts.Select(l => l.Name));
            Assert.Contains("gpuHotSpot", layouts[1].Layout.Items.Select(i => i.Id));
            Assert.DoesNotContain("gpuHotSpot", layouts[0].Layout.Items.Select(i => i.Id));
        }

        [Fact]
        public void View_model_restores_a_saved_library_and_active_layout()
        {
            var lib = new[]
            {
                new NamedCustomLayout("Desk", new CustomLayoutSettings(new[] { new LayoutItem("pins", 12) }, "A", "B")),
                new NamedCustomLayout("Game", new CustomLayoutSettings(new[] { new LayoutItem("gpuCore", 6) }, "C", "D")),
            };
            var vm = new OverlayViewModel(lib, 1);
            Assert.Equal(new[] { "Desk", "Game" }, vm.Custom.LayoutNames);
            Assert.Equal(new[] { "gpuCore" }, Ids(vm.Custom));
            Assert.Equal("C", vm.Temps[2].PinLabel);
        }

        [Fact]
        public void Library_round_trips_through_the_settings_file()
        {
            var store = new SettingsStore(FilePath);
            var lib = new[]
            {
                new NamedCustomLayout("Desk", new CustomLayoutSettings(new[] { new LayoutItem("pins", 12) }, "A", "B")),
                new NamedCustomLayout("Game", new CustomLayoutSettings(new[] { new LayoutItem("gpuCore", 6) }, "C", "D")),
            };
            store.Save(OverlaySettings.Default with { Layout = OverlayLayout.Custom, CustomLayouts = lib, ActiveCustom = 1 });
            var loaded = store.Load(OneScreen);
            Assert.Equal(1, loaded.ActiveCustom);
            Assert.Equal(new[] { "Desk", "Game" }, loaded.CustomLayouts!.Select(l => l.Name));
            Assert.Equal(6, loaded.CustomLayouts![1].Layout.Items[0].Span);
        }

        [Fact]
        public void Old_single_custom_file_becomes_the_first_saved_layout()
        {
            var settings = OverlaySettings.Default with
            {
                Custom = new CustomLayoutSettings(new[] { new LayoutItem("totalPower", 6) }, "X", "Y"),
            };
            var lib = settings.Library();
            Assert.Equal("Custom 1", lib![0].Name);
            Assert.Equal("totalPower", lib[0].Layout.Items[0].Id);
            Assert.Null(OverlaySettings.Default.Library());
        }

        [Fact]
        public void Hostile_library_is_repaired_on_load()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath,
                "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":false,\"Decimals\":2,\"ShowGpuName\":true,\"Layout\":3," +
                "\"ActiveCustom\":99,\"CustomLayouts\":[{\"Name\":\"  \",\"Layout\":{\"Items\":[{\"Id\":\"zzz\",\"Span\":5}],\"External1Name\":\"\",\"External2Name\":null}}," +
                "{\"Name\":\"Same\",\"Layout\":null},{\"Name\":\"same\",\"Layout\":{\"Items\":[],\"External1Name\":\"a\",\"External2Name\":\"b\"}}]}");
            var loaded = new SettingsStore(FilePath).Load(OneScreen);
            var names = loaded.CustomLayouts!.Select(l => l.Name).ToArray();
            Assert.Equal(3, names.Length);
            Assert.Equal("Custom 1", names[0]);
            Assert.Equal(3, names.Select(n => n.ToLowerInvariant()).Distinct().Count());
            Assert.InRange(loaded.ActiveCustom, 0, 2);
            Assert.All(loaded.CustomLayouts!, l => Assert.NotNull(l.Layout));
        }

        [Fact]
        public void Empty_library_list_falls_back_to_nothing()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(FilePath,
                "{\"Left\":300,\"Top\":120,\"Width\":640,\"Height\":200,\"Opacity\":0.5,\"Locked\":false,\"Decimals\":2,\"ShowGpuName\":true,\"Layout\":3,\"CustomLayouts\":[]}");
            var loaded = new SettingsStore(FilePath).Load(OneScreen);
            Assert.Null(loaded.CustomLayouts);
            Assert.Equal(new[] { "Custom 1" }, new OverlayViewModel(loaded.Library(), loaded.ActiveCustom).Custom.LayoutNames);
        }
    }
}
