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

        /// <summary>A graph lower than this is no more than a smudge. The axis needs an area of at least this width and height; in a smaller one the line needs the room.</summary>
        private const double LowestGraph = 12, AxisFromWidth = 84, AxisFromHeight = 30;

        /// <summary>The height of the name and the number above a graph, on one line and on two, and the least height of a tile for a graph under the words.</summary>
        private const double WordsAbove = 28, WordsInTwoLines = 38, StripFrom = 54;

        /// <summary>How near the limit counts as near, as a part of the scale, and for how many seconds it stays so. A change keeps a graph awake for the last.</summary>
        private const double NearPart = 0.13, NearFor = 14, AwakeFor = 6;

        /// <summary>A scale that follows its reading is most of the way there after this many seconds. Without a frame for a whole second the graphs do not glide.</summary>
        private const double EaseSeconds = 0.3, StillAfter = 1;

        private static readonly Pen AxisPen = Fixed(new Pen(AxisY, 1.5)), GridPen = Fixed(new Pen(GridBrush, 1)), FaintPen = Fixed(new Pen(FaultViewModel.Frozen("#73B9C9D9"), 1));

        /// <summary>What of a graph glides from one frame to the next, and where to: its scale, how awake it is, and how clearly its limit shows.</summary>
        private sealed class GraphState
        {
            public required (TileDesign, string) Of { get; init; }
            public double Low, High, Awake, Near, ToLow, ToHigh, ToAwake, ToNear;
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
                Awake += (ToAwake - Awake) * share;
                Near += (ToNear - Near) * share;
            }
        }

        private GraphState? _graph;
        /// <summary>When the last glide frame was drawn; null before the first.</summary>
        private TimeSpan? _framed;

        /// <summary>
        /// One reading as a graph; the words alone while there is nothing to draw. Faint lines go with it: for the pins, of which it is the highest, the
        /// other five; for FPS and Frame Time their 1% low and average, but not behind the number.
        /// </summary>
        private void PaintGraph(DrawingContext dc, TileDesign design, double w, double h)
        {
            var g = Reading();
            var faint = Box!.Tile == null ? Overlay!.PinTrends.Where(t => t != g.Trend).ToArray()
                : g.Trend.Secondary is { } second && design != TileDesign.BehindTheNumber ? new[] { second } : Array.Empty<ReadingTrend>();
            bool measured = Shown(g.Trend, SpanFor(g.Trend.Span)).Length > 0;
            if (measured && design == TileDesign.BehindTheNumber && h >= TileLayout.OneLineBelow && w >= NarrowestBar) { GraphBehindWords(g, faint, w, h); return; }
            if (!measured || design == TileDesign.BehindTheNumber || GraphPlace(g, w, h) is not { } place) { Words(dc, g, PlainArea(w, h)); return; }
            if (place.Head && g.Names[0].StartsWith(PinMaxAt, StringComparison.Ordinal)) g.Names = new[] { g.Names[0], "Max " + g.Names[0][PinMaxAt.Length..], g.Names[^1] };      // keeps its pin beside the top number
            Words(dc, g, place.Words);
            Graph(design, g, faint, place.Picture);
        }

        /// <summary>What <see cref="NamesOf"/> puts before the pin of Pin Max.</summary>
        private const string PinMaxAt = "Pin Max \u00B7 ";

        /// <summary>
        /// Where the words and the graph go, and whether the words are the head of a graph with an axis, beside its top number. Null when the graph has no
        /// room, or would take that of the name or the number.
        /// </summary>
        private (Rect Words, Rect Picture, bool Head)? GraphPlace(Gauge g, double w, double h)
        {
            var (shape, pad, words, picture) = TileLayout.Place(w, h, Swapped);
            if (shape != TileShape.Compact)
                return picture.Width >= NarrowestBar && picture.Height >= LowestGraph && (shape == TileShape.Tall || HoldsWords(g, words)) ? (words, picture, false) : null;
            double inside = Math.Max(0, w - pad * 2);
            foreach (double above in new[] { WordsAbove, WordsInTwoLines })
            {
                double top = above + 3 - AxisText * TopNumber;
                picture = new Rect(pad, top, inside, Math.Max(0, h - top - pad * 0.8));
                if (h < 60 || AxisIn(g, picture) is not { Size: AxisText } axis) break;
                words = new Rect(pad, pad * 0.4, Math.Max(0, inside - axis.Room - 4), above);      // the top number stands beside the words
                if (HeadHolds(g, words)) return (words, picture, true);
            }
            words = new Rect(pad, pad * 0.4, inside, h * 0.64);
            if (h < StripFrom || inside < NarrowestBar || !HoldsWords(g, words) || !KeepsName(g, words, PlainArea(w, h))) return null;
            return (words, new Rect(pad, h * 0.7, inside, h * 0.3 - pad * 0.6), false);
        }

        /// <summary>Whether a whole name, the short one at the least size if need be, and the number fit above a graph. To keep the axis the words give way further than beside a meter.</summary>
        private bool HeadHolds(Gauge g, Rect area)
        {
            double name = WidthOf(g.Names[^1]) * TileLayout.LeastText, number = Widest(g) * NumberBesideName, w = area.Width;
            return OneLine(area) ? name <= Math.Min(w * 0.5, w - NameGap - number) : Math.Max(name, number) <= w;
        }

        /// <summary>The size of the numbers at the Y axis of a graph in this area, and what the axis takes of the width. Size 0 where it has no room; then there is no axis.</summary>
        private (double Size, double Room) AxisIn(Gauge g, Rect r)
        {
            if (r.Width >= AxisFromWidth && r.Height >= AxisFromHeight)
                foreach (double size in new[] { AxisText, TileLayout.LeastText })
                    if (ArrowTip + Widest(g) * size + InsideArrow + 1 is var room && r.Width - room >= NarrowestBar) return (size, room);
            return (0, 5);
        }

        /// <summary>The graph runs through the whole tile and is dim where the words stand. They are drawn on top of it, so they are on the moving layer too.</summary>
        private void GraphBehindWords(Gauge g, IReadOnlyList<ReadingTrend> faint, double w, double h)
        {
            double pad = TileLayout.Place(w, h, false).Pad, edge = w;
            if (w >= 150 && h >= 60) edge = Graph(TileDesign.BehindTheNumber, g, faint, new Rect(-2, pad * 0.6, w + 2 - pad * 0.6, h - pad * 0.6 - 2));
            else Graph(TileDesign.BehindTheNumber, g, faint, new Rect(-2, h * 0.3, w + 9, h * 0.7), bare: true);
            var words = PlainArea(w, h);
            words.Width = Math.Max(0, edge - pad * 2);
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
            var ink = InkOf(design, g, state, plot);
            int decimals = Math.Max(0, (int)Math.Ceiling(-Math.Log10(state.Step) - 1e-9));
            double dot = Math.Clamp(plot.Height * 0.12, 2, design == TileDesign.WakesUp ? 2.4 + state.ToAwake : 3.2);
            var clip = new RectangleGeometry(PlotClip(plot.X, plot.Right, plot.Y, plot.Bottom, flowing: true));
            clip.Freeze();
            var outside = design == TileDesign.BehindTheNumber ? Outside() : null;      // the others keep clear of the round corners, and cutting them costs time on every frame

            _movingParts.Add(d =>
            {
                var clock = Overlay!.Now();
                state.Move(clock, jump: !(clock - _framed < TimeSpan.FromSeconds(StillAfter)));
                if (axis.Size > 0) d.DrawLine(AxisPen, plot.TopRight, plot.BottomRight);
                var now = GraphTime.DisplayTime(history, clock);
                double Y(double v) => plot.Bottom - Math.Clamp((v - state.Low) / (state.High - state.Low), 0, 1) * plot.Height;
                List<Point> PointsOf(ReadingHistory of) => Points(Flowing ? of.Samples : GraphTime.Visible(of, now, span), now, span, plot.X, plot.Right, Y);
                var points = PointsOf(history);
                double? end = Flowing ? FlowingGraph.ValueAt(points, plot.Right) : points.Count > 0 && !double.IsNaN(points[^1].Y) ? points[^1].Y : null;
                double? limit = ink.Limit != null && state.Near > 0.03 ? Y(g.Style.Warning.Limit) : null;

                if (outside != null) d.PushClip(outside);
                d.PushClip(clip);
                d.PushOpacityMask(ink.Mask);
                if (Grid && axis.Size > 0) GridLines(d, now, plot);
                foreach (var other in faint) d.DrawGeometry(null, FaintPen, Joined(PointsOf(other.History)));
                AreaAndLine(d, design, g, ink, state, points, limit, plot);
                d.Pop();
                if (limit is { } at)
                {
                    d.PushOpacity(state.Near * 0.8);
                    d.DrawLine(ink.LimitLine, new Point(plot.X, at), new Point(plot.Right, at));
                    d.Pop();
                }
                d.Pop();
                if (outside != null) d.Pop();

                if (axis.Size > 0) AxisNumbers(d, g, axis, plot, state.High.ToString("F" + decimals, CultureInfo.InvariantCulture), end);
                if (bare || end is not { } y) return;
                d.DrawEllipse(Halo(g.Colour), null, new Point(plot.Right, y), dot * 2.2, dot * 2.2);
                d.DrawEllipse(ink.Line.Brush, null, new Point(plot.Right, y), dot, dot);
            });
            return plot.Right;
        }

        /// <summary>The brushes and pens of a graph. The light is there with Glow only, the limit in Limit in sight only.</summary>
        private sealed record GraphInk(Brush Mask, Brush Area, Pen Line, Pen? Light, Brush? Limit, Pen? LimitLine);

        private GraphInk InkOf(TileDesign design, Gauge g, GraphState state, Rect plot)
        {
            var colour = ((SolidColorBrush)g.Colour).Color;
            double strength = design switch { TileDesign.LimitInSight => 0.25, TileDesign.BehindTheNumber => 0.6, _ => 0.4 };
            var line = RoundPen(Shade(g.Look, g.Colour), design == TileDesign.WakesUp ? 1.5 + state.ToAwake : 2);
            var limit = design == TileDesign.LimitInSight && g.Style.Warning.On ? Cached(g.Style.Warning.Color) : null;
            return new GraphInk(
                design == TileDesign.BehindTheNumber
                    ? DimMiddle(new Rect(0, 0, plot.Right, Canvas.Height), WidthOf(g.Number) * Math.Min(Canvas.Height * 0.6, LargestNumber) + 8)
                    : FadeIn(plot),
                Gradient(WithOpacity(colour, strength), WithOpacity(colour, strength * 0.1)),
                line,
                g.Look == BoxLook.Glow ? RoundPen(Halo(g.Colour), line.Thickness * 2.2) : null,
                limit,
                limit == null ? null : Fixed(new Pen(limit, 1) { DashStyle = new DashStyle(new double[] { 4, 4 }, 0) }));
        }

        /// <summary>The line of the reading with the area under it, and what of it is past the limit, where that shows.</summary>
        private void AreaAndLine(DrawingContext dc, TileDesign design, Gauge g, GraphInk ink, GraphState state, IReadOnlyList<Point> points, double? limit, Rect plot)
        {
            var (area, line) = design switch { TileDesign.WakesUp => (state.Awake, 0.45 + 0.55 * state.Awake), TileDesign.BehindTheNumber => (1, 0.75), _ => (1, 1) };
            if (area < 1) dc.PushOpacity(area);
            dc.DrawGeometry(ink.Area, null, Joined(points, plot.Bottom));
            if (area < 1) dc.Pop();
            if (limit is { } at) PastTheLimit(dc, ink.Limit!, points, at, plot, g.Style.HigherIsWorse, state.Near);
            var trace = Joined(points);
            if (line < 1) dc.PushOpacity(line);
            if (ink.Light != null) dc.DrawGeometry(null, ink.Light, trace);
            dc.DrawGeometry(null, ink.Line, trace);
            if (line < 1) dc.Pop();
        }

        /// <summary>The number at the top of the axis, and the arrow that holds the value and follows the line.</summary>
        private void AxisNumbers(DrawingContext dc, Gauge g, (double Size, double Room) axis, Rect plot, string top, double? end)
        {
            double half = axis.Size * ArrowHeight / 2;
            TopOfAxis(dc, top, plot, axis.Room, axis.Size);
            if (end is { } y && !double.IsNaN(g.Value)) Tag(dc, g.Colour, TextOn(g.Colour), g.Number, plot.Right, y, Math.Clamp(y, plot.Y + half, plot.Bottom - half + 1), axis.Room, axis.Size);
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

        /// <summary>Colours what lies between the line and the limit, on the bad side of it.</summary>
        private void PastTheLimit(DrawingContext dc, Brush colour, IReadOnlyList<Point> points, double limit, Rect plot, bool above, double shown)
        {
            var side = above ? new Rect(plot.X, plot.Y - 2, plot.Width, limit - plot.Y + 2) : new Rect(plot.X, limit, plot.Width, plot.Bottom - limit);
            if (side.Height <= 0) return;
            dc.PushClip(new RectangleGeometry(side));
            dc.PushOpacity(0.5 * shown);
            dc.DrawGeometry(colour, null, Joined(points, limit));
            dc.Pop(); dc.Pop();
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
            state.ToAwake = Awake(Latest(g.Trend.History, AwakeFor), warning.On ? warning.Limit : null, range, g.Style.HigherIsWorse);
            state.ToNear = design == TileDesign.LimitInSight && NearLimit(Latest(g.Trend.History, NearFor), warning.On ? warning.Limit : null, g.Low, g.High, g.Style.HigherIsWorse) ? 1 : 0;

            double low = double.PositiveInfinity, high = double.NegativeInfinity;
            void Hold(double from, double to) { low = Math.Min(low, from); high = Math.Max(high, to); }
            foreach (var trend in faint.Prepend(g.Trend))
                if (Shown(trend, span) is { Length: > 0 } shown) Hold(shown.Min(), g.Trend.WithoutSpike(shown.Max()));      // a spike of a faint line, too, runs off the top
            if (low > high) (low, high) = (g.Low, g.High);      // the readings there are have left the graph
            if (state.ToNear > 0) Hold(warning.Limit, warning.Limit);
            double spread = (high - low) * 0.06, around = spread + range * (0.012 + (design == TileDesign.WakesUp ? 0.12 * (1 - state.ToAwake) : 0));
            double all = Math.Max(high - low + around * 2, range * 0.05), need = Math.Min(high + around, Math.Max(high, g.High));      // no 105 % above a load of 100 %
            if (fresh || need > state.ToHigh || need < state.ToHigh - 1.6 * StepOf(all)) (state.ToHigh, state.Step) = (TopOfScale(need, all), StepOf(all));
            state.ToLow = low - around - spread;
            if (fresh) state.Move(clock, jump: true);
            return state;
        }

        /// <summary>The readings of the time a graph shows, without the gaps.</summary>
        private double[] Shown(ReadingTrend trend, TimeSpan span)
        {
            var since = GraphTime.DisplayTime(trend.History, Overlay!.Now()) - span;
            return trend.History.Samples.Where(s => s.At >= since && !double.IsNaN(s.Value)).Select(s => s.Value).ToArray();
        }

        /// <summary>The readings of the last seconds before the newest one, without the gaps. By time, as some readings come more often than others.</summary>
        private static double[] Latest(ReadingHistory history, double seconds) =>
            history.Samples.Where(s => s.At >= history.Samples[^1].At - TimeSpan.FromSeconds(seconds) && !double.IsNaN(s.Value)).Select(s => s.Value).ToArray();

        /// <summary>How awake a graph is, 0 to 1: by how much the reading moved in the last seconds, and fully past its limit.</summary>
        private static double Awake(double[] latest, double? warning, double range, bool higherIsWorse)
        {
            if (latest.Length == 0) return 0;
            if (warning is { } limit && (higherIsWorse ? latest[^1] > limit : latest[^1] < limit)) return 1;
            return Math.Clamp(((latest.Max() - latest.Min()) / range - 0.05) / 0.08, 0, 1);
        }

        /// <summary>The number at the top of a graph's scale: a round one, at or above the highest reading. The span is what the whole scale covers.</summary>
        public static double TopOfScale(double highest, double span)
        {
            double step = StepOf(span);
            return Math.Ceiling(highest / step - 1e-6) * step;
        }

        private static double StepOf(double span) => ReadingTrend.NiceStep(span / 5);

        /// <summary>Whether one of these readings came near the warning limit, or is past it.</summary>
        public static bool NearLimit(IEnumerable<double> recent, double? warning, double low, double high, bool higherIsWorse) =>
            warning is { } limit && recent.Any(v => Math.Abs(v - limit) < NearPart * (high - low) || (higherIsWorse ? v > limit : v < limit));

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
