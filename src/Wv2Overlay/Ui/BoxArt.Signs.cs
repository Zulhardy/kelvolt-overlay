using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// A small sign beside the number: the arrow, steps and traffic light of small tiles and, in a tile without room for the picture of any other design, that picture made small.
    /// So no design but Number ever shows only its words.
    /// </summary>
    public sealed partial class BoxArt
    {
        /// <summary>The arrow compares the reading with this long ago, and turns when it changed by this part of the reading's scale.</summary>
        private const double ArrowSeconds = 15, ArrowTurns = 0.02;

        /// <summary>The lowest sign that can still be read, and the least height of a tile for a name above a number with a sign, and for a bar under a number.</summary>
        private const double LowestSign = 7, NameAboveSign = 30, LowestBar = 18;

        /// <summary>The width of a sign for each unit of its height, and the most of the tile's height and width it takes.</summary>
        private static (double Shape, double Tall, double Wide) SignShape(TileDesign design) => design switch
        {
            TileDesign.TrafficLight or TileDesign.LowNowHigh => (0.42, 0.74, 0.2),
            TileDesign.Segments or TileDesign.Thermometer => (0.45, 0.7, 0.2),
            TileDesign.Marker => (1.7, 0.4, 0.3),
            TileDesign.Headroom => (2.2, 0.3, 0.3),
            TileDesign.Outline or TileDesign.Ribbon => (1.5, 0.5, 0.28),
            _ => (1.1, 0.5, 0.24),
        };

        /// <summary>
        /// One reading with its sign. The sign stands beside the words or, where a whole name needs the width, beside the number alone; in a tile taller than wide
        /// it stands under them. In the lowest tiles, where it would cost the name, a thin bar at the bottom shows how high the reading is.
        /// </summary>
        private void PaintSign(DrawingContext dc, TileDesign design, double w, double h)
        {
            _wordsOnly = true;      // nothing to swap
            var g = Reading();
            if (design is not (TileDesign.Arrow or TileDesign.Steps or TileDesign.TrafficLight or TileDesign.SixBars)) Glide(new[] { g });      // six bars glide with the pins
            var all = PlainArea(w, h);
            bool gapOnly = design is TileDesign.Balance or TileDesign.Spread or TileDesign.Ribbon;      // these name the two pins wherever they can
            var (shape, tall, wide) = SignShape(design);
            Size SignIn(double high, double most) { double y = Math.Min(Math.Min(high, most / shape), 60); return new Size(y * shape, y); }
            void Put(double x, double y, Size size) => Sign(dc, design, g, new Rect(new Point(x, y), size));

            if (h > w && h >= 60)
            {
                var below = SignIn(h * 0.32, all.Width * 0.6);
                Words(dc, g, new Rect(all.X, all.Y, all.Width, Math.Max(0, all.Height - below.Height - all.X)), below: gapOnly);
                Put(w / 2 - below.Width / 2, h - all.X - below.Height, below);
                return;
            }
            double gap = Math.Max(4, all.X * 0.8);
            foreach (double part in OneLine(all) ? new[] { 1, 0.75, 0.55 } : new[] { 1.0 })
            {
                var beside = SignIn(h * tall, w * wide * part);
                var words = new Rect(all.X, all.Y, Math.Max(0, all.Width - beside.Width - gap), all.Height);
                if (part < 1 && beside.Height < LowestSign || !HeadHolds(g, words, !OneLine(all) ? LeadingNumber : part < 1 ? TileLayout.LeastText : NumberBesideName) || !KeepsName(g, words, all)) continue;
                Words(dc, g, words, below: gapOnly);
                Put(all.Right - beside.Width, h / 2 - beside.Height / 2, beside);
                return;
            }
            var (name, size) = h >= NameAboveSign ? NameFor(g, all.Width, Math.Clamp(all.Height * 0.2, 10.5, 20)) : ("", 0);
            if (name.Length == 0 && NameIn(g, all).Text.Length > 0)
            {
                var narrow = SignIn(h * tall, w * wide * 0.75);
                if (HoldsDesign && narrow.Height >= LowestSign && NarrowLine(dc, g, new Rect(all.X, all.Y, all.Width - narrow.Width - gap, all.Height)))
                {
                    Put(all.Right - narrow.Width, h / 2 - narrow.Height / 2, narrow);
                    return;
                }
                WordsOverBar(dc, g, w, h);
                return;
            }
            double above = size * 1.2, high = all.Height - above;
            foreach (double part in new[] { 1, 0.75, 0.55, 0.4 })
            {
                var sign = SignIn(high * 0.85, w * wide * part);
                double room = all.Width - sign.Width - gap;
                if (sign.Height < LowestSign || room < WidthOf(g.Number) * TileLayout.LeastText) continue;
                var number = NumberFor(g, room, Math.Min(high * 0.95, LargestNumber), 0);
                double line = number.Size * 1.02, top = all.Y + Math.Max(0, (high - line) / 2), middle = top + above + line / 2;
                Write(dc, name, all.X + all.Width / 2, top + size * 0.6, size, Soft);
                WriteNumber(dc, number, all.X + room / 2, middle, TextAlignment.Center, g.Ink, Soft);
                double under = top + size * 1.35;      // clear of the name
                sign = SignIn(Math.Min(sign.Height, all.Bottom - under), sign.Width);
                Put(all.Right - sign.Width, Math.Clamp(middle - sign.Height / 2, under, Math.Max(under, all.Bottom - sign.Height)), sign);
                return;
            }
            WordsOverBar(dc, g, w, h);
        }

        /// <summary>The short name at the least size and the number in what is left of the line; false, and nothing drawn, when that does not fit.</summary>
        private bool NarrowLine(DrawingContext dc, Gauge g, Rect area)
        {
            string name = g.Names[^1];
            double least = TileLayout.LeastText, room = area.Width - WidthOf(name) * least - NameGap * 0.6, y = area.Y + area.Height / 2;
            if (room < Widest(g) * least) return false;
            Write(dc, name, area.X, y, least, Soft, TextAlignment.Left);
            Write(dc, g.Number, area.Right, y, Fit(g.Number, room, Math.Clamp(area.Height * 0.95, 12, 26)), g.Ink, TextAlignment.Right);
            return true;
        }

        /// <summary>The words, and under them a thin bar for how high the reading is. In a tile hardly higher than its number only the words.</summary>
        private void WordsOverBar(DrawingContext dc, Gauge g, double w, double h)
        {
            var all = PlainArea(w, h);
            if (h < LowestBar) { WordsAlone(dc, g, all); return; }
            var over = new Rect(all.X, all.Y, all.Width, Math.Max(0, all.Height - 3));
            WordsAlone(dc, g, HeadHolds(g, over, TileLayout.LeastText) && KeepsName(g, over, all) ? over : all);
            double edge = Math.Min(Corner, w * 0.2), high = h < 24 ? 1.5 : 2.5;
            ThinBar(dc, g, new Rect(edge, h - high - 1, Math.Max(0, w - edge * 2), high));
        }

        /// <summary>How high the reading is, where nothing more than a line has room.</summary>
        private static void ThinBar(DrawingContext dc, Gauge g, Rect track)
        {
            if (track.Width < track.Height) return;
            Pill(dc, BoxLook.Flat, Track, track);
            if (!double.IsNaN(g.Value)) FilledTo(dc, g, track, track.Width * g.Fraction(g.Value));
        }

        private void Sign(DrawingContext dc, TileDesign design, Gauge g, Rect r)
        {
            switch (design)
            {
                case TileDesign.Arrow: Arrow(dc, g, r, double.IsNaN(g.Value) ? null : Direction(g)); break;
                case TileDesign.Steps: Steps(dc, g, r); break;
                case TileDesign.TrafficLight: TrafficLight(dc, g, r); break;
                case TileDesign.LowNowHigh: Between(dc, g, r); break;
                case >= TileDesign.Peak and <= TileDesign.HistoryStrip: HistorySign(dc, design, g, r); break;
                case >= TileDesign.Blocks and <= TileDesign.FrameBars: KindSign(dc, design, g, r); break;
                case >= TileDesign.SixBars and <= TileDesign.Connector: PinGapSign(dc, design, g, r); break;
                case TileDesign.Outline: _meterParts.Add(d => SmallFrame(d, g, r)); break;
                case TileDesign.SpinningFan: _meterParts.Add(d => { var at = new Point(r.X + r.Width / 2, r.Y + r.Height / 2); FanRing(d, g, at, r.Height / 2); FanBlades(d, g, at, r.Height / 2, 0); }); break;
                case TileDesign.Balance or TileDesign.Spread or TileDesign.Ribbon: GapSign(dc, design, g, r); break;
                default: _meterParts.Add(d => Meter(d, design, g, r)); break;
            }
        }

        /// <summary>Where the reading is between its lowest, at the bottom, and its highest.</summary>
        private static void Between(DrawingContext dc, Gauge g, Rect r)
        {
            var seen = g.Trend.History;
            double x = r.X + r.Width / 2, dot = Math.Min(r.Width / 2, 5);
            Pill(dc, BoxLook.Flat, Track, new Rect(x - 1.5, r.Y, 3, r.Height));
            dc.DrawRectangle(HighBrush, null, new Rect(x - dot, r.Y, dot * 2, 2));
            dc.DrawRectangle(LowBrush, null, new Rect(x - dot, r.Bottom - 2, dot * 2, 2));
            if (double.IsNaN(g.Value) || double.IsNaN(seen.Max)) return;
            double share = seen.Max > seen.Min ? Math.Clamp((g.Value - seen.Min) / (seen.Max - seen.Min), 0, 1) : 0.5, y = r.Bottom - 2 - dot * 0.8 - share * Math.Max(0, r.Height - 4 - dot * 1.6);
            Pill(dc, g.Look, g.Colour, new Rect(x - dot * 0.8, y - dot * 0.8, dot * 1.6, dot * 1.6));
        }

        /// <summary>The frame of the Outline design as a sign.</summary>
        private static void SmallFrame(DrawingContext dc, Gauge g, Rect r)
        {
            if (Math.Min(r.Width, r.Height) < 4) return;      // the frame itself is 2 wide
            r.Inflate(-1, -1);
            double round = Math.Min(3, r.Height / 2);
            dc.DrawRoundedRectangle(null, new Pen(Track, 2), r, round, round);
            if (g.Level > 0) Stroke(dc, g.Look, EdgeOf(r, round, g.Level), new Pen(Shade(g.Look, g.Colour), 2), g.Colour);
        }

        /// <summary>For the imbalance: a beam that leans further, two dots further apart, or two lines further apart, the larger the gap between the pins.</summary>
        private static void GapSign(DrawingContext dc, TileDesign design, Gauge g, Rect r)
        {
            double level = g.Fraction(g.Value), middle = r.Y + r.Height / 2, dot = Math.Clamp(r.Height * 0.16, 2, 4), apart = Math.Max(1, level * (r.Height / 2 - dot));
            var (left, right) = design switch
            {
                TileDesign.Balance => (new Point(r.X + dot, middle + apart), new Point(r.Right - dot, middle - apart)),
                TileDesign.Spread => (new Point(r.X + r.Width / 2 - Math.Max(dot + 1, level * (r.Width / 2 - dot)), middle), new Point(r.X + r.Width / 2 + Math.Max(dot + 1, level * (r.Width / 2 - dot)), middle)),
                _ => (new Point(r.X, middle), new Point(r.Right, middle)),
            };
            if (design == TileDesign.Ribbon)
            {
                apart = Math.Max(2, level * r.Height / 2);
                Lit(dc, g.Look, g.Colour, new Rect(r.X, middle - apart, r.Width, apart * 2), 1);
                dc.DrawRectangle(HighBrush, null, new Rect(r.X, middle - apart - 1, r.Width, 1.5));
                dc.DrawRectangle(LowBrush, null, new Rect(r.X, middle + apart - 0.5, r.Width, 1.5));
                return;
            }
            dc.DrawLine(design == TileDesign.Balance ? new Pen(Shade(g.Look, g.Colour), 2) : new Pen(Track, 3), design == TileDesign.Balance ? left : r.Location + new Vector(0, r.Height / 2), design == TileDesign.Balance ? right : new Point(r.Right, middle));
            dc.DrawEllipse(HighBrush, null, design == TileDesign.Balance ? left : right, dot, dot);
            dc.DrawEllipse(LowBrush, null, design == TileDesign.Balance ? right : left, dot, dot);
        }

        /// <summary>1 when the reading rises, -1 when it falls, 0 when it is steady or there is nothing to compare it with.</summary>
        private static int Direction(Gauge g)
        {
            double change = ChangeOver(g.Trend.History), least = ScaleSpan(g) * ArrowTurns;
            if (double.IsNaN(g.Value)) return 0;
            return change >= least ? 1 : change <= -least ? -1 : 0;
        }

        /// <summary>Points up or down in the colour of the reading; to the side and grey while it is steady.</summary>
        private static void Arrow(DrawingContext dc, Gauge g, Rect r, int? direction)
        {
            double half = Math.Min(r.Width, r.Height) / 2, back = half * 0.8;
            var at = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            Point Turned(double along, double across) => direction is 1 or -1 ? new Point(at.X + across, at.Y - along * direction.Value) : new Point(at.X + along, at.Y + across);
            var shape = new StreamGeometry();
            using (var path = shape.Open())
            {
                path.BeginFigure(Turned(back, 0), true, true);
                path.LineTo(Turned(-back, half), true, true);
                path.LineTo(Turned(-back, -half), true, true);
            }
            shape.Freeze();
            var colour = direction == null ? Track : direction == 0 ? Asleep : g.Colour;
            var look = direction is 1 or -1 ? g.Look : BoxLook.Flat;
            if (look == BoxLook.Glow) dc.DrawGeometry(null, new Pen(Halo(colour), 5) { LineJoin = PenLineJoin.Round }, shape);
            dc.DrawGeometry(Shade(look, colour), new Pen(Shade(look, colour), 2) { LineJoin = PenLineJoin.Round }, shape);
        }

        /// <summary>Bars that get higher, as for the strength of a signal; the higher the reading, the more of them are lit.</summary>
        private static void Steps(DrawingContext dc, Gauge g, Rect r)
        {
            int count = r.Width < 16 ? 4 : 5;
            double step = (r.Width + 2) / count, level = g.Fraction(g.Value);
            for (int i = 0; i < count; i++)
            {
                bool lit = !double.IsNaN(g.Value) && (i == 0 || level > (double)i / count);
                double high = r.Height * (0.28 + 0.72 * i / (count - 1));
                Lit(dc, lit ? g.Look : BoxLook.Flat, lit ? g.Colour : Track, new Rect(r.X + i * step, r.Bottom - high, Math.Max(1, step - 2), high), 1);
            }
        }

        /// <summary>A lamp for each limit that is on, the worst at the top, and one for a reading within them. One is lit.</summary>
        private static void TrafficLight(DrawingContext dc, Gauge g, Rect r)
        {
            var level = BoxStyles.Classify(g.Style, g.Value);
            var lamps = new[] { (Of: BoxLevel.Critical, On: g.Style.Critical.On, g.Style.Critical.Color), (Of: BoxLevel.Warning, On: g.Style.Warning.On, g.Style.Warning.Color), (Of: BoxLevel.Normal, On: true, Color: g.Style.Normal) }
                .Where(l => l.On).ToList();
            double each = r.Height / 3, radius = Math.Min(each, r.Width) / 2 * 0.78, top = r.Y + (r.Height - each * lamps.Count) / 2;
            Pill(dc, BoxLook.Flat, Track, new Rect(r.X, top, r.Width, each * lamps.Count));
            for (int i = 0; i < lamps.Count; i++)
            {
                bool lit = !double.IsNaN(g.Value) && lamps[i].Of == level;
                var middle = new Point(r.X + r.Width / 2, top + (i + 0.5) * each);
                var colour = Cached(lit ? lamps[i].Color : "#38" + lamps[i].Color.TrimStart('#'));
                Pill(dc, lit ? g.Look : BoxLook.Flat, colour, new Rect(middle.X - radius, middle.Y - radius, radius * 2, radius * 2));
            }
        }
    }
}
