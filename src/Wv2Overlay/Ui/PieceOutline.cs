using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The panel edge that hugs a piece's readings, also as an L or around a gap.</summary>
    public static class PieceOutline
    {
        /// <summary>The corners of the edge, one loop for the outside and one for every hole, with the panel on the right-hand side.</summary>
        public static IReadOnlyList<IReadOnlyList<Point>> Loops(IReadOnlyList<Rect> boxes, double pad)
        {
            var padded = boxes.Select(b => Rect.Inflate(b, pad, pad)).ToList();
            var xs = Lines(padded.SelectMany(b => new[] { b.Left, b.Right }));
            var ys = Lines(padded.SelectMany(b => new[] { b.Top, b.Bottom }));
            bool Filled(int i, int j) => i >= 0 && j >= 0 && i < xs.Count - 1 && j < ys.Count - 1
                && padded.Any(b => b.Contains(new Point((xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2)));

            // every side between a filled and an empty cell, in the direction that keeps the panel on the right
            var next = new Dictionary<(int, int), List<(int, int)>>();
            void Side((int, int) from, (int, int) to) { if (!next.TryGetValue(from, out var list)) next[from] = list = new List<(int, int)>(); list.Add(to); }
            for (int i = 0; i < xs.Count - 1; i++)
                for (int j = 0; j < ys.Count - 1; j++)
                {
                    if (!Filled(i, j)) continue;
                    if (!Filled(i, j - 1)) Side((i, j), (i + 1, j));
                    if (!Filled(i + 1, j)) Side((i + 1, j), (i + 1, j + 1));
                    if (!Filled(i, j + 1)) Side((i + 1, j + 1), (i, j + 1));
                    if (!Filled(i - 1, j)) Side((i, j + 1), (i, j));
                }

            var loops = new List<IReadOnlyList<Point>>();
            while (next.Count > 0)
            {
                var start = next.Keys.First();
                var path = new List<(int X, int Y)> { start };
                for (var at = Take(start); at != start; at = Take(at)) path.Add(at);
                int n = path.Count;
                loops.Add(path.Where((p, k) => !Straight(path[(k + n - 1) % n], p, path[(k + 1) % n])).Select(p => new Point(xs[p.X], ys[p.Y])).ToList());
            }
            return loops;

            (int, int) Take((int, int) from)
            {
                var list = next[from];
                var to = list[^1];
                list.RemoveAt(list.Count - 1);
                if (list.Count == 0) next.Remove(from);
                return to;
            }
            static bool Straight((int X, int Y) a, (int X, int Y) b, (int X, int Y) c) => (a.X == b.X && b.X == c.X) || (a.Y == b.Y && b.Y == c.Y);
        }

        /// <summary>A corner of the edge to take hold of: where it is, which way it pulls (each part 1 or -1), and the strip of panel along both its sides, as far as the readings.</summary>
        public readonly record struct Corner(Point At, Vector Out, Geometry Strip);

        /// <param name="arm">How far along each side the strip goes; a short side gives its two corners half each.</param>
        /// <param name="clear">How much of the panel along the readings the strips leave free.</param>
        public static IReadOnlyList<Corner> Corners(IReadOnlyList<Rect> boxes, double pad, double arm, double clear = 0)
        {
            var corners = new List<Corner>();
            double wide = Math.Max(7, pad - clear);
            foreach (var loop in Loops(boxes, pad))
                for (int i = 0; i < loop.Count; i++)
                {
                    Point at = loop[i];
                    Vector back = loop[(i + loop.Count - 1) % loop.Count] - at, on = loop[(i + 1) % loop.Count] - at;
                    double alongBack = Math.Min(arm, back.Length / 2), alongOn = Math.Min(arm, on.Length / 2);
                    back.Normalize(); on.Normalize();
                    bool inner = Vector.CrossProduct(-back, on) < 0;      // the panel is on the right-hand side, so a left turn goes around a gap
                    var strip = new GeometryGroup { FillRule = FillRule.Nonzero };
                    void Add(Vector a, Vector b) => strip.Children.Add(new RectangleGeometry(new Rect(at + a, at + b)));
                    if (inner)
                    {
                        Add(-on * wide, back * alongBack); Add(-back * wide, on * alongOn); Add(-(on + back) * wide, (on + back) * 4);      // the rounding fills a bit of the gap
                    }
                    else { Add(new Vector(), back * alongBack + on * wide); Add(new Vector(), on * alongOn + back * wide); }
                    strip.Freeze();
                    corners.Add(new Corner(at, inner ? back + on : -(back + on), strip));
                }
            return corners;
        }

        /// <summary>Sorted, with values that differ by a rounding error taken as one.</summary>
        private static List<double> Lines(IEnumerable<double> values)
        {
            var lines = new List<double>();
            foreach (double v in values.OrderBy(v => v)) if (lines.Count == 0 || v - lines[^1] > 0.5) lines.Add(v);
            return lines;
        }

        /// <summary>The edge as a filled shape with rounded corners.</summary>
        public static Geometry Build(IReadOnlyList<Rect> boxes, double pad, double radius)
        {
            var shape = new StreamGeometry { FillRule = FillRule.EvenOdd };
            using (var draw = shape.Open())
                foreach (var loop in Loops(boxes, pad))
                    for (int i = 0; i < loop.Count; i++)
                    {
                        Point corner = loop[i], before = loop[(i + loop.Count - 1) % loop.Count], after = loop[(i + 1) % loop.Count];
                        Point from = Toward(corner, before, radius), to = Toward(corner, after, radius);
                        if (i == 0) draw.BeginFigure(from, isFilled: true, isClosed: true); else draw.LineTo(from, isStroked: true, isSmoothJoin: true);
                        draw.QuadraticBezierTo(corner, to, isStroked: true, isSmoothJoin: true);
                    }
            shape.Freeze();
            return shape;
        }

        /// <summary>A short side gives its two corners half each.</summary>
        private static Point Toward(Point corner, Point other, double radius)
        {
            var side = other - corner;
            return corner + side * (Math.Min(radius, side.Length / 2) / side.Length);
        }
    }
}
