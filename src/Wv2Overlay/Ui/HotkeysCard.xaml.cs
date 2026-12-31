using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The global hotkeys. Click one and press the new keys; they are in force once they are let go.</summary>
    public partial class HotkeysCard : UserControl
    {
        private IOverlayOptions? _options;
        private readonly Dictionary<Button, string> _last = new();      // the keys each row last had, for switching it on again
        private Button? _waiting;            // the one that is listening for new keys
        private HotkeyGesture? _pressed;     // what it heard, until the keys are let go

        private static readonly (HotkeyAction Action, string Name, Geometry Icon)[] More =
        {
            (HotkeyAction.OpacityUp, "Background opacity up", IconArt.Drop), (HotkeyAction.OpacityDown, "Background opacity down", IconArt.Drop),
            (HotkeyAction.TileUp, "Tile opacity up", IconArt.Drop), (HotkeyAction.TileDown, "Tile opacity down", IconArt.Drop),
            (HotkeyAction.ShowAs, "Tiles, Bar or Text line", IconArt.Bars),
            (HotkeyAction.Alerts, "On-screen alerts on or off", IconArt.Bell), (HotkeyAction.AlarmSound, "Alarm sound on or off", IconArt.Sound),
        };
        private readonly Dictionary<HotkeyAction, (Button Keys, SwitchBox Off)> _more = new();

        public Button KeysOf(HotkeyAction action) => _more[action].Keys;
        public SwitchBox OffOf(HotkeyAction action) => _more[action].Off;

        /// <summary>A row like those in the markup.</summary>
        private void AddRow(HotkeyAction action, string name, Geometry icon)
        {
            var off = new SwitchBox { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ToolTip = "Turn this shortcut on or off" };
            off.SetResourceReference(StyleProperty, "Switch");
            off.Click += OnSwitch;
            AutomationProperties.SetName(off, name + " shortcut");
            var keys = new Button { MinWidth = 130, ToolTip = "Click, then press the new keys" };
            keys.Click += OnKeys;
            keys.PreviewKeyDown += OnKeyDown;
            keys.PreviewKeyUp += OnKeyUp;
            keys.LostKeyboardFocus += OnLostFocus;
            DockPanel.SetDock(off, Dock.Right);
            DockPanel.SetDock(keys, Dock.Right);
            var words = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 10, 0) };
            (action is HotkeyAction.AlarmSound or HotkeyAction.Alerts ? AlertRows : LookRows).Children.Add(new SettingLine { Icon = icon, Child = new DockPanel { Children = { off, keys, words } } });
            _more[action] = (keys, off);
        }

        public HotkeysCard()
        {
            InitializeComponent();
            foreach (var (action, name, icon) in More) { AddRow(action, name, icon); KeysOf(action).Content = OverlaySettings.DefaultHotkey(action); }
            IsVisibleChanged += (_, _) => { if (!IsVisible) Stop(); };
        }

        public void Attach(IOverlayOptions options) { _options = options; Sync(); }

        /// <summary>Shows the hotkeys in force.</summary>
        public void Sync()
        {
            Show(ShowKeys, ShowOff, "Show or hide", _options!.VisibleHotkey);
            Show(LockKeys, LockOff, "Lock or unlock", _options.LockHotkey);
            Show(NextKeys, NextOff, "Next overlay", _options.NextHotkey);
            Show(PieceKeys, PieceOff, "Show or hide one overlay", PieceHotkeys.Range(_options.PieceHotkey));
            Show(SettingsKeys, SettingsOff, "Open or minimize Settings", _options.SettingsHotkey);
            foreach (var (action, name, _) in More) Show(KeysOf(action), OffOf(action), name, _options.Hotkey(action));
            NextThrough.SelectedIndex = _options.NextCyclesAll ? 1 : 0;
            NoteThrough();
        }

        private void Show(Button keys, SwitchBox off, string name, string? hotkey)
        {
            bool on = !string.IsNullOrEmpty(hotkey);
            keys.Content = keys == _waiting ? (_pressed is { } held ? keys == PieceKeys ? PieceHotkeys.Range(held.ToString()) : held.ToString() : "Press keys\u2026") : on ? hotkey : "Off";
            if (keys == _waiting) keys.SetResourceReference(BorderBrushProperty, "Accent"); else keys.ClearValue(BorderBrushProperty);
            AutomationProperties.SetName(keys, $"{name}: {keys.Content}");
            off.IsChecked = on;
            if (on) _last[keys] = keys == PieceKeys ? PieceHotkeys.Of(hotkey!, 0) : hotkey!;
        }

        private void Say(string text, bool problem = false)
        {
            Message.Text = text;
            Message.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            Message.Ink(problem ? "Danger" : "Secondary");
        }

        private void OnKeys(object sender, RoutedEventArgs e)
        {
            Stop();
            _waiting = (Button)sender;
            _options!.HotkeysPaused = true;   // pressed now, the old ones would act on the overlay and never arrive here
            _waiting.Focus();
            Say("Press your preferred key combination using Ctrl, Alt or Win. Press Esc to cancel.");
            Sync();
        }

        /// <summary>Leaves the hotkeys as they are.</summary>
        public void Stop()
        {
            if (_waiting == null) return;
            _waiting = null;
            _pressed = null;
            _options!.HotkeysPaused = false;
            Say("");
            Sync();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (sender != _waiting) return;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Tab && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift) return;   // moves on, which stops this
            e.Handled = true;                                                     // Enter and Esc belong to the hotkey now, not to the window
            if (!e.IsRepeat) Press(Keyboard.Modifiers, key);
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            if (sender != _waiting) return;
            e.Handled = true;
            Release();
        }

        private void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e) { if (sender == _waiting) Stop(); }

        public void Press(ModifierKeys modifiers, Key key)
        {
            if (_waiting == null) return;
            if (key == Key.Escape && modifiers == ModifierKeys.None) { Stop(); return; }
            if (!HotkeyGesture.TryFromKey(modifiers, key, out var gesture)) return;   // a modifier on its own: wait for the real key
            string wrong = !gesture.IsValid ? "Include Ctrl, Alt or Win in your shortcut."
                : _waiting == PieceKeys && key is not (>= Key.D1 and <= Key.D4) ? "Press the keys with a number from 1 to 4." : "";
            _pressed = wrong.Length == 0 ? _waiting == PieceKeys ? gesture with { Key = Key.D1 } : gesture : null;
            Say(wrong, problem: true);
            Sync();
        }

        /// <summary>The keys were let go. Set while they are still down, they would act on the overlay at once.</summary>
        public void Release()
        {
            if (_pressed is not { } keys) return;
            var changed = _waiting!;
            Stop();
            Assign(changed, keys.ToString());
        }

        /// <summary>Gives a row these keys, unless another row has them.</summary>
        private void Assign(Button changed, string keys)
        {
            var wanted = Taken(changed, keys).ToList();
            var rows = new[] { (ShowKeys, "Show or hide", _options!.VisibleHotkey), (LockKeys, "Lock or unlock", _options.LockHotkey), (NextKeys, "Next overlay", _options.NextHotkey),
                (PieceKeys, "Show or hide one overlay", _options.PieceHotkey), (SettingsKeys, "Open or minimize Settings", _options.SettingsHotkey) }
                .Concat(More.Select(m => (KeysOf(m.Action), m.Name, _options.Hotkey(m.Action))));
            foreach (var (button, name, value) in rows)
                if (button != changed && Taken(button, value).Intersect(wanted).FirstOrDefault() is { } both) { Say($"{both} is already assigned to {name}.", problem: true); return; }
            if (ActionOf(changed) is { } action) ApplyOne(k => _options.SetHotkey(action, k), keys, keys);
            else if (changed == NextKeys) ApplyNext(keys);
            else if (changed == PieceKeys) ApplyOne(_options.SetPieceHotkey, keys, PieceHotkeys.Range(keys));
            else if (changed == SettingsKeys) ApplyOne(_options.SetSettingsHotkey, keys, keys);
            else if (changed == ShowKeys) Apply(keys, _options.LockHotkey);
            else Apply(_options.VisibleHotkey, keys);
        }

        /// <summary>Which of the added rows a button belongs to; null for those in the markup.</summary>
        private HotkeyAction? ActionOf(object button) => _more.Where(r => r.Value.Keys == button || r.Value.Off == button).Select(r => (HotkeyAction?)r.Key).FirstOrDefault();

        /// <summary>The keys a row holds: four for the overlays' numbers, one for the others, none when it is off.</summary>
        private IEnumerable<string> Taken(Button row, string value) =>
            row == PieceKeys ? Enumerable.Range(0, LayoutPieces.Max).Select(p => PieceHotkeys.Of(value, p)).Where(k => k.Length > 0)
            : HotkeyGesture.TryParse(value, out var one) ? new[] { one.ToString() } : Enumerable.Empty<string>();

        private void ApplyOne(Func<string, bool> set, string keys, string shown)
        {
            Say(set(keys) ? "" : $"{shown} is already in use by another application.", problem: true);
            Sync();
        }

        private void OnThrough(object sender, SelectionChangedEventArgs e)
        {
            if (_options == null || NextThrough.SelectedIndex < 0) return;
            if (_options.NextCyclesAll != (NextThrough.SelectedIndex == 1)) _options.NextCyclesAll = NextThrough.SelectedIndex == 1;
            NoteThrough();
        }

        private void NoteThrough() => ThroughNote.Text = NextThrough.SelectedIndex == 1
            ? "Every overlay in the list, game ones too."
            : "While a game is open: that game's. Otherwise: the ones with no game.";

        private void ApplyNext(string next)
        {
            Say(_options!.SetNextHotkey(next) ? "" : $"{next} is already in use by another application.", problem: true);
            Sync();
        }

        private void Apply(string visible, string lockKey)
        {
            var (visibleOk, lockOk) = _options!.SetHotkeys(visible, lockKey);
            var refused = new List<string>();
            if (!visibleOk) refused.Add(visible);
            if (!lockOk) refused.Add(lockKey);
            Say(refused.Count == 0 ? "" : $"{string.Join(" and ", refused)} {(refused.Count == 1 ? "is" : "are")} already in use by another application.", problem: true);
            Sync();
        }

        /// <summary>Off, or on again with the keys it had; the usual ones when it was off already at the start.</summary>
        private void OnSwitch(object sender, RoutedEventArgs e)
        {
            Stop();
            var row = new (SwitchBox Switch, Button Keys, string Now, string Usual)[]
            {
                (ShowOff, ShowKeys, _options!.VisibleHotkey, OverlaySettings.DefaultVisibleHotkey), (LockOff, LockKeys, _options.LockHotkey, OverlaySettings.DefaultLockHotkey),
                (NextOff, NextKeys, _options.NextHotkey, OverlaySettings.DefaultNextHotkey), (PieceOff, PieceKeys, _options.PieceHotkey, OverlaySettings.DefaultPieceHotkey),
                (SettingsOff, SettingsKeys, _options.SettingsHotkey, OverlaySettings.DefaultSettingsHotkey),
            }.Concat(More.Select(m => (Switch: OffOf(m.Action), Keys: KeysOf(m.Action), Now: _options.Hotkey(m.Action), Usual: OverlaySettings.DefaultHotkey(m.Action))))
                .First(r => r.Switch == sender);
            if (row.Now.Length == 0)
            {
                Say("");
                Assign(row.Keys, _last.TryGetValue(row.Keys, out var had) ? had : row.Usual);
                Sync();      // the switch goes back when the keys are refused
                return;
            }
            if (ActionOf(sender) is { } action) ApplyOne(k => _options!.SetHotkey(action, k), "", "");
            else if (sender == NextOff) ApplyNext("");
            else if (sender == PieceOff) ApplyOne(_options!.SetPieceHotkey, "", "");
            else if (sender == SettingsOff) ApplyOne(_options!.SetSettingsHotkey, "", "");
            else if (sender == ShowOff) Apply("", _options!.LockHotkey); else Apply(_options!.VisibleHotkey, "");
        }

        private void OnDefaults(object sender, RoutedEventArgs e)
        {
            Stop();
            Apply(OverlaySettings.DefaultVisibleHotkey, OverlaySettings.DefaultLockHotkey);
            string problem = Message.Visibility == Visibility.Visible ? Message.Text : "";
            ApplyNext(OverlaySettings.DefaultNextHotkey);
            if (problem.Length == 0) problem = Message.Visibility == Visibility.Visible ? Message.Text : "";
            ApplyOne(_options!.SetSettingsHotkey, OverlaySettings.DefaultSettingsHotkey, OverlaySettings.DefaultSettingsHotkey);
            if (problem.Length == 0) problem = Message.Visibility == Visibility.Visible ? Message.Text : "";
            ApplyOne(_options.SetPieceHotkey, OverlaySettings.DefaultPieceHotkey, PieceHotkeys.Range(OverlaySettings.DefaultPieceHotkey));
            foreach (var (action, _, _) in More)
            {
                var keys = OverlaySettings.DefaultHotkey(action);
                ApplyOne(k => _options.SetHotkey(action, k), keys, keys);
                if (problem.Length == 0) problem = Message.Visibility == Visibility.Visible ? Message.Text : "";
            }
            NextThrough.SelectedIndex = 0;
            if (problem.Length > 0) Say(problem, problem: true);
        }
    }
}
