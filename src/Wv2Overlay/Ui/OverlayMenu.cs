using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>What the right-click menu shows.</summary>
    public sealed record MenuState(bool Visible, bool Locked, IReadOnlyList<string> CustomNames, int PresetCount, int ActiveCustom,
        string VisibleHotkey, string LockHotkey, string StatusText, bool StatusOk, bool AlertMode = false, ShowAs? ShowAs = Settings.ShowAs.Tiles, bool CanCombine = false, IReadOnlyList<OverlayState>? Overlays = null, bool HeldBySettings = false, bool CanAdd = true);

    /// <summary>One of several overlays in the menu. The last one on the screen can be neither hidden nor removed.</summary>
    public sealed record OverlayState(bool Hidden, bool CanHide, ShowAs ShowAs = ShowAs.Tiles);

    /// <summary>What the right-click menu does.</summary>
    public sealed record MenuActions(Action<int> SetCustom, Action ToggleVisible, Action ToggleLock, Action ToggleAlerts,
        Action Settings, Action ResetPlacement, Action Help, Action Quit, Action<string>? ReadingSettings = null, Action<int>? OverlaySettings = null, Action<ShowAs, int?>? ShowAs = null, Action? Combine = null, Action<int, bool>? HideOverlay = null, Action<int>? RemoveOverlay = null, Action? Readings = null, Action<int?>? NewOverlay = null);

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
    /// The tray and overlay right-click menu: what one does while using the overlay. Everything set once is in Settings. It stays open while things are tried;
    /// only items that open a window (or quit) close it.
    /// </summary>
    public sealed class OverlayMenu : IDisposable
    {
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

            var reading = new ToolStripMenuItem { Name = "reading" };
            reading.Click += (_, __) =>
            {
                string? id = _reading?.Id;      // closing the menu forgets it
                Close();
                if (id != null) _actions.ReadingSettings?.Invoke(id);
            };
            var own = new ToolStripMenuItem { Name = "overlay" };
            own.Click += (_, __) =>
            {
                int? piece = _overlay;
                Close();
                if (piece is { } on) _actions.OverlaySettings?.Invoke(on);
            };
            var readingLine = new ToolStripSeparator();
            _updates.Add(s =>
            {
                own.Text = s.CanCombine ? $"Overlay {_overlay + 1} settings…" : "Overlay settings…";
                own.Available = _overlay != null;
                reading.Text = _reading is { } on ? Plain($"{on.Name} settings…") : "";
                reading.Available = _reading != null;
                readingLine.Available = _reading != null || _overlay != null || s.Overlays?.Any(o => o.Hidden) == true;
            });
            Strip.Items.Add(reading);
            Strip.Items.Add(own);
            void ForOverlay(string name, string text, Func<OverlayState, bool> when, Action<int> action)
            {
                var item = new ToolStripMenuItem { Name = name };
                item.Click += (_, __) => { int? piece = _overlay; Close(); if (piece is { } on) action(on); };
                _updates.Add(s =>
                {
                    item.Available = _overlay is { } on && s.Overlays is { } all && on < all.Count && when(all[on]);
                    item.Text = string.Format(text, _overlay + 1);
                });
                Strip.Items.Add(item);
            }
            ForOverlay("hideOverlay", "Hide overlay {0}", o => o.CanHide, piece => _actions.HideOverlay?.Invoke(piece, true));
            ForOverlay("removeOverlay", "Remove overlay {0}…", o => o.CanHide || o.Hidden, piece => _actions.RemoveOverlay?.Invoke(piece));
            var hiddenLine = new ToolStripSeparator();
            _updates.Add(s => hiddenLine.Available = (_reading != null || _overlay != null) && s.Overlays?.Any(o => o.Hidden) == true);
            Strip.Items.Add(hiddenLine);
            for (int i = 0; i < LayoutPieces.Max; i++)
            {
                int piece = i;
                var show = Command("showOverlay." + piece, $"Show overlay {piece + 1}", () => _actions.HideOverlay?.Invoke(piece, false));
                _updates.Add(s => show.Available = s.Overlays is { } all && piece < all.Count && all[piece].Hidden);
                Strip.Items.Add(show);
            }
            Strip.Items.Add(readingLine);
            Strip.Closed += (_, __) => (_reading, _overlay) = (null, null);

            var status = new ToolStripMenuItem { Name = "status" };
            _updates.Add(s => { status.Text = Plain(s.StatusText); status.Image = s.StatusOk ? _okDot : _offDot; });
            Strip.Items.Add(status);
            Strip.Items.Add(new ToolStripSeparator());

            var layouts = new ValueMenuItem("Layout") { Name = "layout" };
            Prepare(layouts.DropDown);
            _updates.Add(s => UpdateLayouts(layouts, s));
            Strip.Items.Add(layouts);

            var showAs = new ValueMenuItem("Show as") { Name = "showAs" };
            Prepare(showAs.DropDown);
            // on one of several overlays it is about that one, from the tray icon about all of them
            OverlayState? One(MenuState s) => _overlay is { } on && s.Overlays is { } all && on < all.Count ? all[on] : null;
            _updates.Add(s => { showAs.Text = One(s) != null ? $"Show overlay {_overlay + 1} as" : s.Overlays != null ? "Show all overlays as" : "Show as"; showAs.Value = ""; });
            foreach (var (what, text) in new[] { (ShowAs.Tiles, "Tiles"), (ShowAs.Bar, "Bar"), (ShowAs.Text, "Text line") })
            {
                var item = Command("showAs." + what, text, () => _actions.ShowAs?.Invoke(what, _overlay));
                _updates.Add(s => { item.Checked = (One(s)?.ShowAs ?? s.ShowAs) == what; if (item.Checked) showAs.Value = text; });
                showAs.DropDownItems.Add(item);
            }
            Strip.Items.Add(showAs);
            var another = new ToolStripMenuItem { Name = "newOverlay" };
            another.Click += (_, __) => { int? piece = _overlay; Close(); _actions.NewOverlay?.Invoke(piece); };
            _updates.Add(s => { another.Enabled = s.CanAdd; another.Text = s.Overlays?.Count >= LayoutPieces.Max ? "New overlay (up to four)" : "New overlay…"; });
            Strip.Items.Add(another);
            var combine = Command("combine", "Combine into one overlay", () => _actions.Combine?.Invoke());
            _updates.Add(s => combine.Available = s.CanCombine);
            Strip.Items.Add(combine);
            Strip.Items.Add(new ToolStripSeparator());

            var showHide = Command("showHide", "Hide overlay", _actions.ToggleVisible);
            var locked = Command("lock", "Lock overlay", _actions.ToggleLock);
            _updates.Add(s =>
            {
                showHide.Text = (s.Visible ? "Hide " : "Show ") + (s.Overlays is { Count: > 1 } ? "all overlays" : "overlay") + (s.HeldBySettings ? " (close Settings first)" : "");
                showHide.Enabled = !s.HeldBySettings;      // Settings keeps the overlay on screen to show what it changes
                showHide.ShortcutKeyDisplayString = string.IsNullOrEmpty(s.VisibleHotkey) ? null : s.VisibleHotkey;
                locked.ShortcutKeyDisplayString = string.IsNullOrEmpty(s.LockHotkey) ? null : s.LockHotkey;
                locked.Checked = s.Locked;
            });
            Strip.Items.Add(showHide);
            Strip.Items.Add(locked);
            var alerts = Command("alerts", "Alert mode", _actions.ToggleAlerts);
            _updates.Add(s => alerts.Checked = s.AlertMode);
            Strip.Items.Add(alerts);
            Strip.Items.Add(new ToolStripSeparator());

            Strip.Items.Add(Window("readings", "Readings…", () => _actions.Readings?.Invoke()));
            Strip.Items.Add(Window("settings", "Settings…", _actions.Settings));
            Strip.Items.Add(Window("help", "Help", _actions.Help));
            Strip.Items.Add(new ToolStripSeparator());      // it works at once, so not right beside Settings
            Strip.Items.Add(Command("reset", "Reset position and size", _actions.ResetPlacement));   // here too, for when the overlay cannot be seen
            Strip.Items.Add(new ToolStripSeparator());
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

        private (string Id, string Name)? _reading;
        private int? _overlay;

        /// <summary>Opens the menu for a click on the overlay. Its first lines are for the reading under the pointer and the overlay it is in; null for none, as from the tray icon.</summary>
        public void ShowAt(Point at, (string Id, string Name)? reading, int? overlay = null)
        {
            (_reading, _overlay) = (reading, overlay);
            Strip.Show(at);
        }

        public void Close() => Strip.Close();

        public void Dispose()
        {
            Strip.Dispose();
            _okDot.Dispose();
            _offDot.Dispose();
        }

        /// <summary>A menu takes "&amp;" as the mark for an underlined letter; two of them are drawn as one.</summary>
        private static string Plain(string text) => text.Replace("&", "&&");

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

        private int _presetsShown;

        /// <summary>The presets, a line, and the user's own layouts.</summary>
        private void UpdateLayouts(ValueMenuItem layouts, MenuState state)
        {
            var items = layouts.DropDownItems;
            if (_presetsShown != state.PresetCount || !items.OfType<ToolStripMenuItem>().Select(i => i.Text).SequenceEqual(state.CustomNames.Select(Plain)))
            {
                _presetsShown = state.PresetCount;
                var old = items.Cast<ToolStripItem>().ToArray();
                items.Clear();
                foreach (var item in old) item.Dispose();
                for (int i = 0; i < state.CustomNames.Count; i++)
                {
                    int index = i;
                    if (i == state.PresetCount && i > 0) items.Add(new ToolStripSeparator());
                    items.Add(Command("custom." + index, Plain(state.CustomNames[index]), () => _actions.SetCustom(index)));
                }
            }
            foreach (var (item, i) in items.OfType<ToolStripMenuItem>().Select((item, i) => (item, i))) item.Checked = i == state.ActiveCustom;
            layouts.Value = state.ActiveCustom >= 0 && state.ActiveCustom < state.CustomNames.Count ? state.CustomNames[state.ActiveCustom] : "";
        }
    }
}
