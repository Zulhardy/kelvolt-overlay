using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Press-to-capture editor for the two global hotkeys.</summary>
    public partial class HotkeysWindow : Window
    {
        private readonly Func<string, string, (bool VisibleOk, bool LockOk)> _apply;

        public HotkeysWindow(string visible, string lockKey, Func<string, string, (bool VisibleOk, bool LockOk)> apply)
        {
            _apply = apply;
            InitializeComponent();
            VisibleBox.Text = visible;
            LockBox.Text = lockKey;
        }

        private void Say(string text, bool error)
        {
            StatusText.Text = text;
            StatusText.Foreground = new SolidColorBrush(error ? Color.FromRgb(0xE0, 0x60, 0x60) : Color.FromRgb(0x8F, 0xA3, 0xB8));
        }

        private void OnCapture(object sender, KeyEventArgs e)
        {
            var box = (TextBox)sender;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Tab && Keyboard.Modifiers == ModifierKeys.None) return;      // let Tab move focus
            e.Handled = true;
            if ((key == Key.Back || key == Key.Delete) && Keyboard.Modifiers == ModifierKeys.None) { box.Text = ""; Say("That hotkey will be turned off.", false); return; }
            if (!HotkeyGesture.TryFromKey(Keyboard.Modifiers, key, out var g)) return;   // a modifier on its own: wait for the real key
            if (!g.IsValid) { Say("Add Ctrl, Alt or Win to the combination.", true); return; }
            box.Text = g.ToString();
            Say("", false);
        }

        private void OnClear(object sender, RoutedEventArgs e)
        {
            ((string)((Button)sender).Tag == "V" ? VisibleBox : LockBox).Text = "";
        }

        private void OnDefaults(object sender, RoutedEventArgs e)
        {
            VisibleBox.Text = OverlaySettings.DefaultVisibleHotkey;
            LockBox.Text = OverlaySettings.DefaultLockHotkey;
            Say("", false);
        }

        private void OnApply(object sender, RoutedEventArgs e)
        {
            var (visibleOk, lockOk) = _apply(VisibleBox.Text, LockBox.Text);
            if (visibleOk && lockOk) { Say("Saved.", false); return; }
            var problems = new System.Collections.Generic.List<string>();
            if (!visibleOk) problems.Add("show / hide");
            if (!lockOk) problems.Add("lock / unlock");
            Say($"Could not use the {string.Join(" and ", problems)} combination: another program already uses it, or the two are the same. Nothing was changed.", true);
        }

        private void OnClose(object sender, RoutedEventArgs e) => Close();
    }
}
