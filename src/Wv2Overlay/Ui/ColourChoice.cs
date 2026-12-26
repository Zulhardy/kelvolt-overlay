using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>A row of colours to pick from, with "Other…" for one that is typed.</summary>
    public sealed class ColourChoice : WrapPanel
    {
        private readonly Func<string> _current;
        private readonly Action<string> _set;
        private readonly Dictionary<string, Button> _swatches = new Dictionary<string, Button>();

        public ColourChoice(string what, Func<string> current, Action<string> set)
        {
            _current = current;
            _set = set;
            VerticalAlignment = VerticalAlignment.Center;
            foreach (var hex in BoxStyles.Swatches)
            {
                var swatch = new Button { Background = FaultViewModel.Frozen(hex), ToolTip = hex };
                swatch.SetResourceReference(StyleProperty, "Swatch");
                AutomationProperties.SetName(swatch, $"{what} {hex}");
                swatch.Click += (_, __) => { Typed.Visibility = Visibility.Collapsed; _set(hex); Refresh(); };
                _swatches[hex] = swatch;
                Children.Add(swatch);
            }
            Typed = new TextBox { Width = 72, MaxLength = 7, Margin = new Thickness(4, 0, 0, 0), ToolTip = "A colour like #FF8800", Visibility = Visibility.Collapsed };
            AutomationProperties.SetName(Typed, what + ", typed");
            Typed.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
            Typed.LostKeyboardFocus += (_, __) => Commit();
            Other = new Button { Content = "Other\u2026", Padding = new Thickness(8, 1, 8, 1), Margin = new Thickness(4, 0, 0, 0), ToolTip = "Type a colour like #FF8800" };
            Other.Click += (_, __) =>
            {
                Typed.Visibility = Visibility.Visible;
                Typed.Focus();
                Typed.SelectAll();
            };
            Children.Add(Other);
            Children.Add(Typed);
            Refresh();
        }

        public Button Other { get; }
        public TextBox Typed { get; }
        public Button Swatch(string hex) => _swatches[hex];

        /// <summary>What was typed and not taken yet; null when there is nothing.</summary>
        public string? Pending => Typed.Visibility == Visibility.Visible && Typed.Text != _current() ? Typed.Text : null;

        /// <summary>Takes the typed colour; one that cannot be read is put back as it was.</summary>
        public void Commit()
        {
            if (Pending is { } text) _set(text);
            ShowTyped();
        }

        /// <summary>Puts the colour in use in the box, also while the cursor is there.</summary>
        public void ShowTyped() => Typed.Text = _current();

        public void Refresh()
        {
            string current = _current();
            foreach (var pair in _swatches)
                if (string.Equals(pair.Key, current, StringComparison.OrdinalIgnoreCase)) pair.Value.SetResourceReference(Control.BorderBrushProperty, "Text"); else pair.Value.BorderBrush = Brushes.Transparent;
            if (!Typed.IsKeyboardFocused) ShowTyped();
        }
    }
}
