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
    /// <summary>Draws a Custom layout set to "Bar": one line of coloured groups with large values and small figures; at the left or right side of the screen the groups are below each other.</summary>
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

        /// <summary>The one group to draw, for its options in Settings; null for the whole bar.</summary>
        public string? Only { get; set; }

        private int? _piece;

        /// <summary>The piece of the layout whose readings to show; null for all of them.</summary>
        public int? Piece { get => _piece; set { if (_piece == value) return; _piece = value; InvalidateVisual(); } }

        /// <summary>What it draws is shown as a bar; the other pieces may be something else.</summary>
        private bool IsBar => Overlay is { } vm && (_piece is { } p ? vm.Custom.FormatOf(p).ShowAs == Settings.ShowAs.Bar : vm.ShowCustomBar);

        private bool Stands => Only == null && _piece is { } p && Overlay!.Custom.StripStands(p);

        /// <summary>The rows the user put the groups in; null while the bar arranges itself.</summary>
        private IReadOnlyList<IReadOnlyList<StripBlock>>? Rows => Only != null ? null : Overlay!.Custom.StripRows(_piece ?? 0);

        /// <summary>The group or reading being dragged.</summary>
        public StripHand Hand { get; }

        public BarArt() => Hand = new StripHand(this, Groups, ReadingAt, () => CanArrange ? Overlay!.Custom : null, () => _piece ?? 0);

        private static readonly Pen Mark = FrozenPen(Blue, 1.5), Editing = FrozenPen(FaultViewModel.Frozen("#AA17A9E1"), 1, DashStyles.Dash);
        private static readonly Brush ButtonFill = FaultViewModel.Frozen("#0F5E80");
        private static readonly Pen ButtonEdge = FrozenPen(Blue, 1);

        private static Pen FrozenPen(Brush brush, double width, DashStyle? dashes = null)
        {
            var pen = new Pen(brush, width) { DashStyle = dashes ?? DashStyles.Solid };
            pen.Freeze();
            return pen;
        }

        private IReadOnlyList<BarGroup> Drawn() => Only == null ? BarModel.Build(Overlay!, _piece) : BarModel.Build(Overlay!, _piece).Where(g => g.Name == Only).ToList();

        /// <summary>The size of what is drawn, in the bar's own units.</summary>
        public Size NaturalSize => BarLayout.Extent(BarLayout.Place(Drawn(), Stands, Rows));
        public double NaturalWidth => NaturalSize.Width;

        /// <summary>Whichever runs out first: a window wider than the bar's shape must not push the bottom out of sight.</summary>
        private double Fit(IReadOnlyList<BarLayout.Placed> placed)
        {
            var size = BarLayout.Extent(placed);
            double wide = Only == null && _piece == null ? Math.Max(BarLayout.MinWidth - BarLayout.SidePadding, size.Width) : size.Width;
            return Math.Min(ActualWidth / Math.Max(1, wide), ActualHeight / Math.Max(BarLayout.Height, size.Height));
        }

        private (IReadOnlyList<BarLayout.Placed> Placed, double Scale) Where()
        {
            var placed = BarLayout.Place(Drawn(), Stands, Rows);
            return (placed, Fit(placed));
        }

        private static Rect Scaled(Rect r, double s) => new Rect(r.X * s, r.Y * s, r.Width * s, r.Height * s);

        /// <summary>A group's place on the bar, in this element's own units.</summary>
        public Rect Area(string name)
        {
            var (placed, s) = Where();
            var group = placed.First(g => g.Group.Name == name);
            return Scaled(group.Area, s);
        }

        /// <summary>"Set up FPS" was clicked.</summary>
        public event Action? SetUpFpsClicked;

        /// <summary>The "Set up FPS" button, in this element's own units; null when there is none to click. While editing, a press moves the group.</summary>
        public Rect? SetUpFpsArea
        {
            get
            {
                if (Overlay is not { IsEditing: false } || !IsBar || ActualWidth <= 0) return null;
                var (placed, s) = Where();
                return placed.SelectMany(g => g.Blocks).FirstOrDefault(b => b.Button != null) is { } button
                    ? Scaled(new Rect(button.X, button.Top, button.Width, button.Tall), s) : null;
            }
        }

        /// <summary>A press at a point; true when it was on the button.</summary>
        public bool Press(Point at)
        {
            if (SetUpFpsArea?.Contains(at) != true) return false;
            SetUpFpsClicked?.Invoke();
            return true;
        }

        /// <summary>Each reading's place on the bar, in the bar's own units. Two small figures share a column, one above the other. One that is alone on its line has the whole width.</summary>
        private static IEnumerable<(string Id, Rect Place)> Readings(IEnumerable<BarLayout.Placed> placed)
        {
            foreach (var (group, block) in placed.SelectMany(g => g.Blocks.Where(b => b.Button == null).Select(b => (g, b))))
            {
                bool alone = group.IsAlone(block);
                double x = alone ? group.X : block.X - BarLayout.Gap / 2, width = alone ? group.Width : block.Width + BarLayout.Gap;
                if ((block.Large ?? block.Pins ?? block.Graph) is { } one) yield return (one.Id, new Rect(x, block.Top, width, block.Tall));
                double tall = block.Tall / Math.Max(1, block.Small.Count);
                for (int i = 0; i < block.Small.Count; i++) yield return (block.Small[i].Id, new Rect(x, block.Top + i * tall, width, tall));
            }
        }

        /// <summary>The groups as they are drawn, in this element's own units.</summary>
        private IReadOnlyList<StripGroup> Groups()
        {
            if (!IsBar || ActualWidth <= 0) return Array.Empty<StripGroup>();
            var (placed, s) = Where();
            var rows = Rows?.Select(r => r.Select(b => b.Group).ToList()).ToList();
            bool stands = Stands;
            return placed.Select((g, i) =>
            {
                static IEnumerable<string> Ids(BarLayout.Block b) => new[] { b.Large, b.Pins, b.Graph }.OfType<BarPart>().Concat(b.Small).Select(p => p.Id);
                var lines = g.Blocks.Where(b => b.Button == null).GroupBy(b => b.Top).SelectMany(l => g.Above && l.Count() == 1 ? Ids(l.First()).Select(id => new List<string> { id }) : new[] { l.SelectMany(Ids).Distinct().ToList() }).ToList();
                for (int l = lines.Count - 1; l > 0; l--) { lines[l].RemoveAll(id => lines.Take(l).Any(o => o.Contains(id))); if (lines[l].Count == 0) lines.RemoveAt(l); }      // the graph stands below its figure
                var readings = Readings(new[] { g }).GroupBy(r => r.Id).Select(r => new StripReading(r.Key, lines.FindIndex(l => l.Contains(r.Key)), Scaled(r.First().Place, s))).ToList();
                return new StripGroup(g.Group.Name, rows?.FindIndex(r => r.Contains(g.Group.Name)) ?? (stands ? i : 0), Scaled(g.Area, s), lines, readings, Rows?.SelectMany(r => r).FirstOrDefault(b => b.Group == g.Group.Name)?.Loose == true);
            }).ToList();
        }

        /// <summary>The reading at a point; null for a group's name, the "Set up FPS" button and empty space.</summary>
        public string? ReadingAt(Point at)
        {
            if (!IsBar || ActualWidth <= 0) return null;
            var (placed, s) = Where();
            return Readings(placed).FirstOrDefault(r => r.Place.Contains(new Point(at.X / s, at.Y / s))).Id;
        }

        /// <summary>Where a reading is, in this element's own units; null when it is not on the bar.</summary>
        public Rect? AreaOf(string id)
        {
            if (!IsBar || ActualWidth <= 0) return null;
            var (placed, s) = Where();
            var found = Readings(placed).Where(r => r.Id == id).Select(r => r.Place).ToList();
            if (found.Count == 0) return null;
            var all = found.Aggregate(Rect.Union);
            return Scaled(all, s);
        }

        private bool CanArrange => Overlay is { IsEditing: true } && IsBar;

        /// <summary>Boxes what is under the pointer while the layout is being edited; null when the pointer has gone.</summary>
        public void Hover(Point? at)
        {
            Hand.Hover(at);
            if (Cursor == null && at is { } spot && SetUpFpsArea?.Contains(spot) == true) Cursor = Cursors.Hand;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (Press(e.GetPosition(this))) e.Handled = true;      // or the hand would have it
        }

        protected override void OnRender(DrawingContext dc)
        {
            var vm = Overlay;
            if (vm == null || ActualWidth <= 0 || !IsBar) return;
            var (placed, s) = Where();
            bool editing = vm.IsEditing && Only == null;
            if (editing) dc.DrawRectangle(Brushes.Transparent, Editing, new Rect(0, 0, ActualWidth, ActualHeight));
            dc.PushTransform(new ScaleTransform(s, s));
            var look = vm.Look;
            if (look != BoxLook.Flat && placed.Count > 0)
                dc.DrawRoundedRectangle(Shade, null, new Rect(BarLayout.Extent(placed)), 6, 6);
            foreach (var group in placed)
            {
                if (group.X > 0) dc.DrawRectangle(Divider, null, new Rect(group.X, group.Top + 5, 1, group.Tall - 10));
                else if (group.Top > 0) dc.DrawRectangle(Divider, null, new Rect(BarLayout.GroupPad, group.Top, BarLayout.Extent(placed).Width - 2 * BarLayout.GroupPad, 1));
                var colour = FaultViewModel.Frozen(group.Group.Colour);
                if (group.Blocks is not [{ Button: not null }]) Write(dc, group.Group.Name, group.X + BarLayout.GroupPad,
                    group.Above ? group.Top + BarLayout.StandPad + BarLayout.StandName / 2 : group.Top + BarLayout.Height / 2, group.Above ? BarLayout.StandNameSize : BarLayout.NameSize, colour, glow: look == BoxLook.Glow);
                foreach (var block in group.Blocks) Draw(dc, vm, block, look, group.IsAlone(block));
            }
            if (Only == null && vm.Custom.ChosenReading is { } chosen)
                foreach (var (_, place) in Readings(placed).Where(r => r.Id == chosen))
                    dc.DrawRoundedRectangle(null, Mark, Rect.Inflate(place, 0, -1), 4, 4);
            dc.Pop();
            if (editing) Hand.Draw(dc);
        }

        private void Draw(DrawingContext dc, OverlayViewModel vm, BarLayout.Block block, BoxLook look, bool stands)
        {
            double mid = block.Row + BarLayout.Height / 2;
            if (block.Button is { } button)
            {
                dc.DrawRoundedRectangle(ButtonFill, ButtonEdge, new Rect(block.X, block.Row + 4.5, block.Width, BarLayout.Height - 9), 5, 5);
                Write(dc, button.Value, block.X + BarLayout.ButtonPad, mid, BarLayout.LabelSize, White);
            }
            else if (block.Large is { } large)
            {
                // the value ends where its unit begins, so a shorter number does not leave a gap before the unit
                double unit = BarLayout.Measure(large.UnitSlot, BarLayout.UnitSize), end = block.X + block.Width - unit - 1;
                if (stands) end = block.X + BarLayout.LabelWidth(large) + BarLayout.Measure(large.Value, BarLayout.LargeSize);      // there everything begins at the left
                if (large.Label.Length > 0) Write(dc, large.Label, block.X, mid, BarLayout.SmallSize, Soft);   // the tool a total comes from
                Write(dc, large.Value, end - BarLayout.Measure(large.Value, BarLayout.LargeSize), mid, BarLayout.LargeSize, large.Ink);
                Write(dc, large.Unit, end + 1, mid - 4, BarLayout.UnitSize, Soft);
            }
            else if (block.Pins != null) DrawPins(dc, vm, block.X, look, block.Row);
            else if (block.Graph is { } graph) Graph(dc, vm, new Rect(block.X, block.Row + 5, block.Width, BarLayout.Height - 10), look, graph.Ink);
            else
                for (int i = 0; i < block.Small.Count; i++)
                {
                    var p = block.Small[i];
                    double y = block.Small.Count == 1 ? mid : block.Row + 9 + i * 12, x = block.X;
                    if (p.Label.Length > 0) Write(dc, p.Label, x, y, BarLayout.SmallSize, Soft);
                    x += BarLayout.LabelWidth(p);
                    Write(dc, p.Value, x, y, BarLayout.SmallSize, p.Ink);
                    Write(dc, p.Unit, x + BarLayout.Measure(p.Value, BarLayout.SmallSize) + 2, y, BarLayout.SmallSize, Soft);
                }
        }

        /// <summary>The six pins as small bars from x on, in the bar's own units.</summary>
        internal static void DrawPins(DrawingContext dc, OverlayViewModel vm, double x, BoxLook look, double top = 0)
        {
            for (int i = 0; i < vm.Tiles.Count && i < 6; i++)
            {
                var pin = vm.Tiles[i];
                var well = new Rect(x + i * (BarLayout.PinWidth + BarLayout.PinGap), top + 5, BarLayout.PinWidth, BarLayout.Height - 10);
                dc.DrawRectangle(Well, null, well);
                double tall = well.Height * Math.Clamp(pin.Fill, 0, 1);
                if (tall <= 0) continue;
                var fill = new Rect(well.X, well.Bottom - tall, well.Width, tall);
                var brush = vm.InkOf(ReadingView.Bar, "pins", pin.Level);
                if (look == BoxLook.Glow) dc.DrawRoundedRectangle(Halo(brush), null, Rect.Inflate(fill, 1, 2), 2, 2);
                dc.DrawRectangle(brush, null, fill);
            }
        }

        /// <summary>The latest frame times as a small line, newest at the right.</summary>
        private static void Graph(DrawingContext dc, OverlayViewModel vm, Rect r, BoxLook look, Brush ink)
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
            if (look == BoxLook.Glow) dc.DrawGeometry(null, new Pen(Halo(ink), 3.5), line);
            dc.DrawGeometry(null, new Pen(ink, 1), line);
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
