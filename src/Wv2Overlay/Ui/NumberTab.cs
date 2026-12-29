using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// A small tab at the side of an overlay, so it covers no reading: a button with its number and a small wrench, which opens the menu of that overlay, and
    /// below that, set apart, a bin that removes it, after asking. The only overlay has a plain wrench. The button is blue while the menu of the overlay is open.
    /// </summary>
    public sealed class NumberTab : Window
    {
        public const double Side = 34, WideSide = 88, Gap = 10, Low = Side, Tall = 2 * Side + Gap;      // the gap keeps the bin away from the button that is clicked most
        private static readonly Brush Blue = FaultViewModel.Frozen("#17A9E1"), Dark = FaultViewModel.Frozen("#1B2833"), Edge = FaultViewModel.Frozen("#5B7083"), Ink = FaultViewModel.Frozen("#0B131B"), Red = FaultViewModel.Frozen("#C0392B");
        private readonly TextBlock _number = new TextBlock { FontSize = 18, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _hidden = new TextBlock { Text = "Hidden", FontSize = 13, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
        private readonly StackPanel _words;
        private readonly Viewbox _large;
        private readonly System.Windows.Shapes.Path _largeArt, _smallArt;
        private bool _over, _hasNumber;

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

            // with a number the wrench is small, in the corner; alone it fills the button
            _words = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 8, 6), Children = { _number, _hidden } };
            _smallArt = Art(IconArt.Wrench, 2.4);
            Badge = new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 1, 1), Child = Sized(_smallArt, 10) };
            _largeArt = Art(IconArt.Wrench, 2);
            _large = Sized(_largeArt, 21);
            Wrench = Button(new Grid { Children = { _words, Badge, _large } });
            Wrench.MouseEnter += (_, __) => { _over = true; Paint(); };
            Wrench.MouseLeave += (_, __) => { _over = false; Paint(); };
            Wrench.MouseLeftButtonDown += (_, e) => { e.Handled = true; pick(); Dispatcher.BeginInvoke(menu); };      // once the press has been let go of

            Remove = Button(Sized(Art(IconArt.Bin, 1.8), 21));      // a bin: an X reads as "close KelVolt"
            Remove.Margin = new Thickness(0, Gap, 0, 0);
            Remove.MouseEnter += (_, __) => Remove.Background = Remove.BorderBrush = Red;
            Remove.MouseLeave += (_, __) => (Remove.Background, Remove.BorderBrush) = (Dark, Edge);
            Remove.MouseLeftButtonDown += (_, e) => { e.Handled = true; Dispatcher.BeginInvoke(remove); };
            Remove.ToolTip = $"Remove overlay {number}";
            AutomationProperties.SetName(Remove, $"Remove overlay {number}");

            Content = new StackPanel { Children = { Wrench, Remove } };
            HasNumber = true;
            Paint();
        }

        /// <summary>The button as it looks while it is lit, to show in a menu which one to click. The only overlay has just the wrench.</summary>
        public static Border Picture(int number, bool several, bool lit = true)
        {
            var whole = new Grid();
            if (several)
            {
                whole.Children.Add(new TextBlock { Text = number.ToString(), FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 6) });
                var small = Art(IconArt.Wrench, 2.4);
                whole.Children.Add(new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5), Background = Ink, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 1, 1), Child = Sized(small, 10) });
            }
            else
            {
                var large = Art(IconArt.Wrench, 2);
                large.Stroke = Ink;
                whole.Children.Add(Sized(large, 21));
            }
            var button = Button(whole);
            if (lit) button.Background = button.BorderBrush = Blue;
            else foreach (var art in Arts(whole)) art.Stroke = Brushes.White;
            AutomationProperties.SetName(button, several ? $"The settings button of overlay {number}" : "The settings button of the overlay");
            return button;
        }

        /// <summary>The wrench drawings in a picture of the button.</summary>
        private static System.Collections.Generic.IEnumerable<System.Windows.Shapes.Path> Arts(DependencyObject part) =>
            part is System.Windows.Shapes.Path art ? new[] { art } : System.Linq.Enumerable.SelectMany(System.Linq.Enumerable.OfType<DependencyObject>(LogicalTreeHelper.GetChildren(part)), Arts);

        private static System.Windows.Shapes.Path Art(Geometry art, double thickness) =>
            new() { Data = art, Stroke = Brushes.White, StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };

        private static Viewbox Sized(System.Windows.Shapes.Path art, double size) =>
            new() { Width = size, Height = size, Child = new Canvas { Width = 24, Height = 24, Children = { art } } };

        private static Border Button(UIElement child) =>
            new() { Width = Side, Height = Side, CornerRadius = new CornerRadius(7), BorderThickness = new Thickness(1), Background = Dark, BorderBrush = Edge, HorizontalAlignment = HorizontalAlignment.Left, Child = child };

        /// <summary>Blue while pointed at or while the menu of the overlay is open.</summary>
        private void Paint()
        {
            bool lit = IsPicked || _over;
            Wrench.Background = lit ? Blue : Dark;
            Wrench.BorderBrush = lit ? Blue : Edge;
            _number.Foreground = _hidden.Foreground = _largeArt.Stroke = lit ? Ink : Brushes.White;
            Badge.Background = lit ? Ink : Blue;
            _smallArt.Stroke = lit ? Brushes.White : Ink;
        }

        public string Number => _number.Text;

        /// <summary>That number, and the small wrench on it, for tests.</summary>
        public TextBlock NumberText => _number;
        public Border Badge { get; private set; } = null!;

        /// <summary>Opens the menu of the overlay.</summary>
        public Border Wrench { get; private set; } = null!;

        public Border Remove { get; private set; } = null!;

        /// <summary>The side of the tab its bin stands at, when the word beside the number makes the button above it wider.</summary>
        public HorizontalAlignment IconSide { set => Remove.HorizontalAlignment = value; }

        /// <summary>False for the overlay that has to stay, the only one on screen.</summary>
        public bool CanRemove
        {
            get => Remove.Visibility == Visibility.Visible;
            set { Remove.Visibility = value ? Visibility.Visible : Visibility.Collapsed; Resize(); }
        }

        private void Resize() => Height = Side + (CanRemove ? Gap + Side : 0);

        /// <summary>The only overlay has just the wrench.</summary>
        public bool HasNumber
        {
            get => _hasNumber;
            set
            {
                _hasNumber = value;
                _words.Visibility = Badge.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
                _large.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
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
                Width = Wrench.Width = value ? WideSide : Side;
                AutomationProperties.SetName(this, value ? $"Overlay {Number}, hidden" : $"Overlay {Number}");
            }
        }

        public void Pick(bool on)
        {
            IsPicked = on;
            Paint();
        }

        /// <summary>Beside the top of the overlay at its left; at its right when there is no room or another overlay there. When both sides are taken, as with a bar
        /// across the screen, below or above it. Inside only when there is no room anywhere.</summary>
        /// <param name="all">All of the overlay, where its two sides do not cover it; null when they do.</param>
        /// <param name="title">The title bar beside the overlay, or empty: below or above goes past it.</param>
        public static Point Spot(Rect left, Rect right, Rect area, Func<Rect, bool> taken, Size size, Rect title, Rect? all = null)
        {
            bool Free(Point at, out Rect spot) => area.Contains(spot = new Rect(at, size)) && !taken(spot);
            // at the bottom of the screen it is taller than a short overlay: lifted, it stays at the side
            double Lifted(double y) => Math.Max(area.Top, Math.Min(y, area.Bottom - size.Height));      // the menu's gap can reach above the screen
            var places = new System.Collections.Generic.List<Point> { new(left.X - size.Width - 3, Lifted(left.Y)), new(right.Right + 3, Lifted(right.Y)) };
            foreach (var at in places) if (Free(at, out _)) return at;
            double x = Math.Clamp(left.X, area.Left, Math.Max(area.Left, area.Right - size.Width));
            var whole = all ?? Rect.Union(left, right);      // below or above goes past all of it
            foreach (var past in title.IsEmpty ? new[] { whole } : new[] { whole, Rect.Union(whole, title) })
                foreach (double y in new[] { past.Bottom + 3, past.Top - size.Height - 3 })
                    if (Free(new Point(x, y), out var spot) && !spot.IntersectsWith(title)) return spot.TopLeft;
            return new Point(x, Math.Clamp(left.Y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)));
        }
    }
}
