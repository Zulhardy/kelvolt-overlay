using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The designs that show a reading as a meter, from Fill to Lowest, now, highest, on a tile that arranges itself.</summary>
    public sealed partial class BoxArt
    {
        /// <summary>A bar under the words needs a tile at least this high. A narrower bar than this would be squeezed, so it is left out.</summary>
        private const double BarFrom = 48, NarrowestBar = 36;

        /// <summary>In a tile lower than this an outline would touch the words.</summary>
        private const double LowestOutline = 24;

        /// <summary>The smallest ring, and the smallest lights and dial, which have finer parts.</summary>
        private const double SmallestRing = 10, SmallestDial = 13;

        /// <summary>Lies over a fill, so that white can be read on nearly every colour.</summary>
        private static readonly SolidColorBrush Calming = (SolidColorBrush)FaultViewModel.Frozen("#5707131B");
        private static readonly Brush Been = FaultViewModel.Frozen("#73FFFFFF");
        private static readonly Pen DotEdge = Fixed(new Pen(Brushes.White, 1.5));

        /// <summary>Starts the meters of these readings towards their newest values.</summary>
        private void Glide(IReadOnlyList<Gauge> gauges)
        {
            Aim(gauges.Select(g => g.Value).ToArray());
            for (int i = 0; i < gauges.Count; i++) { int at = i; gauges[i].Shown = () => _glide!.At(at, Step); }
        }

        /// <summary>One reading in one of the eleven designs. The words stand still; the meter is drawn on its own layer, so it can glide.</summary>
        private void PaintMeter(DrawingContext dc, TileDesign design, double w, double h)
        {
            var g = Reading();
            Glide(new[] { g });
            var plain = PlainArea(w, h);
            void Moving(Rect area) => _meterParts.Add(d => Meter(d, design, g, area));
            switch (design)
            {
                case TileDesign.Fill:
                    _meterParts.Add(d => FillBehindWords(d, g, new Rect(0, 0, w, h), plain));
                    break;
                case TileDesign.Outline:
                {
                    double thick = OutlineWidth(w, h), edge = Math.Max(plain.Y, thick + Math.Clamp((h - TileLayout.OneLineBelow) * 0.28, 0, 2.5));      // clear of the edge, where that still leaves two lines
                    double side = h < 60 ? 12 : Math.Max(plain.X, thick + 3);      // in a low tile the words are level with the round corners
                    var inside = new Rect(side, edge, Math.Max(0, w - side * 2), Math.Max(0, h - edge * 2));
                    if (h < LowestOutline || WidthOf(g.Number) * TileLayout.LeastText > inside.Width || !KeepsName(g, inside, plain))      // the words need the edge for themselves
                    {
                        double close = thick + 6;
                        if (HoldsDesign && NarrowLine(dc, g, new Rect(close, thick + 2, w - close * 2, h - thick * 2 - 4))) Moving(new Rect(0, 0, w, h));
                        else PaintSign(dc, design, w, h);
                        break;
                    }
                    WordsAlone(dc, g, inside);
                    Moving(new Rect(0, 0, w, h));
                    break;
                }
                case TileDesign.LowNowHigh:
                    LowestNowHighest(dc, g, w, h);
                    break;
                default:
                    if (InThreeParts(design, g, w, h) is { } parts)
                    {
                        NameAndNumber(dc, g, parts.Words, g.Ink, Soft);
                        Moving(parts.Picture);
                        if (LineBelow(g, double.IsNaN(g.Value) ? parts.Ends.Width : parts.Ends.Width * 2 + BetweenEnds * parts.Size, parts.Size) is { } ends)
                        {
                            double middle = parts.Ends.X + parts.Ends.Width / 2;
                            if (ends.Low.Length == 0) Write(dc, ends.Text, middle, h / 2, ends.Size, Soft);
                            else WriteEnds(dc, ends, middle - Math.Max(WidthOf(ends.Text), WidthOf(ends.Low)) * parts.Size / 2, h / 2, parts.Size);
                        }
                        break;
                    }
                    if (PictureFor(design, g, w, h) is not { } place) { PaintSign(dc, design, w, h); break; }
                    Words(dc, g, place.Words);
                    Moving(design == TileDesign.Headroom ? HeadroomBar(dc, g, place.Picture) : place.Picture);
                    break;
            }
        }

        /// <summary>A round picture is no wider than a tile is high. In a large tile it stands in the middle, between the number and the highest and lowest. Null for any other tile.</summary>
        private (Rect Words, Rect Picture, Rect Ends, double Size)? InThreeParts(TileDesign design, Gauge g, double w, double h)
        {
            if (design is not (TileDesign.Ring or TileDesign.Lights or TileDesign.Needle) || !TileLayout.IsLarge(w, h) || h > TileLayout.TallFrom) return null;
            double pad = TileLayout.Place(w, h, false).Pad, radius = h / 2 - (h < TileLayout.OneLineBelow ? 2 : pad * 0.7), size = LargestEnds(w, h), ends = w / 3, words = w / 3;
            if (radius < (design == TileDesign.Ring ? SmallestRing : SmallestDial) || size < TileLayout.LeastText) return null;
            if (!HoldsWords(g, new Rect(0, 0, words - pad * 2, h - pad * 0.8)))      // in a small overlay the words get what the rest leaves
            {
                size = TileLayout.LeastText;
                ends = Ends(g).Select(e => Math.Max(WidthOf(e.High), WidthOf(e.Low))).Append(WidthOf("\u25B2 " + Number(g.Trend, g.High))).Max() * size + pad * 2;
                words = w - ends - radius * 2 - pad;
                double name = WidthOf(g.Names[^1]) * TileLayout.LeastText, room = words - pad * 2;
                if (OneLine(new Rect(0, 0, room, h - pad * 0.8)) ? Math.Max(name / NamePart, name + NameGap + Widest(g) * NumberBesideName) > room : NeededWidth(g) > room) return null;
            }
            Rect Part(double x, double wide) => new Rect((Swapped ? w - x - wide : x) + pad, pad * 0.4, wide - pad * 2, h - pad * 0.8);
            double middle = words + (w - words - ends) / 2;
            return (Part(0, words), new Rect((Swapped ? w - middle : middle) - radius, h / 2 - radius, radius * 2, radius * 2), Part(w - ends, ends), size);
        }

        /// <summary>Where the words and the meter go; null when the meter has no room, or would take that of the name or the number.</summary>
        private (Rect Words, Rect Picture)? PictureFor(TileDesign design, Gauge g, double w, double h)
        {
            var (shape, pad, words, picture) = TileLayout.Place(w, h, Swapped);
            if (design is TileDesign.Ring or TileDesign.Lights or TileDesign.Needle or TileDesign.SpinningFan)
            {
                double least = design is TileDesign.Ring or TileDesign.SpinningFan ? SmallestRing : SmallestDial;
                if (shape != TileShape.Compact) return Math.Min(picture.Width, picture.Height) >= least * 2 && (shape == TileShape.Tall || HoldsWords(g, words)) ? (words, picture) : null;
                double radius = Math.Min(h / 2 - pad * 0.65, w * 0.2);
                if (h * 0.92 >= TwoLines) radius = Math.Min(radius, Math.Max(least, (w - pad * 2.8 - NeededWidth(g)) / 2 - 0.1));      // a little smaller for a longer name
                double x = w - pad - radius * 2;
                var beside = new Rect(pad, pad * 0.4, Math.Max(0, x - pad * 1.8), h - pad * 0.8);
                if (w > h && radius >= least && HoldsWords(g, beside)) return (beside, new Rect(x, h / 2 - radius, radius * 2, radius * 2));
                radius = Math.Min(w / 2 - pad, h * 0.21);
                if (h < 90 || radius < least) return null;
                return (new Rect(pad, pad * 0.5, w - pad * 2, h - radius * 2 - pad * 2), new Rect(w / 2 - radius, h - pad - radius * 2, radius * 2, radius * 2));
            }
            if (picture.Width < NarrowestBar || (shape == TileShape.Wide ? !HoldsWords(g, words) : h < BarFrom)) return null;
            double most = design switch { TileDesign.Segments => 30, TileDesign.Thermometer => 26, TileDesign.Marker => 20, _ => 60 };
            return (words, Centred(picture, most));
        }

        /// <summary>The middle of an area, no higher than this.</summary>
        private static Rect Centred(Rect area, double most)
        {
            double tall = Math.Min(area.Height, most);
            return new Rect(area.X, area.Y + (area.Height - tall) / 2, area.Width, tall);
        }

        /// <summary>Whether a name and the number fit here beside a picture. A long name the user gave may be cut short.</summary>
        private bool HoldsWords(Gauge g, Rect area)
        {
            if (!OneLine(area)) return NeededWidth(g) <= area.Width;
            double name = WidthOf(g.Names[^1]), number = Widest(g);
            name *= Math.Clamp(area.Height * 0.62, 11, 16);
            return Math.Max(name / NamePart, name + NameGap + number * NumberBesideName) <= area.Width;
        }

        /// <summary>The least width of a name above a number beside a picture.</summary>
        private double NeededWidth(Gauge g) => Math.Max(Math.Min(WidthOf(g.Names[^1]) * 11, 60), Widest(g) * 12);

        /// <summary>The width of the number for each unit of its size, or of the top of the scale: a tile must not rearrange itself when 99 becomes 100.</summary>
        private double Widest(Gauge g) => Math.Max(WidthOf(g.Number), WidthOf(Number(g.Trend, g.High)));

        /// <summary>
        /// The meter of a design, in an area of its own and without any text. Fill colours the area from the bottom, Outline follows its edge, Headroom is
        /// the bar alone. Segments and the thermometer stand up in an area taller than wide. Number and Lowest, now, highest have no meter.
        /// </summary>
        private static void Meter(DrawingContext dc, TileDesign design, Gauge g, Rect r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            bool upright = r.Height > r.Width * 1.3;
            double radius = Math.Min(r.Width, r.Height) / 2;
            var middle = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            switch (design)
            {
                case TileDesign.Fill: Rising(dc, g, r); break;
                case TileDesign.Outline: AlongTheEdge(dc, g, r); break;
                case TileDesign.Segments: LightRow(dc, g, r, upright); break;
                case TileDesign.Thermometer: Tube(dc, g, r, upright); break;
                case TileDesign.Marker: MarkedScale(dc, g, r); break;
                case TileDesign.Headroom:
                {
                    var style = g.Style;
                    double left = Headroom(g.Shown(), style.Warning.On ? style.Warning.Limit : null, g.Low, g.High, style.HigherIsWorse);
                    Pill(dc, BoxLook.Flat, Track, r);
                    FilledTo(dc, g, r, r.Width * (PastWarning(g, g.Shown()) ? 1 : left));      // past the warning the whole bar has its colour; empty would look like no reading
                    break;
                }
                case TileDesign.Ring:
                    middle.Y += radius * 0.1;
                    Arc(dc, middle, radius * 0.9, -135, 135, Track, radius * 0.2, cap: PenLineCap.Round);
                    Arc(dc, middle, radius * 0.9, -135, -135 + 270 * g.Level, g.Colour, radius * 0.2, g.Look, PenLineCap.Round);
                    break;
                case TileDesign.Lights: ShiftLights(dc, g, middle + new Vector(0, radius * 0.1), radius); break;
                case TileDesign.Needle:
                    if (r.Width > r.Height * 1.3) radius *= 1.15;      // half a circle has width to spare
                    Dial(dc, g, middle + new Vector(0, radius * 0.47), radius);
                    break;
            }
        }

        /// <summary>The part of an area between two fractions of its length, from the left or, upright, from the bottom.</summary>
        private static Rect Along(Rect r, bool upright, double from, double to) => upright
            ? new Rect(r.X, r.Bottom - to * r.Height, r.Width, Math.Max(0, (to - from) * r.Height))
            : new Rect(r.X + from * r.Width, r.Y, Math.Max(0, (to - from) * r.Width), r.Height);

        /// <summary>A filled bar with round ends.</summary>
        private static void Pill(DrawingContext dc, BoxLook look, Brush brush, Rect r) => Lit(dc, look, brush, r, Math.Min(r.Width, r.Height) / 2);

        /// <summary>A track with round ends, filled this far from the left. A short fill keeps the shape of the track's end.</summary>
        private static void FilledTo(DrawingContext dc, Gauge g, Rect track, double length)
        {
            if (length <= 0) return;
            if (length >= track.Height) { Pill(dc, g.Look, g.Colour, new Rect(track.X, track.Y, length, track.Height)); return; }
            length = Math.Max(length, Math.Min(4, track.Height / 2));      // less could not be seen
            double round = track.Height / 2;
            var fill = Geometry.Combine(new RectangleGeometry(track, round, round), new RectangleGeometry(new Rect(track.X + length - track.Height, track.Y, track.Height, track.Height), round, round),
                GeometryCombineMode.Intersect, null);
            if (g.Look == BoxLook.Glow) dc.DrawGeometry(Halo(g.Colour), new Pen(Halo(g.Colour), 5) { LineJoin = PenLineJoin.Round }, fill);
            dc.DrawGeometry(Shade(g.Look, g.Colour), null, fill);
        }

        /// <summary>The colour blocks behind the number: one in the level's colour or, where low is bad, a band for each zone the reading has reached.</summary>
        private static IEnumerable<(Rect Area, Brush Colour)> Bands(Gauge g, Rect r)
        {
            if (g.Style.HigherIsWorse) { if (g.Level > 0) yield return (Along(r, true, 0, g.Level), g.Colour); }
            else
                foreach (var (from, to, level) in g.Zones)
                    if (g.Level > from) yield return (Along(r, true, from, Math.Min(to, g.Level)), g.ZoneColour(level));
        }

        private static void Rising(DrawingContext dc, Gauge g, Rect r)
        {
            foreach (var (area, colour) in Bands(g, r)) Flood(dc, g.Look, colour, area, edge: false);
            Edge(dc, g.Look, Along(r, true, 0, g.Level));
        }

        /// <summary>The colour that reads on a fill of this colour under <see cref="Calming"/>.</summary>
        private static Brush InkOnFill(Brush fill)
        {
            if (fill is not SolidColorBrush { Color: var c }) return Brushes.White;
            var over = Calming.Color;
            byte Mix(byte own, byte ink) => (byte)(own + (ink - own) * over.A / 255);
            return TextOn(new SolidColorBrush(Color.FromRgb(Mix(c.R, over.R), Mix(c.G, over.G), Mix(c.B, over.B))));
        }

        /// <summary>The fill and the words on it, in white or, over a fill that is still bright, in the colour that reads on it.</summary>
        private void FillBehindWords(DrawingContext dc, Gauge g, Rect all, Rect words)
        {
            Meter(dc, TileDesign.Fill, g, all);
            dc.DrawRectangle(Calming, null, Along(all, true, 0, g.Level));
            var parts = Bands(g, all).Select(b => (b.Area, Ink: InkOnFill(b.Colour))).Prepend((Area: Along(all, true, g.Level, 1), Ink: Brushes.White)).ToList();
            if (parts.All(p => p.Ink == Brushes.White)) { WordsAlone(dc, g, words, Brushes.White); return; }
            foreach (var (area, ink) in parts)
            {
                dc.PushClip(new RectangleGeometry(area));
                WordsAlone(dc, g, words, ink);
                dc.Pop();
            }
        }

        private static double OutlineWidth(double w, double h) => Math.Clamp(Math.Min(w, h) * 0.05, 3, 6);

        /// <summary>The edge of the area lights up from the middle of the bottom, clockwise.</summary>
        private static void AlongTheEdge(DrawingContext dc, Gauge g, Rect r)
        {
            double thick = OutlineWidth(r.Width, r.Height);
            r.Inflate(-Math.Min(thick / 2 + 1, r.Width / 2), -Math.Min(thick / 2 + 1, r.Height / 2));
            double round = Math.Min(Corner - 1, Math.Min(r.Width, r.Height) / 2);
            dc.DrawRoundedRectangle(null, new Pen(Track, thick), r, round, round);
            if (g.Level > 0) Stroke(dc, g.Look, EdgeOf(r, round, g.Level), new Pen(Shade(g.Look, g.Colour), thick), g.Colour);
        }

        /// <summary>This part of a rounded outline, from the middle of the bottom, clockwise.</summary>
        private static Geometry EdgeOf(Rect r, double round, double part)
        {
            double turn = Math.PI / 2 * round, left = part * (2 * (r.Width + r.Height) - 8 * round + 4 * turn);
            var shape = new StreamGeometry();
            using (var path = shape.Open())
            {
                var start = new Point(r.X + r.Width / 2, r.Bottom);
                var at = start;
                path.BeginFigure(at, false, false);
                void Straight(Point to)
                {
                    double length = (to - at).Length;
                    if (left <= 0 || length <= 0) return;
                    path.LineTo(at + (to - at) * Math.Min(1, left / length), true, false);
                    left -= length;
                    at = to;
                }
                foreach (var (x, y, from) in new[] { (r.X + round, r.Bottom - round, 180), (r.X + round, r.Y + round, 270), (r.Right - round, r.Y + round, 0), (r.Right - round, r.Bottom - round, 90) })
                {
                    var corner = new Point(x, y);
                    Straight(On(corner, round, from));
                    if (left <= 0) break;
                    path.ArcTo(On(corner, round, from + 90 * Math.Min(1, left / turn)), new Size(round, round), 0, false, SweepDirection.Clockwise, true, false);
                    left -= turn;
                    at = On(corner, round, from + 90);
                }
                Straight(start);
            }
            shape.Freeze();
            return shape;
        }

        /// <summary>The colour of one of a row of lights: of the zone it is in, but the last one lit has that of the reading, so a limit shows as soon as it is passed.</summary>
        private static Brush LightColour(Gauge g, int light, int count)
        {
            double at = (light + 0.5) / count;
            return at > g.Level ? Track : at + 1.0 / count > g.Level ? g.Colour : g.ZoneColour(g.ZoneAt(at));
        }

        private static void LightRow(DrawingContext dc, Gauge g, Rect r, bool upright)
        {
            double length = upright ? r.Height : r.Width;
            int count = Math.Clamp((int)(length / 9), length < 24 ? 4 : 6, 48);      // under 24 six would be too thin to see
            for (int i = 0; i < count; i++)
            {
                double at = (i + 0.5) / count;
                var light = Along(r, upright, (double)i / count + 1 / length, (i + 1.0) / count - 1 / length);      // a gap of 2 between them
                Lit(dc, at <= g.Level ? g.Look : BoxLook.Flat, LightColour(g, i, count), light, 2);
            }
        }

        private static void ShiftLights(DrawingContext dc, Gauge g, Point centre, double radius)
        {
            int count = radius < SmallestDial ? 7 : radius < 34 ? 13 : radius < 60 ? 19 : 27;
            for (int i = 0; i < count; i++)
            {
                double at = (i + 0.5) / count, angle = -120 + 240.0 * i / (count - 1);
                var look = at <= g.Level ? g.Look : BoxLook.Flat;
                Stroke(dc, look, new LineGeometry(On(centre, radius * 0.74, angle), On(centre, radius, angle)), new Pen(Shade(look, LightColour(g, i, count)), Math.Max(2.5, radius * 0.1)), LightColour(g, i, count));
            }
        }

        /// <summary>A thermometer. Its bulb is full whenever there is a reading; the scale starts where the bulb ends.</summary>
        private static void Tube(DrawingContext dc, Gauge g, Rect r, bool upright)
        {
            double length = upright ? r.Height : r.Width, wide = Math.Min(upright ? r.Width : r.Height, length / 2.6);
            r = upright ? new Rect(r.X + (r.Width - wide) / 2, r.Y, wide, length) : new Rect(r.X, r.Y + (r.Height - wide) / 2, length, wide);
            var stem = Rect.Inflate(r, upright ? -wide * 0.2 : 0, upright ? 0 : -wide * 0.2);
            double bulb = wide / length;
            Pill(dc, BoxLook.Flat, Track, Along(stem, upright, bulb * 0.4, 1));
            bool measured = !double.IsNaN(g.Value);
            if (measured) Pill(dc, g.Look, g.Colour, Along(stem, upright, bulb * 0.4, bulb + (1 - bulb) * g.Level));
            Pill(dc, measured ? g.Look : BoxLook.Flat, measured ? g.Colour : Track, Along(r, upright, 0, bulb));
        }

        /// <summary>A thin scale with a dot at the reading, the stretch it has covered, and its limits.</summary>
        private static void MarkedScale(DrawingContext dc, Gauge g, Rect r)
        {
            double y = r.Y + r.Height / 2, dot = Math.Min(Math.Clamp(r.Height * 0.4, 4.5, 8), r.Width / 2), mark = Math.Min(6, r.Height / 2 + 1);
            double X(double fraction) => r.X + r.Width * fraction;
            dc.DrawRoundedRectangle(Track, null, new Rect(r.X, y - 2, r.Width, 4), 2, 2);
            var seen = g.Trend.History;
            if (!double.IsNaN(seen.Max))
            {
                double from = X(g.Fraction(seen.Min)), to = X(g.Fraction(seen.Max));
                from = Math.Min(from, r.Right - 4);
                dc.DrawRoundedRectangle(Been, null, new Rect(from, y - 2, Math.Max(4, to - from), 4), 2, 2);
            }
            foreach (var rule in new[] { g.Style.Warning, g.Style.Critical })
                if (rule.On && g.Fraction(rule.Limit) is > 0 and < 1 and var at)
                    dc.DrawRectangle(Cached(rule.Color), null, new Rect(X(at) - 1, y - mark, 2, mark * 2));
            if (double.IsNaN(g.Value)) return;
            double x = Math.Max(r.X + dot, Math.Min(X(g.Level), r.Right - dot));      // Clamp would throw on a scale as narrow as the dot, where rounding can put the ends the wrong way round
            Pill(dc, g.Look, g.Colour, new Rect(x - dot, y - dot, dot * 2, dot * 2));
            dc.DrawEllipse(null, DotEdge, new Point(x, y), dot, dot);
        }

        /// <summary>Half a circle with the zones of the limits; without limits it is plain.</summary>
        private static void Dial(DrawingContext dc, Gauge g, Point hub, double radius)
        {
            Arc(dc, hub, radius * 0.9, -90, 90, Track, radius * 0.18);
            foreach (var (from, to, level) in g.Zones)
                if (level != ZoneLevel.Normal) Arc(dc, hub, radius * 0.9, -90 + 180 * from, -90 + 180 * to, g.ZoneColour(level), radius * 0.18, g.Look);
            if (!double.IsNaN(g.Value))
            {
                var hand = new Pen(Shade(g.Look, Brushes.White), Math.Max(2, radius * 0.06)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                Stroke(dc, g.Look, new LineGeometry(hub, On(hub, radius * 0.8, -90 + 180 * g.Level)), hand, Brushes.White);
            }
            double knob = Math.Max(3, radius * 0.1);
            dc.DrawEllipse(Brushes.White, null, hub, knob, knob);
        }

        /// <summary>
        /// How much is left before the warning, 0 to 1 of the way from the good end of the scale; without a warning (null) before the scale ends.
        /// </summary>
        public static double Headroom(double value, double? warning, double low, double high, bool higherIsWorse)
        {
            double good = higherIsWorse ? low : high, end = warning ?? (higherIsWorse ? high : low), way = end - good;
            if (double.IsNaN(value) || (higherIsWorse ? way <= 0 : way >= 0)) return 0;
            return Math.Clamp((end - value) / way, 0, 1);
        }

        /// <summary>Writes how much is left where that fits, and returns the area of the bar.</summary>
        private Rect HeadroomBar(DrawingContext dc, Gauge g, Rect r)
        {
            if (r.Height < 40) return Centred(r, 16);
            string text = LeftOf(g);
            double tall = Math.Min(20, r.Height * 0.36), middle = r.Y + r.Height / 2;
            Write(dc, text, r.X, middle - tall * 0.9, Fit(text, r.Width, 12.5), Soft, TextAlignment.Left);
            return new Rect(r.X, middle, r.Width, tall);
        }

        private string LeftOf(Gauge g)
        {
            if (double.IsNaN(g.Value)) return "";
            var (style, warning) = (g.Style, g.Style.Warning);
            double end = warning.On ? warning.Limit : style.HigherIsWorse ? g.High : g.Low, left = style.HigherIsWorse ? end - g.Value : g.Value - end;
            return WithUnit(g.Trend, warning.On ? Math.Abs(left) : Math.Max(0, left)) + (!PastWarning(g, g.Value) ? " left" : style.HigherIsWorse ? " over" : " under");
        }

        /// <summary>Whether this value is past the Warning limit, if there is one.</summary>
        private static bool PastWarning(Gauge g, double value) => g.Style.Warning is { On: true, Limit: var limit } && (g.Style.HigherIsWorse ? value > limit : value < limit);

        /// <summary>The lowest left and the highest right of the number, or under it; where they do not fit, a sign.</summary>
        private void LowestNowHighest(DrawingContext dc, Gauge g, double w, double h)
        {
            var seen = g.Trend.History;
            double pad = TileLayout.Place(w, h, false).Pad, side = w * (w > 240 ? 0.2 : 0.23);
            string low = Number(g.Trend, seen.Min), high = Number(g.Trend, seen.Max);
            double widest = Math.Max(WidthOf(low), WidthOf(high)), least = widest * TileLayout.LeastText;
            bool under = least <= w * 0.46 - 4;
            void Ends(double fromEdge, double y, double size)
            {
                foreach (var (x, text, arrow, brush) in new[] { (fromEdge, low, "\u25BC", LowBrush), (w - fromEdge, high, "\u25B2", HighBrush) })
                {
                    Write(dc, arrow, x, y - size * 0.75, Math.Clamp(size * 0.7, TileLayout.LeastText, 14), brush);
                    Write(dc, text, x, y + size * 0.45, size, brush);
                }
            }
            void Now(Rect area) => NameAndNumber(dc, g, area, g.Ink, Soft);
            var between = new Rect(pad + side, pad * 0.4, Math.Max(0, w - side * 2 - pad * 2), h - pad * 0.8);
            if (double.IsNaN(g.Value) || double.IsNaN(seen.Max)) Words(dc, g, PlainArea(w, h));
            else if (h > 112 && under)
            {
                Now(new Rect(pad, pad, w - pad * 2, h * 0.62 - pad));
                Ends(w * 0.27, h * 0.8, Math.Clamp(Math.Min(w * 0.36 / widest, h * 0.13), TileLayout.LeastText, 30));
            }
            else if (h is >= 26 and <= 112 && least <= side - pad * 0.5 && HoldsWords(g, between))
            {
                Now(between);
                Ends(pad + side / 2 - 2, h / 2, Math.Clamp(Math.Min((side - pad - 2) / widest, h * 0.3), TileLayout.LeastText, 26));
            }
            else if (h is >= 90 and <= 112 && under)
            {
                Now(new Rect(pad, pad * 0.4, w - pad * 2, h - 32 - pad));
                Ends(w * 0.27, h - 32 * 0.55, 11);
            }
            else if (HoldsDesign && h <= 112)      // under the words, on one line
            {
                _wordsOnly = true;
                double line = h * 0.52, y = line + (h - line) * 0.57, size = Math.Clamp(h * 0.3, TileLayout.LeastText, 16), edge = Math.Max(pad, Corner * 0.6);
                NameAndNumber(dc, g, new Rect(pad, pad * 0.4, w - pad * 2, line - pad * 0.4), g.Ink, Soft);
                size = Math.Min(size, (w - edge * 2 - 8) / (WidthOf("\u25BC " + low) + WidthOf("\u25B2 " + high)));
                Write(dc, "\u25BC " + low, edge, y, size, Soft, TextAlignment.Left, LowBrush);
                Write(dc, "\u25B2 " + high, w - edge, y, size, Soft, TextAlignment.Right, HighBrush);
            }
            else PaintSign(dc, TileDesign.LowNowHigh, w, h);
        }
    }
}
