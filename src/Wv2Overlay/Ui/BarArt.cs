using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Draws a Custom layout set to "Bar": one line of coloured groups with large values and small figures.</summary>
    public sealed class BarArt : FrameworkElement
    {
        public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
            nameof(Overlay), typeof(OverlayViewModel), typeof(BarArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty RevisionProperty = DependencyProperty.Register(
            nameof(Revision), typeof(int), typeof(BarArt), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public OverlayViewModel? Overlay { get => (OverlayViewModel?)GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }

        private static readonly Brush White = Brushes.White, Soft = FaultViewModel.Frozen("#D3DEE9"), Shadow = FaultViewModel.Frozen("#B0000000"),
            Divider = FaultViewModel.Frozen("#2E3D4D"), Well = FaultViewModel.Frozen("#0E1B23"), Blue = FaultViewModel.Frozen("#17A9E1");
        private static readonly Brush Shade = Gradient("#66365D75", "#40132836");

        private static Brush Gradient(string top, string bottom)
        {
            var brush = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top), (Color)ColorConverter.ConvertFromString(bottom), 90);
            brush.Freeze();
            return brush;
        }

        private static Brush Halo(Brush of)
        {
            var c = of is SolidColorBrush s ? s.Color : Colors.White;
            var halo = new SolidColorBrush(Color.FromArgb(0x50, c.R, c.G, c.B));
            halo.Freeze();
            return halo;
        }

        private string? _grabbed, _over;
        private static readonly Pen Mark = FrozenPen(Blue, 1.5), Editing = FrozenPen(FaultViewModel.Frozen("#AA17A9E1"), 1, DashStyles.Dash);

        private static Pen FrozenPen(Brush brush, double width, DashStyle? dashes = null)
        {
            var pen = new Pen(brush, width) { DashStyle = dashes ?? DashStyles.Solid };
            pen.Freeze();
            return pen;
        }

        private double Fit(IReadOnlyList<BarGroup> groups) =>
            Math.Min(ActualWidth / (BarLayout.Width(groups) - BarLayout.SidePadding), ActualHeight / BarLayout.Height);

        private (List<(string Id, Rect Area)> Spots, double Scale) Where()
        {
            var groups = BarModel.Build(Overlay!);
            return (BarLayout.Spots(BarLayout.Place(groups)).ToList(), Fit(groups));
        }

        /// <summary>The middle of a reading's place, in this element's own units.</summary>
        public Point Spot(string id)
        {
            var (spots, s) = Where();
            var area = spots.Last(x => x.Id == id).Area;
            return new Point((area.X + area.Width / 2) * s, (area.Y + area.Height / 2) * s);
        }

        /// <summary>Takes hold of the reading at a point, while the layout is being edited.</summary>
        public bool Grab(Point at)
        {
            if (Overlay is not { IsEditing: true, ShowCustomBar: true }) return false;
            var (spots, s) = Where();
            _grabbed = _over = spots.FirstOrDefault(x => x.Area.Contains(new Point(at.X / s, at.Y / s))).Id;
            return _grabbed != null;
        }

        public void DragTo(Point at)
        {
            if (_grabbed == null) return;
            var (spots, s) = Where();
            var p = new Point(at.X / s, at.Y / s);
            // past either end, or above or below, the nearest place still counts
            static double Off(double v, double from, double to) => v < from ? from - v : v > to ? v - to : 0;
            string over = spots.OrderBy(x => Off(p.X, x.Area.Left, x.Area.Right)).ThenBy(x => Off(p.Y, x.Area.Top, x.Area.Bottom)).First().Id;
            if (over == _over) return;
            _over = over;
            InvalidateVisual();
        }

        public void Drop()
        {
            string? id = _grabbed, target = _over;
            _grabbed = _over = null;
            if (id != null && target != null) Overlay?.Custom.MoveOnBar(id, target);
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (!Grab(e.GetPosition(this))) return;
            CaptureMouse();
            e.Handled = true;      // or the press would move the window
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = Overlay?.IsEditing == true ? Cursors.SizeWE : null;
            DragTo(e.GetPosition(this));
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (_grabbed == null) return;
            Drop();
            ReleaseMouseCapture();
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            if (_grabbed == null) return;      // a drag cut short changes nothing
            _grabbed = _over = null;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            var vm = Overlay;
            if (vm == null || ActualWidth <= 0 || !vm.ShowCustomBar) return;
            var groups = BarModel.Build(vm);
            var placed = BarLayout.Place(groups);
            // whichever runs out first: a window wider than the bar's shape must not push the bottom out of sight
            double s = Fit(groups);
            if (vm.IsEditing) dc.DrawRectangle(Brushes.Transparent, Editing, new Rect(0, 0, ActualWidth, ActualHeight));
            dc.PushTransform(new ScaleTransform(s, s));
            var look = vm.Look;
            if (look != BoxLook.Flat && placed.Count > 0)
                dc.DrawRoundedRectangle(Shade, null, new Rect(0, 0, placed[^1].X + placed[^1].Width, BarLayout.Height), 6, 6);
            foreach (var group in placed)
            {
                if (group.X > 0) dc.DrawRectangle(Divider, null, new Rect(group.X, 5, 1, BarLayout.Height - 10));
                var colour = FaultViewModel.Frozen(group.Group.Colour);
                Write(dc, group.Group.Name, group.X + BarLayout.GroupPad, BarLayout.Height / 2, BarLayout.NameSize, colour, glow: look == BoxLook.Glow);
                foreach (var block in group.Blocks) Draw(dc, vm, block, look);
            }
            if (_grabbed != null && _over != null && _over != _grabbed) MarkPlace(dc, placed);
            dc.Pop();
        }

        /// <summary>Outlines what the held reading would take the place of: a reading in its own group, or another whole group.</summary>
        private void MarkPlace(DrawingContext dc, IReadOnlyList<BarLayout.Placed> placed)
        {
            string group = BarModel.GroupOf(_over!);
            var area = BarModel.GroupOf(_grabbed!) == group ? BarLayout.Spots(placed).Last(x => x.Id == _over).Area
                : placed.Where(g => g.Group.Name == group).Select(g => new Rect(g.X, 0, g.Width, BarLayout.Height)).First();
            dc.DrawRoundedRectangle(null, Mark, Rect.Inflate(area, -1, -1), 3, 3);
        }

        private void Draw(DrawingContext dc, OverlayViewModel vm, BarLayout.Block block, BoxLook look)
        {
            double mid = BarLayout.Height / 2;
            if (block.Large is { } large)
            {
                // the value ends where its unit begins, so a shorter number does not leave a gap before the unit
                double unit = BarLayout.Measure(large.UnitSlot, BarLayout.UnitSize), end = block.X + block.Width - unit - 1;
                Write(dc, large.Value, end - BarLayout.Measure(large.Value, BarLayout.LargeSize), mid, BarLayout.LargeSize, Ink(large));
                Write(dc, large.Unit, end + 1, mid - 4, BarLayout.UnitSize, Soft);
            }
            else if (block.Pins != null)
            {
                for (int i = 0; i < vm.Tiles.Count && i < 6; i++)
                {
                    var pin = vm.Tiles[i];
                    var well = new Rect(block.X + i * (BarLayout.PinWidth + BarLayout.PinGap), 5, BarLayout.PinWidth, BarLayout.Height - 10);
                    dc.DrawRectangle(Well, null, well);
                    double tall = well.Height * Math.Clamp(pin.Fill, 0, 1);
                    if (tall <= 0) continue;
                    var fill = new Rect(well.X, well.Bottom - tall, well.Width, tall);
                    var brush = pin.Accent ?? Blue;
                    if (look == BoxLook.Glow) dc.DrawRoundedRectangle(Halo(brush), null, Rect.Inflate(fill, 1, 2), 2, 2);
                    dc.DrawRectangle(brush, null, fill);
                }
            }
            else if (block.Graph != null) Graph(dc, vm, new Rect(block.X, 5, block.Width, BarLayout.Height - 10), look);
            else
                for (int i = 0; i < block.Small.Count; i++)
                {
                    var p = block.Small[i];
                    double y = block.Small.Count == 1 ? mid : 9 + i * 12, x = block.X;
                    if (p.Label.Length > 0) Write(dc, p.Label, x, y, BarLayout.SmallSize, Soft);
                    x += BarLayout.LabelWidth(p);
                    Write(dc, p.Value, x, y, BarLayout.SmallSize, Ink(p));
                    Write(dc, p.Unit, x + BarLayout.Measure(p.Value, BarLayout.SmallSize) + 2, y, BarLayout.SmallSize, Soft);
                }
        }

        private static Brush Ink(BarPart p) => p.Level != BoxLevel.Normal && p.Accent != null ? p.Accent : White;

        /// <summary>The latest frame times as a small line, newest at the right.</summary>
        private static void Graph(DrawingContext dc, OverlayViewModel vm, Rect r, BoxLook look)
        {
            var samples = vm.TileOf("frameTime")?.Trend?.History.Samples;
            if (samples == null) return;
            var values = samples.Skip(Math.Max(0, samples.Count - 60)).Select(x => x.Value).Where(v => !double.IsNaN(v)).ToList();
            if (values.Count < 2) return;
            double low = values.Min(), high = Math.Max(values.Max(), low + 5);
            var line = new StreamGeometry();
            using (var g = line.Open())
            {
                for (int i = 0; i < values.Count; i++)
                {
                    var p = new Point(r.X + r.Width * i / (values.Count - 1), r.Bottom - r.Height * (values[i] - low) / (high - low));
                    if (i == 0) g.BeginFigure(p, false, false); else g.LineTo(p, true, true);
                }
            }
            if (look == BoxLook.Glow) dc.DrawGeometry(null, new Pen(Halo(White), 3.5), line);
            dc.DrawGeometry(null, new Pen(White, 1), line);
        }

        /// <summary>Text starting at x, centred on y, with a soft dark copy behind it for bright scenes.</summary>
        private void Write(DrawingContext dc, string text, double x, double y, double size, Brush brush, bool glow = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            FormattedText Of(Brush b) => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, BarLayout.Face, size, b, dpi);
            var drawn = Of(brush);
            var at = new Point(x, y - drawn.Height / 2);
            dc.DrawText(Of(Shadow), new Point(at.X + 1, at.Y + 1));
            if (glow) dc.DrawGeometry(null, new Pen(Halo(brush), 3), drawn.BuildGeometry(at));
            dc.DrawText(drawn, at);
        }
    }
}
