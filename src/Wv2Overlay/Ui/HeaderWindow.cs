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
        /// <summary>Design units: the row's height, the least width that holds the handle and the buttons, and the width that has room for the words too.</summary>
        private const double RowHeight = 34, LeastWidth = 235, WordsWidth = 430;
        private const double Larger = 1.2, LeastScale = 1;      // than a piece of the usual size, so the buttons are easy to hit; a little smaller beside a small one, and never larger, however far a bar is stretched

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
            Row = new TitleRow();
            Row.Grip.ToolTip = "Drag here to move this overlay";
            first.Connect(Row);
            Content = _panel = new Border
            {
                CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromArgb(0x14, 255, 255, 255)),
                Background = _brush, Cursor = System.Windows.Input.Cursors.SizeAll, Child = Row,
            };
            _panel.MouseLeftButtonDown += (_, e) => _beside?.BeginMove(_panel, e, this);
            _panel.MouseRightButtonUp += (_, __) => first.OpenMenu();
        }

        public TitleRow Row { get; }

        /// <summary>It is below its piece, not above.</summary>
        public bool IsBelow { get; private set; }

        internal void StandBeside(MainWindow piece, double opacity)
        {
            bool? held = piece.IsMovedByTitle ? IsBelow : null;
            _beside = piece;
            _brush.Opacity = Math.Max(0.05, opacity);      // Windows lets clicks fall through what is not drawn at all
            double scale = Math.Clamp(piece.Scale * Larger, LeastScale, Larger);
            var size = new Size(Math.Max(piece.Bounds.Width, LeastWidth * scale), RowHeight * scale + 2);
            var others = piece.Pieces.Windows.Where(w => w != piece && w.IsShown).Select(w => w.Bounds).ToList();
            var spot = PlacementMath.TitleSpot(piece.Bounds, size, PlacementMath.PickArea(piece.Bounds, MainWindow.WorkAreasDip()), others, held);
            if (piece.IsMovedByTitle) spot.X = piece.Bounds.Left + _aside;      // in the hand it goes with the piece, also past the side of the screen
            else _aside = spot.X - piece.Bounds.Left;
            IsBelow = spot.Y > piece.Bounds.Top;
            if (Left != spot.X) Left = spot.X;
            if (Top != spot.Y) Top = spot.Y;
            if (Width != size.Width) Width = size.Width;
            if (Height != size.Height) Height = size.Height;
            Row.Scale = scale;
            Row.Fit(size.Width - 2, size.Width < WordsWidth * scale, false);
        }

        internal void FadeIn(TimeSpan time) => _panel.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, time));
    }
}
