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
    /// Paints the medium and large box designs and the pin layouts. Everything is laid out in a canvas 104 units high whose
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
        public static readonly DependencyProperty DesignProperty = Register(nameof(Design), BoxDesign.Standard);

        /// <summary>The two halves of a Medium design change sides.</summary>
        public static readonly DependencyProperty SwappedProperty = Register(nameof(Swapped), false);
        public bool Swapped { get => (bool)GetValue(SwappedProperty); set => SetValue(SwappedProperty, value); }

        /// <summary>Changes on every glide frame; only a box that shows a graph follows it, and of that box only the moving lines are drawn again.</summary>
        public static readonly DependencyProperty GlideRevisionProperty = DependencyProperty.Register(
            nameof(GlideRevision), typeof(int), typeof(BoxArt), new PropertyMetadata(0, (d, _) => { if (d is BoxArt art && art.RedrawsOnGlide) art.DrawGraphs(); }));

        /// <summary>Changes when only the FPS readings did, which is more often than the others; the other boxes stand still.</summary>
        public static readonly DependencyProperty FpsRevisionProperty = DependencyProperty.Register(
            nameof(FpsRevision), typeof(int), typeof(BoxArt), new PropertyMetadata(0, (d, _) => { if (d is BoxArt { Box: { } box } art && OverlayViewModel.IsFps(box.Id)) art.Repaint(); }));
        public int FpsRevision { get => (int)GetValue(FpsRevisionProperty); set => SetValue(FpsRevisionProperty, value); }

        public int GlideRevision { get => (int)GetValue(GlideRevisionProperty); set => SetValue(GlideRevisionProperty, value); }

        /// <summary>True when this box's design draws a graph, whose lines move on every glide frame.</summary>
        public bool RedrawsOnGlide => BoxDesigns.ShowsGraph(Design);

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
        private void DrawGraphs() => DrawLayer(_moving, _movingParts);

        private void DrawMeters() => DrawLayer(_meters, _meterParts);

        private void DrawLayer(DrawingVisual layer, List<Action<DrawingContext>> parts)
        {
            using var dc = layer.RenderOpen();
            if (parts.Count == 0 || Box == null || Overlay == null || ActualHeight <= 0) return;
            double scale = ActualHeight / CanvasHeight, opacity = (Box.Tile ?? Overlay.Tiles[0]).ContentOpacity;
            dc.PushTransform(new ScaleTransform(scale, scale));      // no rounded corners to cut here: every line keeps inside its graph
            if (opacity < 1) dc.PushOpacity(opacity);
            foreach (var part in parts) part(dc);
            if (opacity < 1) dc.Pop();
            dc.Pop();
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
            : v.ToString(unit == "MHz" || unit == "MT/s" || unit == "%" || unit == "FPS" ? "0" : "0." + new string('0', unit == "V" ? 3 : decimals), CultureInfo.InvariantCulture);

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
            _painted = Stands && Box != null && Overlay != null ? Showing() : "";
            Paint(dc);
            DrawMeters();
            DrawGraphs();
        }

        private void Paint(DrawingContext dc)
        {
            if (Box == null || Overlay == null || ActualWidth <= 0 || ActualHeight <= 0) return;
            var tile = Box.Tile ?? Overlay.Tiles[0];                 // the pin block follows the pin boxes' opacity
            double width = Begin(dc);
            dc.PushOpacity(tile.BoxOpacity);
            dc.DrawRectangle(BoxBrush, null, new Rect(0, 0, width, CanvasHeight));
            dc.Pop();
            dc.PushOpacity(tile.ContentOpacity);
            const double top = 0;
            switch (Design)
            {
                case >= BoxDesign.MFill: PaintMedium(dc, width); break;
                case >= BoxDesign.SFill: PaintPanel(Design, 0, width, width); break;
                case BoxDesign.PinsBars: PinsBars(dc, width, top); break;
                case BoxDesign.PinLines: PinLines(dc, width, top, 0, width); break;
                case BoxDesign.PinBarsGraphRight:
                {
                    double panel = PanelWidth(true, width);
                    PinsBars(dc, panel, top);
                    PinLines(dc, width, top, panel, width - panel);
                    break;
                }
                case BoxDesign.PinBarsGraphLeft:
                {
                    double panel = PanelWidth(true, width), graph = width - panel;
                    PinLines(dc, width, top, 0, graph);
                    dc.PushTransform(new TranslateTransform(graph, 0));
                    PinsBars(dc, panel, top);
                    dc.Pop();
                    break;
                }
                case BoxDesign.PinsColumns: PinsColumns(dc, width, top); break;
                case BoxDesign.PinsVolts: PinsVolts(dc, width, top); break;
                default:
                    if (Box.Tile is { Trend: { } trend } t) Reading(dc, t, trend, width, top);
                    break;
            }
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        private void Reading(DrawingContext dc, TileViewModel t, ReadingTrend trend, double width, double top)
        {
            // The graph extras (limit lines, stats strip, status timeline) belong to Large boxes only.
            // the bar-and-graph designs of a Medium box are the Large box's half graph, so they are drawn the Large way
            bool large = (Box != null && Box.Shown >= ComponentCatalog.Columns) || Design is BoxDesign.BarGraphRight or BoxDesign.BarGraphLeft;
            var extras = large && BoxStyles.HasGraph(Box!.Id) ? Overlay!.StyleOf(Box.Id) : null;
            switch (Design)
            {
                case BoxDesign.HighLow:
                {
                    double panel = PanelWidth(large, width);
                    Half(dc, t, panel, top);
                    Extremes(dc, trend, panel + (width - panel) / 2, top);
                    break;
                }
                case BoxDesign.Gap:
                    Half(dc, t, width / 2, top);
                    var gap = Overlay!.HotSpotGap;
                    Text(dc, "OVER GPU CORE", width * 0.75, top + 16, 12, Dim);
                    Text(dc, Signed(gap.Samples.Count > 0 ? gap.Samples[^1].Value : double.NaN), width * 0.75, top + 48, BoxText.Value, Brushes.White, width / 2 - 8);
                    Text(dc, "highest " + Signed(gap.Max), width * 0.75, 86, 13, Soft);
                    break;
                case BoxDesign.Graph:
                    Graph(dc, Title(t), trend, 0, width, top, extras: extras);
                    break;
                case BoxDesign.Solid:
                    Half(dc, t, width, top);
                    break;
                case BoxDesign.VuValue:
                    Text(dc, Title(t), width / 2, top + 16, BoxText.Title, Brushes.White, width - 8);
                    Text(dc, t.ValueText, width / 2, top + 46, BoxText.Value, Brushes.White, width - 8);
                    Bars(dc, trend, 16, 68, width - 32, 26);
                    break;
                case BoxDesign.DialPeak:
                    Dial(dc, t, trend, Math.Min(85, width / 2), top);
                    Peak(dc, trend, width * 0.72, top);
                    break;
                case BoxDesign.VuPeak:
                    VuSmall(dc, t, trend, width * 0.6, top);
                    Peak(dc, trend, width * 0.82, top);
                    break;
                case BoxDesign.DialGraph:
                    Dial(dc, t, trend, 85, top);
                    Graph(dc, t.PinLabel, trend, 170, width - 170, top, compact: width - 170 < CompactBelow, extras: extras);
                    break;
                case BoxDesign.GraphDial:
                    Graph(dc, t.PinLabel, trend, 0, width - 170, top, compact: width - 170 < CompactBelow, extras: extras);
                    Dial(dc, t, trend, width - 85, top);
                    break;
                case BoxDesign.Headline:
                    Headline(dc, t, trend, width, top);
                    break;
                case BoxDesign.HalfGraphRight:
                case BoxDesign.BarGraphRight:
                {
                    double panel = PanelWidth(large, width), graph = width - panel;
                    Half(dc, t, panel, top);
                    Graph(dc, large ? t.PinLabel : "", trend, panel, graph, top, compact: !large || graph < CompactBelow, extras: extras);
                    break;
                }
                case BoxDesign.HalfGraphLeft:
                case BoxDesign.BarGraphLeft:
                {
                    double panel = PanelWidth(large, width), graph = width - panel;
                    Graph(dc, large ? t.PinLabel : "", trend, 0, graph, top, compact: !large || graph < CompactBelow, extras: extras);
                    Half(dc, t, panel, top, graph);
                    break;
                }
                case BoxDesign.VuGraph:
                {
                    double meter = VuWidth(width);
                    VuSmall(dc, t, trend, meter, top);
                    Graph(dc, t.PinLabel, trend, meter + 6, width - meter - 6, top, compact: width - meter - 6 < CompactBelow, extras: extras);
                    break;
                }
                case BoxDesign.GraphVu:
                {
                    double meter = VuWidth(width);
                    Graph(dc, t.PinLabel, trend, 0, width - meter - 6, top, compact: width - meter - 6 < CompactBelow, extras: extras);
                    VuSmall(dc, t, trend, meter, top, width - meter);
                    break;
                }
            }
        }

        /// <summary>
        /// Width of the panel (title, value, fill bar) beside a graph. A medium box splits in half; a Large box keeps the panel narrow, as the clocks' dial and
        /// VU meter are, so the graph gets the room.
        /// </summary>
        public static double PanelWidth(bool large, double boxWidth) => large ? Math.Min(170, boxWidth / 2) : boxWidth / 2;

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
            dc.DrawRectangle(t.Accent, null, new Rect(x, CanvasHeight - fill, width, fill));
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

        private void Extremes(DrawingContext dc, ReadingTrend trend, double x, double top)
        {
            double step = (CanvasHeight - top) / 4;
            Text(dc, "HIGHEST", x, top + step * 0.6, BoxText.Caption, Dim);
            Text(dc, WithUnit(trend, trend.History.Max), x, top + step * 1.45, Second, Brushes.White);
            Text(dc, "LOWEST", x, top + step * 2.5, BoxText.Caption, Dim);
            Text(dc, WithUnit(trend, trend.History.Min), x, top + step * 3.35, Second, Brushes.White);
        }

        private void Peak(DrawingContext dc, ReadingTrend trend, double x, double top)
        {
            Text(dc, "HIGHEST", x, top + (CanvasHeight - top) * 0.35, BoxText.Caption, Dim);
            Text(dc, WithUnit(trend, trend.History.Max), x, top + (CanvasHeight - top) * 0.65, Second, Brushes.White);
        }

        /// <summary>
        /// Where a meter's yellow and red segments start: the Warning and Critical limits that are switched on, measured from the bottom of the meter, with
        /// <c>+infinity</c> for a level that is off (no zone). Meters fill upwards, so a lower-is-worse box (FPS, voltage) has no zones.
        /// </summary>
        public static (double YellowFraction, double RedAbove) MeterZones(BoxStyle style, double meterLow, double meterHigh)
        {
            double span = meterHigh - meterLow;
            if (span <= 0 || !style.HigherIsWorse) return (double.PositiveInfinity, double.PositiveInfinity);
            return (style.Warning.On ? (style.Warning.Limit - meterLow) / span : double.PositiveInfinity,
                    style.Critical.On ? style.Critical.Limit - meterLow : double.PositiveInfinity);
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

        private Brush SegmentBrush(ReadingTrend trend, int index, int count)
        {
            double span = trend.MeterHigh - trend.MeterLow;
            double value = double.IsNaN(trend.Value) ? double.NaN : trend.Value - trend.MeterLow;
            double redAbove, yellowFraction;
            Brush warning, critical;
            if (Box?.Tile is ClockTileViewModel clock)          // a clock's zones are kept on the box and already in the clock's own units
            {
                redAbove = clock.RedAbove;
                yellowFraction = span > 0 ? clock.YellowAbove / span : SegmentMeter.DefaultYellowFraction;
                warning = clock.WarningBrush; critical = clock.CriticalBrush;
            }
            else
            {
                var style = Box != null && Overlay != null ? Overlay.StyleOf(Box.Id) : null;
                (yellowFraction, redAbove) = style == null ? (double.PositiveInfinity, double.PositiveInfinity) : MeterZones(style, trend.MeterLow, trend.MeterHigh);
                warning = style == null ? Yellow : Cached(style.Warning.Color);
                critical = style == null ? Red : Cached(style.Critical.Color);
            }
            return SegmentMeter.Segment(index, value, span, redAbove, count, yellowFraction) switch
            {
                SegmentState.Lit => trend.Line,
                SegmentState.Yellow => warning,
                SegmentState.Red => critical,
                _ => OffBrush,
            };
        }

        private void Bars(DrawingContext dc, ReadingTrend trend, double x, double y, double width, double height)
        {
            int count = width > 400 ? 60 : 22;
            double pitch = width / count;
            for (int i = 0; i < count; i++)
                dc.DrawRoundedRectangle(SegmentBrush(trend, i, count), null, new Rect(x + i * pitch, y, Math.Max(1, pitch - 2.5), height), 1.5, 1.5);
        }

        /// <summary>The VU meter beside a graph is at most 200 wide, and shrinks in a narrow box so the graph keeps some room.</summary>
        private static double VuWidth(double boxWidth) => Math.Min(200, boxWidth * 0.42);

        /// <summary>Title, value and segment bar in a column <paramref name="width"/> wide that starts at <paramref name="x"/>.</summary>
        private void VuSmall(DrawingContext dc, TileViewModel t, ReadingTrend trend, double width, double top, double x = 0)
        {
            bool named = !string.IsNullOrEmpty(t.SubText);              // the chip's name goes under the title, squeezing the value a little
            Text(dc, t.PinLabel, x + width / 2, top + (named ? 12 : 16), BoxText.Title, Brushes.White, width - 8);
            if (named) Text(dc, t.SubText, x + width / 2, top + 28, BoxText.Caption, Dim, width - 8);
            Text(dc, WithUnit(trend, trend.Value), x + width / 2, top + (named ? 50 : 48), BoxText.Value, Brushes.White, width - 8);
            Bars(dc, trend, x + 10, 68, width - 20, 28);
        }

        private void Dial(DrawingContext dc, TileViewModel t, ReadingTrend trend, double cx, double top)
        {
            bool named = !string.IsNullOrEmpty(t.SubText);              // the chip's name goes under the title, above the dial
            double fits = Math.Min(85, cx) * 2 - 8;
            Text(dc, t.PinLabel, cx, top + (named ? 10 : 12), BoxText.Title, Brushes.White, fits);
            if (named) Text(dc, t.SubText, cx, top + 25, BoxText.Caption, Dim, fits);
            double room = named ? 8 : 0;                                  // the caption pushes the dial down a little
            double radius = (CanvasHeight - top - 36 - room) / 1.5, cy = top + 30 + room + radius;
            const int count = ShiftLightArc.Segments;
            Point At(double degrees)
            {
                double a = (degrees - 90) * Math.PI / 180;
                return new Point(cx + radius * Math.Cos(a), cy + radius * Math.Sin(a));
            }
            for (int i = 0; i < count; i++)
            {
                double from = -120 + i * 10 + 1.5;
                var arc = new StreamGeometry();
                using (var g = arc.Open())
                {
                    g.BeginFigure(At(from), false, false);
                    g.ArcTo(At(from + 7), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
                }
                dc.DrawGeometry(null, new Pen(SegmentBrush(trend, i, count), radius / 4.5), arc);
            }
            Text(dc, Number(trend, trend.Value), cx, cy, radius * 0.5, Brushes.White);
            Text(dc, trend.Unit, cx, cy + radius * 0.4, radius * 0.24, Soft);
        }

        /// <summary>
        /// Where a graph's plot starts and ends. The Y axis and its numbers are on the right, beside the newest reading; with two scales the second one's
        /// numbers take the left.
        /// </summary>
        public static (double X0, double X1) PlotEdges(double left, double width) => (left + 8, left + width - 40);

        /// <summary>Where up the Y axis a number is written, 0 the bottom and 1 the top; a short graph has room for those two only.</summary>
        public static double[] AxisSteps(bool roomy) => roomy ? new[] { 0.0, 0.5, 1.0 } : new[] { 0.0, 1.0 };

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
            foreach (double k in AxisSteps(roomy))
            {
                double v = low + (high - low) * k;
                if (roomy && k > 0 && Grid) dc.DrawLine(new Pen(GridBrush, 1), new Point(x0, Y(v)), new Point(x1, Y(v)));
                Text(dc, v.ToString(high - low < 2 ? "0.0" : "0", CultureInfo.InvariantCulture), x1 + 20, Math.Min(Y(v), CanvasHeight - 12), roomy ? 13 : 17, Dim);   // the bottom number stays inside the box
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

            dc.DrawLine(new Pen(AxisY, 1.5), new Point(x1, y0 - 3), new Point(x1, y1));
            dc.DrawLine(new Pen(AxisX, 1.5), new Point(x0, y1), new Point(x1, y1));

            if (h.Samples.Count == 0) return;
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
                d.DrawGeometry(null, pen, line);
                d.Pop();
                Head(d, head, pen.Brush);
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
            var pen = new Pen(GridBrush, 1);
            double seconds = now.TotalSeconds, window = FlowingGraph.Window.TotalSeconds;
            for (double at = Math.Floor(seconds / FlowingGraph.GridSeconds) * FlowingGraph.GridSeconds; at > seconds - window; at -= FlowingGraph.GridSeconds)
            {
                double x = x1 - FlowingGraph.Position((seconds - at) / window) * (x1 - x0);
                d.DrawLine(pen, new Point(x, y0), new Point(x, y1));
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

        /// <summary>One big number for a Large box, readable from across the room: a faint graph of the last minute behind it, the title above and highest and lowest below.</summary>
        private void Headline(DrawingContext dc, TileViewModel t, ReadingTrend trend, double width, double top)
        {
            var h = trend.History;
            var (low, high) = ScaleOf(trend);
            double y0 = top + 26, y1 = CanvasHeight - 6;
            double Y(double v) => y1 - (v - low) / (high - low) * (y1 - y0);
            var span = SpanFor(trend.Span);
            var now = GraphTime.DisplayTime(h, Overlay!.Now());
            var shown = GraphTime.Visible(h, now, span);
            if (shown.Count > 1)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, top, width, CanvasHeight - top)));
                var area = new StreamGeometry();
                using (var g = area.Open())
                {
                    bool open = false;
                    TimeSpan lastAt = default;
                    foreach (var (at, v) in shown)
                    {
                        if (double.IsNaN(v))
                        {
                            if (open) { g.LineTo(new Point(XOf(lastAt, now, span, 0, width, 0, _ => 0).X, y1), false, false); open = false; }
                            continue;
                        }
                        var p = XOf(at, now, span, 0, width, v, Y);
                        if (!open) { g.BeginFigure(new Point(p.X, y1), true, true); g.LineTo(p, false, false); open = true; }
                        else g.LineTo(p, false, false);
                        lastAt = at;
                    }
                    if (open) g.LineTo(new Point(XOf(lastAt, now, span, 0, width, 0, _ => 0).X, y1), false, false);
                }
                var points = Flowing ? Points(h.Samples, now, span, 0, width, Y) : null;
                if (points != null) area = Curve(points, y1);
                dc.PushOpacity(0.18);
                dc.DrawGeometry(trend.Line, null, area);
                dc.Pop();
                dc.PushOpacity(0.55);
                dc.DrawGeometry(null, new Pen(trend.Line, 2), points != null ? Curve(points) : PolyLine(shown, now, span, 0, width, Y));
                dc.Pop();
                dc.Pop();
            }
            Text(dc, Title(t), width / 2, top + 15, BoxText.Title, Soft, width - 24);
            Text(dc, WithUnit(trend, trend.Value), width / 2, top + 58, 46, Brushes.White, width - 24);
            Text(dc, $"highest {WithUnit(trend, h.Max)}   \u00B7   lowest {WithUnit(trend, h.Min)}", width / 2, CanvasHeight - 14, 13, Soft, width - 24);
        }

        /// <summary>All six pin currents as six lines; the pin carrying clearly more than the rest is drawn thicker and named under the graph.</summary>
        private void PinLines(DrawingContext dc, double width, double top, double left, double graphWidth)
        {
            var trends = Overlay!.PinTrends;
            var drift = PinDrift.Of(trends.Select(t => t.Value).ToArray());
            var chosen = trends.Select((t, i) => (Name: $"Pin {i + 1}", Trend: t)).ToList();
            string? note = drift is { } d ? $"Pin {d.Index + 1} drifting: {d.Amps.ToString("0.0", CultureInfo.InvariantCulture)} A" : null;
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
                        d.DrawGeometry(null, pen, line);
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
                dc.DrawRoundedRectangle(PinBrush(pins[i]), null, new Rect(x, barTop + barHeight - fill, 13, fill), 2, 2);
                Text(dc, (i + 1).ToString(CultureInfo.InvariantCulture), x + 6.5, 80, 10, Dim);
                if (!double.IsNaN(pins[i].Value) && (worst < 0 || pins[i].Value > pins[worst].Value)) worst = i;
            }
            if (worst < 0) { Text(dc, "Max \u2014", width / 2, 95, 15, Brushes.White); return; }
            var color = pins[worst].Level == BoxLevel.Normal ? Brushes.White : PinBrush(pins[worst]);
            Text(dc, $"Max {pins[worst].ValueText} \u00B7 Pin {worst + 1}", width / 2, 95, 15, color, width - 8);
        }

        private void PinsColumns(DrawingContext dc, double width, double top)
        {
            var pins = Overlay!.Tiles;
            double bottom = 6;                        // clear of the opacity button
            double column = width / 2, step = (CanvasHeight - top - bottom) / 3;
            for (int i = 0; i < pins.Count; i++)
            {
                double x = i / 3 * column + 10, y = top + 3 + step * (i % 3) + step / 2, bar = column - 122;
                var color = pins[i].Level == BoxLevel.Normal ? Brushes.White : PinBrush(pins[i]);
                Text(dc, pins[i].PinLabel, x + 18, y, 14, Brushes.White);
                if (bar > 4)
                {
                    dc.DrawRoundedRectangle(OffBrush, null, new Rect(x + 42, y - 6, bar, 12), 3, 3);
                    dc.DrawRoundedRectangle(PinBrush(pins[i]), null, new Rect(x + 42, y - 6, bar * Math.Clamp(pins[i].Fill, 0, 1), 12), 3, 3);
                }
                Text(dc, pins[i].ValueText, x + column - 46, y, 15, color, 66);
            }
        }

        private void PinsVolts(DrawingContext dc, double width, double top)
        {
            var pins = Overlay!.Tiles;
            double pitch = (width - 8) / pins.Count, box = pitch - 6, height = CanvasHeight - top - 8;
            if (box <= 0) return;                     // too narrow for six pins, as a Row is for a moment before the overlay grows
            double title = BoxText.Fit(BoxText.Title, CanvasHeight, box, BoxText.PinTitlePerWidth), value = BoxText.Fit(BoxText.Value, CanvasHeight, box, BoxText.PinValuePerWidth);
            double volts = BoxText.Fit(14, CanvasHeight, box, 0.24);
            for (int i = 0; i < pins.Count; i++)
            {
                var pin = pins[i];
                double x = 7 + i * pitch, y = top + 4, fill = height * Math.Clamp(pin.Fill, 0, 1);
                var background = new RectangleGeometry(new Rect(x, y, box, height), 7, 7);
                dc.DrawGeometry(OffBrush, null, background);
                dc.PushClip(background);
                dc.DrawRectangle(PinBrush(pin), null, new Rect(x, y + height - fill, box, fill));
                dc.Pop();
                // each line is dark only if the fill has risen to it
                Brush On(double reach) => pin.Fill >= reach ? pin.OnAccent : Brushes.White;
                Text(dc, pin.PinLabel, x + box / 2, y + height * 0.18, title, On(0.85), box - 6);
                Text(dc, pin.ValueText, x + box / 2, y + height * 0.54, value, On(0.5), box - 6);
                Text(dc, pin.SubText, x + box / 2, y + height * 0.85, volts, On(0.2), box - 6);
            }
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
