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
    /// A tile in the user's hand, or a whole group of a bar or text. Its picture follows the pointer over the whole screen. The piece that would take it shows a line where it would land
    /// (in Free a frame, and the readings there make way for it until it moves on); away from every piece it gets a panel of its own, which is what it becomes when it is let go there.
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
        private readonly bool _isGroup;

        /// <param name="id">The reading, or the name of the group.</param>
        /// <param name="pointer">Where the tile was taken hold of, on the screen.</param>
        /// <param name="group">For a group: the part of the bar or text it covers.</param>
        internal TileDrag(MainWindow from, FrameworkElement tile, string id, Point pointer, Rect? group = null)
        {
            _from = from; _tile = tile; Id = id; _isGroup = group != null;
            _custom = ((OverlayViewModel)from.DataContext).Custom;
            var corner = new Point(from.Left, from.Top) + (Vector)tile.TranslatePoint(group?.TopLeft ?? new Point(), from);
            _grab = pointer - corner;
            Size = group?.Size ?? new Size(tile.ActualWidth, tile.ActualHeight);
            _picture = new FloatingTile(tile, Pad, group);
            if (!_isGroup) _tile.Opacity = 0.35;      // a bar or text dims the group itself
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

        /// <summary>It would, but there are as many overlays as there can be.</summary>
        public bool IsFull { get; private set; }

        /// <summary>A group that is held over its own bar or text, which shows itself where it would go.</summary>
        public bool StaysHome => _isGroup && Target == _from;

        /// <summary>Nothing else is in its overlay, so that one only moves.</summary>
        private bool IsAlone => _isGroup ? _custom.IsAlone(_from.Piece, Id) : _custom.AllTiles().Count(t => t.Piece == _from.Piece) == 1;

        /// <summary>The line that shows where it would land, in the target's own coordinates.</summary>
        public Rect Line => _line?.Place ?? Rect.Empty;

        /// <summary>In Free and a Grid: where it would land, on the screen; the whole of a bar or text. And the frame that shows it.</summary>
        public Rect Landing => Target == null ? Rect.Empty : _cells != null ? Target.CellOnScreen(_cells[Id], _custom.Tiles.First(t => t.Id == Id).Span) : Target.Format.IsFree && !_isGroup ? Target.ToScreen(_landing) : Target.Bounds;
        public Window? Mark { get; private set; }

        /// <summary>The larger panel of a Grid that grows when it is let go, on the screen; empty when it does not.</summary>
        public Rect Grown { get; private set; } = Rect.Empty;

        /// <summary>Says that letting go makes another overlay.</summary>
        public DragHint Hint { get; } = new DragHint();

        private int _at;
        private IReadOnlyDictionary<string, GridCell>? _cells;      // of the tiles in the target, when that is a Grid
        private GrownPanel? _grown;
        private Rect _wanted, _landing;      // among the boxes of the target

        public void Move(Point pointer)
        {
            _pointer = pointer;
            Decide();
            var places = !_isGroup && Target is { Format.IsFree: true } into ? _custom.MakeWay(Id, into.Piece, _wanted) : null;
            _landing = places?[Id] ?? Rect.Empty;
            _cells = null;
            if (!_isGroup && Target is { ShowsTiles: true, Format.IsFree: false } grid && (_custom.IsGrid(grid.Piece) || IsBeside(grid)) && grid.CellAt(Box.TopLeft) is { } at
                && (_cells = _custom.CellsWith(Id, grid.Piece, at.X, at.Y)) == null) Target = null;      // no room on the screen: it goes back
            foreach (var w in _from.Pieces.Windows) { w.ShowMadeWay(w == Target ? places : null); w.ShowCells(w == Target ? _cells : null); }
            _picture.Left = Box.X - Pad; _picture.Top = Box.Y - Pad;
            _picture.ShowPanel(Splits);
            ShowLine();
            ShowGrown();
            ShowMark();
            bool alone = _custom.PieceCount > 1 && IsAlone;
            Hint.Say(Splits && !alone ? "Let go to make a new overlay" : null, Rect.Inflate(Box, Pad, Pad));
        }

        /// <summary>Its middle is past the left or right side of a column at the side of the screen, where it goes beside the tiles.</summary>
        private bool IsBeside(MainWindow on) => _custom.IsStack(on.Piece) && Box.X + Box.Width / 2 is var middle && (middle < on.Bounds.Left || middle > on.Bounds.Right);

        private void Decide()
        {
            Target = null; Splits = IsFull = false; _wanted = Rect.Empty;
            var windows = _from.Pieces.Windows.Where(w => w.IsShown).ToList();
            // the panel of Free has gaps, so only its tiles count there, and not the one in the hand
            var boxes = windows.Select(w => (w.Piece, Boxes: !w.Format.IsFree ? new[] { w.Bounds }
                : (IReadOnlyList<Rect>)_custom.TilesOf(w.Piece).Where(t => t.Id != Id).Select(t => w.ToScreen(t.Box)).ToList(), Within: w.ShowsTiles && !w.Format.IsFree && _custom.IsGrid(w.Piece) ? PieceLayout.GridJoinWithin : PieceLayout.JoinWithin)).ToList();
            int over = boxes.FindIndex(b => b.Boxes.Any(r => r.Contains(_pointer)));
            if (over < 0)
            {
                if (IsOverOtherWindow()) return;
                double scale = _from.Scale;
                Rect Design(Rect r) => new Rect(r.X / scale, r.Y / scale, r.Width / scale, r.Height / scale);
                bool alone = IsAlone && (_custom.PieceCount > 1 || _from.Format.IsFree);
                if (_isGroup && IsAlone && !alone) return;      // all of the only overlay: nothing to take it out of
                var drop = PieceLayout.Decide(Design(Box), boxes.Select((b, i) => (i, (IReadOnlyList<Rect>)b.Boxes.Select(Design).ToList(), b.Within)).ToList(), _custom.CanSplit || alone);
                over = drop.Piece ?? -1;
                IsFull = drop.Full;
                if (over < 0) { Splits = true; return; }
            }
            Target = windows[over];
            if (_isGroup) return;      // it goes after what is there
            if (Target.Format.IsFree) _wanted = new Rect(Target.FromScreen(Box.TopLeft), _custom.SizeInFree(Id, Target.Piece));
            else if (Target.ShowsTiles) _at = DropPosition.InsertIndex(Target.OtherTileBounds(Id, out _), _pointer - new Vector(Target.Left, Target.Top), _custom.IsColumn(Target.Piece));
        }

        /// <summary>The panel reaches to where the tile would land, before it is let go. The overlay itself keeps its size until then.</summary>
        private void ShowGrown()
        {
            Grown = Rect.Empty;
            if (_cells != null && Target is { } on)
            {
                var now = on.VisiblePanel;
                var to = on.PanelOnScreen(_cells.Select(c => (c.Value.Row, c.Value.Column, _custom.Tiles.First(t => t.Id == c.Key).Span)).ToList());
                var both = Rect.Union(now, to);
                if (both.Width > now.Width + 2 || both.Height > now.Height + 2)
                {
                    Grown = both;
                    if (_grown == null)
                    {
                        _grown = new GrownPanel();
                        _grown.Put(both, now, on.PanelFill);
                        _grown.Show();
                        ClickThrough.Set(_grown, true);
                        foreach (var above in new[] { Mark, _picture }) if (above?.IsVisible == true) { above.Hide(); above.Show(); }
                    }
                    _grown.Put(both, now, on.PanelFill);
                }
            }
            if (_grown != null) _grown.Opacity = Grown.IsEmpty ? 0 : Target!.Opacity;
        }

        /// <summary>The frame: in Free where it would land, and around a bar or text that would take it.</summary>
        private void ShowMark()
        {
            bool marks = Target != null && !StaysHome && (_isGroup || Target.Format.IsFree || _cells != null || !Target.ShowsTiles);
            if (marks)
            {
                if (Mark == null) { Mark = new LandingMark(); Place(); Mark.Show(); ClickThrough.Set(Mark, true); if (_picture.IsVisible) { _picture.Hide(); _picture.Show(); } }      // the picture stays on top
                Place();
            }
            if (Mark != null) Mark.Opacity = marks ? 1 : 0;

            void Place() { var at = Landing; Mark!.Left = at.X; Mark.Top = at.Y; Mark.Width = at.Width; Mark.Height = at.Height; }
        }

        /// <summary>One of the app's other windows is there: a tile let go over Settings goes nowhere.</summary>
        private bool IsOverOtherWindow() => Application.Current?.Windows.OfType<Window>()
            .Any(w => w is not MainWindow and not HeaderWindow and not FloatingTile and not LandingMark and not GrownPanel and not DragHint && w.IsVisible && new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight).Contains(_pointer)) == true;

        private void ShowLine()
        {
            var on = !_isGroup && _cells == null && Target is { Format.IsFree: false, ShowsTiles: true } ? Target : null;
            if (_lineOn != on)
            {
                RemoveLine();
                if (on?.Content is FrameworkElement root && AdornerLayer.GetAdornerLayer(root) is { } layer) { layer.Add(_line = new DropLine(root)); _lineOn = on; }
            }
            if (on != null) _line?.Put(DropPosition.IndicatorRect(on.OtherTileBounds(Id, out _), _at, _pointer - new Vector(on.Left, on.Top), _custom.IsColumn(on.Piece)));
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
            if (StaysHome) return;
            var left = _isGroup || Target == _from ? null : HoldThoseLeft();
            if (Target is { } onto && _isGroup) _custom.JoinGroup(_from.Piece, Id, onto.Piece, onto.Format.IsFree ? onto.FromScreen(Box.TopLeft) : null);
            else if (Target is { } target)
            {
                if (target.Format.IsFree) _custom.Join(Id, target.Piece, int.MaxValue, _wanted);
                else if (_cells != null)
                {
                    var was = target.BeforeDrop();
                    var from = _custom.PutInGrid(Id, target.Piece, _cells);
                    if (was is { } before) _from.Pieces.WindowOf(Id)?.HoldTiles(from, before);
                }
                else target.TakeIn(Id, target.ShowsTiles ? _at : int.MaxValue);
                left?.Invoke();
                Follow(_custom.Tiles.First(t => t.Id == Id).Piece);
            }
            else if (Splits)
            {
                var panel = Rect.Inflate(Box, Pad, Pad);
                var areas = MainWindow.WorkAreasDip();
                var kept = PlacementMath.Clamp(panel, areas, 0, 0);
                var place = new LayoutPiece(kept.Left, kept.Top, Scale: _from.Scale).At(kept, PlacementMath.PickArea(kept, areas));
                int made = _isGroup ? _custom.SplitGroup(_from.Piece, Id, place) : _custom.Split(Id, place);
                left?.Invoke();
                if (made >= 0) Follow(made);
            }
        }

        /// <summary>Keeps the other tiles of the Grid it is taken from where they are on the screen, once it is gone.</summary>
        private Action? HoldThoseLeft()
        {
            var rest = _custom.TilesOf(_from.Piece).FirstOrDefault(t => t.Id != Id);
            if (rest == null || !_custom.IsGrid(_from.Piece) || _from.BeforeDrop() is not { } was) return null;
            var first = _custom.FirstWithout(Id, _from.Piece);
            return first == default && rest.Cell == null ? null : () => _from.Pieces.WindowOf(rest.Id)?.HoldTiles(first, was);
        }

        private void Follow(int piece) => _custom.ActivePiece = _custom.NewPiece = piece;

        /// <summary>The tile stays where it was.</summary>
        public void Cancel() { if (!_ended) End(); }

        private void End()
        {
            _ended = true;
            foreach (var w in _from.Pieces.Windows) { w.ShowMadeWay(null); w.ShowCells(null); }
            RemoveLine();
            _picture.Close();
            Hint.Close();
            Mark?.Close();
            Mark = null;
            _grown?.Close();
            _grown = null;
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

        /// <summary>What a Grid gets more of its panel; the overlay itself is left out, as it is seen through both.</summary>
        private sealed class GrownPanel : Window
        {
            private readonly System.Windows.Shapes.Path _shape = new();

            public GrownPanel()
            {
                WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
                Topmost = true; ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; Focusable = false;
                MinWidth = MinHeight = 0;
                Title = "KelVolt larger grid";
                Content = _shape;
            }

            public void Put(Rect all, Rect without, Brush fill)
            {
                Left = all.X; Top = all.Y; Width = all.Width; Height = all.Height;
                _shape.Fill = fill;
                _shape.Data = new CombinedGeometry(GeometryCombineMode.Exclude, new RectangleGeometry(new Rect(all.Size), 10, 10), new RectangleGeometry(Rect.Offset(without, -all.X, -all.Y), 10, 10));
            }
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
        internal sealed class FloatingTile : Window
        {
            private readonly Border _panel;

            /// <param name="part">The part of it to show; left out, all of it.</param>
            public FloatingTile(FrameworkElement tile, double pad, Rect? part = null)
            {
                var shown = part ?? new Rect(0, 0, tile.ActualWidth, tile.ActualHeight);
                WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
                Topmost = true; ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; Focusable = false;
                Title = "KelVolt tile";
                MinWidth = MinHeight = 0; Width = shown.Width + 2 * pad; Height = shown.Height + 2 * pad;
                Content = _panel = new Border
                {
                    CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1.5), Padding = new Thickness(Math.Max(0, pad - 1.5)),
                    Child = new Image { Source = PictureOf(tile, shown), Stretch = Stretch.Fill, Opacity = 0.9 },
                };
            }

            public void ShowPanel(bool on)
            {
                _panel.Background = on ? Panel : null;
                _panel.BorderBrush = on ? Blue : null;
            }

            private static ImageSource PictureOf(FrameworkElement tile, Rect part)
            {
                var dpi = VisualTreeHelper.GetDpi(tile);
                var size = part.Size;
                var drawing = new DrawingVisual();
                // the brush counts from the tile's parent, so the tile's own place there comes off
                using (var draw = drawing.RenderOpen()) draw.DrawRectangle(new VisualBrush(tile) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(part.TopLeft + VisualTreeHelper.GetOffset(tile), size) }, null, new Rect(size));
                var picture = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(size.Width * dpi.DpiScaleX)), Math.Max(1, (int)Math.Ceiling(size.Height * dpi.DpiScaleY)), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
                picture.Render(drawing);
                picture.Freeze();
                return picture;
            }
        }
    }
}
