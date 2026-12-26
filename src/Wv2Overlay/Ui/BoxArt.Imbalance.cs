using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    /// <summary>The designs of Imbalance alone: Balance, Spread and Ribbon. Each shows the highest pin, the lowest, and the gap between them.</summary>
    public sealed partial class BoxArt
    {
        /// <summary>A tile this small names the two pins under the number instead of drawing them.</summary>
        private const double GapPictureFromWidth = 96, GapPictureFromHeight = 46;

        /// <summary>The usual size of the amps under the scales.</summary>
        private const double AmpsText = 12.5;

        private static readonly Pen Post = Fixed(new Pen(Bracket, 3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round });

        /// <summary>The highest pin, the lowest, and what the six carry.</summary>
        private sealed record GapSides(PinStats Pins, double[] Amps)
        {
            public string High => "P" + (Pins.MaxIndex + 1);
            public string Low => "P" + (Pins.MinIndex + 1);
        }

        private void PaintGap(DrawingContext dc, TileDesign design, double w, double h)
        {
            var g = Reading();
            var amps = Overlay!.Tiles.Select(t => t.Value).ToArray();
            var sides = new GapSides(PinStats.Of(amps), amps);
            bool roomy = h >= GapPictureFromHeight && (w >= GapPictureFromWidth || h >= 100);
            if (sides.Pins.MaxIndex < 0 || double.IsNaN(g.Value) || !roomy || GapPlace(design, w, h) is not { } place || !HoldsWords(g, place.Words))
            {
                if (sides.Pins.MaxIndex < 0 || double.IsNaN(g.Value)) { _wordsOnly = true; Words(dc, g, PlainArea(w, h), below: true); }
                else PaintSign(dc, design, w, h);
                return;
            }
            if (design == TileDesign.Spread) Words(dc, g, place.Words);
            else NameAndNumber(dc, g, place.Words, g.Ink, Soft);      // the picture itself says what each pin carries
            if (design == TileDesign.Ribbon) { Ribbon(g, sides, place.Picture, TileLayout.Place(w, h, Swapped).Shape != TileShape.Compact); return; }
            Glide(new[] { g });
            _meterParts.Add(d => { if (design == TileDesign.Balance) Scales(d, g, sides, place.Picture); else SixDots(d, g, sides, place.Picture); });
        }

        /// <summary>Where the words and the picture go; null when the picture would be too small to read.</summary>
        private (Rect Words, Rect Picture)? GapPlace(TileDesign design, double w, double h)
        {
            var (shape, pad, words, picture) = TileLayout.Place(w, h, Swapped);
            if (design == TileDesign.Balance)
            {
                if (w / h > 1.6)      // the scales need height, so they go beside the words sooner than another picture
                {
                    double wide = w * (w > 420 ? 0.34 : 0.45) - pad, rest = w - wide - pad * 2.5;
                    return (new Rect(Swapped ? w - pad - wide : pad, pad * 0.4, wide, h - pad * 0.8), new Rect(Swapped ? pad : wide + pad * 1.5, pad * 0.5, rest, h - pad));
                }
                words = new Rect(pad, pad * 0.6, Math.Max(0, w - pad * 2), h * 0.46 - pad * 0.6);
                picture = new Rect(pad, h * 0.46, words.Width, h * 0.54 - pad * 0.6);
                return picture.Height >= 40 && picture.Width >= 52 ? (words, picture) : null;      // narrower the two discs would touch
            }
            if (shape == TileShape.Compact)
            {
                bool dots = design == TileDesign.Spread;
                double top = dots ? h * 0.6 : pad * 0.4 + WordsAbove;
                words = new Rect(pad, pad * 0.4, Math.Max(0, w - pad * 2), top - pad * 0.4);
                picture = new Rect(pad, top, words.Width, Math.Max(0, h - top - pad * 0.6));
            }
            return picture.Height >= LowestGraph && picture.Width >= 72 ? (words, picture) : null;      // the two pins need their names
        }

        /// <summary>A pair of scales. The highest pin is on the heavy side; at the top of the reading's scale they hang all the way down.</summary>
        private void Scales(DrawingContext dc, Gauge g, GapSides sides, Rect r)
        {
            double disc = Math.Clamp(Math.Min(r.Height * 0.17, r.Width * 0.11), 11, 19), arm = Math.Min(r.Width / 2 - disc - 2, 150);
            var (amps, size) = Alike(new[] { new[] { Number(g.Trend, sides.Pins.MaxA), Number(g.Trend, sides.Pins.MinA) } }, Math.Min(disc + 5, arm - 2) * 2, AmpsText);
            double under = r.Height >= disc * 2 + 32 && size >= TileLayout.LeastText ? 14 : 0;
            double drop = Math.Max(0, Math.Min(arm * 0.45, (r.Height - disc * 2 - under - 10) / 2)) * g.Level, along = Math.Sqrt(arm * arm - drop * drop);
            var pivot = new Point(r.X + r.Width / 2, r.Y + (r.Height - under) * 0.46);
            double floor = r.Bottom - 2;
            dc.DrawLine(Post, pivot, new Point(pivot.X, floor));
            dc.DrawLine(Post, new Point(pivot.X - arm * 0.22, floor), new Point(pivot.X + arm * 0.22, floor));
            Point heavy = pivot + new Vector(-along, drop), light = pivot + new Vector(along, -drop);
            var beam = new Pen(Shade(g.Look, g.Colour), Math.Clamp(disc * 0.3, 3, 6)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            Stroke(dc, g.Look, new LineGeometry(heavy, light), beam, g.Colour);
            dc.DrawEllipse(Brushes.White, null, pivot, 4, 4);
            foreach (var (at, name, text, colour) in new[] { (heavy, sides.High, amps[0], HighBrush), (light, sides.Low, amps[1], LowBrush) })
            {
                dc.DrawEllipse(colour, null, at, disc, disc);
                Write(dc, name, at.X, at.Y, Math.Clamp(disc * 1.02, TileLayout.LeastText, 17), Track);
                if (under > 0) Write(dc, text, at.X, at.Y + disc + 8, size, Brushes.White);
            }
        }

        /// <summary>Six dots on one line. The coloured stretch between the outer two is the gap.</summary>
        private void SixDots(DrawingContext dc, Gauge g, GapSides sides, Rect r)
        {
            var pins = sides.Pins;
            double dot = Math.Clamp(r.Height * 0.13, 3.5, 8);
            string high = $"{sides.High} {Number(g.Trend, pins.MaxA)}", low = $"{sides.Low} {Number(g.Trend, pins.MinA)}";
            var (labels, size) = Alike(new[] { new[] { high, low }, new[] { sides.High, sides.Low } }, r.Width * 0.32 - dot - 5, Math.Clamp(r.Height * 0.3, 11, 17));
            double label = labels.Max(WidthOf) * size, middle = r.X + r.Width / 2, y = r.Y + r.Height / 2;
            double stretch = (r.Width - (label + dot + 5) * 2) * g.Level, from = middle - stretch / 2, to = middle + stretch / 2;
            double X(double amps) => pins.ImbalanceA > 0 ? from + (amps - pins.MinA) / pins.ImbalanceA * stretch : middle;
            foreach (var (left, right) in new[] { (r.X, from - dot - 10 - label), (to + dot + 10 + label, r.Right) })
                if (right > left) dc.DrawRectangle(Track, null, new Rect(left, y - 1, right - left, 2));
            dc.PushOpacity(0.55);
            Pill(dc, g.Look, g.Colour, new Rect(from - dot * 0.75, y - dot * 0.75, stretch + dot * 1.5, dot * 1.5));
            dc.Pop();
            for (int i = 0; i < sides.Amps.Length; i++)
                if (i != pins.MaxIndex && i != pins.MinIndex && !double.IsNaN(sides.Amps[i])) dc.DrawEllipse(Soft, null, new Point(X(sides.Amps[i]), y), dot * 0.8, dot * 0.8);
            dc.DrawEllipse(LowBrush, DotEdge, new Point(from, y), dot, dot);
            dc.DrawEllipse(HighBrush, DotEdge, new Point(to, y), dot, dot);
            Write(dc, labels[1], from - dot - 5, y, size, LowBrush, TextAlignment.Right);
            Write(dc, labels[0], to + dot + 5, y, size, HighBrush, TextAlignment.Left);
        }

        /// <summary>The highest and the lowest of these readings at every moment.</summary>
        internal static (ReadingHistory High, ReadingHistory Low) Ends(IReadOnlyList<ReadingTrend> trends)
        {
            var (high, low) = (new ReadingHistory(), new ReadingHistory());
            int count = trends.Min(t => t.History.Samples.Count);
            for (int i = count; i > 0; i--)
            {
                var stats = PinStats.Of(trends.Select(t => t.History.Samples[^i].Value).ToArray());
                high.Add(trends[0].History.Samples[^i].At, stats.MaxA);
                low.Add(trends[0].History.Samples[^i].At, stats.MinA);
            }
            return (high, low);
        }

        /// <summary>The highest and the lowest pin as two gliding lines, with the gap between them filled. A tag at the end of each names it.</summary>
        /// <param name="roomy">With room for the number at the top of the axis.</param>
        private void Ribbon(Gauge g, GapSides sides, Rect r, bool roomy)
        {
            var (high, low) = Ends(Overlay!.PinTrends);
            var span = SpanFor(g.Trend.Span);
            double tall = AxisText * ArrowHeight, room = 4;
            string[]? tags = null;
            foreach (var way in new[] { new[] { $"{sides.High} {Number(g.Trend, sides.Pins.MaxA)}", $"{sides.Low} {Number(g.Trend, sides.Pins.MinA)}" }, new[] { sides.High, sides.Low } })
            {
                double need = ArrowTip + way.Max(WidthOf) * AxisText + InsideArrow + 1;
                if (tags != null || r.Height < tall * 2 + 1 || r.Width - need < Math.Max(NarrowestBar, r.Width * 0.5)) continue;
                (tags, room) = (way, need);
            }
            double top = tags != null && roomy && r.Height >= tall * 2 + 1 + AxisText * TopNumber ? AxisText * TopNumber : 0;
            var plot = new Rect(r.X, r.Y + top, r.Width - room, r.Height - top);
            var state = AimedAt(high, low, span);
            var mask = FadeIn(plot);
            var clip = new RectangleGeometry(PlotClip(plot.X, plot.Right, plot.Y, plot.Bottom, flowing: true));
            clip.Freeze();
            var between = Frozen(WithOpacity(((SolidColorBrush)g.Colour).Color, 0.38));
            Pen upper = RoundPen(HighBrush, 2), lower = RoundPen(LowBrush, 2);

            _movingParts.Add(d =>
            {
                var clock = Overlay!.Now();
                state.Move(clock, jump: !(clock - _framed < TimeSpan.FromSeconds(StillAfter)));
                var now = GraphTime.DisplayTime(high, clock);
                double Y(double v) => plot.Bottom - Math.Clamp((v - state.Low) / (state.High - state.Low), 0, 1) * plot.Height;
                List<Point> PointsOf(ReadingHistory of) => Points(Flowing ? of.Samples : GraphTime.Visible(of, now, span), now, span, plot.X, plot.Right, Y);
                double? EndOf(List<Point> line) => Flowing ? FlowingGraph.ValueAt(line, plot.Right) : line.Count > 0 && !double.IsNaN(line[^1].Y) ? line[^1].Y : null;
                List<Point> above = PointsOf(high), below = PointsOf(low);
                if (tags != null) d.DrawLine(AxisPen, plot.TopRight, plot.BottomRight);
                d.PushClip(clip);
                d.PushOpacityMask(mask);
                if (Grid && tags != null) GridLines(d, now, plot);
                d.DrawGeometry(between, null, Between(above, below));
                Stroke(d, Look, Joined(above), upper);
                Stroke(d, Look, Joined(below), lower);
                d.Pop(); d.Pop();
                if (top > 0) TopOfAxis(d, state.High.ToString("F1", CultureInfo.InvariantCulture), plot, room, AxisText);
                if (EndOf(above) is not { } y1 || EndOf(below) is not { } y2) return;
                if (tags != null)
                {
                    double half = tall / 2, apart = tall + 1, first = Math.Clamp(y1, plot.Y + half, plot.Bottom - half - apart), second = Math.Clamp(y2, plot.Y + half + apart, plot.Bottom - half);
                    if (second - first < apart)
                    {
                        double middle = Math.Clamp((first + second) / 2, plot.Y + half + apart / 2, plot.Bottom - half - apart / 2);
                        (first, second) = (middle - apart / 2, middle + apart / 2);
                    }
                    Tag(d, HighBrush, Track, tags[0], plot.Right, y1, first, room, AxisText);
                    Tag(d, LowBrush, Track, tags[1], plot.Right, y2, second, room, AxisText);
                }
                d.DrawEllipse(HighBrush, null, new Point(plot.Right, y1), 3, 3);
                d.DrawEllipse(LowBrush, null, new Point(plot.Right, y2), 3, 3);
            });
        }

        /// <summary>The scale of the ribbon: at least 0.8 A, so a small gap looks small.</summary>
        private GraphState AimedAt(ReadingHistory high, ReadingHistory low, TimeSpan span)
        {
            var key = (TileDesign.Ribbon, Box!.Id);
            bool fresh = _graph?.Of != key;
            var state = fresh ? _graph = new GraphState { Of = key } : _graph!;
            var clock = Overlay!.Now();
            var since = GraphTime.DisplayTime(high, clock) - span;
            double[] Seen(ReadingHistory of) => of.Samples.Where(s => s.At >= since && !double.IsNaN(s.Value)).Select(s => s.Value).DefaultIfEmpty(0).ToArray();
            double top = Seen(high).Max(), bottom = Seen(low).Min(), around = Math.Max(0.8 - (top - bottom), 0) / 2 + 0.12;
            (state.ToHigh, state.ToLow) = (Math.Ceiling((top + around) * 2 - 1e-6) / 2, bottom - around);
            if (fresh) state.Move(clock, jump: true);
            return state;
        }

        /// <summary>The area between two lines with the same moments and gaps.</summary>
        private StreamGeometry Between(IReadOnlyList<Point> above, IReadOnlyList<Point> below)
        {
            var shape = new StreamGeometry();
            using (var path = shape.Open())
            {
                var back = new List<(Point From, Point Control1, Point Control2, Point To)>();
                void Return()
                {
                    if (back.Count == 0) return;
                    path.LineTo(back[^1].To, false, false);
                    for (int i = back.Count - 1; i >= 0; i--) path.BezierTo(back[i].Control2, back[i].Control1, back[i].From, false, false);
                    back.Clear();
                }
                foreach (var (up, down) in PiecesOf(above).Zip(PiecesOf(below)))
                {
                    if (back.Count == 0 || back[^1].To != down.From) { Return(); path.BeginFigure(up.From, true, true); }
                    path.BezierTo(up.Control1, up.Control2, up.To, false, false);
                    back.Add(down);
                }
                Return();
            }
            shape.Freeze();
            return shape;
        }

        private IEnumerable<(Point From, Point Control1, Point Control2, Point To)> PiecesOf(IReadOnlyList<Point> points) => Flowing ? FlowingGraph.Pieces(points)
            : points.Zip(points.Skip(1)).Where(p => !double.IsNaN(p.First.Y) && !double.IsNaN(p.Second.Y))
                .Select(p => (p.First, p.First + (p.Second - p.First) / 3, p.First + (p.Second - p.First) * 2 / 3, p.Second));

        private static Brush Frozen(Color colour)
        {
            var brush = new SolidColorBrush(colour);
            brush.Freeze();
            return brush;
        }
    }
}
