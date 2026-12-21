using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class OverlayMenuTests
    {
        private static void RunSta(Action action)
        {
            Exception? failure = null;
            var thread = new Thread(() => { try { action(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) throw new Xunit.Sdk.XunitException(failure.ToString());
        }

        private sealed class Harness
        {
            public MenuState State = new MenuState(true, false, 0.8, 0.75, false, HotSpotProvider.GpuZ, 1, true,
                OverlayLayout.Custom, new[] { "My favorite" }, 0, "Ctrl+Alt+O", "Ctrl+Alt+L", "Connected", true);
            public readonly List<string> Calls = new List<string>();
            public readonly OverlayMenu Menu;

            public Harness()
            {
                Menu = new OverlayMenu(() => State, new MenuActions(
                    SetLayout: l => { Calls.Add("layout"); State = State with { Layout = l }; },
                    SetCustom: i => { Calls.Add("custom"); State = State with { ActiveCustom = i, Layout = OverlayLayout.Custom }; },
                    ToggleVisible: () => { Calls.Add("visible"); State = State with { Visible = !State.Visible }; },
                    ToggleLock: () => { Calls.Add("lock"); State = State with { Locked = !State.Locked }; },
                    SetOpacity: v => { Calls.Add("opacity"); State = State with { Opacity = v }; },
                    SetTileOpacity: v => State = State with { TileOpacity = v },
                    ToggleFade: () => State = State with { FadeContent = !State.FadeContent },
                    SetHotSpot: v => State = State with { HotSpot = v },
                    SetDecimals: d => State = State with { Decimals = d },
                    ToggleGpuName: () => State = State with { ShowGpuName = !State.ShowGpuName },
                    EditLayout: () => Calls.Add("editLayout"),
                    Hotkeys: () => Calls.Add("hotkeys"),
                    ResetPlacement: () => Calls.Add("reset"),
                    About: () => Calls.Add("about"),
                    Quit: () => Calls.Add("quit")));
            }

            public ToolStripMenuItem Item(string name) => (ToolStripMenuItem)Menu.Strip.Items.Find(name, true).Single();
            public string Value(string name) => ((ValueMenuItem)Item(name)).Value;
            public string[] ChildNames(string name) => Item(name).DropDownItems.OfType<ToolStripMenuItem>().Select(i => i.Name!).ToArray();
            public string[] ChildTexts(string name) => Item(name).DropDownItems.OfType<ToolStripMenuItem>().Select(i => i.Text!).ToArray();
        }

        private static void With(Action<Harness> test) => RunSta(() =>
        {
            var h = new Harness();
            try { test(h); } finally { h.Menu.Dispose(); }
        });

        private static string Percent(double v) => $"{v:P0}".Replace(" ", "");

        [Fact]
        public void Structure_matches_the_design() => With(h =>
        {
            Assert.Equal(new[] { "status", "layoutHeader", "layout.Basic", "layout.Power", "layout.All", "layout.Custom", "editLayout",
                "showHide", "lock", "appearance", "hotSpot", "settings", "about", "quit" },
                h.Menu.Strip.Items.OfType<ToolStripMenuItem>().Select(i => i.Name));
            Assert.Equal(new[] { "panelOpacity", "boxOpacity", "fade", "decimals", "gpuName" }, h.ChildNames("appearance"));
            Assert.Equal(new[] { "hotkeys", "reset" }, h.ChildNames("settings"));
        });

        [Fact]
        public void Settings_clicks_keep_the_menu_open() => With(h =>
        {
            h.Menu.Strip.Show(0, 0);
            h.Item("lock").PerformClick();
            h.Item("opacity.60").PerformClick();
            h.Menu.Strip.Close(ToolStripDropDownCloseReason.ItemClicked);
            Assert.True(h.Menu.Strip.Visible);
        });

        [Theory]
        [InlineData(ToolStripDropDownCloseReason.Keyboard)]
        [InlineData(ToolStripDropDownCloseReason.AppClicked)]
        public void Esc_and_outside_clicks_close(ToolStripDropDownCloseReason reason) => With(h =>
        {
            h.Menu.Strip.Show(0, 0);
            h.Item("lock").PerformClick();
            h.Menu.Strip.Close(reason);
            Assert.False(h.Menu.Strip.Visible);
        });

        [Theory]
        [InlineData("editLayout")]
        [InlineData("hotkeys")]
        [InlineData("about")]
        [InlineData("quit")]
        public void Window_opening_items_close_the_menu(string name) => With(h =>
        {
            h.Menu.Strip.Show(0, 0);
            h.Item(name).PerformClick();
            Assert.False(h.Menu.Strip.Visible);
            Assert.Equal(new[] { name }, h.Calls);
        });

        [Fact]
        public void Ticks_and_values_update_after_a_click() => With(h =>
        {
            h.Item("lock").PerformClick();
            Assert.True(h.Item("lock").Checked);
            h.Item("opacity.60").PerformClick();
            Assert.True(h.Item("opacity.60").Checked);
            Assert.False(h.Item("opacity.80").Checked);
            Assert.Equal(Percent(0.6), h.Value("panelOpacity"));
        });

        [Fact]
        public void Choosing_the_ticked_option_keeps_it_ticked() => With(h =>
        {
            h.Item("opacity.60").PerformClick();
            h.Item("opacity.60").PerformClick();
            Assert.True(h.Item("opacity.60").Checked);
        });

        [Theory]
        [InlineData(0, true, false)]    // the layout already in use: nothing to ask
        [InlineData(1, true, true)]
        [InlineData(1, false, false)]
        public void Only_a_real_switch_with_unsaved_changes_prompts(int index, bool unsaved, bool expected) =>
            Assert.Equal(expected, OverlayController.SwitchPrompts(index, 0, unsaved));

        [Fact]
        public void Saved_layout_list_follows_the_state() => With(h =>
        {
            h.State = h.State with { CustomNames = new[] { "A", "B" }, ActiveCustom = 1, Layout = OverlayLayout.Custom };
            h.Menu.Refresh();
            Assert.Equal(new[] { "A", "B" }, h.ChildTexts("layout.Custom"));
            Assert.True(h.Item("custom.1").Checked);
            Assert.Equal("B", h.Value("layout.Custom"));
            var first = h.Item("custom.0");
            h.Menu.Refresh();
            Assert.Same(first, h.Item("custom.0"));   // no rebuild while open
            h.State = h.State with { CustomNames = new[] { "C" }, ActiveCustom = 0 };
            h.Menu.Refresh();
            Assert.Equal(new[] { "C" }, h.ChildTexts("layout.Custom"));
        });

        [Fact]
        public void Status_show_hide_and_hotkeys_follow_the_state() => With(h =>
        {
            Assert.Equal("Connected", h.Value("status"));
            Assert.Equal("Ctrl+Alt+L", h.Item("lock").ShortcutKeyDisplayString);
            h.State = h.State with { Visible = false, LockHotkey = "" };
            h.Menu.Refresh();
            Assert.Equal("Show overlay", h.Item("showHide").Text);
            Assert.Null(h.Item("lock").ShortcutKeyDisplayString);
        });

        private static IEnumerable<ToolStripDropDown> DropDowns(ToolStripDropDown root)
        {
            yield return root;
            foreach (var item in root.Items.OfType<ToolStripMenuItem>().Where(i => i.HasDropDownItems))
                foreach (var d in DropDowns(item.DropDown)) yield return d;
        }

        [Fact]
        public void Every_drop_down_uses_the_dark_renderer_and_background() => With(h =>
        {
            var all = DropDowns(h.Menu.Strip).ToList();
            Assert.Equal(8, all.Count);   // root, custom, appearance, two opacities, decimals, hot spot, settings
            foreach (var d in all)
            {
                Assert.IsType<DarkMenuRenderer>(d.Renderer);
                Assert.Equal(System.Drawing.ColorTranslator.FromHtml("#161F29").ToArgb(), d.BackColor.ToArgb());
            }
        });

        [Theory]
        [InlineData("USB lock blocked (WireView2 runs as another user?)", "A")]
        [InlineData("Connected", "WWWWWWWWWWWWWWWWWWWWWWWW")]
        public void Long_names_and_status_widen_the_rows(string status, string layoutName) => With(h =>
        {
            h.Menu.Strip.Show(0, 0);
            h.State = h.State with { StatusText = status, CustomNames = new[] { layoutName } };
            h.Menu.Refresh();
            Application.DoEvents();
            foreach (var v in h.Menu.Strip.Items.OfType<ValueMenuItem>())
            {
                int needed = TextRenderer.MeasureText(v.Text, v.Font).Width + TextRenderer.MeasureText(v.Value, v.Font).Width + 48;
                Assert.True(v.Width >= needed, $"{v.Name}: {v.Width} < {needed}");
                Assert.True(v.Width >= h.Menu.Strip.Width - 12, $"{v.Name}: {v.Width} leaves a gap in {h.Menu.Strip.Width}");
                Assert.True(v.Width <= h.Menu.Strip.Width, $"{v.Name}: {v.Width} leaves the menu, {h.Menu.Strip.Width} wide");
            }
        });
    }
}
