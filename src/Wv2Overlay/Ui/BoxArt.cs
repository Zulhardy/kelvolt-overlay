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
    /// <summary>
    /// Paints every box of the Custom layout and of the alerts. Everything is laid out in a canvas 104 units high whose
    /// width follows the box, then scaled to the box.
    /// </summary>
    public sealed partial class BoxArt : FrameworkElement
    {
        private const double CanvasHeight = BoxText.BoxHeight, Corner = 12;
        /// <summary>A graph narrower than this (canvas units) has no room for a title line, so it shows the highest and lowest instead.</summary>
        private const double CompactBelow = 320;
        /// <summary>Text size of the highest and lowest, which stand beside the reading itself.</summary>
        private const double Second = 20;
        private static readonly Brush BoxBrush = FaultViewModel.Frozen("#1E3A4A"), OffBrush = FaultViewModel.Frozen("#0E1B23"),
            Dim = FaultViewModel.Frozen("#8FA3B8"), Soft = FaultViewModel.Frozen("#B9C9D9"), GridBrush = FaultViewModel.Frozen("#2B4051"),
            AxisY = FaultViewModel.Frozen("#E5483B"), AxisX = FaultViewModel.Frozen("#2E9BD6"),
            HighBrush = FaultViewModel.Frozen("#FF6B5E"), LowBrush = FaultViewModel.Frozen("#5BB8FF"),
            Blue = FaultViewModel.Frozen("#0FA0D8"), Yellow = FaultViewModel.Frozen("#F2C200"), Red = FaultViewModel.Frozen("#E5483B");
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        private static DependencyProperty Register<T>(string name, T fallback) => DependencyProperty.Register(
            name, typeof(T), typeof(BoxArt), new FrameworkPropertyMetadata(fallback, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty BoxProperty = Register<CustomItemViewModel?>(nameof(Box), null);
        public static readonly DependencyProperty OverlayProperty = Register<OverlayViewModel?>(nameof(Overlay), null);
        /// <summary>Changes on every poll, whether or not a reading did.</summary>
        public static readonly DependencyProperty RevisionProperty = DependencyProperty.Register(
            nameof(Revision), typeof(int), typeof(BoxArt), new PropertyMetadata(0, (d, _) => ((BoxArt)d).Repaint()));
        public static readonly DependencyProperty DesignProperty = Register(nameof(Design), BoxDesign.SFill);

        /// <summary>The two halves of a Medium design change sides.</summary>
        public static readonly DependencyProperty SwappedProperty = Register(nameof(Swapped), false);
        public bool Swapped { get => (bool)GetValue(SwappedProperty); set => SetValue(SwappedProperty, value); }

        /// <summary>How large the overlay is drawn; see <see cref="TileLayout.Canvas"/>.</summary>
        public static readonly DependencyProperty ScaleProperty = Register(nameof(Scale), 1.0);
        public double Scale { get => (double)GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }

        private TileDesign? _newDesign;
        /// <summary>Draws the box in one of the designs that arrange themselves, instead of <see cref="Design"/>. Only until the app switches to them.</summary>
        internal TileDesign? NewDesign { get => _newDesign; set { _newDesign = value; InvalidateVisual(); } }

        /// <summary>The size such a design is laid out in.</summary>
        private (double Width, double Height, double Zoom) Canvas => TileLayout.Canvas(ActualWidth, ActualHeight, Scale);

        /// <summary>Changes on every glide frame; only a box that shows a graph follows it, and of that box only the moving lines are drawn again.</summary>
        public static readonly DependencyProperty GlideRevisionProperty = DependencyProperty.Register(
            nameof(GlideRevision), typeof(int), typeof(BoxArt), new PropertyMetadata(0, (d, _) => { if (d is BoxArt art && art.RedrawsOnGlide) art.NextFrame(); }));

        /// <summary>Changes on every step of a tile's alarm; only a box whose colour changed with it is drawn again.</summary>
        public static readonly DependencyProperty AlarmRevisionProperty = DependencyProperty.Register(
            nameof(AlarmRevision), typeof(int), typeof(BoxArt), new PropertyMetadata(0, (d, _) => { if (d is BoxArt { Box: { } } art && art._glowPainted != art.GlowNow()) art.InvalidateVisual(); }));
        public int AlarmRevision { get => (int)GetValue(AlarmRevisionProperty); set => SetValue(AlarmRevisionProperty, value); }

        private double _glowPainted;
        private double GlowNow() => Overlay == null || Box == null ? 0 : Box.Tile?.Glow ?? Overlay.Tiles.Sum(t => t.Glow);

        /// <summary>The colour that reads on an alarm; null while the tile is still dark behind it.</summary>
        private static Brush? InkOn(TileViewModel tile) => tile.Glow > 0.5 && tile.AlarmBrush is { } colour && TextOn(colour) != Brushes.White ? TextOn(colour) : null;

        /// <summary>The alarm's colour over a tile's background.</summary>
        private void Glow(DrawingContext dc, TileViewModel tile, Rect area, double corner = Corner)
        {
            if (tile.Glow <= 0 || tile.AlarmBrush == null) return;
            dc.PushOpacity(tile.Glow);
            dc.DrawRoundedRectangle(tile.AlarmBrush, null, area, corner, corner);
            dc.Pop();
        }

        /// <summary>How much of the tile's design is left while its alarm shows: gone at half of it, so it never mixes with <see cref="AlarmFace"/>.</summary>
        private static double DesignLeft(TileViewModel alarm) => Math.Clamp(1 - 2 * alarm.Glow, 0, 1);

        /// <summary>
        /// What a tile shows in its alarm's colour: its name and its number. The designs draw their numbers in the warning colour, which cannot be read on itself.
        /// </summary>
        private void AlarmFace(DrawingContext dc, TileViewModel tile, double width)
        {
            double shown = Math.Clamp(2 * tile.Glow - 1, 0, 1);
            if (shown <= 0 || tile.AlarmBrush == null) return;
            var ink = TextOn(tile.AlarmBrush);
            dc.PushOpacity(shown);
            Text(dc, tile.PinLabel, width / 2, 24, BoxText.Title, ink, width - 12);
            Text(dc, tile.Trend is { } trend ? WithUnit(trend, trend.Value) : tile.ValueText, width / 2, 66, 38, ink, width - 12);
            dc.Pop();
        }

        /// <summary>Changes when only the FPS readings did, which is more often than the others; the other boxes stand still.</summary>
        public static readonly DependencyProperty FpsRevisionProperty = DependencyProperty.Register(
            nameof(FpsRevision), typeof(int), typeof(BoxArt), new PropertyMetadata(0, (d, _) => { if (d is BoxArt { Box: { } box } art && OverlayViewModel.IsFps(box.Id)) art.Repaint(); }));
        public int FpsRevision { get => (int)GetValue(FpsRevisionProperty); set => SetValue(FpsRevisionProperty, value); }

        public int GlideRevision { get => (int)GetValue(GlideRevisionProperty); set => SetValue(GlideRevisionProperty, value); }

        /// <summary>True when this box's design draws a graph or fans, which move on every glide frame.</summary>
        public bool RedrawsOnGlide => NewDesign != null ? _movingParts.Count > 0 : BoxDesigns.ShowsGraph(Design) || BoxDesigns.ShowsFans(Design);

        /// <summary>
        /// The lines that glide have a layer of their own on top of the box. Everything else (background, title, numbers, grid) is drawn only when a reading
        /// changes: drawing all of it again on every frame was most of the overlay's processor use.
        /// </summary>
        private readonly DrawingVisual _moving = new();
        private readonly List<Action<DrawingContext>> _movingParts = new();
        /// <summary>The meters glide only when a reading changes, so a frame of a graph beside one leaves it alone.</summary>
        private readonly DrawingVisual _meters = new();
        private readonly List<Action<DrawingContext>> _meterParts = new();

        public BoxArt()
        {
            AddVisualChild(_meters);
            AddVisualChild(_moving);
        }

        protected override int VisualChildrenCount => 2;
        protected override Visual GetVisualChild(int index) => index == 0 ? _meters : index == 1 ? _moving : throw new ArgumentOutOfRangeException(nameof(index));

        /// <summary>Draws the moving lines where they are now; what they need was worked out by the last full drawing of the box.</summary>
        private void DrawGraphs() { StartLayer(2); DrawLayer(_moving, _movingParts); }

        private void NextFrame() { _framed = Overlay?.Now(); DrawGraphs(); }

        private void DrawMeters() { StartLayer(1); DrawLayer(_meters, _meterParts); }

        private void DrawLayer(DrawingVisual layer, List<Action<DrawingContext>> parts)
        {
            using var dc = layer.RenderOpen();
            if (parts.Count == 0 || Box == null || Overlay == null || ActualHeight <= 0) return;
            double scale = NewDesign != null ? Canvas.Zoom : ActualHeight / CanvasHeight, opacity = PinsApart ? 1 : Overlay.FadeOf(Box.Tile).Content * DesignLeft(Overlay.AlarmTile(Box.Tile));
            dc.PushTransform(new ScaleTransform(scale, scale));      // only the meters are cut to the rounded corners: every line keeps inside its graph
            bool cut = layer == _meters && NewDesign != null && !PinsApart;
            if (cut) dc.PushClip(Outside());
            if (opacity < 1) dc.PushOpacity(opacity);
            foreach (var part in parts) part(dc);
            if (opacity < 1) dc.Pop();
            if (cut) dc.Pop();
            dc.Pop();
        }

        /// <summary>The outline of a tile that arranges itself, on its own canvas.</summary>
        private Geometry Outside()
        {
            var (width, height, _) = Canvas;
            var outline = new RectangleGeometry(new Rect(0, 0, width, height), Corner, Corner);
            outline.Freeze();
            return outline;
        }

        /// <summary>Scales to the canvas and rounds the corners; returns the canvas width. Ends with two pops.</summary>
        private double Begin(DrawingContext dc)
        {
            double scale = ActualHeight / CanvasHeight, width = ActualWidth / scale;
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, CanvasHeight), Corner, Corner));
            return width;
        }

        private static Pen Fixed(Pen pen) { pen.Freeze(); return pen; }

        public CustomItemViewModel? Box { get => (CustomItemViewModel?)GetValue(BoxProperty); set => SetValue(BoxProperty, value); }
        public OverlayViewModel? Overlay { get => (OverlayViewModel?)GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }
        public BoxDesign Design { get => (BoxDesign)GetValue(DesignProperty); set => SetValue(DesignProperty, value); }

        /// <summary>The graph scale, widened to include the data.</summary>
        public static (double Low, double High) Range(double low, double high, double min, double max) =>
            (min < low ? min : low, max > high ? max : high);

        /// <summary>The graph's vertical scale: the fixed one, widened to hold the data of this reading and of its second line.</summary>
        public static (double Low, double High) ScaleOf(ReadingTrend trend)
        {
            if (trend.AutoScale && trend.FittedScale is { } fitted) return fitted;   // eased by ReadingTrend.UpdateScale
            var (low, high) = Range(trend.Low, trend.High, trend.History.Min, trend.WithoutSpike(trend.History.Max));
            if (trend.Secondary is { } second) (low, high) = Range(low, high, second.History.Min, second.History.Max);
            return (low, high);
        }

        /// <summary>Grid and scale numbers need height; edit mode gives it to the buttons.</summary>
        public static bool ShowsGrid(double height) => height >= 60;

        /// <summary>A reading as the plain boxes write it: clocks whole, volts always to three places.</summary>
        public static string Format(string unit, int decimals, double v) => double.IsNaN(v) ? "\u2014"
            : v.ToString(unit == "MHz" || unit == "MT/s" || unit == "%" || unit == "FPS" || unit == "RPM" ? "0" : "0." + new string('0', unit == "V" ? 3 : decimals), CultureInfo.InvariantCulture);

        /// <summary>The box title, with the source tool where there is one.</summary>
        public static string Title(TileViewModel t) => string.IsNullOrEmpty(t.SubText) ? t.PinLabel : $"{t.PinLabel} ({t.SubText})";

        /// <summary>Double-click starts highest and lowest again; a single click still drags the window.</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2 && ResetHighestAndLowest()) e.Handled = true;
        }

        /// <summary>Starts this box's highest and lowest again (every pin's, for the pin box); false when it has none.</summary>
        public bool ResetHighestAndLowest()
        {
            if (Box == null || Overlay == null) return false;
            var trends = Box.Tile?.Trend is { } own ? new[] { own } : Box.Tile == null ? Overlay.PinTrends.ToArray() : Array.Empty<ReadingTrend>();
            foreach (var trend in trends) Overlay.ResetExtremes(trend);
            return trends.Length > 0;
        }

        protected override void OnRender(DrawingContext dc)
        {
            _movingParts.Clear();
            _meterParts.Clear();
            _glowPainted = GlowNow();
            StartLayer(0);
            Paint(dc);
            _painted = Stands && Box != null && Overlay != null ? Showing() : "";
            DrawMeters();
            DrawGraphs();
        }

        /// <summary>True when each pin is a tile of its own, faded by itself.</summary>
        private bool PinsApart => Box!.Tile == null && (NewDesign is { } design ? design == TileDesign.OriginalPins && ShowsSixPins(design) : Design == BoxDesign.PinTiles);

        private void Paint(DrawingContext dc)
        {
            if (Box == null || Overlay == null || ActualWidth <= 0 || ActualHeight <= 0) return;
            if (NewDesign is { } design) { PaintTile(dc, design); return; }
            var fade = Overlay.FadeOf(Box.Tile);
            double width = Begin(dc);
            var alarm = Overlay.AlarmTile(Box.Tile);
            bool pinTiles = PinsApart, fanTiles = FansApart && Design == BoxDesign.MFill;
            var back = Look == BoxLook.Flat ? BoxBrush : ShadedBox;
            if (pinTiles)
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, CanvasHeight));      // the gaps show the panel, but still take the mouse
                foreach (var (area, pin) in PinTileAreas(width).Zip(Overlay.Tiles))
                {
                    dc.PushOpacity(pin.BoxOpacity);
                    dc.DrawRoundedRectangle(back, null, area, Corner, Corner);
                    dc.Pop();
                    Glow(dc, pin, area);
                }
            }
            else if (fanTiles)
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, CanvasHeight));
                dc.PushOpacity(fade.Box);
                foreach (var area in FanTileAreas(width)) dc.DrawRoundedRectangle(back, null, area, Corner, Corner);
                dc.Pop();
            }
            else
            {
                dc.PushOpacity(fade.Box);
                dc.DrawRectangle(back, null, new Rect(0, 0, width, CanvasHeight));
                dc.Pop();
            }
            if (!pinTiles)
            {
                Glow(dc, alarm, new Rect(0, 0, width, CanvasHeight));
                AlarmFace(dc, alarm, width);
            }
            dc.PushOpacity(pinTiles ? 1 : fade.Content * DesignLeft(alarm));
            if (Box.Id == "checks") Checks(dc, width);
            else if (pinTiles) PaintPinTiles(width);
            else if (FansApart) PaintEachFan(width);
            else if (BoxDesigns.ShowsFans(Design)) PaintFans(width);
            else if (Design >= BoxDesign.LLevel) PaintLarge(dc, width);
            else if (Design >= BoxDesign.MFill) PaintMedium(dc, width);
            else PaintPanel(Design, 0, width, width);
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        /// <summary>A tile that arranges itself: background, alarm and fading, as for the other designs, with the design in between.</summary>
        private void PaintTile(DrawingContext dc, TileDesign design)
        {
            var (width, height, zoom) = Canvas;
            var all = new Rect(0, 0, width, height);
            var fade = Overlay!.FadeOf(Box!.Tile);
            var alarm = Overlay.AlarmTile(Box.Tile);
            dc.PushTransform(new ScaleTransform(zoom, zoom));
            if (PinsApart) { PaintOriginalPins(dc, width, height); dc.Pop(); return; }
            dc.PushClip(Outside());
            dc.PushOpacity(fade.Box);
            dc.DrawRectangle(Look == BoxLook.Flat ? BoxBrush : ShadedBox, null, all);
            dc.Pop();
            Glow(dc, alarm, all);
            AlarmWords(dc, alarm, PlainArea(width, height));
            double shown = fade.Content * DesignLeft(alarm);
            if (shown > 0)
            {
                dc.PushOpacity(shown);
                PaintDesign(dc, design, width, height);
                dc.Pop();
            }
            dc.Pop(); dc.Pop();
        }

        /// <summary>Draws a design on a canvas of this size: what stands still at once, the rest as parts of the meters' or the moving layer.</summary>
        private void PaintDesign(DrawingContext dc, TileDesign design, double w, double h)
        {
            if (ShowsSixPins(design)) { PaintPins(dc, design, w, h); return; }
            if (design == TileDesign.OriginalPins) design = TileDesign.Fill;      // one filled tile, for the highest pin
            switch (design)
            {
                case >= TileDesign.Fill and <= TileDesign.LowNowHigh and not TileDesign.Number: PaintMeter(dc, design, w, h); break;
                case >= TileDesign.Flow and <= TileDesign.BehindTheNumber: PaintGraph(dc, design, w, h); break;
                case >= TileDesign.Balance and <= TileDesign.Ribbon: PaintGap(dc, design, w, h); break;
                case TileDesign.SpinningFan: PaintSpinningFans(dc, w, h); break;
                case TileDesign.Checks: PaintChecks(dc, w, h); break;
                default: Words(dc, Reading(), PlainArea(w, h)); break;
            }
        }

        private string Number(ReadingTrend trend, double v) => Format(trend.Unit, Overlay!.Decimals, v);

        private string WithUnit(ReadingTrend trend, double v) => double.IsNaN(v) ? "\u2014" : Number(trend, v) + " " + trend.Unit;

        private string Signed(double v) => double.IsNaN(v) ? "\u2014"
            : (v < 0 ? "" : "+") + Format("\u00B0C", Overlay!.Decimals, v) + " \u00B0C";

        /// <summary>The familiar fill-bar box, in the left part of the canvas.</summary>
        private void Half(DrawingContext dc, TileViewModel t, double width, double top, double x = 0)
        {
            // a clock has no fill or value text of its own: its bar rises with the speed up to the dial's full scale
            var clock = t as ClockTileViewModel;
            var trend = t.Trend;
            double level = clock != null && trend != null ? (double.IsNaN(trend.Value) ? 0 : trend.Value / clock.Max) : t.Fill;
            string value = clock != null && trend != null ? WithUnit(trend, trend.Value) : t.ValueText;
            double fill = Math.Clamp(level, 0, 1) * CanvasHeight;
            Flood(dc, Look, t.Accent ?? Blue, new Rect(x, CanvasHeight - fill, width, fill));
            bool named = !string.IsNullOrEmpty(t.SubText);              // on a line of its own, so a long one does not shrink the title
            var above = new Rect(x, 0, width, CanvasHeight - fill);
            var over = new Rect(x, CanvasHeight - fill, width, fill);
            void Write(string text, double y, double size)              // white on the dark box; where the fill has risen behind it, the colour that reads on the fill
            {
                if (t.OnAccent == Brushes.White || fill <= 0) { Text(dc, text, x + width / 2, y, size, Brushes.White, width - 8); return; }
                foreach (var (area, brush) in new[] { (above, (Brush)Brushes.White), (over, t.OnAccent) })
                {
                    dc.PushClip(new RectangleGeometry(area));
                    Text(dc, text, x + width / 2, y, size, brush, width - 8);
                    dc.Pop();
                }
            }
            Write(t.PinLabel, top + (named ? 14 : 18), BoxText.Title);
            if (named) Write(t.SubText, top + 31, BoxText.Caption);
            Write(value, 84, BoxText.Value);
        }

        private static readonly System.Collections.Generic.Dictionary<string, Brush> BrushCache = new System.Collections.Generic.Dictionary<string, Brush>();

        private static Brush Cached(string hex)
        {
            lock (BrushCache)
            {
                if (!BrushCache.TryGetValue(hex, out var brush)) BrushCache[hex] = brush = FaultViewModel.Frozen(hex);
                return brush;
            }
        }

        /// <summary>
        /// Where a graph's plot starts and ends. The Y axis and its numbers are on the right, beside the newest reading; with two scales the second one's
        /// numbers take the left.
        /// </summary>
        public static (double X0, double X1) PlotEdges(double left, double width) => (left + 8, left + width - 40);

        /// <summary>Where up the Y axis a number is written, 0 the bottom and 1 the top; a short graph has room for those two only.</summary>
        public static double[] AxisSteps(bool roomy) => roomy ? new[] { 0.0, 0.5, 1.0 } : new[] { 0.0, 1.0 };

        /// <summary>
        /// The tag with a graph's value, right of the axis at the height of its dot, and whether each number of the scale leaves it enough room.
        /// The tag stays inside the box and below the title; its tip stays at the dot.
        /// </summary>
        public static (Rect Tag, bool[] Shown) TagBeside(double x1, double dot, double top, bool roomy, IReadOnlyList<double> numbers)
        {
            double half = roomy ? 8 : 10, middle = Math.Clamp(dot, top + 23 + half, CanvasHeight - 1 - half);
            return (new Rect(x1 + 9, middle - half, 30, half * 2), numbers.Select(y => Math.Abs(y - middle) >= half + (roomy ? 6 : 8)).ToArray());
        }

        /// <summary>The numbers up the Y axis, and between them the reading's value in a tag that moves with the dot.</summary>
        private void ScaleNumbers(DrawingContext dc, IReadOnlyList<(string Text, double Y)> numbers, double x1, double top, bool roomy, Point? head = null, string value = "", Brush? line = null)
        {
            bool[]? shown = null;
            if (head is { } dot && value.Length > 0)
            {
                (var tag, shown) = TagBeside(x1, dot.Y, top, roomy, numbers.Select(n => n.Y).ToList());
                var tip = new StreamGeometry();
                using (var g = tip.Open())
                {
                    g.BeginFigure(new Point(x1 + 4, dot.Y), true, true);
                    g.LineTo(new Point(tag.X + 1, tag.Y + 2), true, false);
                    g.LineTo(new Point(tag.X + 1, tag.Bottom - 2), true, false);
                }
                tip.Freeze();
                dc.DrawGeometry(line, null, tip);
                dc.DrawRoundedRectangle(line, null, tag, 3, 3);
                Text(dc, value, tag.X + tag.Width / 2, tag.Y + tag.Height / 2, roomy ? 13 : 16, TextOn(line!), tag.Width - 3);
            }
            for (int i = 0; i < numbers.Count; i++)
                if (shown == null || shown[i]) Text(dc, numbers[i].Text, x1 + 20, numbers[i].Y, roomy ? 13 : 17, Dim);
        }

        /// <summary>Axes, grid, highest and lowest as dashed lines and the last minute as a line, newest at the right.</summary>
        private void Graph(DrawingContext dc, string name, ReadingTrend trend, double left, double width, double top, bool compact = false, BoxStyle? extras = null)
        {
            var h = trend.History;
            var span = SpanFor(trend.Span);
            bool roomy = ShowsGrid(ActualHeight);
            if (compact)   // beside a reading that already shows the value: just the highest and lowest
                Text(dc, $"max {WithUnit(trend, h.Max)}   min {WithUnit(trend, h.Min)}", left + 8, top + 15, 12, Soft, width - 16, leftAligned: true);
            else
            {
                string extremes = $"  (min: {Number(trend, h.Min)} - max: {Number(trend, h.Max)})";
                Text(dc, $"{name}: {WithUnit(trend, trend.Value)}{extremes}", left + 8, top + 15, 15, Brushes.White, width - 16, leftAligned: true);
            }

            bool timeline = extras is { Timeline: true } && roomy && !compact, strip = extras is { StatsStrip: true } && roomy && !compact;
            var (x0, x1) = PlotEdges(left, width);
            double y0 = top + 29, y1 = roomy ? (timeline ? 84 : 88) : 97;
            if (x1 - x0 < 20 || y1 - y0 < 10) return;
            var (low, high) = ScaleOf(trend);
            double Y(double v) => y1 - (v - low) / (high - low) * (y1 - y0);
            var numbers = new List<(string, double)>();
            foreach (double k in AxisSteps(roomy))
            {
                double v = low + (high - low) * k;
                if (roomy && k > 0 && Grid) dc.DrawLine(new Pen(GridBrush, 1), new Point(x0, Y(v)), new Point(x1, Y(v)));
                numbers.Add((v.ToString(high - low < 2 ? "0.0" : "0", CultureInfo.InvariantCulture), Math.Min(Y(v), CanvasHeight - 12)));   // the bottom number stays inside the box
            }
            if (roomy)
            {
                var gridPen = new Pen(GridBrush, 1);
                if (Grid && Flowing) _movingParts.Add(d => MovingGrid(d, GraphTime.DisplayTime(h, Overlay!.Now()), x0, x1, y0, y1));
                else if (Grid) for (int i = 1; i <= 3; i++)
                {
                    double x = x0 + i * (x1 - x0) / 3;
                    dc.DrawLine(gridPen, new Point(x, y0), new Point(x, y1));
                }
                if (strip) Text(dc, StatsLine(trend, extras!, span), x0, timeline ? 98 : 97, 12, Soft, x1 - x0, leftAligned: true);
                else
                {
                    Text(dc, Ago(span), x0 + 30, timeline ? 98 : 97, 12, Dim);
                    Text(dc, "now", x1 - 14, timeline ? 98 : 97, 12, Dim);
                }
                if (timeline) _movingParts.Add(d => Timeline(d, h, extras!, GraphTime.DisplayTime(h, Overlay!.Now()), span, x0, x1, y1 + 2.5));
            }
            if (extras is { LimitLines: true } && roomy) LimitLines(dc, extras, low, high, x0, x1, y0, y1);
            void Dashed(double v, Brush brush)
            {
                if (!double.IsNaN(v) && v >= low && v <= high) dc.DrawLine(new Pen(brush, 1.2) { DashStyle = new DashStyle(new double[] { 5, 4 }, 0) }, new Point(x0, Y(v)), new Point(x1, Y(v)));
            }
            Dashed(h.Max, HighBrush);
            Dashed(h.Min, LowBrush);
            if (extras is { LimitLines: true } && roomy && h.Samples.Count > 0) LimitsOutOfView(dc, trend, extras, low, high, x0, x1, y0, y1);

            dc.DrawLine(new Pen(AxisY, 1.5), new Point(x1, y0 - 3), new Point(x1, y1));
            dc.DrawLine(new Pen(AxisX, 1.5), new Point(x0, y1), new Point(x1, y1));

            if (h.Samples.Count == 0) { ScaleNumbers(dc, numbers, x1, top, roomy); return; }
            string value = double.IsNaN(trend.Value) ? "" : Number(trend, trend.Value);
            var plot = new RectangleGeometry(PlotClip(x0, x1, y0, y1, Flowing));   // the glide draws a sample or two past the left edge
            plot.Freeze();
            var pen = Fixed(new Pen(trend.Line, 2));
            var second = trend.Secondary;
            var secondPen = second == null ? null : Fixed(new Pen(second.Line, 1.3) { DashStyle = new DashStyle(new double[] { 3, 3 }, 0) });
            _movingParts.Add(d =>
            {
                var now = GraphTime.DisplayTime(h, Overlay!.Now());
                d.PushClip(plot);
                if (second != null && second.History.Samples.Count > 0)
                    d.DrawGeometry(null, secondPen, Trace(second.History, now, span, x0, x1, Y).Line);
                var (line, head) = Trace(h, now, span, x0, x1, Y);
                Stroke(d, Look, line, pen);
                d.Pop();
                Head(d, head, pen.Brush);
                ScaleNumbers(d, numbers, x1, top, roomy, head, value, pen.Brush);
            });
        }

        private bool Flowing => Overlay!.FlowingGraphs;

        private bool Grid => Overlay!.GraphGrid;

        private TimeSpan SpanFor(TimeSpan own) => Flowing ? FlowingGraph.Window : own;

        /// <summary>A reading's line as it stands at <paramref name="now"/>, and the point at its newest end (null when there is none to mark).</summary>
        private (StreamGeometry Line, Point? Head) Trace(ReadingHistory history, TimeSpan now, TimeSpan span, double x0, double x1, Func<double, double> y)
        {
            if (Flowing)
            {
                // the curve runs through every reading and is clipped to the plot, so its shape does not change as it reaches an edge
                var points = Points(history.Samples, now, span, x0, x1, y);
                double? end = FlowingGraph.ValueAt(points, x1);
                return (Curve(points), end is { } e ? new Point(x1, e) : null);
            }
            var shown = GraphTime.Visible(history, now, span);
            Point? head = shown.Count > 0 && !double.IsNaN(shown[^1].Value) ? XOf(shown[^1].At, now, span, x0, x1, shown[^1].Value, y) : null;
            return (PolyLine(shown, now, span, x0, x1, y), head);
        }

        /// <summary>
        /// What a graph's lines are cut to. A flowing line runs on past now to the readings not reached yet, so it is cut exactly at the Y axis;
        /// a steady one ends at now by itself and keeps a little room there.
        /// </summary>
        public static Rect PlotClip(double x0, double x1, double y0, double y1, bool flowing) =>
            new Rect(x0, y0 - 2, x1 - x0 + (flowing ? 0 : 4), y1 - y0 + 4);

        /// <summary>The dot on the newest end of a line; drawn outside the clip, so the axis does not cut it in half.</summary>
        private static void Head(DrawingContext d, Point? head, Brush line)
        {
            if (head is { } p) d.DrawEllipse(line, null, p, 3, 3);
        }

        /// <summary>The upright grid lines of a flowing graph, which move and bunch up as the readings do.</summary>
        private void MovingGrid(DrawingContext d, TimeSpan now, double x0, double x1, double y0, double y1)
        {
            double seconds = now.TotalSeconds, window = FlowingGraph.Window.TotalSeconds;
            for (double at = Math.Floor(seconds / FlowingGraph.GridSeconds) * FlowingGraph.GridSeconds; at > seconds - window; at -= FlowingGraph.GridSeconds)
            {
                double x = x1 - FlowingGraph.Position((seconds - at) / window) * (x1 - x0);
                d.DrawLine(GridPen, new Point(x, y0), new Point(x, y1));
            }
        }

        private List<Point> Points(IReadOnlyList<(TimeSpan At, double Value)> samples, TimeSpan now, TimeSpan span, double x0, double x1, Func<double, double> y)
        {
            var points = new List<Point>(samples.Count);
            foreach (var (at, v) in samples) points.Add(XOf(at, now, span, x0, x1, v, value => double.IsNaN(value) ? double.NaN : y(value)));
            return points;
        }

        /// <summary>The smooth line through these points; with a <paramref name="floor"/>, the area under it.</summary>
        private static StreamGeometry Curve(IReadOnlyList<Point> points, double? floor = null)
        {
            var curve = new StreamGeometry();
            using (var g = curve.Open())
            {
                Point? end = null;
                void Close() { if (floor is { } f && end is { } e) g.LineTo(new Point(e.X, f), false, false); }
                foreach (var (from, c1, c2, to) in FlowingGraph.Pieces(points))
                {
                    if (end != from)
                    {
                        Close();
                        g.BeginFigure(floor is { } f ? new Point(from.X, f) : from, floor != null, floor != null);
                        if (floor != null) g.LineTo(from, false, false);
                    }
                    g.BezierTo(c1, c2, to, floor == null, true);
                    end = to;
                }
                Close();
            }
            curve.Freeze();
            return curve;
        }

        /// <summary>Where a sample sits on a graph that shows the minute ending at <paramref name="now"/>.</summary>
        private Point XOf(TimeSpan at, TimeSpan now, TimeSpan span, double x0, double x1, double value, Func<double, double> y)
        {
            double age = (now - at).TotalSeconds / span.TotalSeconds;
            return new Point(x1 - (Flowing ? FlowingGraph.Position(age) : age) * (x1 - x0), y(value));
        }

        /// <summary>The axis label for the left edge of a graph that covers <paramref name="span"/>.</summary>
        private static string Ago(TimeSpan span) => span >= ReadingHistory.Window ? "1 min ago" : $"{span.TotalSeconds:0} s ago";

        /// <summary>The line through these points over the last minute, ending at <paramref name="now"/>; a gap in the readings breaks the line.</summary>
        private StreamGeometry PolyLine(IReadOnlyList<(TimeSpan At, double Value)> points, TimeSpan now, TimeSpan span, double x0, double x1, Func<double, double> y)
        {
            var line = new StreamGeometry();
            using (var g = line.Open())
            {
                bool drawing = false;
                foreach (var (at, v) in points)
                {
                    if (double.IsNaN(v)) { drawing = false; continue; }
                    var p = XOf(at, now, span, x0, x1, v, y);
                    if (drawing) g.LineTo(p, true, true); else g.BeginFigure(p, false, false);
                    drawing = true;
                }
            }
            line.Freeze();
            return line;
        }

        /// <summary>One vertical scale that holds every one of these readings (the union of their own scales); zero to one for none.</summary>
        public static (double Low, double High) SharedScale(IEnumerable<ReadingTrend> trends)
        {
            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            foreach (var trend in trends)
            {
                var (l, h) = ScaleOf(trend);
                low = Math.Min(low, l); high = Math.Max(high, h);
            }
            return double.IsInfinity(low) ? (0, 1) : (low, high);
        }

        /// <summary>The faint filled graph drawn behind or beside a number, flowing when the graphs flow.</summary>
        private void Backdrop(DrawingContext dc, ReadingTrend trend, Brush brush, Rect plot, Rect clip)
        {
            var h = trend.History;
            var (low, high) = ScaleOf(trend);
            double x0 = plot.X, x1 = plot.Right, y0 = plot.Y, y1 = plot.Bottom;
            double Y(double v) => y1 - (v - low) / (high - low) * (y1 - y0);
            var span = SpanFor(trend.Span);
            var now = GraphTime.DisplayTime(h, Overlay!.Now());
            var shown = GraphTime.Visible(h, now, span);
            if (shown.Count > 1)
            {
                dc.PushClip(new RectangleGeometry(clip));
                var area = new StreamGeometry();
                using (var g = area.Open())
                {
                    bool open = false;
                    TimeSpan lastAt = default;
                    foreach (var (at, v) in shown)
                    {
                        if (double.IsNaN(v))
                        {
                            if (open) { g.LineTo(new Point(XOf(lastAt, now, span, x0, x1, 0, _ => 0).X, y1), false, false); open = false; }
                            continue;
                        }
                        var p = XOf(at, now, span, x0, x1, v, Y);
                        if (!open) { g.BeginFigure(new Point(p.X, y1), true, true); g.LineTo(p, false, false); open = true; }
                        else g.LineTo(p, false, false);
                        lastAt = at;
                    }
                    if (open) g.LineTo(new Point(XOf(lastAt, now, span, x0, x1, 0, _ => 0).X, y1), false, false);
                }
                var points = Flowing ? Points(h.Samples, now, span, x0, x1, Y) : null;
                if (points != null) area = Curve(points, y1);
                dc.PushOpacity(0.18);
                dc.DrawGeometry(brush, null, area);
                dc.Pop();
                dc.PushOpacity(0.55);
                Stroke(dc, Look, points != null ? Curve(points) : PolyLine(shown, now, span, x0, x1, Y), new Pen(brush, 2));
                dc.Pop();
                dc.Pop();
            }
        }

        /// <summary>One big number for a Large box, readable from across the room: a faint graph of the last minute behind it, the title above and highest and lowest below.</summary>
        private void Headline(DrawingContext dc, TileViewModel t, ReadingTrend trend, double width, double top)
        {
            Backdrop(dc, trend, trend.Line, new Rect(0, top + 26, width, CanvasHeight - 6 - top - 26), new Rect(0, top, width, CanvasHeight - top));
            var h = trend.History;
            Text(dc, Title(t), width / 2, top + 15, BoxText.Title, Soft, width - 24);
            Text(dc, WithUnit(trend, trend.Value), width / 2, top + 58, 46, Brushes.White, width - 24);
            Text(dc, $"highest {WithUnit(trend, h.Max)}   \u00B7   lowest {WithUnit(trend, h.Min)}", width / 2, CanvasHeight - 14, 13, Soft, width - 24);
        }

        /// <summary>All six pin currents as six lines; the pin carrying clearly more than the rest is drawn thicker and named under the graph.</summary>
        private void PinLines(DrawingContext dc, double width, double top, double left, double graphWidth)
        {
            var trends = Overlay!.PinTrends;
            var drift = PinDrift.Of(trends.Select(t => t.Value).ToArray());
            var chosen = trends.Select((t, i) => (Name: Overlay.Tiles[i].PinLabel, Trend: t)).ToList();
            string? note = drift is { } d ? $"{Overlay.Tiles[d.Index].PinLabel} drifting: {d.Amps.ToString("0.0", CultureInfo.InvariantCulture)} A" : null;
            dc.PushTransform(new TranslateTransform(left, 0));
            Lines(dc, graphWidth, top, chosen, i => drift?.Index == i ? 3.6 : 1.8, note, drift is { } n ? trends[n.Index].Line : null, left);
            dc.Pop();
        }

        /// <summary>One entry of the pin graph's legend: shorter where it has less room, rather than too small to read.</summary>
        public static string LegendText(int index, string name, string value, string unit, double slot) =>
            slot >= 90 ? $"{name}: {value} {unit}" : slot >= 50 ? $"{index + 1}: {value}" : $"{index + 1}";

        /// <summary>The graph behind Pin lines: a legend of dot, name and live value, then one line per reading drawn over the last minute.</summary>
        private void Lines(DrawingContext dc, double width, double top, List<(string Name, ReadingTrend Trend)> chosen, Func<int, double> thickness, string? note, Brush? noteBrush, double left)
        {
            bool roomy = ShowsGrid(ActualHeight);
            double slot = (width - 16) / Math.Max(1, chosen.Count);
            for (int i = 0; i < chosen.Count; i++)
            {
                var (name, trend) = chosen[i];
                double x = 8 + i * slot;
                dc.DrawEllipse(trend.Line, null, new Point(x + 5, top + 15), 4, 4);
                string shown = LegendText(i, name, Number(trend, trend.Value), trend.Unit, slot);
                double start = slot < 30 ? 10 : 14, room = slot - (slot < 30 ? 11 : 20);      // a narrow slot gives its margins to the number
                if (room >= 6) Text(dc, shown, x + start, top + 15, 14, trend.Line, room, leftAligned: true);
            }

            var (x0, x1) = PlotEdges(0, width);
            double y0 = top + 29, y1 = roomy ? 88 : 97;
            if (x1 - x0 < 20 || y1 - y0 < 10) return;
            var withSpan = SpanFor(chosen.Where(c => c.Trend.History.Samples.Count > 0).Select(c => c.Trend.Span).DefaultIfEmpty(TimeSpan.FromSeconds(15)).Max());
            var (low, high) = SharedScale(chosen.Select(c => c.Trend));
            double Y(double v) => y1 - (v - low) / (high - low) * (y1 - y0);
            foreach (double k in AxisSteps(roomy))
            {
                double v = low + (high - low) * k, y = Y(v);
                if (roomy && k > 0 && Grid) dc.DrawLine(new Pen(GridBrush, 1), new Point(x0, y), new Point(x1, y));
                Text(dc, v.ToString(high - low < 2 ? "0.0" : "0", CultureInfo.InvariantCulture), x1 + 20, Math.Min(y, CanvasHeight - 12), roomy ? 13 : 17, Dim);
            }
            if (roomy)
            {
                var gridPen = new Pen(GridBrush, 1);
                if (Grid && !Flowing) for (int i = 1; i <= 3; i++) dc.DrawLine(gridPen, new Point(x0 + i * (x1 - x0) / 3, y0), new Point(x0 + i * (x1 - x0) / 3, y1));
                if (note == null || width >= CompactBelow)          // a narrow graph has room for the note or the times, not both
                {
                    Text(dc, Ago(withSpan), x0 + 30, 97, 12, Dim);
                    Text(dc, "now", x1 - 14, 97, 12, Dim);
                }
            }
            dc.DrawLine(new Pen(AxisY, 1.5), new Point(x1, y0 - 3), new Point(x1, y1));
            dc.DrawLine(new Pen(AxisX, 1.5), new Point(x0, y1), new Point(x1, y1));
            var lines = chosen.Select((c, i) => (c.Trend.History, Pen: Fixed(new Pen(c.Trend.Line, thickness(i))))).Where(l => l.History.Samples.Count > 0).ToList();
            if (lines.Count > 0)
            {
                var span = withSpan;                                                // the slowest reading decides how much time the graph covers
                var plot = new RectangleGeometry(PlotClip(x0, x1, y0, y1, Flowing));
                plot.Freeze();
                _movingParts.Add(d =>
                {
                    var clock = Overlay!.Now();
                    var now = lines.Min(l => GraphTime.DisplayTime(l.History, clock));   // the slowest reading sets the pace, so none runs out of data
                    d.PushTransform(new TranslateTransform(left, 0));
                    if (Grid && Flowing && roomy) MovingGrid(d, now, x0, x1, y0, y1);
                    d.PushClip(plot);
                    var heads = new List<(Point? At, Brush Line)>();
                    foreach (var (history, pen) in lines)
                    {
                        var (line, head) = Trace(history, now, span, x0, x1, Y);
                        Stroke(d, Look, line, pen);
                        heads.Add((head, pen.Brush));
                    }
                    d.Pop();
                    foreach (var (at, brush) in heads) Head(d, at, brush);
                    d.Pop();
                });
            }
            if (note != null) Text(dc, note, (x0 + x1) / 2, roomy ? 95 : 100, 12, noteBrush ?? Brushes.White);
        }

        /// <summary>Warning and Critical as dashed lines in their colours, with the zone beyond each tinted; only levels that are switched on and fall inside the graph's scale.</summary>
        private static void LimitLines(DrawingContext dc, BoxStyle style, double low, double high, double x0, double x1, double y0, double y1)
        {
            double Y(double v) => y1 - (v - low) / (high - low) * (y1 - y0);
            foreach (var rule in new[] { style.Warning, style.Critical })
            {
                if (!rule.On || rule.Limit < low || rule.Limit > high) continue;
                var brush = FaultViewModel.Frozen(rule.Color);
                double y = Y(rule.Limit);
                dc.PushOpacity(0.14);
                dc.DrawRectangle(brush, null, style.HigherIsWorse ? new Rect(x0, y0, x1 - x0, Math.Max(0, y - y0)) : new Rect(x0, y, x1 - x0, Math.Max(0, y1 - y)));
                dc.Pop();
                dc.DrawLine(new Pen(brush, 1.2) { DashStyle = new DashStyle(new double[] { 5, 4 }, 0) }, new Point(x0, y), new Point(x1, y));
            }
        }

        /// <summary>The words for the limits a graph's scale leaves out, above it and below it; without the level's name where there is little room.</summary>
        public static ((string Text, string Colour)[] Above, (string Text, string Colour)[] Below) OutOfView(BoxStyle style, double low, double high, Func<double, string> write, bool named)
        {
            var on = new[] { ("Warning ", style.Warning), ("Critical ", style.Critical) }.Where(l => l.Item2.On).ToArray();
            (string, string) Words(string arrow, (string Name, LevelRule Rule) l) => ($"{arrow} {(named ? l.Name : "")}{write(l.Rule.Limit)}", l.Rule.Color);
            return (on.Where(l => l.Item2.Limit > high).Select(l => Words("\u25B2", l)).ToArray(), on.Where(l => l.Item2.Limit < low).Select(l => Words("\u25BC", l)).ToArray());
        }

        /// <summary>A small marker at the top or bottom edge for each limit out of the graph's view: its line cannot be drawn there, and the switch would seem to do nothing.</summary>
        private void LimitsOutOfView(DrawingContext dc, ReadingTrend trend, BoxStyle style, double low, double high, double x0, double x1, double y0, double y1)
        {
            var (above, below) = OutOfView(style, low, high, v => WithUnit(trend, v), named: x1 - x0 >= 300);
            foreach (var (words, y) in new[] { (above, y0 + 6), (below, y1 - 8) })
            {
                double x = x0 + 4;
                foreach (var (text, colour) in words)
                {
                    double width = BarLayout.Measure(text, 11) + 10;
                    if (x + width > x1) break;
                    dc.DrawRoundedRectangle(MarkerBack, null, new Rect(x, y - 7, width, 14), 4, 4);
                    Text(dc, text, x + 5, y, 11, Cached(colour), width, leftAligned: true);
                    x += width + 4;
                }
            }
        }

        private static readonly Brush MarkerBack = FaultViewModel.Frozen("#B00B131B");

        /// <summary>A thin band under the graph: the level of each stretch of the last minute, in the box's colours.</summary>
        private void Timeline(DrawingContext dc, ReadingHistory history, BoxStyle style, TimeSpan now, TimeSpan span, double x0, double x1, double y)
        {
            foreach (var (from, to, level) in GraphTime.Bands(history, style, now, span))
            {
                // the band under a flowing graph is stretched the same way as the line above it
                double a = Flowing ? 1 - FlowingGraph.Position(1 - from) : from, b = Flowing ? 1 - FlowingGraph.Position(1 - to) : to;
                dc.DrawRectangle(Cached(BoxStyles.ColorFor(style, level)), null, new Rect(x0 + a * (x1 - x0), y, Math.Max(0.5, (b - a) * (x1 - x0)), 4));
            }
        }

        /// <summary>"now 52.1 · avg 50.4 · high 58.0 · low 45.2", and the seconds over Warning when that level is on.</summary>
        private string StatsLine(ReadingTrend trend, BoxStyle style, TimeSpan span)
        {
            var (average, over) = GraphStats.Of(trend.History, style, span);
            string text = $"now {WithUnit(trend, trend.Value)} \u00B7 avg {WithUnit(trend, average)} \u00B7 high {WithUnit(trend, trend.History.Max)} \u00B7 low {WithUnit(trend, trend.History.Min)}";
            if (style.Warning.On) text += $" \u00B7 {over:0} s {(style.HigherIsWorse ? "over" : "under")} {WithUnit(trend, style.Warning.Limit)}";
            return text;
        }

        private static Brush PinBrush(TileViewModel pin) => pin.Accent ?? Blue;

        private void PinsBars(DrawingContext dc, double width, double top)
        {
            var pins = Overlay!.Tiles;
            double x0 = width / 2 - 55, barTop = top + 26, barHeight = Math.Max(8, 72 - barTop);
            Text(dc, "Pins", width / 2, top + 13, BoxText.Title, Brushes.White);
            int worst = -1;
            for (int i = 0; i < pins.Count; i++)
            {
                double x = x0 + i * 19, fill = barHeight * Math.Clamp(pins[i].Fill, 0, 1);
                dc.DrawRoundedRectangle(OffBrush, null, new Rect(x, barTop, 13, barHeight), 2, 2);
                Lit(dc, Look, PinBrush(pins[i]), new Rect(x, barTop + barHeight - fill, 13, fill), 2);
                Text(dc, (i + 1).ToString(CultureInfo.InvariantCulture), x + 6.5, 80, 10, Dim);
                if (!double.IsNaN(pins[i].Value) && (worst < 0 || pins[i].Value > pins[worst].Value)) worst = i;
            }
            if (worst < 0) { Text(dc, "Max \u2014", width / 2, 95, 15, Brushes.White); return; }
            var color = pins[worst].Level == BoxLevel.Normal ? Brushes.White : PinBrush(pins[worst]);
            Text(dc, $"Max {pins[worst].ValueText} \u00B7 {pins[worst].PinLabel}", width / 2, 95, 15, color, width - 8);
        }

        /// <summary>Text centred on (x, y), or starting at x when <paramref name="leftAligned"/>; shrunk to fit <paramref name="maxWidth"/>.</summary>
        private void Text(DrawingContext dc, string text, double x, double y, double size, Brush brush, double maxWidth = 0, bool leftAligned = false, bool rightAligned = false)
        {
            if (string.IsNullOrEmpty(text) || size <= 0) return;
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var key = (text, size, brush, dpi, maxWidth);
            if (!_textCache.TryGetValue(key, out var f))
            {
                f = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, brush, dpi);
                if (maxWidth > 0 && f.Width > maxWidth) f.SetFontSize(size * maxWidth / f.Width);
                if (_textCache.Count >= 600) _textCache.Clear();   // values change as readings move; start again rather than grow
                _textCache[key] = f;
            }
            dc.DrawText(f, new Point(leftAligned ? x : rightAligned ? x - f.Width : x - f.Width / 2, y - f.Height / 2));
        }

        /// <summary>Laying text out is the costly part of a redraw, and a graph redraws every display frame while most of its labels never change, so each laid-out label is kept.</summary>
        private readonly Dictionary<(string, double, Brush, double, double), FormattedText> _textCache = new();
    }
}
