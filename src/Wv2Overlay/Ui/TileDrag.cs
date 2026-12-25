using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// A tile in the user's hand. Its picture follows the pointer over the whole screen. The piece that would take it shows a line where it would land; away
    /// from every piece it gets a panel of its own, which is what it becomes when it is let go there.
    /// </summary>
    public sealed class TileDrag
    {
        private static readonly Brush Blue = Frozen(Color.FromRgb(0x17, 0xA9, 0xE1)), Panel = Frozen(Color.FromArgb(0xB8, 0, 0, 0));
        private static Brush Frozen(Color colour) { var brush = new SolidColorBrush(colour); brush.Freeze(); return brush; }

        private readonly MainWindow _from;
        private readonly FrameworkElement _tile;
        private readonly CustomLayoutViewModel _custom;
        private readonly Vector _grab;
        private readonly FloatingTile _picture;
        private DropLine? _line;
        private MainWindow? _lineOn;
        private Point _pointer;
        private bool _ended;

        /// <param name="pointer">Where the tile was taken hold of, on the screen.</param>
        internal TileDrag(MainWindow from, FrameworkElement tile, string id, Point pointer)
        {
            _from = from; _tile = tile; Id = id;
            _custom = ((OverlayViewModel)from.DataContext).Custom;
            var corner = new Point(from.Left, from.Top) + (Vector)tile.TranslatePoint(new Point(), from);
            _grab = pointer - corner;
            Size = new Size(tile.ActualWidth, tile.ActualHeight);
            _picture = new FloatingTile(tile, Pad);
            _tile.Opacity = 0.35;
            Move(pointer);
            _picture.Show();
            ClickThrough.Set(_picture, true);
        }

        public string Id { get; }
        public Size Size { get; }
        private double Pad => ShapeLayout.HiddenHeaderPad * _from.Scale;

        /// <summary>The tile's place on the screen.</summary>
        public Rect Box => new Rect(_pointer - _grab, Size);

        /// <summary>The window that floats along, for tests.</summary>
        public Window Picture => _picture;

        /// <summary>The window of the piece that would take it.</summary>
        public MainWindow? Target { get; private set; }

        /// <summary>It would become a piece of its own.</summary>
        public bool Splits { get; private set; }

        /// <summary>The line that shows where it would land, in the target's own coordinates.</summary>
        public Rect Line => _line?.Place ?? Rect.Empty;

        private int _at;

        public void Move(Point pointer)
        {
            _pointer = pointer;
            Decide();
            _picture.Left = Box.X - Pad; _picture.Top = Box.Y - Pad;
            _picture.ShowPanel(Splits);
            ShowLine();
        }

        private void Decide()
        {
            Target = null; Splits = false;
            var windows = _from.Pieces.Windows.Where(w => w.IsVisible).ToList();
            Target = windows.FirstOrDefault(w => w.Bounds.Contains(_pointer));
            if (Target == null)
            {
                if (IsOverOtherWindow()) return;
                double scale = _from.Scale;
                Rect Design(Rect r) => new Rect(r.X / scale, r.Y / scale, r.Width / scale, r.Height / scale);
                bool alone = _custom.AllTiles().Count(t => t.Piece == _from.Piece) == 1 && _custom.PieceCount > 1;
                var drop = PieceLayout.Decide(Design(Box), windows.Select((w, i) => (i, (IReadOnlyList<Rect>)new[] { Design(w.Bounds) })).ToList(), _custom.CanSplit || alone);
                Target = drop.Piece is int i ? windows[i] : null;
                Splits = Target == null;
            }
            if (Target != null) _at = DropPosition.InsertIndex(Target.OtherTileBounds(Id, out _), _pointer - new Vector(Target.Left, Target.Top));
        }

        /// <summary>One of the app's other windows is there: a tile let go over Settings goes nowhere.</summary>
        private bool IsOverOtherWindow() => Application.Current?.Windows.OfType<Window>()
            .Any(w => w is not MainWindow and not HeaderWindow and not FloatingTile && w.IsVisible && new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight).Contains(_pointer)) == true;

        private void ShowLine()
        {
            if (_lineOn != Target)
            {
                RemoveLine();
                if (Target?.Content is FrameworkElement root && AdornerLayer.GetAdornerLayer(root) is { } layer) { layer.Add(_line = new DropLine(root)); _lineOn = Target; }
            }
            if (Target != null) _line?.Put(DropPosition.IndicatorRect(Target.OtherTileBounds(Id, out _), _at, _pointer - new Vector(Target.Left, Target.Top)));
        }

        private void RemoveLine()
        {
            if (_line != null) AdornerLayer.GetAdornerLayer(_line.AdornedElement)?.Remove(_line);
            _line = null; _lineOn = null;
        }

        /// <summary>Let go: the tile goes where the picture shows.</summary>
        public void Drop()
        {
            if (_ended) return;
            End();
            if (Target is { } target) target.TakeIn(Id, _at);
            else if (Splits)
            {
                var panel = Rect.Inflate(Box, Pad, Pad);
                var areas = MainWindow.WorkAreasDip();
                var kept = PlacementMath.Clamp(panel, areas, 0, 0);
                int made = _custom.Split(Id, new LayoutPiece(kept.Left, kept.Top, PlacementMath.IsAtSide(kept, PlacementMath.PickArea(kept, areas)), Scale: _from.Scale));
                if (made >= 0) _custom.ActivePiece = made;
            }
        }

        /// <summary>The tile stays where it was.</summary>
        public void Cancel() { if (!_ended) End(); }

        private void End()
        {
            _ended = true;
            RemoveLine();
            _picture.Close();
            _tile.Opacity = 1;
        }

        /// <summary>A bar where the tile would land.</summary>
        private sealed class DropLine : Adorner
        {
            public DropLine(UIElement on) : base(on) => IsHitTestVisible = false;
            public Rect Place { get; private set; } = Rect.Empty;
            public void Put(Rect place) { if (place != Place) { Place = place; InvalidateVisual(); } }
            protected override void OnRender(DrawingContext dc) { if (!Place.IsEmpty) dc.DrawRoundedRectangle(Blue, null, Place, 2, 2); }
        }

        /// <summary>The tile's picture in a window of its own, so nothing cuts it off. Clicks go through it.</summary>
        private sealed class FloatingTile : Window
        {
            private readonly Border _panel;

            public FloatingTile(FrameworkElement tile, double pad)
            {
                WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
                Topmost = true; ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; Focusable = false;
                Title = "KelVolt tile";
                Width = tile.ActualWidth + 2 * pad; Height = tile.ActualHeight + 2 * pad;
                Content = _panel = new Border
                {
                    CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1.5), Padding = new Thickness(Math.Max(0, pad - 1.5)),
                    Child = new Image { Source = PictureOf(tile), Stretch = Stretch.Fill, Opacity = 0.9 },
                };
            }

            public void ShowPanel(bool on)
            {
                _panel.Background = on ? Panel : null;
                _panel.BorderBrush = on ? Blue : null;
            }

            private static ImageSource PictureOf(FrameworkElement tile)
            {
                var dpi = VisualTreeHelper.GetDpi(tile);
                var size = new Size(tile.ActualWidth, tile.ActualHeight);
                var drawing = new DrawingVisual();
                // the brush counts from the tile's parent, so the tile's own place there comes off
                using (var draw = drawing.RenderOpen()) draw.DrawRectangle(new VisualBrush(tile) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect((Point)VisualTreeHelper.GetOffset(tile), size) }, null, new Rect(size));
                var picture = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(size.Width * dpi.DpiScaleX)), Math.Max(1, (int)Math.Ceiling(size.Height * dpi.DpiScaleY)), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
                picture.Render(drawing);
                picture.Freeze();
                return picture;
            }
        }
    }
}
