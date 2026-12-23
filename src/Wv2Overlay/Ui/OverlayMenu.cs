using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>What the right-click menu shows.</summary>
    public sealed record MenuState(bool Visible, bool Locked, double Opacity, double TileOpacity, bool FadeContent,
        HotSpotProvider HotSpot, int Decimals, bool ShowPcName, OverlayLayout Layout,
        IReadOnlyList<string> CustomNames, int ActiveCustom, string VisibleHotkey, string LockHotkey,
        string StatusText, bool StatusOk, bool AlertMode = false);

    /// <summary>What the right-click menu does.</summary>
    public sealed record MenuActions(Action<OverlayLayout> SetLayout, Action<int> SetCustom, Action ToggleVisible,
        Action ToggleLock, Action<double> SetOpacity, Action<double> SetTileOpacity, Action ToggleFade,
        Action<HotSpotProvider> SetHotSpot, Action<int> SetDecimals, Action TogglePcName, Action EditLayout,
        Action Hotkeys, Action ResetPlacement, Action About, Action Quit, Action? ToggleAlerts = null, Action? Help = null);

    /// <summary>A menu item that also shows its current value on the right.</summary>
    public sealed class ValueMenuItem : ToolStripMenuItem
    {
        private const int ArrowSpace = 24;   // at 96 DPI
        private string _value = "";
        public ValueMenuItem(string text) : base(text) { }

        /// <summary>
        /// Held as the shortcut text, which is what makes the drop-down reserve a column for it.
        /// </summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string Value
        {
            get => _value;
            set
            {
                if (_value == value) return;
                _value = value;
                ShortcutKeyDisplayString = value;
                Owner?.PerformLayout();
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!HasDropDownItems) return;   // Windows draws shortcut text itself, but not beside a submenu arrow
            int right = ArrowSpace * (Owner?.DeviceDpi ?? 96) / 96;
            TextRenderer.DrawText(e.Graphics, _value, Font, new Rectangle(0, 0, Width - right, Height), DarkMenuRenderer.Secondary,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>
    /// The tray and overlay right-click menu. It stays open while settings are tried out;
    /// only items that open a window (or quit) close it.
    /// </summary>
    public sealed class OverlayMenu : IDisposable
    {
        private static readonly double[] OpacityChoices = { 0.4, 0.6, 0.8, 1.0 };
        private static readonly double[] TileOpacityChoices = { 0.25, 0.5, 0.75, 1.0 };
        private static readonly (HotSpotProvider Value, string Text, string Short)[] HotSpotChoices =
        {
            (HotSpotProvider.GpuZ, "GPU-Z", "GPU-Z"), (HotSpotProvider.HwInfo, "HWiNFO64 (Shared Memory Support on)", "HWiNFO64"),
            (HotSpotProvider.Aida64, "AIDA64 (shared memory on)", "AIDA64"),
        };
        private static readonly OverlayLayout[] Layouts = { OverlayLayout.Basic, OverlayLayout.Power, OverlayLayout.All, OverlayLayout.Custom };

        private readonly Func<MenuState> _state;
        private readonly MenuActions _actions;
        private readonly List<Action<MenuState>> _updates = new List<Action<MenuState>>();
        private readonly List<ToolStripDropDown> _dropDowns = new List<ToolStripDropDown>();
        private readonly DarkMenuRenderer _renderer = new DarkMenuRenderer();
        private readonly Bitmap _okDot = Dot(DarkMenuRenderer.Ok), _offDot = Dot(DarkMenuRenderer.Secondary);

        public ContextMenuStrip Strip { get; } = new ContextMenuStrip();

        public OverlayMenu(Func<MenuState> state, MenuActions actions)
        {
            _state = state;
            _actions = actions;
            Prepare(Strip);

            var status = Value("status", "Overlay");
            _updates.Add(s => { status.Value = s.StatusText; status.Image = s.StatusOk ? _okDot : _offDot; });
            Strip.Items.Add(status);
            Strip.Items.Add(new ToolStripSeparator());
            Strip.Items.Add(new ToolStripMenuItem("Layout") { Name = "layoutHeader" });

            foreach (var layout in Layouts)
            {
                var item = layout == OverlayLayout.Custom ? Value("layout.Custom", "Custom") : new ToolStripMenuItem(layout.ToString()) { Name = "layout." + layout };
                OnClick(item, () => _actions.SetLayout(layout));
                _updates.Add(s => item.Checked = s.Layout == layout);
                Strip.Items.Add(item);
                if (item is ValueMenuItem custom)
                {
                    Prepare(custom.DropDown);
                    _updates.Add(s => UpdateSavedLayouts(custom, s));
                }
            }
            Strip.Items.Add(Window("editLayout", "Edit layout…", _actions.EditLayout));
            Strip.Items.Add(new ToolStripSeparator());

            var showHide = Command("showHide", "Hide overlay", _actions.ToggleVisible);
            var locked = Command("lock", "Lock position (click-through)", _actions.ToggleLock);
            _updates.Add(s =>
            {
                showHide.Text = s.Visible ? "Hide overlay" : "Show overlay";
                showHide.ShortcutKeyDisplayString = string.IsNullOrEmpty(s.VisibleHotkey) ? null : s.VisibleHotkey;
                locked.ShortcutKeyDisplayString = string.IsNullOrEmpty(s.LockHotkey) ? null : s.LockHotkey;
                locked.Checked = s.Locked;
            });
            Strip.Items.Add(showHide);
            Strip.Items.Add(locked);
            var alerts = Command("alerts", "Alert mode (hide until a warning)", () => _actions.ToggleAlerts?.Invoke());
            _updates.Add(s => alerts.Checked = s.AlertMode);
            Strip.Items.Add(alerts);
            Strip.Items.Add(new ToolStripSeparator());

            var appearance = Submenu("appearance", "Appearance");
            appearance.DropDownItems.Add(Choices("panelOpacity", "Panel opacity", OpacityChoices,
                v => "opacity." + (int)Math.Round(v * 100), Percent, Percent, _actions.SetOpacity, s => s.Opacity));
            appearance.DropDownItems.Add(Choices("boxOpacity", "Tile opacity", TileOpacityChoices,
                v => "tile." + (int)Math.Round(v * 100), Percent, Percent, _actions.SetTileOpacity, s => s.TileOpacity));
            var fade = Command("fade", "Also fade text and bars", _actions.ToggleFade);
            _updates.Add(s => fade.Checked = s.FadeContent);
            appearance.DropDownItems.Add(fade);
            appearance.DropDownItems.Add(Choices("decimals", "Decimals", new[] { 1, 2, 3 },
                d => "decimals." + d, d => d.ToString(), d => d.ToString(), _actions.SetDecimals, s => s.Decimals));
            var pc = Command("pcName", "Show overlay name", _actions.TogglePcName);
            _updates.Add(s => pc.Checked = s.ShowPcName);
            appearance.DropDownItems.Add(pc);
            Strip.Items.Add(appearance);

            Strip.Items.Add(Choices("hotSpot", "GPU tool source", HotSpotChoices.Select(c => c.Value).ToArray(),
                v => "hotSpot." + v, v => HotSpotChoices.First(c => c.Value == v).Text, v => HotSpotChoices.First(c => c.Value == v).Short,
                _actions.SetHotSpot, s => s.HotSpot));

            var settings = Submenu("settings", "Settings");
            settings.DropDownItems.Add(Window("hotkeys", "Hotkeys…", _actions.Hotkeys));
            settings.DropDownItems.Add(Command("reset", "Reset position && size", _actions.ResetPlacement));
            Strip.Items.Add(settings);

            Strip.Items.Add(new ToolStripSeparator());
            Strip.Items.Add(Window("help", "Help", () => _actions.Help?.Invoke()));
            Strip.Items.Add(Window("about", "About", _actions.About));
            Strip.Items.Add(Window("quit", "Quit", _actions.Quit));

            Strip.Opening += (_, __) => Refresh();
            Refresh();
        }

        public void Refresh()
        {
            var state = _state();
            foreach (var update in _updates) update(state);
            foreach (var dropDown in _dropDowns) Fit(dropDown);
        }

        public void Close() => Strip.Close();

        public void Dispose()
        {
            Strip.Dispose();
            _okDot.Dispose();
            _offDot.Dispose();
        }

        private static string Percent(double value) => $"{value:P0}".Replace(" ", "");

        private static ValueMenuItem Value(string name, string text) => new ValueMenuItem(text) { Name = name };

        /// <summary>Dark colours, and clicking an item no longer dismisses the drop-down.</summary>
        private void Prepare(ToolStripDropDown dropDown)
        {
            dropDown.Renderer = _renderer;
            dropDown.BackColor = DarkMenuRenderer.Background;
            dropDown.ForeColor = DarkMenuRenderer.TextColor;
            dropDown.Closing += (_, e) => { if (e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) e.Cancel = true; };
            _dropDowns.Add(dropDown);
        }

        /// <summary>Roomier rows.</summary>
        private static void Fit(ToolStripDropDown dropDown)
        {
            foreach (var item in dropDown.Items.OfType<ToolStripMenuItem>())
                item.Padding = new Padding(0, 3, 0, 3);
        }

        private static Bitmap Dot(Color color)
        {
            var bitmap = new Bitmap(16, 16);
            using var g = Graphics.FromImage(bitmap);
            using var brush = new SolidBrush(color);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(brush, 4, 4, 8, 8);
            return bitmap;
        }

        private void OnClick(ToolStripMenuItem item, Action action) => item.Click += (_, __) => { action(); Refresh(); };

        private ToolStripMenuItem Command(string name, string text, Action action)
        {
            var item = new ToolStripMenuItem(text) { Name = name };
            OnClick(item, action);
            return item;
        }

        /// <summary>An item that opens a window: the menu gets out of its way first.</summary>
        private ToolStripMenuItem Window(string name, string text, Action action)
        {
            var item = new ToolStripMenuItem(text) { Name = name };
            item.Click += (_, __) => { Close(); action(); };
            return item;
        }

        private ToolStripMenuItem Submenu(string name, string text)
        {
            var item = new ToolStripMenuItem(text) { Name = name };
            Prepare(item.DropDown);
            return item;
        }

        private ValueMenuItem Choices<T>(string name, string text, T[] values, Func<T, string> itemName, Func<T, string> itemText,
            Func<T, string> shortText, Action<T> set, Func<MenuState, T> current) where T : notnull
        {
            var parent = Value(name, text);
            Prepare(parent.DropDown);
            foreach (var value in values)
            {
                var item = Command(itemName(value), itemText(value), () => set(value));
                _updates.Add(s => item.Checked = EqualityComparer<T>.Default.Equals(current(s), value));
                parent.DropDownItems.Add(item);
            }
            _updates.Add(s => parent.Value = shortText(current(s)));
            return parent;
        }

        private void UpdateSavedLayouts(ValueMenuItem custom, MenuState state)
        {
            var items = custom.DropDownItems;
            if (!items.Cast<ToolStripItem>().Select(i => i.Text).SequenceEqual(state.CustomNames))
            {
                var old = items.Cast<ToolStripItem>().ToArray();
                items.Clear();
                foreach (var item in old) item.Dispose();
                for (int i = 0; i < state.CustomNames.Count; i++)
                {
                    int index = i;
                    items.Add(Command("custom." + index, state.CustomNames[index], () => _actions.SetCustom(index)));
                }
            }
            for (int i = 0; i < items.Count; i++)
                ((ToolStripMenuItem)items[i]).Checked = state.Layout == OverlayLayout.Custom && i == state.ActiveCustom;
            custom.Value = state.ActiveCustom >= 0 && state.ActiveCustom < state.CustomNames.Count ? state.CustomNames[state.ActiveCustom] : "";
        }
    }
}
