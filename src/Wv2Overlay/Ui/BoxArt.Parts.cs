using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {
        private static readonly Brush Track = FaultViewModel.Frozen("#0C1C26"), Outline = FaultViewModel.Frozen("#8FA3B8");
        private static readonly TimeSpan GlideTime = TimeSpan.FromMilliseconds(300);

        /// <summary>How far the meters have moved from the previous reading to the newest; 1 when they stand still.</summary>
        public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
            nameof(Step), typeof(double), typeof(BoxArt), new PropertyMetadata(1.0, (d, _) => ((BoxArt)d).DrawMeters()));
        public double Step { get => (double)GetValue(StepProperty); set => SetValue(StepProperty, value); }

        private MeterGlide? _glide;
        private int _glideCount;

        /// <summary>Starts the meters towards new readings; nothing is animated, or drawn again, when they have not changed.</summary>
        private void Aim(IReadOnlyList<double> values)
        {
            bool first = _glide == null || _glideCount != values.Count;
            if (first) { _glide = new MeterGlide(values.Count); _glideCount = values.Count; }
            if (!_glide!.Aim(values) || first) return;
            var glide = new DoubleAnimation(0, 1, GlideTime);
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(glide, 30);   // otherwise it runs at the screen's full rate
            BeginAnimation(StepProperty, glide);
        }

        /// <summary>One reading as a meter sees it: what it says, where it sits on its scale, and its colours and limits.</summary>
        private sealed class Gauge
        {
            public required string Name { get; init; }
            /// <summary>The names a tile that arranges itself chooses from, the fullest first.</summary>
            public IReadOnlyList<string> Names { get => _names ??= new[] { Name }; set => _names = value; }
            private IReadOnlyList<string>? _names;
            public string Caption { get; init; } = "";
            public required string ValueText { get; init; }
            public string Unit => Trend.Unit;
            /// <summary>The value without its unit.</summary>
            public string Number => Unit.Length > 0 && ValueText.EndsWith(" " + Unit, StringComparison.Ordinal) ? ValueText[..^(Unit.Length + 1)] : ValueText;
            public double Value { get; init; }
            public double Low { get; init; }
            public double High { get; init; }
            public required BoxStyle Style { get; init; }
            public required ReadingTrend Trend { get; init; }
            public BoxLook Look { get; init; }
            /// <summary>Where the meter is drawn right now, which trails <see cref="Value"/> while it glides.</summary>
            public Func<double> Shown { get; set; } = () => double.NaN;

            public double Fraction(double v) => double.IsNaN(v) || High <= Low ? 0 : Math.Clamp((v - Low) / (High - Low), 0, 1);
            public double Level => Fraction(Shown());
            private LevelRule? Rule => BoxStyles.Classify(Style, Value) switch { BoxLevel.Critical => Style.Critical, BoxLevel.Warning => Style.Warning, _ => null };
            /// <summary>The colour of a meter at this reading.</summary>
            public Brush Colour => Cached(Rule?.Color ?? Style.Normal);
            /// <summary>The colour of the value's text: white until a limit is passed.</summary>
            public Brush Ink => Rule is { } rule ? Cached(rule.Color) : Plain;
            /// <summary>The colour of the text within the limits.</summary>
            public Brush Plain { get; init; } = Brushes.White;
            public Brush Normal => Cached(Style.Normal);

            public IReadOnlyList<(double From, double To, ZoneLevel Level)> Zones => MeterMath.Zones(
                Style.Warning.On ? Style.Warning.Limit : null, Style.Critical.On ? Style.Critical.Limit : null, Style.HigherIsWorse, Low, High);

            public Brush ZoneColour(ZoneLevel level) => level == ZoneLevel.Critical ? Cached(Style.Critical.Color) : level == ZoneLevel.Warning ? Cached(Style.Warning.Color) : Normal;
            /// <summary>The empty part of a zone: its colour, faint; the normal stretch is just the dark track.</summary>
            public Brush Faint(ZoneLevel level) => level == ZoneLevel.Normal ? Track : Cached("#4D" + (level == ZoneLevel.Critical ? Style.Critical : Style.Warning).Color.TrimStart('#'));
            public ZoneLevel ZoneAt(double fraction) => Zones.First(z => fraction <= z.To + 1e-9).Level;
        }

        private Gauge GaugeOf(TileViewModel t, ReadingTrend trend, string id)
        {
            var clock = t as ClockTileViewModel;
            return new Gauge
            {
                Name = t.PinLabel,
                Names = NamesOf(t, id),
                Caption = t.SubText,
                Value = trend.Value,
                ValueText = clock != null ? WithUnit(trend, trend.Value) : t.ValueText,
                Low = trend.MeterLow,
                High = clock?.Max ?? trend.MeterHigh,
                Style = Overlay!.StyleOf(id),
                Trend = trend,
                Look = Look,
                Plain = t == Overlay.Checks ? Overlay.ChecksBrush : Brushes.White,
            };
        }

        private List<Gauge> PinGauges()
        {
            var style = Overlay!.StyleOf("pins");
            bool renamed = Overlay.Custom.IsRenamed("pins");
            return Overlay.Tiles.Select((t, i) => new Gauge
            {
                Name = "P" + (i + 1),
                Names = renamed ? new[] { t.PinLabel, "P" + (i + 1) } : new[] { "P" + (i + 1) },
                Value = t.Value,
                ValueText = double.IsNaN(t.Value) ? "\u2014" : Format("A", Overlay.Decimals, t.Value),
                Low = 0,
                High = Overlay.PinTrends[i].MeterHigh,
                Style = style,
                Trend = Overlay.PinTrends[i],
                Look = Look,
            }).ToList();
        }

        internal static Brush TextOn(Brush fill) =>
            fill is SolidColorBrush { Color: var c } && c.R * 0.299 + c.G * 0.587 + c.B * 0.114 > 150 ? Track : Brushes.White;

        /// <summary>A bar that fills to the right, its zones faint until the reading reaches them.</summary>
        private static void Bar(DrawingContext dc, Gauge g, Rect r)
        {
            foreach (var (from, to, level) in g.Zones)
            {
                dc.DrawRectangle(g.Faint(level), null, new Rect(r.X + from * r.Width, r.Y, (to - from) * r.Width, r.Height));
                if (g.Style.HigherIsWorse) continue;
                double lit = Math.Min(to, g.Level) - from;   // where low is bad the bar fills in bands, red first
                if (lit > 0) Lit(dc, g.Look, g.ZoneColour(level), new Rect(r.X + from * r.Width, r.Y, lit * r.Width, r.Height));
            }
            if (g.Style.HigherIsWorse && g.Level > 0) Lit(dc, g.Look, g.Colour, new Rect(r.X, r.Y, g.Level * r.Width, r.Height));
        }

        private static Brush Segment(Gauge g, int i, int count)
        {
            var zone = g.ZoneAt((i + 0.5) / count);
            bool lit = i < g.Level * count;
            return lit ? g.ZoneColour(zone) : g.Faint(zone);
        }

        private static void Segments(DrawingContext dc, Gauge g, Rect r, int count)
        {
            double pitch = r.Width / count;
            for (int i = 0; i < count; i++)
                MeterCell(dc, g, i, count, new Rect(r.X + i * pitch, r.Y, Math.Max(1, pitch - 2), r.Height), 1);
        }

        /// <summary>A point on a circle; 0 degrees is straight up and angles run clockwise.</summary>
        private static Point On(Point centre, double radius, double degrees)
        {
            double a = (degrees - 90) * Math.PI / 180;
            return new Point(centre.X + radius * Math.Cos(a), centre.Y + radius * Math.Sin(a));
        }

        private static void Arc(DrawingContext dc, Point centre, double radius, double from, double to, Brush brush, double thickness, BoxLook look = BoxLook.Flat, PenLineCap cap = PenLineCap.Flat)
        {
            if (to - from < 0.1 || radius <= 0) return;
            var arc = new StreamGeometry();
            using (var g = arc.Open())
            {
                g.BeginFigure(On(centre, radius, from), false, false);
                g.ArcTo(On(centre, radius, to), new Size(radius, radius), 0, to - from > 180, SweepDirection.Clockwise, true, false);
            }
            Stroke(dc, look, arc, new Pen(Shade(look, brush), thickness) { StartLineCap = cap, EndLineCap = cap }, brush);
        }

        private static void Lights(DrawingContext dc, Gauge g, Point centre, double radius, int count, double length)
        {
            for (int i = 0; i < count; i++)
            {
                double angle = -120 + i * 240.0 / (count - 1);
                Stroke(dc, i < g.Level * count ? g.Look : BoxLook.Flat, Segment(g, i, count), Math.Max(2, radius * 0.12), On(centre, radius - length, angle), On(centre, radius, angle));
            }
        }

        private static void Ring(DrawingContext dc, Gauge g, Point centre, double radius, double thickness)
        {
            const double start = -135, sweep = 270;
            foreach (var (from, to, level) in g.Zones)
            {
                Arc(dc, centre, radius, start + from * sweep, start + to * sweep, g.Faint(level), thickness);
                if (!g.Style.HigherIsWorse) Arc(dc, centre, radius, start + from * sweep, start + Math.Min(to, g.Level) * sweep, g.ZoneColour(level), thickness, g.Look);
            }
            if (g.Style.HigherIsWorse) Arc(dc, centre, radius, start, start + g.Level * sweep, g.Colour, thickness, g.Look);
        }

        private static void Needle(DrawingContext dc, Gauge g, Point centre, double radius)
        {
            foreach (var (from, to, level) in g.Zones)
                Arc(dc, centre, radius, -90 + from * 180, -90 + to * 180, g.ZoneColour(level), Math.Max(3, radius * 0.16), g.Look);
            Stroke(dc, g.Look, Brushes.White, Math.Max(2, radius * 0.07), centre, On(centre, radius * 0.82, -90 + g.Level * 180));
            dc.DrawEllipse(Brushes.White, null, centre, Math.Max(2, radius * 0.1), Math.Max(2, radius * 0.1));
        }

        /// <summary>The last minute as a small line with the limits dashed across it.</summary>
        private void Spark(DrawingContext dc, Gauge g, Rect r)
        {
            var (low, high) = ScaleOf(g.Trend);
            double Y(double v) => r.Bottom - (v - low) / (high - low) * r.Height;
            foreach (var rule in new[] { g.Style.Warning, g.Style.Critical })
                if (rule.On && rule.Limit > low && rule.Limit < high)
                    dc.DrawLine(new Pen(Cached(rule.Color), 1) { DashStyle = DashStyles.Dash }, new Point(r.X, Y(rule.Limit)), new Point(r.Right, Y(rule.Limit)));
            var h = g.Trend.History;
            if (h.Samples.Count < 2) return;
            dc.PushClip(new RectangleGeometry(r));
            Stroke(dc, g.Look, PolyLine(h.Samples, GraphTime.DisplayTime(h, Overlay!.Now()), SpanFor(g.Trend.Span), r.X, r.Right, Y), new Pen(g.Normal, 1.5));
            dc.Pop();
        }

        private const string BoltShape = "M54,40 L22,92 L42,92 L32,136 L72,76 L50,76 L64,40 Z";

        /// <summary>The shape of a reading's side gauge: a thermometer, a bolt, a chip, a clock face or a screen.</summary>
        private static Geometry Icon(string id) => id switch
        {
            "totalCurrent" or "totalPower" or "gpuPower" or "avgVoltage" or "pinMax" or "pins" or "pinImbalance" => Geometry.Parse(BoltShape),
            "gpuLoad" or "cpuLoad" or "vramUsed" or "ramUsed" => new RectangleGeometry(new Rect(20, 50, 52, 72), 6, 6),
            "fps" or "fpsLow1" or "fpsLow01" or "frameTime" => new RectangleGeometry(new Rect(10, 58, 72, 56), 6, 6),
            _ when ComponentCatalog.IsClock(id) => new EllipseGeometry(new Point(46, 90), 36, 36),
            _ => new CombinedGeometry(GeometryCombineMode.Union, new RectangleGeometry(new Rect(36, 42, 20, 78), 10, 10), new EllipseGeometry(new Point(46, 116), 18, 18)),
        };

        private static void SideGauge(DrawingContext dc, Gauge g, string id, Rect r)
        {
            var shape = Icon(id);
            var bounds = shape.Bounds;
            double scale = Math.Min(r.Width / bounds.Width, r.Height / bounds.Height);
            dc.PushTransform(new TranslateTransform(r.X + (r.Width - bounds.Width * scale) / 2, r.Y + (r.Height - bounds.Height * scale) / 2));
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.PushTransform(new TranslateTransform(-bounds.X, -bounds.Y));
            if (g.Look == BoxLook.Glow) dc.DrawGeometry(null, new Pen(Halo(g.Colour), 12), shape);
            dc.DrawGeometry(Track, new Pen(Outline, 4), shape);
            dc.PushClip(shape);
            // a thermometer's scale is its stem; the bulb under it is always full
            bool stem = shape is CombinedGeometry;
            double zero = stem ? 104 : bounds.Bottom, one = stem ? 44 : bounds.Top;
            double Y(double f) => zero - f * (zero - one);
            foreach (var (from, to, level) in g.Zones)
                if (level != ZoneLevel.Normal)
                    dc.DrawRectangle(g.Faint(level), null, new Rect(bounds.X, to >= 1 ? bounds.Top : Y(to), bounds.Width, Math.Max(0, Y(from) - (to >= 1 ? bounds.Top : Y(to)))));
            if (!double.IsNaN(g.Value)) Lit(dc, g.Look, g.Colour, new Rect(bounds.X, Y(g.Level), bounds.Width, Math.Max(0, bounds.Bottom - Y(g.Level))));
            dc.Pop();
            dc.Pop(); dc.Pop(); dc.Pop();
        }
    }
}
