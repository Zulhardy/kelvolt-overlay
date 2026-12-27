using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// A small tab at the side of an overlay, so it covers no reading: its number when there are several, below that a wrench that opens the menu of that
    /// overlay, and below that an X that removes it, after asking. The number is blue while the menu of the overlay is open.
    /// </summary>
    public sealed class NumberTab : Window
    {
        public const double Side = 34, WideSide = 88, Gap = 3, Low = Side, Tall = 3 * Side + 2 * Gap;
        private static readonly Brush Blue = FaultViewModel.Frozen("#17A9E1"), Dark = FaultViewModel.Frozen("#1B2833"), Edge = FaultViewModel.Frozen("#5B7083"), Ink = FaultViewModel.Frozen("#0B131B"), Red = FaultViewModel.Frozen("#C0392B");
        private readonly TextBlock _number = new TextBlock { FontSize = 19, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private readonly Border _tab;
        private readonly TextBlock _hidden = new TextBlock { Text = "Hidden", FontSize = 13, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };

        /// <param name="pick">New readings go to this overlay.</param>
        /// <param name="menu">Opens the menu of this overlay.</param>
        /// <param name="remove">Asks whether to remove this overlay, and does it.</param>
        public NumberTab(int number, Action pick, Action menu, Action remove)
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Focusable = false;
            MinWidth = MinHeight = 0; Width = Side;
            Title = $"KelVolt overlay {number}";
            AutomationProperties.SetName(this, $"Overlay {number}");
            Cursor = Cursors.Hand;
            _number.Text = number.ToString();
            Wrench = IconButton(IconArt.Wrench, menu, Blue);
            Remove = IconButton(IconArt.Cross, remove, Red);
            Remove.Margin = new Thickness(0, Gap, 0, 0);
            Remove.ToolTip = $"Remove overlay {number}";
            AutomationProperties.SetName(Remove, $"Remove overlay {number}");
            _tab = new Border { Height = Side, Margin = new Thickness(0, 0, 0, Gap), CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(1), Child = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { _number, _hidden } } };
            _tab.MouseLeftButtonDown += (_, e) => { pick(); e.Handled = true; };
            Content = new StackPanel { Children = { _tab, Wrench, Remove } };
            HasNumber = true;
        }

        private Border IconButton(Geometry art, Action open, Brush over)
        {
            var icon = new System.Windows.Shapes.Path { Data = art, Stroke = Brushes.White, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            var button = new Border
            {
                Width = Side, Height = Side, CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(1), Background = Dark, BorderBrush = Edge, HorizontalAlignment = HorizontalAlignment.Left,
                Child = new Viewbox { Width = 21, Height = 21, Child = new Canvas { Width = 24, Height = 24, Children = { icon } } },
            };
            button.MouseEnter += (_, __) => { button.Background = button.BorderBrush = over; icon.Stroke = over == Blue ? Ink : Brushes.White; };
            button.MouseLeave += (_, __) => { (button.Background, button.BorderBrush) = (Dark, Edge); icon.Stroke = Brushes.White; };
            button.MouseLeftButtonDown += (_, e) => { e.Handled = true; Dispatcher.BeginInvoke(open); };      // once the press has been let go of
            return button;
        }

        public string Number => _number.Text;

        /// <summary>Opens the menu of the overlay.</summary>
        public Border Wrench { get; }

        public Border Remove { get; }

        /// <summary>The side of the tab its buttons stand at, when the word beside the number makes it wider.</summary>
        public HorizontalAlignment IconSide { set => Wrench.HorizontalAlignment = Remove.HorizontalAlignment = value; }

        /// <summary>False for the overlay that has to stay, the only one on screen.</summary>
        public bool CanRemove
        {
            get => Remove.Visibility == Visibility.Visible;
            set { Remove.Visibility = value ? Visibility.Visible : Visibility.Collapsed; Resize(); }
        }

        private void Resize() => Height = (HasNumber ? Side + Gap : 0) + Side + (CanRemove ? Gap + Side : 0);

        /// <summary>The only overlay has just the wrench.</summary>
        public bool HasNumber
        {
            get => _tab.Visibility == Visibility.Visible;
            set
            {
                _tab.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                Resize();
                Wrench.ToolTip = value ? $"Overlay {Number} settings" : "Overlay settings";
                AutomationProperties.SetName(Wrench, (string)Wrench.ToolTip);
            }
        }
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

        /// <summary>Beside the top of the overlay at its left; at its right when there is no room or another overlay there. When both sides are taken, as with a bar
        /// across the screen, below or above it. Inside only when there is no room anywhere.</summary>
        /// <param name="title">The title bar beside the overlay, or empty: below or above goes past it.</param>
        public static Point Spot(Rect left, Rect right, Rect area, Func<Rect, bool> taken, Size size, Rect title)
        {
            bool Free(Point at, out Rect spot) => area.Contains(spot = new Rect(at, size)) && !taken(spot);
            var places = new System.Collections.Generic.List<Point> { new(left.X - size.Width - 3, left.Y), new(right.Right + 3, right.Y) };
            foreach (var at in places) if (Free(at, out _)) return at;
            double x = Math.Clamp(left.X, area.Left, Math.Max(area.Left, area.Right - size.Width));
            var whole = Rect.Union(left, right);
            foreach (var past in title.IsEmpty ? new[] { whole } : new[] { whole, Rect.Union(whole, title) })
                foreach (double y in new[] { past.Bottom + 3, past.Top - size.Height - 3 })
                    if (Free(new Point(x, y), out var spot) && !spot.IntersectsWith(title)) return spot.TopLeft;
            return new Point(x, Math.Clamp(left.Y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)));
        }
    }
}
