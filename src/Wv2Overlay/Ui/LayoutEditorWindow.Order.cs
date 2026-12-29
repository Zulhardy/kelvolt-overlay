using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>The order of the tiles on the Overlays page: take one and put it elsewhere.</summary>
    public sealed partial class LayoutEditorWindow
    {
        private int _shownRow = -1;
        private UniformGrid? _tiles;

        /// <summary>A click loads the tile's overlay when the button is let go; moved first, the tile is taken along.</summary>
        private void Draggable(ListBoxItem row)
        {
            Point? pressed = null;
            row.ToolTip = "Click to load it. Drag to sort, or press Alt and an arrow key";
            row.PreviewMouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;      // or the list would load it at once
                CommitNames();
                EndRename(keep: true);
                pressed = e.GetPosition(LayoutList);
                row.CaptureMouse();
            };
            row.MouseMove += (_, e) =>
            {
                if (pressed is not { } from) return;
                var at = e.GetPosition(LayoutList);
                if (_dragged == null)
                {
                    if (Math.Abs(at.X - from.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(at.Y - from.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                    StartDrag(LayoutList.Items.IndexOf(row), at);
                }
                else DragTo(at);
            };
            row.MouseLeftButtonUp += (_, e) =>
            {
                if (pressed == null) return;
                pressed = null;
                e.Handled = true;
                if (_dragged != null)
                {
                    DragTo(e.GetPosition(LayoutList));
                    EndDrag(drop: true);
                    row.ReleaseMouseCapture();
                    return;
                }
                row.ReleaseMouseCapture();
                int i = LayoutList.Items.IndexOf(row);
                if (i < 0 || !new Rect(row.RenderSize).Contains(e.GetPosition(row))) return;
                LayoutList.SelectedIndex = i;
                if (i < LayoutList.Items.Count) RowAt(_vm.ActiveIndex).Focus();
            };
            row.LostMouseCapture += (_, __) => { pressed = null; EndDrag(drop: false); };
        }

        private ListBoxItem? _dragged;
        private Point _dragAt;                       // where the pointer is, in the list
        private FrameworkElement? _shadow, _fist;
        private Rectangle? _outline;

        /// <summary>A tile is taken up: a copy of it travels with a closed hand, and its place stays marked.</summary>
        internal void StartDrag(int from, Point at)
        {
            if (from < 0 || from >= LayoutList.Items.Count) return;
            _dragged = RowAt(from);
            var cell = (Grid)_dragged.Content;
            cell.Children[0].Opacity = 0.3;
            _outline = new Rectangle { StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 3 }, RadiusX = 4, RadiusY = 4, IsHitTestVisible = false };
            _outline.SetResourceReference(Shape.StrokeProperty, "Secondary");
            cell.Children.Add(_outline);
            DragLayer.Children.Add(_shadow = ShadowOf(from));
            DragLayer.Children.Add(_fist = new Viewbox
            {
                Width = 26, Height = 26,      // drawn, as Windows has no closed hand of its own
                Child = new Canvas { Width = 24, Height = 24, Children = { new Path { Data = IconArt.Fist, Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 1.3, StrokeLineJoin = PenLineJoin.Round } } },
            });
            Mouse.OverrideCursor = Cursors.None;
            PreviewKeyDown += OnDragKey;
            DragTo(at);
            DropLine.Visibility = Visibility.Collapsed;
        }

        private FrameworkElement ShadowOf(int i)
        {
            var layout = _vm.Library[i];
            var name = new TextBlock { Text = layout.Name, FontSize = FontSize, TextTrimming = TextTrimming.CharacterEllipsis };
            name.SetResourceReference(TextBlock.ForegroundProperty, "Text");
            var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { name } };
            if (layout.Game is { } game)
            {
                var chip = Chip("WarningBack", "Warning");      // under the name, as in the tile
                bool shared = _vm.Library.Count(l => l.Game?.SameGame(game) == true) > 1;
                ((TextBlock)chip.Child).Text = (shared && layout.Starts ? "\u25B6 " : "") + Under(layout.Name, game);
                Paint(chip, !shared || layout.Starts);
                chip.HorizontalAlignment = HorizontalAlignment.Left;
                chip.Margin = new Thickness(0, 2, 0, 0);
                chip.Visibility = Visibility.Visible;
                lines.Children.Add(chip);
            }
            var shadow = new Border
            {
                Child = lines, MinHeight = 40, Width = RowAt(i).ActualWidth, Padding = new Thickness(8, 3, 8, 3), Opacity = 0.9, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1),
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 6, Opacity = 0.45 },
            };
            shadow.SetResourceReference(Border.BackgroundProperty, "Back");
            shadow.SetResourceReference(Border.BorderBrushProperty, "Accent");
            return shadow;
        }

        internal void DragTo(Point at)
        {
            if (_dragged == null) return;
            _dragAt = at;
            var here = LayoutList.TranslatePoint(at, DragLayer);
            Canvas.SetLeft(_shadow!, here.X - 24);
            Canvas.SetTop(_shadow!, here.Y - 20);
            Canvas.SetLeft(_fist!, here.X - 13);
            Canvas.SetTop(_fist!, here.Y - 8);
            ShowDrop(at);
        }

        /// <param name="drop">False leaves the list as it was.</param>
        internal void EndDrag(bool drop)
        {
            if (_dragged is not { } row) return;
            int from = LayoutList.Items.IndexOf(row);
            int to = drop ? DropIndex(from, _dragAt) : from;
            _dragged = null;
            var cell = (Grid)row.Content;
            cell.Children[0].Opacity = 1;
            cell.Children.Remove(_outline);
            DragLayer.Children.Clear();
            DropLine.Visibility = Visibility.Collapsed;
            Mouse.OverrideCursor = null;
            PreviewKeyDown -= OnDragKey;
            _vm.MoveLayout(from, to);
        }

        private void OnDragKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            EndDrag(drop: false);
            Mouse.Capture(null);
        }

        private ListBoxItem RowAt(int i) => (ListBoxItem)LayoutList.Items[i];
        private Rect PlaceOfTile(int i) => new Rect(RowAt(i).TranslatePoint(new Point(0, 0), LayoutList), RowAt(i).RenderSize);

        /// <summary>How many tiles come before this point, read line after line.</summary>
        private int Before(Point at) => Enumerable.Range(0, LayoutList.Items.Count).Count(i =>
        {
            var tile = PlaceOfTile(i);
            return tile.Bottom <= at.Y || tile.Top <= at.Y && tile.Left + tile.Width / 2 < at.X;
        });

        /// <summary>Where the tile at <paramref name="from"/> lands when it is let go here.</summary>
        internal int DropIndex(int from, Point at)
        {
            int gap = Before(at);
            return Math.Min(gap > from ? gap - 1 : gap, LayoutList.Items.Count - 1);
        }

        private void ShowDrop(Point at)
        {
            int gap = Before(at), last = LayoutList.Items.Count - 1;
            var next = PlaceOfTile(Math.Min(gap, last));
            DropLine.Height = next.Height;
            Canvas.SetLeft(DropLine, LayoutList.Margin.Left + (gap > last ? next.Right - 2 : next.Left));
            Canvas.SetTop(DropLine, LayoutList.Margin.Top + next.Top);
            DropLine.Visibility = Visibility.Visible;
            // near an edge of the page it moves along, so a tile can be taken past what is in sight
            double inSight = LayoutList.TranslatePoint(at, PageScroll).Y;
            if (inSight < 24) PageScroll.ScrollToVerticalOffset(PageScroll.VerticalOffset - 8);
            else if (inSight > PageScroll.ViewportHeight - 24) PageScroll.ScrollToVerticalOffset(PageScroll.VerticalOffset + 8);
        }

        /// <summary>The loaded overlay so many places on or back.</summary>
        internal void NudgeRow(int by)
        {
            CommitNames();
            EndRename(keep: true);
            _vm.MoveLayout(_vm.ActiveIndex, _vm.ActiveIndex + by);
            Dispatcher.BeginInvoke(new Action(() => RowAt(_vm.ActiveIndex).Focus()), DispatcherPriority.Input);
        }

        private void OnListKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.System || e.SystemKey is not (Key.Up or Key.Down or Key.Left or Key.Right)) return;
            e.Handled = true;
            int line = _tiles?.Columns ?? 1;
            NudgeRow(e.SystemKey switch { Key.Left => -1, Key.Right => 1, Key.Up => -line, _ => line });
        }

        private void OnTilesLoaded(object sender, RoutedEventArgs e)
        {
            _tiles = (UniformGrid)sender;
            FitTiles();
        }

        private void OnListSized(object sender, SizeChangedEventArgs e) => FitTiles();

        /// <summary>Three tiles across, fewer where the page is narrow, so a name can still be read.</summary>
        private void FitTiles()
        {
            if (_tiles != null && LayoutList.ActualWidth > 0) _tiles.Columns = Math.Clamp((int)(LayoutList.ActualWidth / 150), 1, 3);
        }

        /// <summary>When another overlay is the loaded one, the page moves to show its tile; not when Settings opens.</summary>
        private void ShowLoadedRow()
        {
            if (_shownRow == _vm.ActiveIndex) return;
            bool opening = _shownRow < 0;
            _shownRow = _vm.ActiveIndex;
            if (opening) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                int i = _vm.ActiveIndex;
                if (i < LayoutList.Items.Count && RowAt(i).IsVisible) RowAt(i).BringIntoView();
            }), DispatcherPriority.Loaded);
        }
    }
}
