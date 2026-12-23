using System;
using System.Collections.Generic;
using System.Windows;

namespace Wv2Overlay.Display
{
    /// <summary>
    /// The Flowing graphs look: a minute across, the newest readings stretched out so they move quickly and slow down as they age, joined by a
    /// smooth curve that never goes above or below the two readings it runs between (so no peak looks higher than it was).
    /// </summary>
    public static class FlowingGraph
    {
        public static readonly TimeSpan Window = ReadingHistory.Window;

        /// <summary>With the grid on, an upright line every this many seconds, moving with the readings.</summary>
        public const int GridSeconds = 4;

        /// <summary>15 gives the newest fifth of the window (12 seconds) half the width.</summary>
        private const double Stretch = 15;

        /// <summary>
        /// How far left of the right edge an age sits, as a fraction of the width; the age is a fraction of the window. A negative age (a reading
        /// the graph has not reached yet) goes on past the right edge at the edge's own speed.
        /// </summary>
        public static double Position(double age) =>
            (age <= 0 ? age * Stretch : Math.Log(1 + Stretch * age)) / Math.Log(1 + Stretch);

        /// <summary>The curve as one Bézier piece per pair of neighbouring points, left to right; a point with no Y is a gap.</summary>
        public static IEnumerable<(Point From, Point Control1, Point Control2, Point To)> Pieces(IReadOnlyList<Point> points)
        {
            for (int i = 0; i + 1 < points.Count; i++)
            {
                Point a = points[i], b = points[i + 1];
                if (double.IsNaN(a.Y) || double.IsNaN(b.Y)) continue;
                double third = (b.X - a.X) / 3;
                yield return (a, new Point(a.X + third, a.Y + SlopeAt(points, i, i + 1) * third),
                                 new Point(b.X - third, b.Y - SlopeAt(points, i + 1, i) * third), b);
            }
        }

        /// <summary>The curve's height at <paramref name="x"/>; null before it, after it or in a gap.</summary>
        public static double? ValueAt(IReadOnlyList<Point> points, double x)
        {
            foreach (var (from, c1, c2, to) in Pieces(points))
            {
                if (x < from.X || x > to.X || to.X <= from.X) continue;
                double t = (x - from.X) / (to.X - from.X), u = 1 - t;       // the control points sit a third apart, so X runs evenly with t
                return u * u * u * from.Y + 3 * u * u * t * c1.Y + 3 * u * t * t * c2.Y + t * t * t * to.Y;
            }
            return null;
        }

        /// <summary>
        /// The slope through point <paramref name="i"/> (Fritsch–Butland): flat at a high or low point, else a weighted harmonic mean of the
        /// slopes either side, which is what keeps the curve inside its readings. At an end of the line it is the slope towards the neighbour.
        /// </summary>
        private static double SlopeAt(IReadOnlyList<Point> points, int i, int neighbour)
        {
            static double Slope(Point a, Point b) => b.X > a.X ? (b.Y - a.Y) / (b.X - a.X) : 0;
            if (i == 0 || i == points.Count - 1 || double.IsNaN(points[i - 1].Y) || double.IsNaN(points[i + 1].Y))
                return neighbour > i ? Slope(points[i], points[neighbour]) : Slope(points[neighbour], points[i]);
            double before = Slope(points[i - 1], points[i]), after = Slope(points[i], points[i + 1]);
            if (before * after <= 0) return 0;
            double left = points[i].X - points[i - 1].X, right = points[i + 1].X - points[i].X;
            double w1 = 2 * right + left, w2 = right + 2 * left;
            return (w1 + w2) / (w1 / before + w2 / after);
        }
    }
}
