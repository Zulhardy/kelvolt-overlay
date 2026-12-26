using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {
        /// <summary>The narrowest canvas the designs are laid out for.</summary>
        private const double Narrowest = 70;

        private string _painted = "";

        /// <summary>True for a design whose picture only changes when a reading does.</summary>
        private bool Stands => NewDesign == null ? !BoxDesigns.ShowsGraph(Design) : _movingParts.Count == 0 || NewDesign == TileDesign.SpinningFan;

        /// <summary>Everything such a picture depends on, so a poll that changes none of it paints nothing.</summary>
        private string Showing()
        {
            var parts = new List<object?> { Design, Swapped, Box?.Id, Box?.SizedByBox, Overlay!.Decimals, Overlay.FlowingGraphs, Overlay.Look };
            if (NewDesign != null || !BoxDesigns.IsSmall(Design))       // the highest and lowest beside it, and the Hot Spot's lead over the core
            {
                foreach (var trend in Box?.Tile?.Trend is { } shown ? new[] { shown } : Overlay.PinTrends.ToArray())
                {
                    parts.Add(trend.History.Max); parts.Add(trend.History.Min);
                }
                if (Box?.Id == "gpuHotSpot" && Design < BoxDesign.LLevel) parts.Add(Overlay.HotSpotGap.Samples.Count > 0 ? Overlay.HotSpotGap.Samples[^1].Value : null);
                if (Design is BoxDesign.LPeakHold or BoxDesign.LRings or BoxDesign.LReadout)   // the average, written to what the box shows of it
                    foreach (var trend in Box?.Tile?.Trend is { } averaged ? new[] { averaged } : Overlay.PinTrends.ToArray())
                        parts.Add(Display.MeterMath.Average(trend.History).ToString("0.000", CultureInfo.InvariantCulture));
            }
            var tiles = Box?.Tile is { } one ? new[] { one } : Overlay.Tiles.ToArray();
            if (Box?.Id == "pinImbalance") tiles = tiles.Concat(Overlay.Tiles).ToArray();
            foreach (var t in tiles) parts.AddRange(new object?[] { t.PinLabel, t.SubText, t.ValueText, t.Value, t.BoxOpacity, t.ContentOpacity, t.Glow, t.AlarmBrush, t.Trend?.Value });
            if (Box?.Id == "gpuFan") foreach (var fan in Overlay.FanTrends) { parts.Add(fan.Value); parts.Add(fan.History.Max); }
            if (Box?.Id == "checks") foreach (var check in Overlay.Faults) parts.Add(check.StateText);
            parts.Add(Overlay.StyleOf(Box?.Tile == null ? "pins" : Box.Id));
            // a trace, and the graph behind a large number, move with time even when the number stands still
            if (Design is BoxDesign.STrace or BoxDesign.MNumber or BoxDesign.LColumns)
                foreach (var trend in Box?.Tile?.Trend is { } own ? new[] { own } : Overlay.PinTrends.ToArray())
                    parts.Add(trend.History.Samples.Count > 0 ? trend.History.Samples[^1].At : null);
            return string.Join("|", parts);
        }

        /// <summary>Paints again, unless it would come out the same.</summary>
        private void Repaint()
        {
            if (Box != null && Overlay != null && Stands && _painted == Showing()) return;
            InvalidateVisual();
        }

        /// <summary>
        /// One of the nine Small designs, filling the box from <paramref name="x"/> for <paramref name="width"/>: a whole Small box, or a half of a
        /// Medium one. All of it is drawn on the meters' layer, so they can glide.
        /// </summary>
        private void PaintPanel(BoxDesign design, double x, double width, double boxWidth)
        {
            bool pins = Box!.Tile == null;
            var gauges = pins ? PinGauges() : Box.Tile!.Trend is { } trend ? new List<Gauge> { GaugeOf(Box.Tile, trend, Box.Id) } : null;
            if (gauges == null) return;
            // a box much taller than it is wide gets the same design, smaller and in the middle
            double shrink = Math.Min(1, width / Narrowest);
            width = Math.Max(width, Narrowest);
            Aim(gauges.Select(g => g.Value).ToArray());
            for (int i = 0; i < gauges.Count; i++) { int at = i; gauges[i].Shown = () => _glide!.At(at, Step); }
            _meterParts.Add(dc =>
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, boxWidth, CanvasHeight), Corner, Corner));
                dc.PushClip(new RectangleGeometry(new Rect(x, 0, width * shrink, CanvasHeight)));
                dc.PushTransform(new TranslateTransform(x, CanvasHeight * (1 - shrink) / 2));
                dc.PushTransform(new ScaleTransform(shrink, shrink));
                if (pins) SmallPins(dc, gauges, design, width);
                else if (Box.Id == "pinImbalance") SmallImbalance(dc, gauges[0], design, width);
                else Small(dc, gauges[0], design, width, CanvasHeight);
                dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
            });
        }

        private void Small(DrawingContext dc, Gauge g, BoxDesign design, double w, double h)
        {
            double mid = w / 2, fit = w - 8;
            bool named = g.Caption.Length > 0;
            void Heading(Brush brush)
            {
                Text(dc, g.Name, mid, named ? 12 : 15, BoxText.Title, brush, fit);
                if (named) Text(dc, g.Caption, mid, 27, BoxText.Caption, Soft, fit);
            }
            void Caption_(Brush brush)
            {
                Text(dc, g.Name, 8, 13, 15, brush, w - 16, leftAligned: true);
                if (named) Text(dc, g.Caption, 8, 27, 11, Soft, w - 16, leftAligned: true);
            }
            double top = named ? 36 : 27;   // where the instrument may start

            switch (design)
            {
                case BoxDesign.SFill:
                {
                    // one block in the level's colour; where low is bad, a band for each zone the fill has reached
                    var bands = new List<(Rect Area, Brush Fill)>();
                    if (g.Style.HigherIsWorse) { if (g.Level > 0) bands.Add((new Rect(0, h * (1 - g.Level), w, h * g.Level), g.Colour)); }
                    else
                        foreach (var (from, to, level) in g.Zones)
                        {
                            double up = Math.Min(to, g.Level);
                            if (up > from) bands.Add((new Rect(0, h * (1 - up), w, h * (up - from)), g.ZoneColour(level)));
                        }
                    foreach (var (area, fill) in bands) Flood(dc, g.Look, fill, area, edge: false);
                    if (bands.Count > 0) Edge(dc, g.Look, new Rect(0, h * (1 - g.Level), w, h * g.Level));   // one edge round the whole fill
                    var bare = new Rect(0, 0, w, h * (1 - g.Level));
                    // white on the dark box; over each band, the colour that reads on it
                    void Over(string text, double y, double size)
                    {
                        // where two colours meet behind the text, neither suits all of it: a dark patch under it instead
                        if (bands.Any(b => b.Area.Top > y - size * 0.45 && b.Area.Top < y + size * 0.45))
                        {
                            double wide = Math.Min(fit, text.Length * size * 0.56 + 10);
                            dc.DrawRoundedRectangle(Track, null, new Rect(mid - wide / 2, y - size * 0.6, wide, size * 1.2), 5, 5);
                            Text(dc, text, mid, y, size, Brushes.White, fit);
                            return;
                        }
                        foreach (var (area, brush) in bands.Select(b => (b.Area, TextOn(b.Fill))).Prepend((bare, Brushes.White)))
                        {
                            dc.PushClip(new RectangleGeometry(area));
                            Text(dc, text, mid, y, size, brush, fit);
                            dc.Pop();
                        }
                    }
                    Over(g.Name, named ? 12 : 15, BoxText.Title);
                    if (named) Over(g.Caption, 27, BoxText.Caption);
                    Over(g.ValueText, h - 19, BoxText.Value);
                    break;
                }
                case BoxDesign.SLights:
                {
                    Heading(Brushes.White);
                    double radius = Math.Max(12, Math.Min(mid - 8, (h - top - 4) / 1.5));
                    var centre = new Point(mid, top + radius + 2);
                    Lights(dc, g, centre, radius, 17, radius * 0.28);
                    Text(dc, g.ValueText, mid, centre.Y + radius * 0.1, radius * 0.55, g.Ink, radius * 1.2);
                    break;
                }
                case BoxDesign.SVu:
                {
                    Heading(Brushes.White);
                    double tall = Math.Clamp(h - top - 40, 12, 28);
                    Text(dc, g.ValueText, mid, top + 17, BoxText.Value, g.Ink, fit);
                    Segments(dc, g, new Rect(8, h - 8 - tall, w - 16, tall), w > 220 ? 36 : 18);
                    break;
                }
                case BoxDesign.SGauge:
                    Heading(Brushes.White);
                    SideGauge(dc, g, Box!.Id, new Rect(6, top + 2, w * 0.3, h - top - 8));
                    Text(dc, g.ValueText, w * 0.67, (top + h) / 2, BoxText.Value, g.Ink, w * 0.6);
                    break;
                case BoxDesign.SRing:
                {
                    Heading(Brushes.White);
                    double radius = Math.Max(10, Math.Min(mid - 8, (h - top - 6) / 1.75));
                    var centre = new Point(mid, top + radius + 4);
                    Ring(dc, g, centre, radius, radius * 0.22);
                    Text(dc, g.ValueText, mid, centre.Y, radius * 0.55, g.Ink, radius * 1.6);
                    break;
                }
                case BoxDesign.SMonitor:
                    Caption_(g.Normal);
                    Text(dc, g.ValueText, w - 8, h - 36, 32, g.Ink, fit, rightAligned: true);
                    Bar(dc, g, new Rect(8, h - 14, w - 16, 7));
                    break;
                case BoxDesign.STrace:
                    Caption_(Brushes.White);
                    Text(dc, g.ValueText, w - 8, named ? 40 : 33, 20, g.Ink, fit, rightAligned: true);
                    Spark(dc, g, new Rect(8, 54, w - 16, h - 60));
                    break;
                case BoxDesign.SNeedle:
                {
                    Heading(Brushes.White);
                    double radius = Math.Max(10, Math.Min(mid - 10, h - top - 28));   // the value goes under the hub
                    var centre = new Point(mid, top + radius + 3);
                    Needle(dc, g, centre, radius);
                    Text(dc, g.ValueText, mid, h - 10, 17, g.Ink, fit);
                    break;
                }
                default:   // SPlain
                    Text(dc, g.Name, mid, named ? 18 : 24, BoxText.Title, Brushes.White, fit);
                    if (named) Text(dc, g.Caption, mid, 35, BoxText.Caption, Soft, fit);
                    Text(dc, g.ValueText, mid, named ? 68 : 66, 36, g.Ink, fit);
                    break;
            }
        }

        /// <summary>The two pins being compared, along the bottom of every Imbalance design.</summary>
        private void PinTags(DrawingContext dc, double left, double width, double y)
        {
            var amps = Overlay!.Tiles.Select(t => t.Value).ToArray();
            var (high, low) = MeterMath.PinExtremes(amps);
            double half = width / 2;
            string Tag(string word, int pin) => pin < 0 ? word + " \u2014" : $"{word} P{pin + 1} {Format("A", Overlay.Decimals, amps[pin])} A";
            for (int i = 0; i < 2; i++)
            {
                var box = new Rect(left + i * half + 3, y, half - 6, 14);
                dc.DrawRoundedRectangle(Track, null, box, 4, 4);
                Text(dc, i == 0 ? Tag("High", high) : Tag("Low", low), box.X + box.Width / 2, y + 7, 10, Brushes.White, box.Width - 4);
            }
        }

        private void SmallImbalance(DrawingContext dc, Gauge g, BoxDesign design, double w)
        {
            const double content = 86;
            var gauge = new Gauge
            {
                Name = g.Name, ValueText = g.ValueText, Value = g.Value, Low = g.Low, High = g.High, Style = g.Style, Trend = g.Trend, Shown = g.Shown, Look = g.Look,
            };                                                          // without its caption: the two tags say which pins
            if (design == BoxDesign.SGauge)
            {
                Text(dc, gauge.Name, w / 2, 12, BoxText.Title, Brushes.White, w - 8);
                var pins = PinGauges();
                var (high, low) = MeterMath.PinExtremes(pins.Select(p => p.Value).ToArray());
                double pitch = (w - 12) / pins.Count;
                for (int i = 0; i < pins.Count; i++)
                {
                    double x = 6 + i * pitch, tall = 40 * pins[i].Fraction(pins[i].Value);
                    Lit(dc, gauge.Look, i == high || i == low ? gauge.Colour : Dim, new Rect(x + 1, 62 - tall, pitch - 3, tall), 2);
                    Text(dc, "P" + (i + 1), x + pitch / 2, 69, 9, Soft);
                }
                Text(dc, "Gap " + gauge.ValueText, w / 2, 80, 13, gauge.Ink, w - 8);
            }
            else Small(dc, gauge, design, w, content);
            double tags = Math.Min(w, 220);
            PinTags(dc, (w - tags) / 2, tags, content + 2);
        }

        /// <summary>The same nine designs, each shrunk to six.</summary>
        private void SmallPins(DrawingContext dc, List<Gauge> pins, BoxDesign design, double w)
        {
            for (int i = 0; i < pins.Count; i++)
            {
                var g = pins[i];
                if (design is BoxDesign.SFill or BoxDesign.SGauge)   // six upright columns
                {
                    double pitch = (w - 4) / 6, x = 2 + i * pitch, cx = x + pitch / 2;
                    double half = (design == BoxDesign.SFill ? pitch - 4 : pitch * 0.45) / 2, round = design == BoxDesign.SFill ? 2 : half;
                    var tube = new Rect(cx - half, 17, half * 2, 68);
                    dc.DrawRoundedRectangle(Track, new Pen(design == BoxDesign.SFill ? Track : Outline, 1), tube, round, round);
                    double tall = tube.Height * g.Level;
                    if (tall > 0) Lit(dc, g.Look, g.Colour, new Rect(tube.X, tube.Bottom - tall, tube.Width, tall), round);
                    Text(dc, g.Name, cx, 9, 10, Soft);
                    Text(dc, g.ValueText, cx, 95, 10, g.Ink, pitch - 1);
                }
                else if (design == BoxDesign.SVu)                    // six rows
                {
                    double y = 2 + i * 17;
                    Text(dc, g.Name, 4, y + 8, 10, Soft, leftAligned: true);
                    Segments(dc, g, new Rect(20, y + 3, w - 64, 10), 14);
                    Text(dc, g.ValueText, w - 4, y + 8, 10, g.Ink, 38, rightAligned: true);
                }
                else if (design == BoxDesign.SMonitor)               // two by three
                {
                    double cw = w / 2, x = i % 2 * cw, y = i / 2 * 34.0;
                    Text(dc, g.Name, x + 6, y + 13, 11, g.Normal, leftAligned: true);
                    Text(dc, g.ValueText, x + cw - 6, y + 14, 16, g.Ink, cw - 30, rightAligned: true);
                    Bar(dc, g, new Rect(x + 6, y + 26, cw - 12, 4));
                }
                else                                                 // three by two, or six across where there is room
                {
                    int across = w >= 220 ? 6 : 3;
                    double cw = w / across, x = i % across * cw, y = across == 6 ? 24 : i / 3 * 52.0, cx = x + cw / 2, radius = Math.Min(18, cw / 2 - 4);
                    switch (design)
                    {
                        case BoxDesign.SLights:
                            Lights(dc, g, new Point(cx, y + 22), radius, 11, 6);
                            Text(dc, g.ValueText, cx, y + 26, 11, g.Ink, radius * 1.7);
                            Text(dc, g.Name, cx, y + 43, 10, Soft);
                            break;
                        case BoxDesign.SRing:
                            Ring(dc, g, new Point(cx, y + 21), radius, 4);
                            Text(dc, g.ValueText, cx, y + 21, 11, g.Ink, radius * 1.6);
                            Text(dc, g.Name, cx, y + 45, 10, Soft);
                            break;
                        case BoxDesign.STrace:
                            Text(dc, g.Name, x + 4, y + 10, 10, Soft, leftAligned: true);
                            Text(dc, g.ValueText, x + cw - 4, y + 10, 11, g.Ink, cw - 20, rightAligned: true);
                            Spark(dc, g, new Rect(x + 3, y + 19, cw - 6, 28));
                            break;
                        case BoxDesign.SNeedle:
                            Needle(dc, g, new Point(cx, y + 24), radius);
                            Text(dc, g.ValueText, cx, y + 35, 11, g.Ink, cw - 4);
                            Text(dc, g.Name, cx, y + 46, 9, Soft);
                            break;
                        default:
                            Text(dc, g.Name, cx, y + 12, 11, Soft);
                            Text(dc, g.ValueText, cx, y + 33, 17, g.Ink, cw - 4);
                            break;
                    }
                }
            }
        }
    }
}
