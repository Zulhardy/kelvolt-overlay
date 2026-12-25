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
    /// A tile in the user's hand. Its picture follows the pointer over the whole screen. The piece that would take it shows a line where it would land
    /// (in Free a frame, as it lands where it is let go, against the readings there); away from every piece it gets a panel of its own, which is what it becomes when it is let go there.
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

        /// <summary>In Free: where it would land, on the screen, and the frame that shows it.</summary>
        public Rect Landing => Target == null ? Rect.Empty : Target.ToScreen(_landing);
        public Window? Mark { get; private set; }

        /// <summary>Says that letting go makes another overlay.</summary>
        public DragHint Hint { get; } = new DragHint();

        private int _at;
        private Rect _landing;      // among the boxes of the target

        public void Move(Point pointer)
        {
            _pointer = pointer;
            if (_custom.IsFree) DecideFree(); else Decide();
            _picture.Left = Box.X - Pad; _picture.Top = Box.Y - Pad;
            _picture.ShowPanel(Splits);
            if (_custom.IsFree) ShowMark(); else ShowLine();
            bool alone = _custom.PieceCount > 1 && _custom.AllTiles().Count(t => t.Piece == _from.Piece) == 1;      // that one only moves
            Hint.Say(Splits && !alone ? "Let go to make a new overlay" : null, Rect.Inflate(Box, Pad, Pad));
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

        private void DecideFree()
        {
            Target = null; Splits = false;
            var windows = _from.Pieces.Windows.Where(w => w.IsVisible).ToList();
            var boxes = windows.Select((w, i) => (Piece: i, Boxes: (IReadOnlyList<Rect>)_custom.TilesOf(w.Piece).Where(t => t.Id != Id).Select(t => w.ToScreen(t.Box)).ToList())).ToList();
            int over = boxes.FindIndex(b => b.Boxes.Any(r => r.Contains(_pointer)));
            if (over < 0)
            {
                if (IsOverOtherWindow()) return;
                double scale = _from.Scale;
                Rect Design(Rect r) => new Rect(r.X / scale, r.Y / scale, r.Width / scale, r.Height / scale);
                bool alone = boxes.Any(b => windows[b.Piece] == _from && b.Boxes.Count == 0);
                over = PieceLayout.Decide(Design(Box), boxes.Select(b => (b.Piece, (IReadOnlyList<Rect>)b.Boxes.Select(Design).ToList())).ToList(), _custom.CanSplit || alone).Piece ?? -1;
                if (over < 0) { Splits = true; return; }
            }
            Target = windows[over];
            _landing = _custom.Landing(Id, Target.Piece, new Rect(Target.FromScreen(Box.TopLeft), _custom.Tiles.First(t => t.Id == Id).Box.Size));
        }

        private void ShowMark()
        {
            if (Target != null)
            {
                if (Mark == null) { Mark = new LandingMark(); Place(); Mark.Show(); ClickThrough.Set(Mark, true); if (_picture.IsVisible) { _picture.Hide(); _picture.Show(); } }      // the picture stays on top
                Place();
            }
            if (Mark != null) Mark.Opacity = Target != null ? 1 : 0;

            void Place() { var at = Landing; Mark!.Left = at.X; Mark.Top = at.Y; Mark.Width = at.Width; Mark.Height = at.Height; }
        }

        /// <summary>One of the app's other windows is there: a tile let go over Settings goes nowhere.</summary>
        private bool IsOverOtherWindow() => Application.Current?.Windows.OfType<Window>()
            .Any(w => w is not MainWindow and not HeaderWindow and not FloatingTile and not LandingMark and not DragHint && w.IsVisible && new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight).Contains(_pointer)) == true;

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
            if (Target is { } to && _custom.IsFree) { _custom.Join(Id, to.Piece, int.MaxValue, _landing); _custom.ActivePiece = _custom.Tiles.First(t => t.Id == Id).Piece; }
            else if (Target is { } target) target.TakeIn(Id, _at);
            else if (Splits)
            {
                var panel = Rect.Inflate(Box, Pad, Pad);
                var areas = MainWindow.WorkAreasDip();
                var kept = PlacementMath.Clamp(panel, areas, 0, 0);
                int made = _custom.Split(Id, new LayoutPiece(kept.Left, kept.Top, Scale: _from.Scale).At(kept, PlacementMath.PickArea(kept, areas)));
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
            Hint.Close();
            Mark?.Close();
            Mark = null;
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

        /// <summary>A frame where the tile would land in Free, which can be outside the window of the piece; also around the piece another one would be combined with.</summary>
        internal sealed class LandingMark : Window
        {
            private static readonly Brush Tint = Frozen(Color.FromArgb(0x38, 0x17, 0xA9, 0xE1));

            /// <summary>The side with a thick line; null for none.</summary>
            public ResizeEdge? Thick { get; private set; }

            public void Thicken(ResizeEdge? side)
            {
                Thick = side;
                double On(ResizeEdge edge) => side == edge ? 9 : 2;
                ((Border)Content).BorderThickness = new Thickness(On(ResizeEdge.Left), On(ResizeEdge.Top), On(ResizeEdge.Right), On(ResizeEdge.Bottom));
            }

            public LandingMark()
            {
                WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
                Topmost = true; ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; Focusable = false;
                MinWidth = MinHeight = 0;
                Title = "KelVolt landing place";
                Content = new Border { Margin = new Thickness(2), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2), BorderBrush = Blue, Background = Tint };
            }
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
