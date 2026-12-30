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
        private Button? _waiting;            // the one that is listening for new keys
        private HotkeyGesture? _pressed;     // what it heard, until the keys are let go

        public HotkeysCard()
        {
            InitializeComponent();
            IsVisibleChanged += (_, _) => { if (!IsVisible) Stop(); };
        }

        public void Attach(IOverlayOptions options) { _options = options; Sync(); }

        /// <summary>Shows the hotkeys in force.</summary>
        public void Sync()
        {
            Show(ShowKeys, ShowOff, "Show or hide", _options!.VisibleHotkey);
            Show(LockKeys, LockOff, "Lock or unlock", _options.LockHotkey);
            Show(NextKeys, NextOff, "Next overlay", _options.NextHotkey);
            NextThrough.SelectedIndex = _options.NextCyclesAll ? 1 : 0;
            NoteThrough();
        }

        private void Show(Button keys, Button off, string name, string? hotkey)
        {
            bool on = !string.IsNullOrEmpty(hotkey);
            keys.Content = keys == _waiting ? _pressed?.ToString() ?? "Press keys\u2026" : on ? hotkey : "Off";
            if (keys == _waiting) keys.SetResourceReference(BorderBrushProperty, "Accent"); else keys.ClearValue(BorderBrushProperty);
            AutomationProperties.SetName(keys, $"{name}: {keys.Content}");
            off.IsEnabled = on;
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
            _pressed = gesture.IsValid ? gesture : null;
            Say(gesture.IsValid ? "" : "Include Ctrl, Alt or Win in your shortcut.", problem: true);
            Sync();
        }

        /// <summary>The keys were let go. Set while they are still down, they would act on the overlay at once.</summary>
        public void Release()
        {
            if (_pressed is not { } keys) return;
            var changed = _waiting;
            Stop();
            var user = new[] { (ShowKeys, "Show or hide", _options!.VisibleHotkey), (LockKeys, "Lock or unlock", _options.LockHotkey), (NextKeys, "Next overlay", _options.NextHotkey) }
                .Where(o => o.Item1 != changed && HotkeyGesture.TryParse(o.Item3, out var taken) && taken == keys).Select(o => o.Item2).FirstOrDefault();
            if (user != null) Say($"{keys} is already assigned to {user}.", problem: true);
            else if (changed == NextKeys) ApplyNext(keys.ToString());
            else if (changed == ShowKeys) Apply(keys.ToString(), _options.LockHotkey);
            else Apply(_options.VisibleHotkey, keys.ToString());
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

        private void OnOff(object sender, RoutedEventArgs e)
        {
            Stop();
            if (sender == NextOff) ApplyNext("");
            else if (sender == ShowOff) Apply("", _options!.LockHotkey); else Apply(_options!.VisibleHotkey, "");
        }

        private void OnDefaults(object sender, RoutedEventArgs e)
        {
            Stop();
            Apply(OverlaySettings.DefaultVisibleHotkey, OverlaySettings.DefaultLockHotkey);
            string problem = Message.Visibility == Visibility.Visible ? Message.Text : "";
            ApplyNext(OverlaySettings.DefaultNextHotkey);
            NextThrough.SelectedIndex = 0;
            if (problem.Length > 0) Say(problem, problem: true);
        }
    }
}
