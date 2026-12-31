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
            /// <summary>Set where the value is written in another unit than the one the meter is scaled in.</summary>
            public string? WrittenUnit { get; init; }
            public string Unit => WrittenUnit ?? Trend.Unit;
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
                WrittenUnit = id == "wvFan" && t.ValueText.EndsWith(" RPM", StringComparison.Ordinal) ? "RPM" : null,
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
    }
}
