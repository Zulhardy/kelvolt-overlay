using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {
        /// <summary>The narrowest canvas the Large designs are laid out for; a narrower box gets the same design, smaller.</summary>
        private const double NarrowestLarge = 480;
        private static readonly Brush Panel = FaultViewModel.Frozen("#B005080A"), Well = FaultViewModel.Frozen("#730C1C26"), Span = FaultViewModel.Frozen("#59FFFFFF"),
            ScaleInk = FaultViewModel.Frozen("#B9C9D9"), Pointer = FaultViewModel.Frozen("#FF5A4D");

        /// <summary>The ten designs of a Large box, all of them shapes only a wide box can take.</summary>
        private void PaintLarge(DrawingContext dc, double width)
        {
            if (Design == BoxDesign.LGraphSpent) { GraphAndTimeSpent(dc, width); return; }
            bool pins = Box!.Tile == null;
            var gauges = pins ? PinGauges() : Box.Tile!.Trend is { } trend ? new List<Gauge> { GaugeOf(Box.Tile, trend, Box.Id) } : null;
            if (gauges == null) return;
            double shrink = Math.Min(1, width / NarrowestLarge), w = Math.Max(width, NarrowestLarge);
            Aim(gauges.Select(g => g.Value).ToArray());
            for (int i = 0; i < gauges.Count; i++) { int at = i; gauges[i].Shown = () => _glide!.At(at, Step); }
            var design = Design;
            void Drawn(DrawingContext d)
            {
                d.PushClip(new RectangleGeometry(new Rect(0, 0, width, CanvasHeight), Corner, Corner));
                d.PushTransform(new TranslateTransform(0, CanvasHeight * (1 - shrink) / 2));
                d.PushTransform(new ScaleTransform(shrink, shrink));
                if (pins) LargePins(d, gauges, design, w);
                else Large(d, gauges[0], design, w);
                d.Pop(); d.Pop(); d.Pop();
            }
            if (design == BoxDesign.LColumns || (design == BoxDesign.LLowNowHigh && pins)) Drawn(dc);      // nothing here glides
            else _meterParts.Add(Drawn);
            if (design != BoxDesign.LReadout) return;
            // the strip is a graph: its own layer, so it glides and flows like the others
            _movingParts.Add(d =>
            {
                d.PushClip(new RectangleGeometry(new Rect(0, 0, width, CanvasHeight), Corner, Corner));
                d.PushTransform(new TranslateTransform(0, CanvasHeight * (1 - shrink) / 2));
                d.PushTransform(new ScaleTransform(shrink, shrink));
                for (int i = 0; i < gauges.Count; i++)
                {
                    var g = gauges[i];
                    if (pins)
                    {
                        double column = w / 6, left = 6 + i * (w - 12) / 6 + 8;
                        Backdrop(d, g.Trend, g.Trend.Line, new Rect(left, 70, column - 18, 22), new Rect(left, 66, column - 18, 28));
                    }
                    else Backdrop(d, g.Trend, g.Normal, new Rect(11, 48, w - 22, 45), new Rect(11, 44, w - 22, 50));
                }
                d.Pop(); d.Pop(); d.Pop();
            });
        }

        /// <summary>Where the words for the highest and lowest sit: by their marks, but never over each other, the name or the edge.</summary>
        public static (double High, double Low) LevelLabels(double highX, double lowX, double width)
        {
            double high = Math.Clamp(highX, 240, width - 50), low = Math.Clamp(lowX, 240, width - 50);
            if (high - low >= 96) return (high, low);
            low = Math.Clamp((high + low) / 2 - 48, 240, width - 146);      // too close: apart around their middle
            return (low + 96, low);
        }

        /// <summary>Where a value sits along a scale that starts at <paramref name="x"/>.</summary>
        private static double Along(Gauge g, double v, double x, double width) => x + g.Fraction(v) * width;

        /// <summary>The worst the reading has been: the highest, or the lowest where low is bad.</summary>
        private static (string Word, double Value) Worst(Gauge g) =>
            g.Style.HigherIsWorse ? ("highest", g.Trend.History.Max) : ("lowest", g.Trend.History.Min);

        private string Write(Gauge g, double v) => WithUnit(g.Trend, v);

        /// <summary>The reading's name at the top left, with its chip or, for the imbalance, its two pins under it.</summary>
        private void LargeHead(DrawingContext dc, Gauge g, double width = 190)
        {
            Text(dc, g.Name, 8, 12, 15, Brushes.White, width, leftAligned: true);
            if (Box!.Id == "pinImbalance") PinNames(dc, 8, 26, width, leftAligned: true);
            else if (g.Caption.Length > 0) Text(dc, g.Caption, 8, 26, 11, Soft, width, leftAligned: true);
        }

        /// <summary>The same reading drawn at another of its values, such as its highest.</summary>
        private static Gauge At(Gauge g, double value) => new Gauge
        {
            Name = g.Name, ValueText = g.ValueText, Value = value, Low = g.Low, High = g.High, Style = g.Style, Trend = g.Trend, Look = g.Look, Shown = () => value,
        };

        private void Large(DrawingContext dc, Gauge g, BoxDesign design, double w)
        {
            var history = g.Trend.History;
            double average = MeterMath.Average(history);
            var (word, worst) = Worst(g);
            switch (design)
            {
                case BoxDesign.LLevel:
                {
                    var bar = new Rect(6, 36, w - 12, 52);     // the limit numbers go under it, clear of the value and the fill
                    LargeHead(dc, g);
                    Bar(dc, g, bar);
                    foreach (var rule in new[] { g.Style.Warning, g.Style.Critical })
                    {
                        if (!rule.On || rule.Limit <= g.Low || rule.Limit >= g.High) continue;
                        double x = Along(g, rule.Limit, bar.X, bar.Width);
                        dc.DrawLine(new Pen(Soft, 1), new Point(x, bar.Bottom), new Point(x, bar.Bottom + 4));
                        Text(dc, Write(g, rule.Limit), g.Style.HigherIsWorse ? x + 3 : x - 3, bar.Bottom + 9, 10, Soft, 60,
                            leftAligned: g.Style.HigherIsWorse, rightAligned: !g.Style.HigherIsWorse);
                    }
                    if (!double.IsNaN(history.Max))
                    {
                        double highX = Along(g, history.Max, bar.X, bar.Width), lowX = Along(g, history.Min, bar.X, bar.Width);
                        var dashed = new Pen(Brushes.White, 1.5) { DashStyle = DashStyles.Dash };
                        foreach (double x in new[] { highX, lowX }) dc.DrawLine(dashed, new Point(x, bar.Y - 2), new Point(x, bar.Bottom + 2));
                        var (highAt, lowAt) = LevelLabels(highX, lowX, w);
                        Text(dc, $"high {Write(g, history.Max)}", highAt, 30, 11, Brushes.White, 90);
                        Text(dc, $"low {Write(g, history.Min)}", lowAt, 30, 11, Brushes.White, 90);
                    }
                    double wide = Math.Min(230, g.ValueText.Length * 20 + 16);
                    dc.DrawRoundedRectangle(Track, null, new Rect(14, 42, wide, 40), 8, 8);
                    Text(dc, g.ValueText, 22, 62, 34, g.Ink, wide - 14, leftAligned: true);
                    break;
                }
                case BoxDesign.LRev:
                {
                    LargeHead(dc, g);
                    const int count = 48;
                    double pitch = (w - 20) / count;
                    for (int i = 0; i < count; i++)
                    {
                        double tall = 12 + 49 * Math.Pow(i / (count - 1.0), 1.6);
                        MeterCell(dc, g, i, count, new Rect(10 + i * pitch, 99 - tall, Math.Max(1, pitch - 2), tall), 1.5);
                    }
                    Text(dc, g.ValueText, w / 2, 24, 32, g.Ink, 200);
                    Text(dc, $"{word} {Write(g, worst)}", w - 8, 12, 11, Soft, 160, rightAligned: true);
                    break;
                }
                case BoxDesign.LPeakHold:
                {
                    LargeHead(dc, g);
                    var top = new Rect(58, 36, w - 172, 28);
                    var bottom = new Rect(58, 70, w - 172, 15);
                    Held(dc, g, top, 56, worst);
                    Held(dc, At(g, average), bottom, 56, average);
                    Text(dc, "NOW", 8, 50, 10, Dim, leftAligned: true);
                    Text(dc, "AVERAGE", 8, 78, 10, Dim, leftAligned: true);
                    Text(dc, Number(g.Trend, g.Low), bottom.X, 95, 10, Dim, leftAligned: true);
                    Text(dc, Number(g.Trend, g.High), bottom.Right, 95, 10, Dim, rightAligned: true);
                    Text(dc, $"white mark = {word} {Write(g, worst)}", w - 8, 12, 11, Soft, 220, rightAligned: true);
                    Text(dc, g.ValueText, w - 8, 52, 24, g.Ink, 100, rightAligned: true);
                    Text(dc, Write(g, average), w - 8, 78, 13, ScaleInk, 90, rightAligned: true);
                    break;
                }
                case BoxDesign.LGauge:
                {
                    LargeHead(dc, g);
                    var tube = new Rect(48, 50, w - 194, 28);
                    Tube(dc, g, tube);
                    for (int i = 0; i <= 8; i++)
                    {
                        double x = tube.X + i * tube.Width / 8;
                        dc.DrawLine(new Pen(Dim, 1), new Point(x, 84), new Point(x, 89));
                        Text(dc, Number(g.Trend, g.Low + (g.High - g.Low) * i / 8), x, 97, 10, Dim);
                    }
                    if (!double.IsNaN(worst)) Triangle(dc, Along(g, worst, tube.X, tube.Width), 48, Brushes.White);
                    Text(dc, $"{word} {Write(g, worst)}", w - 8, 12, 11, Soft, 160, rightAligned: true);
                    Text(dc, g.ValueText, w - 8, 66, 30, g.Ink, 122, rightAligned: true);
                    break;
                }
                case BoxDesign.LRings:
                {
                    LargeHead(dc, g, w * 0.2);
                    var rings = new[] { ("NOW", g.Value, g), ("HIGHEST", history.Max, At(g, history.Max)), ("LOWEST", history.Min, At(g, history.Min)), ("AVERAGE", average, At(g, average)) };
                    double first = w * 0.305, step = w * 0.191;
                    for (int i = 0; i < rings.Length; i++)
                    {
                        var (name, v, gauge) = rings[i];
                        var centre = new Point(first + i * step, 48);
                        double radius = Math.Min(i == 0 ? 38 : 31, step / 2 - 6);
                        Ring(dc, gauge, centre, radius, i == 0 ? 9 : 7);
                        Text(dc, Write(g, v), centre.X, centre.Y, i == 0 ? 15 : 13, gauge.Ink, radius * 1.7);
                        Text(dc, name, centre.X, 97, 10, Dim);
                    }
                    break;
                }
                case BoxDesign.LTuner:
                {
                    LargeHead(dc, g);
                    double x0 = 20, length = w - 40, y = 68;
                    Ruler(dc, g, x0, length, y);
                    double at = Along(g, g.Shown(), x0, length), window = Math.Clamp(at, 270, w - 70);
                    Stroke(dc, g.Look, Pointer, 2.5, new Point(at, 36), new Point(at, 78));
                    dc.DrawRoundedRectangle(Track, new Pen(Pointer, 1.5), new Rect(window - 60, 6, 120, 28), 6, 6);
                    Text(dc, g.ValueText, window, 20, 19, g.Ink, 112);
                    if (!double.IsNaN(history.Max)) Triangle(dc, Along(g, history.Max, x0, length), 57, HighBrush);
                    if (!double.IsNaN(history.Min)) Triangle(dc, Along(g, history.Min, x0, length), 57, LowBrush);
                    break;
                }
                case BoxDesign.LReadout:
                {
                    dc.DrawRoundedRectangle(Panel, null, new Rect(6, 6, w - 12, 92), 6, 6);
                    LargeHead(dc, g, Math.Min(190, w * 0.45 - 105));
                    Text(dc, g.ValueText, w * 0.45, 28, 28, g.Ink, 90, rightAligned: true);
                    int i = 0;
                    foreach (var (name, v) in new[] { ("MIN", history.Min), ("AVG", average), ("MAX", history.Max) })
                    {
                        double x = w * (0.59 + 0.135 * i++);
                        Text(dc, name, x, 18, 10, Dim);
                        Text(dc, Write(g, v), x, 35, 16, g.Normal, w * 0.12);
                    }
                    break;
                }
                case BoxDesign.LColumns:
                    LargeHead(dc, g);
                    Columns(dc, g, new Rect(11, 34, w - 22, 66), 42);
                    Text(dc, g.ValueText, w - 8, 19, 23, g.Ink, 180, rightAligned: true);
                    break;
                default:   // LLowNowHigh
                {
                    dc.DrawRoundedRectangle(Wash(g), null, new Rect(6, 6, w - 12, 76), 6, 6);
                    LargeHead(dc, g, w * 0.3);
                    Text(dc, g.ValueText, w / 2, 45, 42, g.Ink, w * 0.4);
                    Text(dc, "LOWEST", w * 0.19, 46, 10, Dim);
                    Text(dc, Write(g, history.Min), w * 0.19, 64, 21, LowBrush, w * 0.2);
                    Text(dc, "HIGHEST", w * 0.81, 46, 10, Dim);
                    Text(dc, Write(g, history.Max), w * 0.81, 64, 21, HighBrush, w * 0.2);
                    var track = new Rect(11, 90, w - 22, 7);
                    dc.DrawRoundedRectangle(Track, null, track, 3, 3);
                    if (!double.IsNaN(history.Min))
                        dc.DrawRectangle(Span, null, new Rect(Along(g, history.Min, track.X, track.Width), track.Y, Math.Max(1, (g.Fraction(history.Max) - g.Fraction(history.Min)) * track.Width), track.Height));
                    var dot = new Point(Along(g, g.Shown(), track.X, track.Width), track.Y + 3.5);
                    if (g.Look == BoxLook.Glow) dc.DrawEllipse(Halo(g.Colour), null, dot, 11, 11);
                    dc.DrawEllipse(Shade(g.Look, g.Colour), new Pen(Brushes.White, 1.5), dot, 6, 6);
                    break;
                }
            }
        }

        /// <summary>The ten designs again, each for six pins at once.</summary>
        private void LargePins(DrawingContext dc, List<Gauge> pins, BoxDesign design, double w)
        {
            double column = w / 6;
            for (int i = 0; i < pins.Count; i++)
            {
                var g = pins[i];
                var history = g.Trend.History;
                var (word, worst) = Worst(g);
                var own = g.Trend.Line;
                double row = 5 + i * 16.2, cx = (i + 0.5) * column;
                // the three by two designs
                double cell = w / 3, x = i % 3 * cell + 6, y = i / 3 * 52.0 + 2;
                void Cell()
                {
                    Text(dc, g.Name, x, y + 9, 11, Soft, leftAligned: true);
                    Text(dc, g.ValueText, x + cell - 12, y + 10, 14, g.Ink, cell - 40, rightAligned: true);
                }
                switch (design)
                {
                    case BoxDesign.LLevel:
                        Text(dc, g.Name, 8, row + 7, 11, Soft, leftAligned: true);
                        Bar(dc, g, new Rect(30, row + 1, w - 90, 12));
                        if (!double.IsNaN(history.Max)) dc.DrawRectangle(Brushes.White, null, new Rect(Along(g, history.Max, 30, w - 90) - 1, row, 2, 14));
                        Text(dc, g.ValueText, w - 8, row + 7, 12, g.Ink, 50, rightAligned: true);
                        break;
                    case BoxDesign.LPeakHold:
                        Text(dc, g.Name, 8, row + 7, 11, Soft, leftAligned: true);
                        Held(dc, g, new Rect(30, row + 2, w - 90, 10), 48, worst);
                        Text(dc, g.ValueText, w - 8, row + 7, 12, g.Ink, 50, rightAligned: true);
                        break;
                    case BoxDesign.LRev:
                        Cell();
                        for (int s = 0; s < 24; s++)
                        {
                            double tall = 7 + 20 * Math.Pow(s / 23.0, 1.6), pitch = (cell - 12) / 24;
                            MeterCell(dc, g, s, 24, new Rect(x + s * pitch, y + 46 - tall, Math.Max(1, pitch - 1.5), tall));
                        }
                        break;
                    case BoxDesign.LGauge:
                        Cell();
                        Tube(dc, g, new Rect(x + 16, y + 24, cell - 30, 13));
                        break;
                    case BoxDesign.LColumns:
                        Cell();
                        Columns(dc, g, new Rect(x, y + 19, cell - 12, 28), 30);
                        break;
                    case BoxDesign.LRings:
                    {
                        double radius = Math.Min(30, column / 2 - 8);
                        var centre = new Point(cx, 42);
                        Ring(dc, g, centre, radius, 7);
                        Text(dc, g.ValueText, cx, centre.Y, 13, g.Ink, radius * 1.6);
                        Text(dc, g.Name, cx, 82, 11, Soft);
                        Text(dc, "highest " + Number(g.Trend, history.Max), cx, 95, 10, ScaleInk, column - 4);
                        break;
                    }
                    case BoxDesign.LTuner:
                    {
                        if (i == 0)
                        {
                            Text(dc, "Pins", 8, 12, 15, Brushes.White, leftAligned: true);
                            Ruler(dc, g, 20, w - 40, 72);
                        }
                        double at = Along(g, g.Shown(), 20, w - 40);
                        Stroke(dc, g.Look, own, 2, new Point(at, 36), new Point(at, 72));
                        Text(dc, $"{g.Name}  {g.ValueText}", 100 + (i + 0.5) * (w - 110) / 6, 20, 12, own, (w - 110) / 6 - 4);
                        break;
                    }
                    case BoxDesign.LReadout:
                        if (i == 0) dc.DrawRoundedRectangle(Panel, null, new Rect(6, 6, w - 12, 92), 6, 6);
                        double left = 6 + i * (w - 12) / 6 + 8;
                        Text(dc, "PIN " + (i + 1), left, 18, 11, own, leftAligned: true);
                        Text(dc, g.ValueText, left, 44, 22, g.Ink, column - 14, leftAligned: true);
                        Text(dc, $"{Number(g.Trend, history.Min)} \u2013 {Number(g.Trend, history.Max)}", left, 63, 10, Dim, column - 14, leftAligned: true);
                        break;
                    default:   // LLowNowHigh
                    {
                        var box = new Rect(i * column + 5, 6, column - 8, 92);
                        dc.DrawRoundedRectangle(Shade(g.Look, Wash(g)), null, box, 6, 6);
                        if (g.Look == BoxLook.Glow) dc.DrawRoundedRectangle(null, new Pen(Halo(g.Colour), 4), box, 6, 6);   // round it only: a light under it would darken the wash
                        double mid = box.X + box.Width / 2;
                        Text(dc, "PIN " + (i + 1), mid, 18, 11, Soft);
                        Text(dc, g.ValueText, mid, 48, 26, g.Ink, box.Width - 6);
                        Text(dc, "high " + Number(g.Trend, history.Max), mid, 73, 11, HighBrush, box.Width - 4);
                        Text(dc, "low " + Number(g.Trend, history.Min), mid, 88, 11, LowBrush, box.Width - 4);
                        break;
                    }
                }
            }
        }

        /// <summary>The level's colour washed over the box once a limit is passed; a plain dark well until then.</summary>
        private static Brush Wash(Gauge g) => BoxStyles.Classify(g.Style, g.Value) == BoxLevel.Normal || g.Colour is not SolidColorBrush { Color: var c }
            ? Well : Cached($"#47{c.R:X2}{c.G:X2}{c.B:X2}");

        /// <summary>Segments with a white outline on the one the held value reaches.</summary>
        private static void Held(DrawingContext dc, Gauge g, Rect r, int count, double held)
        {
            Segments(dc, g, r, count);
            if (double.IsNaN(held)) return;
            double pitch = r.Width / count;
            int at = Math.Clamp((int)Math.Round(g.Fraction(held) * count) - 1, 0, count - 1);
            dc.DrawRectangle(null, new Pen(Brushes.White, 1.5), new Rect(r.X + at * pitch, r.Y - 1.5, Math.Max(1, pitch - 2), r.Height + 3));
        }

        /// <summary>The side gauge lying down: a tube with its zones in the glass and a bulb that keeps the colour of the scale's start.</summary>
        private static void Tube(DrawingContext dc, Gauge g, Rect r)
        {
            var glass = new RectangleGeometry(r, r.Height / 2, r.Height / 2);
            if (g.Look == BoxLook.Glow) dc.DrawGeometry(null, new Pen(Halo(g.Colour), 10), glass);
            dc.DrawGeometry(Track, null, glass);
            dc.PushClip(glass);
            Bar(dc, g, r);
            dc.Pop();
            var outline = new Pen(Outline, 1.5);
            dc.DrawGeometry(null, outline, glass);
            var start = g.Style.HigherIsWorse ? g.Normal : g.ZoneColour(g.ZoneAt(0));
            dc.DrawEllipse(start, outline, new Point(r.X, r.Y + r.Height / 2), r.Height * 0.8, r.Height * 0.8);
        }

        /// <summary>A scale like a radio's, with the zones along it.</summary>
        private void Ruler(DrawingContext dc, Gauge g, double x, double width, double y)
        {
            foreach (var (from, to, level) in g.Zones)
            {
                if (level == ZoneLevel.Normal) continue;
                dc.PushOpacity(0.55);
                dc.DrawRectangle(g.ZoneColour(level), null, new Rect(x + from * width, y - 10, (to - from) * width, 10));
                dc.Pop();
            }
            dc.DrawLine(new Pen(ScaleInk, 1.5), new Point(x, y), new Point(x + width, y));
            for (int i = 0; i <= 50; i++)
            {
                double at = x + i * width / 50;
                bool major = i % 5 == 0;
                dc.DrawLine(new Pen(ScaleInk, major ? 1.5 : 0.8), new Point(at, y), new Point(at, y + (major ? 9 : 5)));
                if (major) Text(dc, Number(g.Trend, g.Low + (g.High - g.Low) * i / 50), at, y + 19, 10, Dim);
            }
        }

        private static void Triangle(DrawingContext dc, double x, double tip, Brush brush)
        {
            var shape = new StreamGeometry();
            using (var s = shape.Open())
            {
                s.BeginFigure(new Point(x, tip), true, true);
                s.LineTo(new Point(x - 5, tip - 8), false, false);
                s.LineTo(new Point(x + 5, tip - 8), false, false);
            }
            dc.DrawGeometry(brush, null, shape);
        }

        /// <summary>The newest readings as upright bars in their level's colour, older ones fainter, with the limits dashed across.</summary>
        private void Columns(DrawingContext dc, Gauge g, Rect r, int count)
        {
            var (low, high) = ScaleOf(g.Trend);
            double Y(double v) => r.Bottom - Math.Clamp((v - low) / (high - low), 0, 1) * r.Height;
            var samples = g.Trend.History.Samples;
            int first = Math.Max(0, samples.Count - count);
            double pitch = r.Width / count;
            for (int i = first; i < samples.Count; i++)
            {
                double v = samples[i].Value;
                if (double.IsNaN(v)) continue;
                int at = count - (samples.Count - i);
                double top = Math.Min(Y(v), r.Bottom - 2);
                dc.PushOpacity(0.45 + 0.55 * at / count);
                Lit(dc, g.Look, Cached(BoxStyles.ColorFor(g.Style, BoxStyles.Classify(g.Style, v))), new Rect(r.X + at * pitch, top, Math.Max(1, pitch - 2), r.Bottom - top));
                dc.Pop();
            }
            foreach (var rule in new[] { g.Style.Warning, g.Style.Critical })
                if (rule.On && rule.Limit >= low && rule.Limit <= high)
                    dc.DrawLine(new Pen(Cached(rule.Color), 1) { DashStyle = DashStyles.Dash }, new Point(r.X, Y(rule.Limit)), new Point(r.Right, Y(rule.Limit)));
        }

        /// <summary>The graph with its extras, and beside it how long the reading sat at each height; the pins get a bar each instead.</summary>
        private void GraphAndTimeSpent(DrawingContext dc, double width)
        {
            var t = Box!.Tile;
            double graph = width < 360 ? width : width * 0.79;
            if (t == null)
            {
                PinLines(dc, graph, 0, 0, graph);
                if (graph >= width) return;
                var pins = PinGauges();
                for (int i = 0; i < pins.Count; i++)
                {
                    double row = 8 + i * 15.5, x = graph + 18, length = width - x - 44;
                    Text(dc, pins[i].Name, graph + 2, row + 6, 10, Soft, leftAligned: true);
                    if (length > 0) Lit(dc, pins[i].Look, pins[i].Trend.Line, new Rect(x, row + 1, pins[i].Fraction(pins[i].Value) * length, 10));
                    Text(dc, pins[i].ValueText, width - 6, row + 6, 11, pins[i].Ink, 38, rightAligned: true);
                }
                return;
            }
            if (t.Trend is not { } trend) return;
            var gauge = GaugeOf(t, trend, Box.Id);
            var extras = BoxStyles.HasGraph(Box.Id) ? Overlay!.StyleOf(Box.Id) : null;
            Graph(dc, Title(t), trend, 0, graph, 0, extras: extras);
            PinNames(dc, graph / 2, 27, graph - 16);
            if (graph >= width) return;

            const int bins = 12;
            double side = graph + 8, room = width - side - 8;
            Text(dc, "TIME SPENT", width - 8, 12, 10, Dim, room, rightAligned: true);
            double least = trend.History.Samples.Where(s => !double.IsNaN(s.Value)).Select(s => s.Value).DefaultIfEmpty(double.NaN).Min();
            double most = trend.History.Samples.Where(s => !double.IsNaN(s.Value)).Select(s => s.Value).DefaultIfEmpty(double.NaN).Max();
            if (double.IsNaN(least)) return;
            var counts = MeterMath.TimeSpent(trend.History, bins, least, most);
            double step = (most - least) / bins;
            for (int i = 0; i < bins; i++)
            {
                var colour = Cached(BoxStyles.ColorFor(gauge.Style, BoxStyles.Classify(gauge.Style, least + (i + 0.5) * step)));
                Lit(dc, gauge.Look, colour, new Rect(side, 83 - i * 5.3, Math.Max(1, counts[i] / (double)Math.Max(1, counts.Max()) * room), 4.6));
            }
            Text(dc, $"{Write(gauge, least)} to {Write(gauge, most)}", side, 96, 10, Dim, room, leftAligned: true);
        }
    }
}
