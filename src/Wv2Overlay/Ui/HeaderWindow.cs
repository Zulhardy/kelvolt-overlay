using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>The title bar of a layout in pieces. It stands beside the piece last pointed at, so no reading moves when it shows, and its buttons act on all pieces.</summary>
    public sealed class HeaderWindow : Window
    {
        /// <summary>The height, as of a Windows 11 window beside every overlay; the least width that holds the handle and the buttons, and the width that has room for the words too.</summary>
        private const double BarHeight = 32, LeastWidth = 286, WordsWidth = 482;

        private readonly SolidColorBrush _brush = new(Colors.Black);
        private readonly Border _panel;
        private MainWindow? _beside;
        private double _aside;      // how far to the right of its piece it begins

        internal HeaderWindow(MainWindow first)
        {
            Title = "KelVolt title bar";
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false;
            MinWidth = MinHeight = 0;
            DataContext = first.DataContext;
            Row = new TitleRow { Margin = new Thickness(0, -2, 0, -2) };      // less space above and below, so the buttons stay 28 high: easy to hit
            Row.Grip.ToolTip = "Drag here to move this overlay";
            first.Connect(Row);
            Content = _panel = new Border
            {
                CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromArgb(0x14, 255, 255, 255)),
                Background = _brush, Cursor = System.Windows.Input.Cursors.SizeAll, Child = Row,
            };
            _panel.MouseLeftButtonDown += (_, e) => _beside?.BeginMove(_panel, e, this);
            _panel.MouseRightButtonUp += (_, __) => first.OpenMenu();
            // after a drag by the bar the keyboard is here, not on the overlay
            PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Delete) first.DeletePressed?.Invoke(); };
        }

        public TitleRow Row { get; }

        /// <summary>It is below its piece, not above.</summary>
        public bool IsBelow { get; private set; }

        /// <summary>Where the bar of a piece stands.</summary>
        internal static Rect PlaceFor(MainWindow piece)
        {
            var (spot, size) = Place(piece, null);
            return new Rect(spot, size);
        }

        private static (Point Spot, Size Size) Place(MainWindow piece, bool? held)
        {
            var of = piece.Painted(piece.Bounds);
            var size = new Size(Math.Max(of.Width, LeastWidth), BarHeight);
            var others = piece.Pieces.Windows.Where(w => w != piece && w.IsShown).Select(w => w.Bounds).ToList();
            return (PlacementMath.TitleSpot(of, size, PlacementMath.PickArea(of, MainWindow.WorkAreasDip()), others, held), size);
        }

        internal void StandBeside(MainWindow piece)
        {
            bool? held = piece.IsMovedByTitle ? IsBelow : null;
            _beside = piece;
            var (spot, size) = Place(piece, held);
            if (piece.IsMovedByTitle) spot.X = piece.Bounds.Left + _aside;      // in the hand it goes with the piece, also past the side of the screen
            else _aside = spot.X - piece.Bounds.Left;
            IsBelow = spot.Y > piece.Bounds.Top;
            if (Left != spot.X) Left = spot.X;
            if (Top != spot.Y) Top = spot.Y;
            if (Width != size.Width) Width = size.Width;
            if (Height != size.Height) Height = size.Height;
            Row.Fit(size.Width - 2, size.Width < WordsWidth, false);
            Follow(piece);
        }

        /// <summary>As see-through as the overlay it stands beside; the fainter it is, the stronger its icons.</summary>
        internal void Follow(MainWindow piece)
        {
            double opacity = piece.PanelBrush.Opacity;
            _brush.Opacity = opacity;
            Row.Faint((Settings.OverlaySettings.Default.Opacity - opacity) / (Settings.OverlaySettings.Default.Opacity - Settings.OverlaySettings.MinOpacity));
        }

        internal void FadeIn(TimeSpan time) => _panel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, time));
    }
}
