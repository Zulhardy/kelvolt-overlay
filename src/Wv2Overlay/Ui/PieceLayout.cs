using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>Where a dragged reading goes when it is let go: the piece it joins, or null for a new one. Full: it had to join, because there are no more pieces to be had.</summary>
    public readonly record struct Drop(int? Piece, bool Full);

    /// <summary>Pure geometry of a piece whose panel follows its readings: they always touch, so a piece is one shape. In design units; a place can be left of or above 0.</summary>
    public static class PieceLayout
    {
        /// <summary>A reading let go this close to a piece joins it.</summary>
        public const double JoinWithin = 42;

        private const double Near = 0.5;

        private static double Common(double a1, double a2, double b1, double b2) => Math.Min(a2, b2) - Math.Max(a1, b1);

        /// <summary>True when the boxes share part of a side; meeting in a corner is not enough.</summary>
        public static bool Touch(Rect a, Rect b)
        {
            double x = Common(a.Left, a.Right, b.Left, b.Right), y = Common(a.Top, a.Bottom, b.Top, b.Bottom);
            return (Math.Abs(x) <= Near && y > Near) || (Math.Abs(y) <= Near && x > Near);
        }

        public static double Distance(Rect a, Rect b) =>
            new Vector(Math.Max(0, -Common(a.Left, a.Right, b.Left, b.Right)), Math.Max(0, -Common(a.Top, a.Bottom, b.Top, b.Bottom))).Length;

        /// <summary>The closest place to the box that shares a side with one of the others and covers none. Beside the outermost box there always is one.</summary>
        public static Rect Against(Rect box, IReadOnlyList<Rect> others, bool snap)
        {
            var best = box;
            double nearest = double.MaxValue;
            foreach (var o in others)
            {
                foreach (double y in Along(box.Y, box.Height, o.Top, o.Bottom, FreeLayout.StepY, snap, others.SelectMany(b => new[] { b.Bottom, b.Top - box.Height }))) { Try(o.Right, y); Try(o.Left - box.Width, y); }
                foreach (double x in Along(box.X, box.Width, o.Left, o.Right, FreeLayout.StepX, snap, others.SelectMany(b => new[] { b.Right, b.Left - box.Width }))) { Try(x, o.Bottom); Try(x, o.Top - box.Height); }
            }
            return best;

            void Try(double x, double y)
            {
                double distance = (new Point(x, y) - box.Location).LengthSquared;
                if (distance >= nearest) return;
                var spot = new Rect(x, y, box.Width, box.Height);
                if (others.Any(b => FreeLayout.Overlaps(b, spot))) return;
                best = spot; nearest = distance;
            }
        }

        /// <summary>The places along one side of a box that keep at least a step of it in common: lined up with either end, beside another box, and in steps or right where it was let go.</summary>
        private static IEnumerable<double> Along(double wanted, double length, double from, double to, double step, bool snap, IEnumerable<double> beside)
        {
            double keep = Math.Min(step, Math.Min(length, to - from) / 2), first = from - length + keep, last = to - keep;
            yield return from;
            yield return to - length;
            foreach (double at in beside) if (at >= first && at <= last) yield return at;
            if (snap) for (double at = from + Math.Ceiling((first - from) / step) * step; at <= last; at += step) yield return at;
            else yield return Math.Clamp(wanted, first, last);
        }

        /// <summary>Brings the boxes that came loose back against the rest. What still touches stays where it is, counted from the first box.</summary>
        public static IReadOnlyList<Rect> CloseUp(IReadOnlyList<Rect> boxes)
        {
            var result = boxes.ToArray();
            var left = Enumerable.Range(1, Math.Max(0, boxes.Count - 1)).ToList();
            var done = new List<Rect>(boxes.Take(1));
            while (left.Count > 0)
            {
                int next = left.FindIndex(i => done.Any(d => Touch(d, result[i])) && !done.Any(d => FreeLayout.Overlaps(d, result[i])));
                if (next < 0)
                {
                    next = left.IndexOf(left.MinBy(i => done.Min(d => Distance(d, result[i]))));
                    result[left[next]] = Against(result[left[next]], done, snap: false);
                }
                done.Add(result[left[next]]);
                left.RemoveAt(next);
            }
            return result;
        }

        /// <summary>The box that grew stays; the ones it now covers go right or down, whichever is less, and push on what is there.</summary>
        public static IReadOnlyList<Rect> MakeRoom(IReadOnlyList<Rect> boxes, int grown)
        {
            var result = boxes.ToArray();
            var placed = new List<Rect> { boxes[grown] };
            foreach (int i in Enumerable.Range(0, boxes.Count).Where(i => i != grown).OrderBy(i => boxes[i].X + boxes[i].Y))
            {
                var box = boxes[i];
                // every step goes right or down past a placed box, so this ends
                while (placed.FindIndex(p => FreeLayout.Overlaps(p, box)) is >= 0 and var at)
                {
                    double right = placed[at].Right - box.Left, down = placed[at].Bottom - box.Top;
                    box.Offset(right <= down ? right : 0, right <= down ? 0 : down);
                }
                result[i] = box;
                placed.Add(box);
            }
            return result;
        }

        /// <param name="canSplit">Whether one more piece is allowed, not counting one the reading leaves empty.</param>
        public static Drop Decide(Rect box, IReadOnlyList<(int Piece, IReadOnlyList<Rect> Boxes)> pieces, bool canSplit)
        {
            var filled = pieces.Where(p => p.Boxes.Count > 0).ToList();
            if (filled.Count == 0) return new Drop(null, false);
            var (piece, distance) = filled.Select(p => (p.Piece, Distance: p.Boxes.Min(b => Distance(b, box)))).MinBy(p => p.Distance);
            return distance <= JoinWithin ? new Drop(piece, false) : canSplit ? new Drop(null, false) : new Drop(piece, true);
        }
    }
}
