using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The designs that show a reading as a gliding graph, from Flow to Behind the number, on a tile that arranges itself.</summary>
    public sealed partial class BoxArt
    {
        /// <summary>The usual size of the numbers at the axis, and what they need for each unit of it: the top number its height, the value the height of its arrow.</summary>
        private const double AxisText = 12, TopNumber = 1.1, ArrowHeight = 1.35;

        /// <summary>From the axis to the end of the arrow: the tip of the arrow, and the space beside the value in it.</summary>
        private const double ArrowTip = 8, InsideArrow = 8;

        /// <summary>A graph lower than this is no more than a smudge. The numbers at the axis need an area of this height, and leave the plot at least this width; without them the axis is a line alone.</summary>
        private const double LowestGraph = 12, AxisFromHeight = 30, NarrowestPlot = 28;

        /// <summary>The height of the name and the number above a graph, on one line and on two, and the least height of a tile for a graph under the words.</summary>
        private const double WordsAbove = 28, WordsInTwoLines = 38, StripFrom = 54;

        /// <summary>The size from which a number leads the name beside it.</summary>
        private const double LeadingNumber = 17;

        /// <summary>As parts of the reading's scale: how far from calm a column of Wakes up gets its colour, and the least its graph covers, so a calm reading stays low.</summary>
        private const double WokenFrom = 0.06, WakesUpCovers = 0.2;

        /// <summary>The width of a column with the space after it, and the least height of one.</summary>
        private const double ColumnStep = 6, LowestColumn = 2;

        /// <summary>A scale that follows its reading is most of the way there after this many seconds. Without a frame for a whole second the graphs do not glide.</summary>
        private const double EaseSeconds = 0.3, StillAfter = 1;

        private static readonly Pen AxisPen = Fixed(new Pen(AxisY, 1.5)), GridPen = Fixed(new Pen(GridBrush, 1)), FaintPen = Fixed(new Pen(FaultViewModel.Frozen("#73B9C9D9"), 1));

        private static readonly Brush Asleep = FaultViewModel.Frozen("#6F889B");

        /// <summary>What of a graph glides from one frame to the next, and where to: its scale.</summary>
        private sealed class GraphState
        {
            public required (TileDesign, string) Of { get; init; }
            public double Low, High, ToLow, ToHigh;
            /// <summary>The steps the top number goes in.</summary>
            public double Step;
            public TimeSpan At;

            /// <summary>Moves on to this time, or with <paramref name="jump"/> to the end.</summary>
            public void Move(TimeSpan now, bool jump)
            {
                double passed = (now - At).TotalSeconds, share = jump || passed < 0 ? 1 : 1 - Math.Exp(-passed / EaseSeconds);
                At = now;
                Low += (ToLow - Low) * share;
                High += (ToHigh - High) * share;
            }
        }

        private GraphState? _graph;
        /// <summary>When the last glide frame was drawn; null before the first.</summary>
        private TimeSpan? _framed;

        /// <summary>
        /// One reading as a graph; the words alone while there is nothing to draw. Faint lines go with it: for the pins, of which it is the highest, the
        /// other five; for FPS and Frame Time their 1% low and average. Not behind the number, nor with the columns of Wakes up.
        /// </summary>
        private void PaintGraph(DrawingContext dc, TileDesign design, double w, double h)
        {
            var g = Reading();
            var faint = design == TileDesign.WakesUp ? Array.Empty<ReadingTrend>() : Box!.Tile == null ? Overlay!.PinTrends.Where(t => t != g.Trend).ToArray()
                : g.Trend.Secondary is { } second && design != TileDesign.BehindTheNumber ? new[] { second } : Array.Empty<ReadingTrend>();
            bool measured = Shown(g.Trend, SpanFor(g.Trend.Span)).Length > 0;
            if (measured && design == TileDesign.BehindTheNumber && h >= LowestOutline && w >= NarrowestBar) { GraphBehindWords(g, faint, w, h); return; }
            if (!measured) { Words(dc, g, PlainArea(w, h)); return; }
            if (design == TileDesign.BehindTheNumber) { WordsOverBar(dc, g, w, h); return; }
            if (GraphPlace(g, w, h) is not { } place)
            {
                if (HoldsDesign) { GraphUnderWords(dc, design, g, faint, w, h); return; }
                PaintSign(dc, BoxDesigns.Sign(design)!.Value, w, h);
                return;
            }
            if (place.Head && g.Names[0].StartsWith(PinMaxAt, StringComparison.Ordinal)) g.Names = new[] { g.Names[0], "Max " + g.Names[0][PinMaxAt.Length..], g.Names[^1] };      // keeps its pin in the little room there is
            Words(dc, g, place.Words);
            Graph(design, g, faint, place.Picture);
        }

        /// <summary>In a Medium tile too narrow for a graph beside the words: those on one line, and the graph under them over the whole width.</summary>
        private void GraphUnderWords(DrawingContext dc, TileDesign design, Gauge g, IReadOnlyList<ReadingTrend> faint, double w, double h)
        {
            _wordsOnly = true;      // nothing to swap
            var area = PlainArea(w, h);
            double line = Math.Clamp(h * 0.5, 13, WordsAbove), edge = Math.Max(area.X, Corner * 0.6);
            var words = new Rect(area.X, area.Y, area.Width, line - area.Y);
            if (KeepsName(g, words, area) || !NarrowLine(dc, g, words)) NameAndNumber(dc, g, words, g.Ink, Soft);
            Graph(design, g, faint, new Rect(edge, line + 2, w - edge * 2, h - line - 4));      // clear of the tail of a p
        }

        /// <summary>What <see cref="NamesOf"/> puts before the pin of Max Pin Current.</summary>
        private const string PinMaxAt = "Max Pin Current \u00B7 ";

        /// <summary>
        /// Where the words and the graph go, and whether the words are the head of the graph: beside its top number. Null when the graph has no
        /// room, or would take that of the name or the number.
        /// </summary>
        private (Rect Words, Rect Picture, bool Head)? GraphPlace(Gauge g, double w, double h)
        {
            var (shape, pad, words, picture) = TileLayout.Place(w, h, Swapped);
            if (shape != TileShape.Compact)
                return picture.Width >= NarrowestBar && picture.Height >= LowestGraph && (shape == TileShape.Tall || HoldsWords(g, words)) ? (words, picture, false) : null;
            double inside = Math.Max(0, w - pad * 2);
            foreach (var (above, number) in new[] { (WordsAbove, LeadingNumber), (WordsInTwoLines, NumberBesideName), (WordsAbove, NumberBesideName) })      // two lines before a number smaller than its name
            {
                double top = above + 3 - AxisText * TopNumber;
                picture = new Rect(pad, top, inside, Math.Max(0, h - top - pad * 0.8));
                if (h < 60 || AxisIn(g, picture) is not { Size: AxisText } axis) break;
                words = new Rect(pad, pad * 0.4, Math.Max(0, inside - axis.Room), above);      // the top number stands beside the words
                if (HeadHolds(g, words, number)) return (words, picture, true);
            }
            words = new Rect(pad, pad * 0.4, inside, h * 0.64);
            if (h < StripFrom || inside < NarrowestBar || !HoldsWords(g, words) || !KeepsName(g, words, PlainArea(w, h))) return null;
            return (words, new Rect(pad, h * 0.7, inside, h * 0.3 - pad * 0.6), false);
        }

        /// <summary>Whether a whole name, the short one at the least size if need be, and the number at a least size fit above a graph. To keep the axis the words give way further than beside a meter.</summary>
        private bool HeadHolds(Gauge g, Rect area, double least)
        {
            double name = WidthOf(g.Names[^1]) * TileLayout.LeastText, number = Widest(g) * least, w = area.Width;
            return OneLine(area) ? name <= Math.Min(w * NamePart, w - NameGap - number) : Math.Max(name, number) <= w;
        }

        /// <summary>The size of the numbers at the Y axis of a graph in this area, and what the axis takes of the width. Size 0 where they have no room.</summary>
        private (double Size, double Room) AxisIn(Gauge g, Rect r)
        {
            if (r.Height >= AxisFromHeight)
                foreach (double size in new[] { AxisText, TileLayout.LeastText })
                    if (ArrowTip + Widest(g) * size + InsideArrow + 1 is var room && r.Width - room >= NarrowestPlot) return (size, room);
            return (0, 5);
        }

        /// <summary>The graph runs through the whole tile and is dim where the words stand. They are drawn on top of it, so they are on the moving layer too.</summary>
        private void GraphBehindWords(Gauge g, IReadOnlyList<ReadingTrend> faint, double w, double h)
        {
            double pad = TileLayout.Place(w, h, false).Pad, edge = w;
            if (w >= 150 && h >= 60) edge = Graph(TileDesign.BehindTheNumber, g, faint, new Rect(-2, pad * 0.6, w + 2 - pad * 0.6, h - pad * 0.6 - 2));
            else Graph(TileDesign.BehindTheNumber, g, faint, new Rect(-2, h * 0.3, w + 9, h * 0.7), bare: true);
            var words = PlainArea(w, h);
            words.Width = Math.Max(0, edge - pad * 2 - (edge < w ? 6 : 0));      // clear of the axis
            var ink = g.Ink == Brushes.White ? null : Brushes.White;      // past a limit the graph has its colour, on which a number in that colour cannot be read
            _movingParts.Add(d => Words(d, g, words, ink));
        }

        /// <summary>
        /// Adds a graph in this area to the moving layer: everything of it, as its scale moves too. What does not change between two readings is made here, once.
        /// Returns where the plot ends and the axis stands.
        /// </summary>
        /// <param name="bare">Without the axis and the dot.</param>
        private double Graph(TileDesign design, Gauge g, IReadOnlyList<ReadingTrend> faint, Rect r, bool bare = false)
        {
            var axis = bare ? (Size: 0, Room: 5) : AxisIn(g, r);
            double top = axis.Size * TopNumber;
            var plot = new Rect(r.X, r.Y + top, r.Width - axis.Room, r.Height - top);
            var history = g.Trend.History;
            var span = SpanFor(g.Trend.Span);
            var state = Aimed(design, g, faint, span);
            var ink = InkOf(design, g, plot);
            int decimals = Math.Max(0, (int)Math.Ceiling(-Math.Log10(state.Step) - 1e-9));
            double dot = Math.Clamp(plot.Height * 0.12, 2, 3.2);
            var clip = new RectangleGeometry(PlotClip(plot.X, plot.Right, plot.Y, plot.Bottom, flowing: true));
            clip.Freeze();
            var outside = design == TileDesign.BehindTheNumber ? Outside() : null;      // the others keep clear of the round corners, and cutting them costs time on every frame

            _movingParts.Add(d =>
            {
                var clock = Overlay!.Now();
                state.Move(clock, jump: !(clock - _framed < TimeSpan.FromSeconds(StillAfter)));
                if (!bare) d.DrawLine(AxisPen, plot.TopRight, plot.BottomRight);
                var now = GraphTime.DisplayTime(history, clock);
                double Y(double v) => plot.Bottom - Math.Clamp((v - state.Low) / (state.High - state.Low), 0, 1) * plot.Height;
                List<Point> PointsOf(ReadingHistory of) => Points(Flowing ? of.Samples : GraphTime.Visible(of, now, span), now, span, plot.X, plot.Right, Y);
                var points = PointsOf(history);
                double? end = Flowing ? FlowingGraph.ValueAt(points, plot.Right) : points.Count > 0 && !double.IsNaN(points[^1].Y) ? points[^1].Y : null;

                if (outside != null) d.PushClip(outside);
                d.PushClip(clip);
                d.PushOpacityMask(ink.Mask);
                if (design == TileDesign.LimitInSight) LimitZones(d, g, plot, Y);
                if (Grid && axis.Size > 0) GridLines(d, now, plot);
                foreach (var other in faint) d.DrawGeometry(null, FaintPen, Joined(PointsOf(other.History)));
                if (design == TileDesign.WakesUp) Columns(d, g, points, state, plot);
                else AreaAndLine(d, design, ink, points, plot);
                d.Pop();
                d.Pop();
                if (outside != null) d.Pop();

                if (axis.Size > 0) AxisNumbers(d, g, axis, plot, state.High.ToString("F" + decimals, CultureInfo.InvariantCulture), end);
                if (bare || design == TileDesign.WakesUp || end is not { } y) return;
                double light = dot * (design == TileDesign.LimitInSight ? 1.7 : 2.2);
                d.DrawEllipse(Halo(ink.Bare), null, new Point(plot.Right, y), light, light);
                d.DrawEllipse(ink.Line.Brush, null, new Point(plot.Right, y), dot, dot);
            });
            return plot.Right;
        }

        /// <summary>The brushes and pens of a graph, and the colour of its line before it is shaded. The light is there with Glow only.</summary>
        private sealed record GraphInk(Brush Mask, Brush Area, Brush Bare, Pen Line, Pen? Light);

        private GraphInk InkOf(TileDesign design, Gauge g, Rect plot)
        {
            var colour = ((SolidColorBrush)g.Colour).Color;
            double strength = design == TileDesign.BehindTheNumber ? 0.6 : 0.4;
            var bare = design == TileDesign.LimitInSight ? Brushes.White : g.Colour;      // white can be read on both zones
            var line = RoundPen(Shade(g.Look, bare), 2);
            return new GraphInk(
                design == TileDesign.BehindTheNumber
                    ? DimMiddle(new Rect(0, 0, plot.Right, Canvas.Height), WidthOf(g.Number) * Math.Min(Canvas.Height * 0.6, LargestNumber) + 8)
                    : FadeIn(plot),
                Gradient(WithOpacity(colour, strength), WithOpacity(colour, strength * 0.1)),
                bare,
                line,
                g.Look == BoxLook.Glow ? RoundPen(Halo(bare), line.Thickness * 2.2) : null);
        }

        /// <summary>The line of the reading with the area under it; Limit in sight has the line alone.</summary>
        private void AreaAndLine(DrawingContext dc, TileDesign design, GraphInk ink, IReadOnlyList<Point> points, Rect plot)
        {
            if (design != TileDesign.LimitInSight) dc.DrawGeometry(ink.Area, null, Joined(points, plot.Bottom));
            var trace = Joined(points);
            bool dim = design == TileDesign.BehindTheNumber;
            if (dim) dc.PushOpacity(0.75);
            if (ink.Light != null) dc.DrawGeometry(null, ink.Light, trace);
            dc.DrawGeometry(null, ink.Line, trace);
            if (dim) dc.Pop();
        }

        /// <summary>
        /// The reading as columns that stand still while it runs through them: grey while it is calm, coloured where it moved towards its bad side, and in the colour of a limit past that.
        /// </summary>
        private static void Columns(DrawingContext dc, Gauge g, IReadOnlyList<Point> points, GraphState state, Rect plot)
        {
            int count = Math.Max(6, (int)(plot.Width / ColumnStep));
            double step = plot.Width / count, scale = state.High - state.Low, range = g.High > g.Low ? g.High - g.Low : 1;
            double ValueOf(double y) => state.Low + (plot.Bottom - y) / plot.Height * scale;
            var tops = new double[count];
            for (int i = 0, at = 1; i < count; i++)
            {
                double x = plot.X + (i + 0.5) * step;
                while (at < points.Count && !(points[at].X >= x)) at++;
                var (from, to) = at < points.Count ? (points[at - 1], points[at]) : (default, default);
                tops[i] = at < points.Count && from.X <= x && to.X > from.X ? from.Y + (to.Y - from.Y) * (x - from.X) / (to.X - from.X) : double.NaN;
            }
            var values = tops.Where(y => !double.IsNaN(y)).Select(ValueOf).ToArray();
            if (values.Length == 0) return;
            double calm = g.Style.HigherIsWorse ? values.Min() : values.Max();
            foreach (var alike in Enumerable.Range(0, count).Where(i => !double.IsNaN(tops[i])).GroupBy(i => ColourOf(ValueOf(tops[i]))))
            {
                var shape = new StreamGeometry();
                using (var path = shape.Open())
                    foreach (int i in alike)
                    {
                        double left = plot.X + i * step, right = left + step - 2, top = Math.Min(tops[i], plot.Bottom - LowestColumn);
                        path.BeginFigure(new Point(left, plot.Bottom), true, true);
                        path.LineTo(new Point(left, top), false, false);
                        path.LineTo(new Point(right, top), false, false);
                        path.LineTo(new Point(right, plot.Bottom), false, false);
                    }
                shape.Freeze();
                if (g.Look == BoxLook.Glow && alike.Key != Asleep) dc.DrawGeometry(null, new Pen(Halo(alike.Key), 3), shape);
                dc.DrawGeometry(Shade(g.Look, alike.Key), null, shape);
            }

            Brush ColourOf(double value) => BoxStyles.Classify(g.Style, value) switch
            {
                BoxLevel.Critical => Cached(g.Style.Critical.Color),
                BoxLevel.Warning => Cached(g.Style.Warning.Color),
                _ => Math.Abs(value - calm) > range * WokenFrom ? g.Normal : Asleep,
            };
        }

        /// <summary>A line at each limit, and past it a light tint of its colour.</summary>
        private static void LimitZones(DrawingContext dc, Gauge g, Rect plot, Func<double, double> y)
        {
            var (warning, critical, worse) = (g.Style.Warning, g.Style.Critical, g.Style.HigherIsWorse);
            double end = worse ? plot.Y : plot.Bottom, red = critical.On ? y(critical.Limit) : end;
            if (warning.On) Zone(warning, y(warning.Limit), worse ? Math.Min(red, y(warning.Limit)) : Math.Max(red, y(warning.Limit)), "#1F");
            if (critical.On) Zone(critical, red, end, "#40");

            void Zone(LevelRule rule, double from, double to, string strength)
            {
                dc.DrawRectangle(Cached(strength + rule.Color.TrimStart('#')), null, new Rect(new Point(plot.X, from), new Point(plot.Right, to)));
                dc.DrawRectangle(Cached(rule.Color), null, new Rect(plot.X, Math.Clamp(from - 0.75, plot.Y, plot.Bottom - 1.5), plot.Width, 1.5));
            }
        }

        /// <summary>The number at the top of the axis, and the arrow that holds the value and follows the line.</summary>
        private void AxisNumbers(DrawingContext dc, Gauge g, (double Size, double Room) axis, Rect plot, string top, double? end)
        {
            double half = axis.Size * ArrowHeight / 2;
            TopOfAxis(dc, top, plot, axis.Room, axis.Size);
            if (end is { } y && !double.IsNaN(g.Value)) Tag(dc, g.Colour, TextOn(g.Colour), g.Number, plot.Right, y, Math.Clamp(y, Math.Min(plot.Y + half + 2, plot.Bottom - half + 1), plot.Bottom - half + 1), axis.Room, axis.Size);
        }

        /// <summary>The number at the top of the axis, in the room beside the plot.</summary>
        private void TopOfAxis(DrawingContext dc, string text, Rect plot, double room, double size)
        {
            double wide = room - ArrowTip - 1;
            Write(dc, text, plot.Right + ArrowTip + wide / 2, plot.Y - size * TopNumber / 2, Fit(text, wide, size), Soft);
        }

        /// <summary>An arrow with a text in it, at this height beside the plot, that points at <paramref name="y"/> on the axis.</summary>
        private void Tag(DrawingContext dc, Brush colour, Brush ink, string text, double axis, double y, double at, double room, double size)
        {
            double wide = room - ArrowTip - 1, half = size * ArrowHeight / 2;
            var tip = new StreamGeometry();
            using (var path = tip.Open())
            {
                path.BeginFigure(new Point(axis + 2, y), true, true);
                path.LineTo(new Point(axis + ArrowTip + 1, at - half + 2), false, false);
                path.LineTo(new Point(axis + ArrowTip + 1, at + half - 2), false, false);
            }
            tip.Freeze();
            dc.DrawGeometry(colour, null, tip);
            dc.DrawRoundedRectangle(colour, null, new Rect(axis + ArrowTip, at - half, wide, half * 2), 3, 3);
            Write(dc, text, axis + ArrowTip + wide / 2, at, size, ink);
        }

        private void GridLines(DrawingContext dc, TimeSpan now, Rect plot)
        {
            foreach (double y in new[] { plot.Y, plot.Y + plot.Height / 2 }) dc.DrawLine(GridPen, new Point(plot.X, y), new Point(plot.Right, y));
            if (Flowing) MovingGrid(dc, now, plot.X, plot.Right, plot.Y, plot.Bottom);
            else for (int i = 1; i < 3; i++) dc.DrawLine(GridPen, new Point(plot.X + i * plot.Width / 3, plot.Y), new Point(plot.X + i * plot.Width / 3, plot.Bottom));
        }

        /// <summary>The line through these points, or with a <paramref name="floor"/> the area between it and that height: smooth when the graphs flow, else straight.</summary>
        private StreamGeometry Joined(IReadOnlyList<Point> points, double? floor = null)
        {
            if (Flowing) return Curve(points, floor);
            var shape = new StreamGeometry();
            using (var path = shape.Open())
                for (int i = 0; i < points.Count; i++)
                {
                    if (double.IsNaN(points[i].Y)) continue;
                    bool first = i == 0 || double.IsNaN(points[i - 1].Y), last = i == points.Count - 1 || double.IsNaN(points[i + 1].Y);
                    if (first) path.BeginFigure(floor is { } from ? new Point(points[i].X, from) : points[i], floor != null, floor != null);
                    if (!first || floor != null) path.LineTo(points[i], floor == null, true);
                    if (last && floor is { } to) path.LineTo(new Point(points[i].X, to), false, false);
                }
            shape.Freeze();
            return shape;
        }

        /// <summary>Where the scale and the rest of a graph have to go for the readings there are now. A graph that was not shown before starts there.</summary>
        private GraphState Aimed(TileDesign design, Gauge g, IReadOnlyList<ReadingTrend> faint, TimeSpan span)
        {
            var key = (design, Box!.Id);
            bool fresh = _graph?.Of != key;
            var state = fresh ? _graph = new GraphState { Of = key } : _graph!;
            var clock = Overlay!.Now();
            var (warning, range) = (g.Style.Warning, g.High > g.Low ? g.High - g.Low : 1);

            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            void Hold(double from, double to) { low = Math.Min(low, from); high = Math.Max(high, to); }
            foreach (var trend in faint.Prepend(g.Trend))
                if (Shown(trend, span) is { Length: > 0 } shown) Hold(shown.Min(), g.Trend.WithoutSpike(shown.Max()));      // a spike of a faint line, too, runs off the top
            if (low > high) (low, high) = (g.Low, g.High);      // the readings there are have left the graph
            if (design == TileDesign.LimitInSight)      // the limits, and a part of the scale past them for their zones
                foreach (var rule in new[] { warning, g.Style.Critical })
                    if (rule.On && rule.Limit + range * (g.Style.HigherIsWorse ? 0.05 : -0.05) is var past && Math.Clamp(past, Math.Min(low, g.Low), Math.Max(high, g.High)) is var end) Hold(end, end);
            double spread = (high - low) * 0.06, around = spread + range * 0.012, above = design == TileDesign.WakesUp ? Math.Max(0, range * WakesUpCovers - (high - low)) : 0;
            double all = Math.Max(high - low + around * 2 + above, range * 0.05), need = Math.Min(high + around + above, Math.Max(high, g.High));      // no 105 % above a load of 100 %
            if (fresh || need > state.ToHigh || need < state.ToHigh - 1.6 * StepOf(all)) (state.ToHigh, state.Step) = (TopOfScale(need, all), StepOf(all));
            state.ToLow = design switch
            {
                TileDesign.WakesUp => Math.Min(low - spread - range * 0.02, state.ToHigh - range * WakesUpCovers),      // calm columns are stubs, also where the scale cannot go higher
                TileDesign.LimitInSight => Math.Max(low - around - (g.Style.HigherIsWorse ? (high - low) * 0.3 : spread), Math.Min(low, g.Low)),      // room under the line, which its limits would press down
                _ => low - around - spread,
            };
            if (fresh) state.Move(clock, jump: true);
            return state;
        }

        /// <summary>The readings of the time a graph shows, without the gaps.</summary>
        private double[] Shown(ReadingTrend trend, TimeSpan span)
        {
            var since = GraphTime.DisplayTime(trend.History, Overlay!.Now()) - span;
            return trend.History.Samples.Where(s => s.At >= since && !double.IsNaN(s.Value)).Select(s => s.Value).ToArray();
        }

        /// <summary>The number at the top of a graph's scale: a round one, at or above the highest reading. The span is what the whole scale covers.</summary>
        public static double TopOfScale(double highest, double span)
        {
            double step = StepOf(span);
            return Math.Ceiling(highest / step - 1e-6) * step;
        }

        private static double StepOf(double span) => ReadingTrend.NiceStep(span / 5);

        private static Color WithOpacity(Color c, double opacity) => Color.FromArgb((byte)Math.Round(255 * opacity), c.R, c.G, c.B);

        private static Pen RoundPen(Brush brush, double thickness) =>
            Fixed(new Pen(brush, thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round });

        /// <summary>A mask that lets the oldest readings fade away at the left.</summary>
        private static Brush FadeIn(Rect plot)
        {
            var mask = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(plot.X, 0), new Point(plot.X + plot.Width * 0.3, 0)) { MappingMode = BrushMappingMode.Absolute };
            mask.Freeze();
            return mask;
        }

        /// <summary>A mask that dims the middle of an area, from top to bottom and as wide as the number there.</summary>
        private static Brush DimMiddle(Rect area, double number)
        {
            var middle = new Point(area.X + area.Width / 2, area.Y + area.Height / 2);
            double share = Math.Min(1, number / area.Width), dim = Math.Min(0.95, Math.Sqrt(share * share + 0.2));      // 0.2 for a corner of the number, high or low in the area
            var mask = new RadialGradientBrush(new GradientStopCollection { new(Color.FromArgb(0x55, 0, 0, 0), dim), new(Colors.Black, 1) })
            {
                MappingMode = BrushMappingMode.Absolute, Center = middle, GradientOrigin = middle, RadiusX = area.Width / 2, RadiusY = area.Height,
            };
            mask.Freeze();
            return mask;
        }
    }
}
