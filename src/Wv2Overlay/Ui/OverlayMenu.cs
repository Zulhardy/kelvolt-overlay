using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>What the right-click menu shows.</summary>
    public sealed record MenuState(bool Visible, bool Locked, IReadOnlyList<string> CustomNames, int ActiveCustom,
        string VisibleHotkey, string LockHotkey, string StatusText, bool StatusOk, bool AlertMode = false, ShowAs? ShowAs = Settings.ShowAs.Tiles, bool CanCombine = false, IReadOnlyList<OverlayState>? Overlays = null, bool HeldBySettings = false, bool CanAdd = true, LayoutShape? Shape = LayoutShape.Grid, bool StatusShown = true, string PieceHotkey = "", string SettingsHotkey = "", bool Off = false, bool CanTurnOff = false, IReadOnlyList<bool>? OffList = null, string AlertsHotkey = "");

    /// <summary>One of several overlays in the menu. The last one on the screen can be neither hidden nor removed.</summary>
    public sealed record OverlayState(bool Hidden, bool CanHide, ShowAs ShowAs = ShowAs.Tiles, LayoutShape Shape = LayoutShape.Grid);

    /// <summary>What the right-click menu does.</summary>
    public sealed record MenuActions(Action<int> SetCustom, Action ToggleVisible, Action ToggleLock, Action ToggleAlerts,
        Action Settings, Action ResetPlacement, Action Help, Action Quit, Action<string>? ReadingSettings = null, Action<int>? OverlaySettings = null, Action<ShowAs, int?>? ShowAs = null, Action? Combine = null, Action<int, bool>? HideOverlay = null, Action<int>? RemoveOverlay = null, Action? Readings = null, Action<int?>? NewOverlay = null, Action<SettingsPage>? SettingsPage = null, Action<LayoutShape, int?>? ArrangeTiles = null, Action? CreateOverlay = null,
        Func<string, bool>? CanMoveOut = null, Action<string>? MoveOut = null, Action? ToggleOff = null);

    /// <summary>
    /// The tray and overlay right-click menu: what one does while using the overlay. Everything set once is in Settings. It stays open while things are tried;
    /// only items that open a window (or quit) close it.
    /// </summary>
    public sealed class OverlayMenu : IDisposable
    {
        private readonly Func<MenuState> _state;
        private readonly MenuActions _actions;
        private readonly List<Action<MenuState>> _updates = new List<Action<MenuState>>();
        private readonly DispatcherTimer _watch = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(50) };

        public ContextMenu Menu { get; } = new StayingMenu();

        public bool IsOpen => Menu.IsOpen;

        public event Action? Opened, Closed;

        public OverlayMenu(Func<MenuState> state, MenuActions actions)
        {
            _state = state;
            _actions = actions;
            MenuTheme.Attach(Menu);      // it belongs to no window
            Menu.SetResourceReference(FrameworkElement.StyleProperty, "LineMenu");

            var reading = new MenuLine("reading");
            reading.Click += (_, __) =>
            {
                string? id = _reading?.Id;      // closing the menu forgets it
                Close();
                if (id != null) _actions.ReadingSettings?.Invoke(id);
            };
            var own = new MenuLine("overlay");
            own.Click += (_, __) =>
            {
                int? piece = _overlay;
                Close();
                if (piece is { } on) _actions.OverlaySettings?.Invoke(on);
            };
            var moveOut = new MenuLine("moveOut", "Move to its own overlay");
            moveOut.Click += (_, __) =>
            {
                string? id = _reading?.Id;
                Close();
                if (id != null) _actions.MoveOut?.Invoke(id);
            };
            var readingLine = Line();
            _updates.Add(s =>
            {
                own.Text = s.CanCombine ? $"Overlay {_overlay + 1} settings…" : "Overlay settings…";
                own.Available = _overlay != null;
                reading.Text = _reading is { } on ? $"{on.Name} settings…" : "";
                reading.Available = _reading != null;
                moveOut.Available = _reading is { } tile && _actions.CanMoveOut?.Invoke(tile.Id) == true;
                Show(readingLine, _reading != null || _overlay != null || s.Overlays?.Any(o => o.Hidden) == true);
            });
            Menu.Items.Add(reading);
            Menu.Items.Add(moveOut);
            Menu.Items.Add(own);
            void ForOverlay(string name, string text, Func<OverlayState, bool> when, Action<int> action)
            {
                var item = new MenuLine(name);
                item.Click += (_, __) => { int? piece = _overlay; Close(); if (piece is { } on) action(on); };
                _updates.Add(s =>
                {
                    item.Available = _overlay is { } on && s.Overlays is { } all && on < all.Count && when(all[on]);
                    item.Text = string.Format(text, _overlay + 1);
                    if (name == "hideOverlay") item.Value = PieceHotkeys.Of(s.PieceHotkey, _overlay ?? 0);
                });
                Menu.Items.Add(item);
            }
            ForOverlay("hideOverlay", "Hide overlay {0}", o => o.CanHide, piece => _actions.HideOverlay?.Invoke(piece, true));
            ForOverlay("removeOverlay", "Remove overlay {0}…", o => o.CanHide || o.Hidden, piece => _actions.RemoveOverlay?.Invoke(piece));
            var hiddenLine = Line();
            _updates.Add(s => Show(hiddenLine, (_reading != null || _overlay != null) && s.Overlays?.Any(o => o.Hidden) == true));
            Menu.Items.Add(hiddenLine);
            for (int i = 0; i < LayoutPieces.Max; i++)
            {
                int piece = i;
                var show = Command("showOverlay." + piece, $"Show overlay {piece + 1}", () => _actions.HideOverlay?.Invoke(piece, false));
                _updates.Add(s => { show.Available = s.Overlays is { } all && piece < all.Count && all[piece].Hidden; show.Value = PieceHotkeys.Of(s.PieceHotkey, piece); });
                Menu.Items.Add(show);
            }
            Menu.Items.Add(readingLine);

            var status = new MenuLine("status") { IsHitTestVisible = false, Focusable = false };      // it only tells
            _updates.Add(s => { status.Text = s.StatusText; status.Dot = s.StatusOk; });
            Menu.Items.Add(status);
            var statusLine = Line();
            Menu.Items.Add(statusLine);
            _updates.Add(s => { Show(statusLine, s.StatusShown); status.Visibility = statusLine.Visibility; });

            var layouts = new MenuLine("layout", "Your overlays");
            _updates.Add(s => UpdateLayouts(layouts, s));
            Menu.Items.Add(layouts);
            var turnOff = Window("turnOff", "Turn off", () => _actions.ToggleOff?.Invoke());      // it closes, so another overlay can come up
            _updates.Add(s =>
            {
                turnOff.Available = s.CustomNames.Count > 1 && s.ActiveCustom >= 0 && s.ActiveCustom < s.CustomNames.Count;
                if (turnOff.Available) turnOff.Text = (s.Off ? "Turn on \u201C" : "Turn off \u201C") + s.CustomNames[s.ActiveCustom] + "\u201D";
                turnOff.IsEnabled = s.Off || s.CanTurnOff;
            });
            Menu.Items.Add(turnOff);

            var showAs = new MenuLine("showAs", "Show as");
            // on one of several overlays it is about that one, from the tray icon about all of them
            OverlayState? One(MenuState s) => _overlay is { } on && s.Overlays is { } all && on < all.Count ? all[on] : null;
            _updates.Add(s => { showAs.Text = One(s) != null ? $"Show overlay {_overlay + 1} as" : s.Overlays != null ? "Show all overlays as" : "Show as"; showAs.Value = ""; });
            foreach (var (what, text) in new[] { (ShowAs.Tiles, "Tiles"), (ShowAs.Bar, "Bar"), (ShowAs.Text, "Text line") })
            {
                var item = Command("showAs." + what, text, () => _actions.ShowAs?.Invoke(what, _overlay), clicksToo: what == ShowAs.Tiles);
                if (what == ShowAs.Tiles) AddShapes(item, s => One(s) is { } one ? (one.ShowAs, one.Shape) : (s.ShowAs, s.Shape));
                _updates.Add(s => { item.IsChecked = (One(s)?.ShowAs ?? s.ShowAs) == what; if (item.IsChecked) showAs.Value = text; });
                showAs.Items.Add(item);
            }
            Menu.Items.Add(showAs);
            var another = new MenuLine("newOverlay");
            another.Click += (_, __) => { int? piece = _overlay; Close(); _actions.NewOverlay?.Invoke(piece); };
            _updates.Add(s => { another.IsEnabled = s.CanAdd; another.Text = s.Overlays?.Count >= LayoutPieces.Max ? "New overlay (up to four)" : "New overlay…"; });
            Menu.Items.Add(another);
            var combine = Command("combine", "Combine into one overlay", () => _actions.Combine?.Invoke());
            _updates.Add(s => combine.Available = s.CanCombine);
            Menu.Items.Add(combine);
            Menu.Items.Add(Line());

            var showHide = Command("showHide", "Hide overlay", _actions.ToggleVisible);
            var locked = Command("lock", "Lock overlay", _actions.ToggleLock);
            _updates.Add(s =>
            {
                showHide.Text = (s.Visible ? "Hide " : "Show ") + (s.Overlays is { Count: > 1 } ? "all overlays" : "overlay") + (s.HeldBySettings ? " (close Settings first)" : "");
                showHide.IsEnabled = !s.HeldBySettings;      // Settings keeps the overlay on screen to show what it changes
                showHide.Value = s.VisibleHotkey;
                locked.Value = s.LockHotkey;
                locked.IsChecked = s.Locked;
            });
            Menu.Items.Add(showHide);
            Menu.Items.Add(locked);
            var alerts = Command("alerts", "On-screen alerts", _actions.ToggleAlerts);
            _updates.Add(s => { alerts.IsChecked = s.AlertMode; alerts.Value = s.AlertsHotkey; });
            Menu.Items.Add(alerts);
            Menu.Items.Add(Line());

            Menu.Items.Add(Window("readings", "Readings…", () => _actions.Readings?.Invoke()));
            var settings = Window("settings", "Settings", _actions.Settings, clicksToo: true);      // the word itself opens it where it was, its list on a page
            foreach (var page in new[] { SettingsPage.Overlays, SettingsPage.Appearance, SettingsPage.Alerts, SettingsPage.Controls })
                settings.Items.Add(Window("settings." + page, page == SettingsPage.Alerts ? "Alarms and alerts" : page.ToString(),() => _actions.SettingsPage?.Invoke(page)));
            _updates.Add(s => settings.Value = s.SettingsHotkey);
            Menu.Items.Add(settings);
            Menu.Items.Add(Window("help", "Help", _actions.Help));
            Menu.Items.Add(Line());      // it works at once, so not right beside Settings
            Menu.Items.Add(Command("reset", "Reset position and size", _actions.ResetPlacement));   // here too, for when the overlay cannot be seen
            Menu.Items.Add(Line());
            Menu.Items.Add(Window("quit", "Quit", _actions.Quit));

            Menu.Opened += (_, __) =>
            {
                if (!IsOpen) return;
                if (System.Windows.Media.VisualTreeHelper.GetChildrenCount(Menu) > 0 && System.Windows.Media.VisualTreeHelper.GetChild(Menu, 0) is FrameworkElement lines) Motion.SlideOpen(lines);
                Fades(Motion.On);
                _watch.Start();
                Opened?.Invoke();
            };
            Menu.Closed += (_, __) =>
            {
                if (IsOpen) return;      // opened again somewhere else
                Fades(false);
                _watch.Stop();
                (_reading, _overlay) = (null, null);
                Closed?.Invoke();
            };
            Menu.PreviewKeyDown += (_, e) =>
            {
                if (e.Key != System.Windows.Input.Key.Escape) return;
                e.Handled = true;
                if (OpenLists.LastOrDefault() is { } line) { line.IsSubmenuOpen = false; line.Focus(); }      // first the list, then the menu
                else Close();
            };
            _watch.Tick += (_, __) => Watch();
            Refresh();
        }

        /// <summary>It slides open by itself, so Windows' own fade is only for closing (see App.xaml).</summary>
        private void Fades(bool on)
        {
            if (Menu.Parent is System.Windows.Controls.Primitives.Popup popup) popup.PopupAnimation = on ? System.Windows.Controls.Primitives.PopupAnimation.Fade : System.Windows.Controls.Primitives.PopupAnimation.None;
        }

        public void Refresh()
        {
            var state = _state();
            foreach (var update in _updates) update(state);
        }

        private (string Id, string Name)? _reading;
        private int? _overlay;

        /// <summary>Opens the menu for a click on the overlay. Its first lines are for the reading under the pointer and the overlay it is in; null for none, as from the tray icon.</summary>
        /// <param name="at">In pixels, as Windows tells where the mouse is.</param>
        public void ShowAt(System.Drawing.Point at, (string Id, string Name)? reading, int? overlay = null)
        {
            Close();
            (_reading, _overlay) = (reading, overlay);
            Refresh();
            (_wasDown, AskedForFocus) = (Mouse().Down, false);      // the press that opens it
            Place(at);
            Menu.IsOpen = true;
        }

        /// <summary>For the icon near the clock. The taskbar has the keyboard then, not a game, so the menu may ask for it: Esc and the arrows work.</summary>
        public void ShowFromTray(System.Drawing.Point at)
        {
            ShowAt(at, null);
            AskedForFocus = true;
            if (PresentationSource.FromVisual(Menu) is HwndSource source) SetForegroundWindow(source.Handle);
        }

        /// <summary>For tests: a menu opened on the overlay must leave the keyboard to the game.</summary>
        internal bool AskedForFocus { get; private set; }

        /// <summary>Down and to the right of the mouse, or to the other side where the screen ends.</summary>
        private void Place(System.Drawing.Point at)
        {
            double scale = MainWindow.SystemScale();
            var room = System.Windows.Forms.Screen.FromPoint(at).WorkingArea;
            Menu.MaxHeight = room.Height / scale;
            Menu.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double Along(double from, double size, double start, double end) =>
                from + size <= end ? from : from - size >= start ? from - size : Math.Max(start, end - size);
            Menu.Placement = System.Windows.Controls.Primitives.PlacementMode.AbsolutePoint;
            Menu.HorizontalOffset = Along(at.X / scale, Menu.DesiredSize.Width, room.Left / scale, room.Right / scale);
            Menu.VerticalOffset = Along(at.Y / scale, Menu.DesiredSize.Height, room.Top / scale, room.Bottom / scale);
        }

        public void Close() => ((StayingMenu)Menu).Close();

        /// <summary>
        /// WPF closes a menu as soon as Windows takes the mouse away from it, such as when the overlay under it goes away in alert mode.
        /// This one closes only when it is told to, as <see cref="Watch"/> already looks for clicks elsewhere.
        /// </summary>
        private sealed class StayingMenu : ContextMenu
        {
            private bool _told;

            static StayingMenu() => IsOpenProperty.OverrideMetadata(typeof(StayingMenu), new FrameworkPropertyMetadata(false, null,
                (menu, open) => (bool)open || (((StayingMenu)menu).IsOpen && !((StayingMenu)menu)._told)));

            public void Close()
            {
                _told = true;
                try { IsOpen = false; CoerceValue(IsOpenProperty); }
                finally { _told = false; }
            }
        }

        /// <summary>The lines whose list is open, the list of a list last.</summary>
        private IEnumerable<MenuLine> OpenLists
        {
            get
            {
                for (var line = Open(Menu); line != null; line = Open(line)) yield return line;
                static MenuLine? Open(ItemsControl of) => of.Items.OfType<MenuLine>().FirstOrDefault(l => l.IsSubmenuOpen);
            }
        }

        public void Dispose()
        {
            Close();
            _watch.Stop();
        }

        /// <summary>Where the mouse is and whether a button is down. Tests put their own here.</summary>
        internal Func<(System.Drawing.Point At, bool Down)> Mouse { get; set; } = () => (System.Windows.Forms.Cursor.Position, (GetAsyncKeyState(1) | GetAsyncKeyState(2)) != 0);      // also a tap that is over already

        private bool _wasDown;

        /// <summary>
        /// Windows does not tell a menu about clicks in another program, such as a game in front. So while it is open, and only then, it looks at the mouse itself.
        /// The click still goes where it was aimed.
        /// </summary>
        private void Watch()
        {
            var (at, down) = Mouse();
            bool pressed = down && !_wasDown;
            _wasDown = down;
            if (pressed && IsOutside(at, Places())) Close();
        }

        internal static bool IsOutside(System.Drawing.Point pixels, IEnumerable<Rect> menus) => !menus.Any(m => m.Contains(pixels.X, pixels.Y));

        /// <summary>The menu and its open lists, in pixels.</summary>
        private IEnumerable<Rect> Places()
        {
            foreach (var part in OpenLists.Select(l => l.Template?.FindName("List", l) as FrameworkElement).Prepend(Menu))
                if (part != null && PresentationSource.FromVisual(part) != null)
                    yield return new Rect(part.PointToScreen(default), part.PointToScreen(new Point(part.ActualWidth, part.ActualHeight)));
        }

        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);

        private static Separator Line()
        {
            var line = new Separator();
            line.SetResourceReference(FrameworkElement.StyleProperty, "MenuSeparator");
            return line;
        }

        private static void Show(UIElement line, bool on) => line.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

        private MenuLine Command(string key, string text, Action action, bool clicksToo = false)
        {
            var item = new MenuLine(key, text) { ClicksToo = clicksToo };
            item.Click += (_, e) => { if (!ReferenceEquals(e.Source, item)) return; action(); Refresh(); };      // not a click in its list
            return item;
        }

        /// <summary>How tiles are arranged, in one click also from a bar or text. The same choice as "Arrangement" in the menu of the overlay.</summary>
        private void AddShapes(MenuLine tiles, Func<MenuState, (ShowAs? ShowAs, LayoutShape? Shape)> now)
        {
            _updates.Add(_ => tiles.Value = "");
            foreach (var (name, shape) in OverlayPanel.Shapes)
            {
                var item = Command($"{tiles.Key}.{shape}", name, () => _actions.ArrangeTiles?.Invoke(shape, _overlay));
                _updates.Add(s => { item.IsChecked = now(s) == (ShowAs.Tiles, shape); if (item.IsChecked) tiles.Value = name; });
                tiles.Items.Add(item);
            }
        }

        /// <summary>A line that opens a window: the menu gets out of its way first.</summary>
        private MenuLine Window(string key, string text, Action action, bool clicksToo = false)
        {
            var item = new MenuLine(key, text) { ClicksToo = clicksToo };
            item.Click += (_, e) => { if (!ReferenceEquals(e.Source, item)) return; Close(); action(); };      // not a click in its list
            return item;
        }

        /// <summary>A line by its key; there is no other way to find one, as a key may have a dot.</summary>
        public MenuLine Item(string key) => All(Menu).First(l => l.Key == key);

        private static IEnumerable<MenuLine> All(ItemsControl of) => of.Items.OfType<MenuLine>().SelectMany(l => All(l).Prepend(l));

        /// <summary>The layouts in the order of the list in Settings.</summary>
        private void UpdateLayouts(MenuLine layouts, MenuState state)
        {
            var items = layouts.Items;
            var named = items.OfType<MenuLine>().Where(i => i.Key.StartsWith("custom."));
            if (items.Count == 0 || !named.Select(i => i.Text).SequenceEqual(state.CustomNames))
            {
                items.Clear();
                for (int i = 0; i < state.CustomNames.Count; i++)
                {
                    int index = i;
                    items.Add(Command("custom." + index, state.CustomNames[index], () => _actions.SetCustom(index)));
                }
                items.Add(Line());
                items.Add(Command("createOverlay", "+ Create overlay", () => _actions.CreateOverlay?.Invoke()));
            }
            foreach (var (item, i) in named.ToList().Select((item, i) => (item, i)))
            {
                item.IsChecked = i == state.ActiveCustom;
                item.Value = state.OffList is { } off && i < off.Count && off[i] ? "Off" : "";
            }
            layouts.Value = state.ActiveCustom >= 0 && state.ActiveCustom < state.CustomNames.Count ? state.CustomNames[state.ActiveCustom] : "";
        }
    }
}
