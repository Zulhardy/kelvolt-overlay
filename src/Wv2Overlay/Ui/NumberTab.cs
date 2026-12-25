using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The number of an overlay on a small tab at the side of it, so it covers no reading. Blue on the one Settings changes; a click picks another.</summary>
    public sealed class NumberTab : Window
    {
        public const double Side = 24, WideSide = 68;
        private static readonly Brush Blue = FaultViewModel.Frozen("#17A9E1"), Dark = FaultViewModel.Frozen("#1B2833"), Edge = FaultViewModel.Frozen("#5B7083"), Ink = FaultViewModel.Frozen("#0B131B");
        private readonly TextBlock _number = new TextBlock { FontSize = 14, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private readonly Border _tab;
        private readonly TextBlock _hidden = new TextBlock { Text = "Hidden", FontSize = 11.5, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };

        public NumberTab(int number, Action pick)
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Focusable = false;
            MinWidth = MinHeight = 0; Width = Height = Side;
            Title = $"KelVolt overlay {number}";
            AutomationProperties.SetName(this, $"Overlay {number}");
            Cursor = Cursors.Hand;
            _number.Text = number.ToString();
            Content = _tab = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Child = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { _number, _hidden } } };
            MouseLeftButtonDown += (_, e) => { pick(); e.Handled = true; };
        }

        public string Number => _number.Text;
        public bool IsPicked { get; private set; }

        /// <summary>The word beside the number, on an overlay the user hid.</summary>
        public bool SaysHidden
        {
            get => _hidden.Visibility == Visibility.Visible;
            set
            {
                if (SaysHidden == value) return;
                _hidden.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                Width = value ? WideSide : Side;
                AutomationProperties.SetName(this, value ? $"Overlay {Number}, hidden" : $"Overlay {Number}");
            }
        }

        public void Pick(bool on)
        {
            IsPicked = on;
            _tab.Background = on ? Blue : Dark;
            _tab.BorderBrush = on ? Blue : Edge;
            _number.Foreground = _hidden.Foreground = on ? Ink : Brushes.White;
        }

        /// <summary>Beside the top of the overlay at its left; at its right when there is no room or another overlay there. Inside only when both sides are taken.</summary>
        public static Point Spot(Rect left, Rect right, Rect area, Func<Rect, bool> taken, double width = Side)
        {
            foreach (var at in new[] { new Point(left.X - width - 3, left.Y), new Point(right.Right + 3, right.Y) })
            {
                var spot = new Rect(at, new Size(width, Side));
                if (area.Contains(spot) && !taken(spot)) return at;
            }
            return new Point(Math.Clamp(left.X, area.Left, Math.Max(area.Left, area.Right - width)), Math.Clamp(left.Y, area.Top, Math.Max(area.Top, area.Bottom - Side)));
        }
    }
}
