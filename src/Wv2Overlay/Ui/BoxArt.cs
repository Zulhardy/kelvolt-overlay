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
        public static readonly DependencyProperty DesignProperty = Register(nameof(Design), TileDesign.Fill);

        /// <summary>The picture is on the left of the words.</summary>
        public static readonly DependencyProperty SwappedProperty = Register(nameof(Swapped), false);
        public bool Swapped { get => (bool)GetValue(SwappedProperty); set => SetValue(SwappedProperty, value); }

        /// <summary>How large the overlay is drawn; see <see cref="TileLayout.Canvas"/>.</summary>
        public static readonly DependencyProperty ScaleProperty = Register(nameof(Scale), 1.0);
        public double Scale { get => (double)GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }

        /// <summary>The size the tile is laid out in.</summary>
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

        /// <summary>Changes when only the FPS readings did, which is more often than the others; the other boxes stand still.</summary>
        public static readonly DependencyProperty FpsRevisionProperty = DependencyProperty.Register(
            nameof(FpsRevision), typeof(int), typeof(BoxArt), new PropertyMetadata(0, (d, _) => { if (d is BoxArt { Box: { } box } art && OverlayViewModel.IsFps(box.Id)) art.Repaint(); }));
        public int FpsRevision { get => (int)GetValue(FpsRevisionProperty); set => SetValue(FpsRevisionProperty, value); }

        public int GlideRevision { get => (int)GetValue(GlideRevisionProperty); set => SetValue(GlideRevisionProperty, value); }

        /// <summary>True when this box's design draws a graph or fans, which move on every glide frame.</summary>
        public bool RedrawsOnGlide => _movingParts.Count > 0;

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
            double scale = Canvas.Zoom, opacity = PinsApart ? 1 : Overlay.FadeOf(Box.Tile).Content * DesignLeft(Overlay.AlarmTile(Box.Tile));
            dc.PushTransform(new ScaleTransform(scale, scale));      // only the meters are cut to the rounded corners: every line keeps inside its graph
            bool cut = layer == _meters && !PinsApart;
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

        private static Pen Fixed(Pen pen) { pen.Freeze(); return pen; }

        public CustomItemViewModel? Box { get => (CustomItemViewModel?)GetValue(BoxProperty); set => SetValue(BoxProperty, value); }
        public OverlayViewModel? Overlay { get => (OverlayViewModel?)GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }
        public TileDesign Design { get => (TileDesign)GetValue(DesignProperty); set => SetValue(DesignProperty, value); }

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

        private string _painted = "";

        /// <summary>True for a design whose picture only changes when a reading does.</summary>
        private bool Stands => _movingParts.Count == 0 || Design == TileDesign.SpinningFan || BoxDesigns.Flows(Design);

        /// <summary>Everything such a picture depends on, so a poll that changes none of it paints nothing.</summary>
        private string Showing()
        {
            var parts = new List<object?> { Design, Swapped, Box?.Id, Box?.SizedByBox, Overlay!.Decimals, Overlay.FlowingGraphs, Overlay.Look };
            foreach (var trend in Box?.Tile?.Trend is { } shown ? new[] { shown } : Overlay.PinTrends.ToArray())
            {
                parts.Add(trend.History.Max); parts.Add(trend.History.Min);
            }
            var tiles = Box?.Tile is { } one ? new[] { one } : Overlay.Tiles.ToArray();
            if (Box?.Id == "pinImbalance") tiles = tiles.Concat(Overlay.Tiles).ToArray();
            foreach (var t in tiles) parts.AddRange(new object?[] { t.PinLabel, t.SubText, t.ValueText, t.Value, t.BoxOpacity, t.ContentOpacity, t.Glow, t.AlarmBrush, t.Trend?.Value });
            if (Box?.Id == "gpuFan") foreach (var fan in Overlay.FanTrends) { parts.Add(fan.Value); parts.Add(fan.History.Max); }
            if (Box?.Id == "checks") foreach (var check in Overlay.Faults) parts.Add(check.StateText);
            if (Design == TileDesign.Flow && Box != null) parts.Add(Direction(Reading()));
            if (Box != null) { parts.Add(HistoryShowing(Design)); parts.Add(KindShowing(Design)); }
            parts.Add(Overlay.StyleOf(Box?.Tile == null ? "pins" : Box.Id));
            if (Design == TileDesign.Connector) parts.Add(Overlay.StyleOf("pins"));      // whose limits colour its pins
            return string.Join("|", parts);
        }

        /// <summary>Paints again, unless it would come out the same.</summary>
        private void Repaint()
        {
            if (Box != null && Overlay != null && Stands && _painted == Showing()) return;
            InvalidateVisual();
        }

        /// <summary>True when each pin is a tile of its own, faded by itself.</summary>
        private bool PinsApart => Design == TileDesign.OriginalPins && ShowsSixPins(Design);

        /// <summary>The whole tile: background, alarm and fading, with the design in between.</summary>
        private void Paint(DrawingContext dc)
        {
            if (Box == null || Overlay == null || ActualWidth <= 0 || ActualHeight <= 0) return;
            var design = BoxDesigns.At(Design, Box.Shown);
            var (width, height, zoom) = Canvas;
            var all = new Rect(0, 0, width, height);
            var fade = Overlay.FadeOf(Box.Tile);
            var alarm = Overlay.AlarmTile(Box.Tile);
            dc.PushTransform(new ScaleTransform(zoom, zoom));
            if (PinsApart) { PaintOriginalPins(dc, width, height); dc.Pop(); Box.IsWide = false; return; }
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
            if (shown > 0) Box.IsWide = !_wordsOnly && !ShowsSixPins(design) && TileLayout.IsBeside(design, width, height);
        }

        /// <summary>A Medium or Large tile, which shows what its design is called in the smallest overlay too.</summary>
        private bool HoldsDesign => TileLayout.HoldsDesign(Canvas.Width, Canvas.Height, Box!.Shown);

        /// <summary>The last drawing had no room for the picture of the design.</summary>
        private bool _wordsOnly;

        /// <summary>Draws a design on a canvas of this size: what stands still at once, the rest as parts of the meters' or the moving layer.</summary>
        private void PaintDesign(DrawingContext dc, TileDesign design, double w, double h)
        {
            _wordsOnly = h < TileLayout.LeastHeight;
            if (_wordsOnly) return;
            if (ShowsSixPins(design)) { PaintPins(dc, design, w, h); return; }
            if (design == TileDesign.OriginalPins) design = TileDesign.Fill;      // one filled tile, for the highest pin
            switch (design)
            {
                case >= TileDesign.Fill and <= TileDesign.LowNowHigh and not TileDesign.Number: PaintMeter(dc, design, w, h); break;
                case >= TileDesign.Flow and <= TileDesign.BehindTheNumber: PaintGraph(dc, design, w, h); break;
                case >= TileDesign.Balance and <= TileDesign.Ribbon: PaintGap(dc, design, w, h); break;
                case TileDesign.SpinningFan: PaintSpinningFans(dc, w, h); break;
                case TileDesign.Checks: PaintChecks(dc, w, h); break;
                case >= TileDesign.Arrow and <= TileDesign.TrafficLight: PaintSign(dc, design, w, h); break;
                case >= TileDesign.Peak and <= TileDesign.ColourTile: PaintHistoryDesign(dc, design, w, h); break;
                case >= TileDesign.Blocks and <= TileDesign.FrameBars: PaintKind(dc, design, w, h); break;
                case >= TileDesign.SixBars and <= TileDesign.Connector: PaintPinGap(dc, design, w, h); break;
                default: WordsAlone(dc, Reading(), PlainArea(w, h)); break;
            }
        }

        private string Number(ReadingTrend trend, double v) => Format(trend.Unit, Overlay!.Decimals, v);

        private string WithUnit(ReadingTrend trend, double v) => double.IsNaN(v) ? "\u2014" : Number(trend, v) + " " + trend.Unit;

        private static readonly System.Collections.Generic.Dictionary<string, Brush> BrushCache = new System.Collections.Generic.Dictionary<string, Brush>();

        private static Brush Cached(string hex)
        {
            lock (BrushCache)
            {
                if (!BrushCache.TryGetValue(hex, out var brush)) BrushCache[hex] = brush = FaultViewModel.Frozen(hex);
                return brush;
            }
        }

        private bool Flowing => Overlay!.FlowingGraphs;

        private bool Grid => Overlay!.GraphGrid;

        private TimeSpan SpanFor(TimeSpan own) => Flowing ? FlowingGraph.Window : own;

        /// <summary>
        /// What a graph's lines are cut to. A flowing line runs on past now to the readings not reached yet, so it is cut exactly at the Y axis;
        /// a steady one ends at now by itself and keeps a little room there.
        /// </summary>
        public static Rect PlotClip(double x0, double x1, double y0, double y1, bool flowing) =>
            new Rect(x0, y0 - 2, x1 - x0 + (flowing ? 0 : 4), y1 - y0 + 4);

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
    }
}
