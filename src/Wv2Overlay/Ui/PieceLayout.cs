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

        /// <summary>The same for a Grid, which grows there: rather more than half a small tile, and one row.</summary>
        public const double GridJoinWithin = 78;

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

        /// <summary>How far a group of boxes has to move, as it is, to share a side with one of the others and cover none: the shortest way.</summary>
        public static Vector GroupAgainst(IReadOnlyList<Rect> group, IReadOnlyList<Rect> others, bool snap)
        {
            var best = new Vector();
            double nearest = double.MaxValue;
            foreach (var g in group)
                foreach (var o in others)
                {
                    foreach (double y in Lines(g.Top, g.Bottom, o.Top, others.SelectMany(b => new[] { b.Top, b.Bottom }), FreeLayout.StepY)) { Try(o.Right - g.Left, y); Try(o.Left - g.Right, y); }
                    foreach (double x in Lines(g.Left, g.Right, o.Left, others.SelectMany(b => new[] { b.Left, b.Right }), FreeLayout.StepX)) { Try(x, o.Bottom - g.Top); Try(x, o.Top - g.Bottom); }

                    void Try(double x, double y)
                    {
                        var by = new Vector(x, y);
                        if (by.LengthSquared >= nearest || !Touch(Rect.Offset(g, by), o)) return;
                        if (group.Any(b => { var at = Rect.Offset(b, by); return others.Any(other => FreeLayout.Overlaps(other, at)); })) return;
                        best = by; nearest = by.LengthSquared;
                    }
                }
            return best;

            // moves that line an end up with a line of the others, and the least one: to the grid, or none at all
            IEnumerable<double> Lines(double from, double to, double origin, IEnumerable<double> lines, double step) =>
                lines.SelectMany(l => new[] { l - from, l - to }).Append(snap ? Math.Round((from - origin) / step) * step + origin - from : 0).Distinct();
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

        /// <summary>The shortest way straight left, right, up or down to one of the others, so a box stays in its row or column; null when none is in its way.</summary>
        private static Rect? Slide(Rect box, IReadOnlyList<Rect> others)
        {
            if (others.Any(o => FreeLayout.Overlaps(o, box))) return null;
            var ways = new List<Vector>();
            foreach (var o in others)
            {
                if (Common(box.Top, box.Bottom, o.Top, o.Bottom) > Near) ways.Add(new Vector(o.Left >= box.Right ? o.Left - box.Right : o.Right - box.Left, 0));
                if (Common(box.Left, box.Right, o.Left, o.Right) > Near) ways.Add(new Vector(0, o.Top >= box.Bottom ? o.Top - box.Bottom : o.Bottom - box.Top));
            }
            return ways.Count == 0 ? null : Rect.Offset(box, ways.MinBy(w => w.Length));      // the nearest one it meets, so nothing is passed over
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
                    result[left[next]] = Slide(result[left[next]], done) ?? Against(result[left[next]], done, snap: false);
                }
                done.Add(result[left[next]]);
                left.RemoveAt(next);
            }
            return result;
        }

        /// <summary>The number of a box in the biggest group of boxes that touch: when the rest comes to it, the least moves.</summary>
        public static int InBiggest(IReadOnlyList<Rect> boxes)
        {
            var left = Enumerable.Range(0, boxes.Count).ToList();
            int best = 0, most = 0;
            while (left.Count > 0)
            {
                var group = new List<int> { left[0] };
                left.RemoveAt(0);
                for (int g = 0; g < group.Count; g++)
                {
                    var near = left.Where(i => Touch(boxes[group[g]], boxes[i])).ToList();
                    group.AddRange(near);
                    left.RemoveAll(near.Contains);
                }
                if (group.Count > most) { most = group.Count; best = group[0]; }
            }
            return best;
        }

        /// <summary>The box that grew stays; the ones it now covers go the way it grew, or right or down, whichever is less, and push on what is there.</summary>
        public static IReadOnlyList<Rect> MakeRoom(IReadOnlyList<Rect> boxes, int grown, ResizeEdge way = ResizeEdge.Right | ResizeEdge.Bottom)
        {
            if ((way & (ResizeEdge.Left | ResizeEdge.Top)) != 0)
                return MakeRoom(boxes.Select(b => FreeLayout.Mirrored(b, way)).ToList(), grown, FreeLayout.Mirrored(way)).Select(b => FreeLayout.Mirrored(b, way)).ToList();
            var result = boxes.ToArray();
            var placed = new List<Rect> { boxes[grown] };
            foreach (int i in Enumerable.Range(0, boxes.Count).Where(i => i != grown).OrderBy(i => boxes[i].X + boxes[i].Y))
            {
                var box = boxes[i];
                // every step goes right or down past a placed box, so this ends
                while (placed.FindIndex(p => FreeLayout.Overlaps(p, box)) is >= 0 and var at)
                {
                    double right = placed[at].Right - box.Left, down = placed[at].Bottom - box.Top;
                    bool goesRight = way == ResizeEdge.Right || (way != ResizeEdge.Bottom && right <= down);
                    box.Offset(goesRight ? right : 0, goesRight ? 0 : down);
                }
                result[i] = box;
                placed.Add(box);
            }
            return result;
        }

        /// <summary>
        /// Where a reading in the hand lands, first, and then where the others go for it. Held over others by more than half, it takes a place in their row or column and they step
        /// aside; otherwise it lands in the clear beside them. Always counted from where the others stand at rest, so they are back when it moves away.
        /// </summary>
        /// <param name="home">Where it was taken from, when that is among these: the others rather go there than further out.</param>
        public static IReadOnlyList<Rect> MakeWay(Rect wanted, IReadOnlyList<Rect> others, Rect? home = null)
        {
            var spot = Against(wanted, others, snap: true);
            double least = Away(spot);
            var way = ResizeEdge.Right;
            if (others.Any(o => FreeLayout.Overlaps(o, wanted)))
                foreach (var o in others)
                {
                    foreach (double y in new[] { o.Top, o.Bottom - wanted.Height }) { Try(o.Right, y, ResizeEdge.Right); Try(o.Left - wanted.Width, y, ResizeEdge.Left); }
                    foreach (double x in new[] { o.Left, o.Right - wanted.Width }) { Try(x, o.Bottom, ResizeEdge.Bottom); Try(x, o.Top - wanted.Height, ResizeEdge.Top); }
                    Try(o.Left, o.Top, Aside(o));
                }
            return CloseUp(MakeRoom(others.Prepend(spot).ToList(), 0, way));

            // in its own sizes, as a wide tile has further to go before it is over another
            double Away(Rect at) => new Vector((at.X - wanted.X) / wanted.Width, (at.Y - wanted.Y) / wanted.Height).Length;

            // where a reading goes that has its place taken: into the place that came free if it fits, and else along its own row or column
            ResizeEdge Aside(Rect o)
            {
                var free = HomeFrom(o);
                bool across = others.Any(n => n != o && Common(n.Top, n.Bottom, o.Top, o.Bottom) > Near);
                bool fits = home is { } h && Math.Abs(h.X - o.X) <= Near && Math.Abs(h.Width - o.Width) <= Near;
                if (free is ResizeEdge.Left or ResizeEdge.Right || free != null && (fits || !across)) return free.Value;
                return across || !others.Any(n => Touch(n, o)) ? ResizeEdge.Right : ResizeEdge.Bottom;
            }

            // the side the place it left is on, in the same row or column
            ResizeEdge? HomeFrom(Rect at) => home is not { } h ? null
                : Common(h.Top, h.Bottom, at.Top, at.Bottom) > Near ? (h.X < at.X ? ResizeEdge.Left : ResizeEdge.Right)
                : Common(h.Left, h.Right, at.Left, at.Right) > Near ? (h.Y < at.Y ? ResizeEdge.Top : ResizeEdge.Bottom) : null;

            void Try(double x, double y, ResizeEdge to)
            {
                var at = new Rect(x, y, wanted.Width, wanted.Height);
                double away = Away(at) + (HomeFrom(at) == to ? 0 : to is ResizeEdge.Left or ResizeEdge.Top ? 0.05 : 0.03);      // of two places as near, the one that moves the least
                if (away >= least) return;
                away += Math.Max(0, others.Count(o => FreeLayout.Overlaps(o, at)) - 1) * 0.25;
                if (away < least) (spot, least, way) = (at, away, to);
            }
        }

        /// <param name="canSplit">Whether one more piece is allowed, not counting one the reading leaves empty.</param>
        public static Drop Decide(Rect box, IReadOnlyList<(int Piece, IReadOnlyList<Rect> Boxes, double Within)> pieces, bool canSplit)
        {
            var filled = pieces.Where(p => p.Boxes.Count > 0).ToList();
            if (filled.Count == 0) return new Drop(null, false);
            var near = filled.Select(p => (p.Piece, Distance: p.Boxes.Min(b => Distance(b, box)), p.Within)).OrderBy(p => p.Distance).ToList();
            foreach (var p in near) if (p.Distance <= p.Within) return new Drop(p.Piece, false);
            return canSplit ? new Drop(null, false) : new Drop(near[0].Piece, true);
        }
    }
}
