using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>The "Start from a shape" arrangements of the Free layout.</summary>
    public enum FreeStart { TriangleTopLeft, TriangleTopRight, TriangleBottomLeft, TriangleBottomRight, TopRow, BottomRow, LeftColumn, RightColumn }

    /// <summary>Pure geometry of the Free layout, in design units (a Small box is 520/3 wide, a roomy row 78 tall).</summary>
    public static class FreeLayout
    {
        public const double StepX = ShapeLayout.DesignWidthUnits / 24, StepY = 13;   // the "Snap to grid" grid; it matches the Grid shape's places
        public const double MinWidth = 60, MinHeight = 39;
        private static readonly Size Empty = new Size(ShapeLayout.DesignWidthUnits, 102);

        /// <summary>The boxes of a Grid, Row or Column at the places they are drawn now; the rows share the canvas height.</summary>
        public static IReadOnlyList<Rect> FromSpans(IReadOnlyList<int> spans, int columns, Size canvas)
        {
            var placed = SpanLayout.Place(spans, columns);
            if (placed.Count == 0) return new List<Rect>();
            double w = canvas.Width / columns, h = canvas.Height / (placed[placed.Count - 1].Row + 1);
            return placed.Select(p => new Rect(p.Column * w, p.Row * h, p.Span * w, h)).ToList();
        }

        public static Rect Move(Rect box, Vector delta, Size canvas, bool snap)
        {
            double x = box.X + delta.X, y = box.Y + delta.Y;
            if (snap) { x = Snap(x, StepX); y = Snap(y, StepY); }
            return new Rect(Math.Max(0, Math.Min(x, canvas.Width - box.Width)), Math.Max(0, Math.Min(y, canvas.Height - box.Height)), box.Width, box.Height);
        }

        /// <summary>Drags the right and/or bottom side; the top-left corner stays.</summary>
        public static Rect Resize(Rect box, ResizeEdge edge, Vector delta, Size canvas, bool snap)
        {
            double w = box.Width, h = box.Height;
            if ((edge & ResizeEdge.Right) != 0)
                w = Math.Max(MinWidth, Math.Min(snap ? Snap(w + delta.X, StepX) : w + delta.X, canvas.Width - box.X));
            if ((edge & ResizeEdge.Bottom) != 0)
                h = Math.Max(MinHeight, Math.Min(snap ? Snap(h + delta.Y, StepY) : h + delta.Y, canvas.Height - box.Y));
            return new Rect(box.X, box.Y, w, h);
        }

        /// <summary>Which size's designs a box of this width offers: Small, Medium or Large.</summary>
        public static int SpanFor(double width) => width < 217 ? 4 : width < 390 ? 6 : SpanLayout.Columns;

        /// <summary>A place for one more box: the first gap that holds it, else a new strip below (the canvas grows).</summary>
        public static (Rect Box, Size Canvas) Add(IReadOnlyList<Rect> boxes, Size size, Size canvas)
        {
            double width = Math.Max(canvas.Width, size.Width);
            for (double y = 0; y + size.Height <= canvas.Height + 0.01; y += StepY)
                for (double x = 0; x + size.Width <= width + 0.01; x += StepX)
                {
                    var spot = new Rect(new Point(x, y), size);
                    if (!boxes.Any(b => Overlaps(b, spot))) return (spot, new Size(width, canvas.Height));
                }
            double below = boxes.Count == 0 ? 0 : boxes.Max(b => b.Bottom);
            return (new Rect(new Point(0, below), size), new Size(width, Math.Max(canvas.Height, below + size.Height)));
        }

        /// <summary>
        /// Arranges boxes of the given sizes in a starting shape; the canvas is exactly what they cover and the result is in the order given.
        /// Rows and columns line up along the screen edge they are meant for; a triangle is a staircase of lines hugging its corner.
        /// </summary>
        public static (IReadOnlyList<Rect> Boxes, Size Canvas) Arrange(FreeStart start, IReadOnlyList<Size> sizes)
        {
            var boxes = new Rect[sizes.Count];
            if (sizes.Count == 0) return (boxes, Empty);
            double tallest = sizes.Max(s => s.Height), widest = sizes.Max(s => s.Width), x = 0, y = 0;
            switch (start)
            {
                case FreeStart.TopRow:
                case FreeStart.BottomRow:
                    for (int i = 0; i < sizes.Count; x += sizes[i].Width, i++)
                        boxes[i] = new Rect(new Point(x, start == FreeStart.TopRow ? 0 : tallest - sizes[i].Height), sizes[i]);
                    break;
                case FreeStart.LeftColumn:
                case FreeStart.RightColumn:
                    for (int i = 0; i < sizes.Count; y += sizes[i].Height, i++)
                        boxes[i] = new Rect(new Point(start == FreeStart.LeftColumn ? 0 : widest - sizes[i].Width, y), sizes[i]);
                    break;
                default:
                    Triangle(start, sizes, boxes);
                    break;
            }
            return (boxes, new Size(boxes.Max(b => b.Right), boxes.Max(b => b.Bottom)));
        }

        private static void Triangle(FreeStart start, IReadOnlyList<Size> sizes, Rect[] boxes)
        {
            bool right = start == FreeStart.TriangleTopRight || start == FreeStart.TriangleBottomRight;
            bool bottom = start == FreeStart.TriangleBottomLeft || start == FreeStart.TriangleBottomRight;

            // k, k-1, ... 1 boxes to a line, the spare places taken off the longest lines
            int k = 1;
            while (k * (k + 1) / 2 < sizes.Count) k++;
            int spare = k * (k + 1) / 2 - sizes.Count;
            var counts = Enumerable.Range(0, k).Select(i => k - i - (i < spare ? 1 : 0)).ToList();

            // the widest boxes go on the long side, so the steps stay steps with mixed sizes (equal widths keep their order)
            var order = Enumerable.Range(0, sizes.Count).OrderByDescending(i => sizes[i].Width).ToList();
            var lines = new List<List<int>>();
            int next = 0;
            foreach (int count in counts) { lines.Add(order.Skip(next).Take(count).ToList()); next += count; }
            if (bottom) lines.Reverse();

            double widest = lines.Max(l => l.Sum(i => sizes[i].Width)), y = 0;
            foreach (var line in lines)
            {
                double x = right ? widest - line.Sum(i => sizes[i].Width) : 0;
                foreach (int i in line) { boxes[i] = new Rect(new Point(x, y), sizes[i]); x += sizes[i].Width; }
                y += line.Max(i => sizes[i].Height);
            }
        }

        /// <summary>
        /// Where a box that was let go on top of others ends up: the closest spot to where it is that lines up with a side of a box or of the
        /// area and covers nothing. With no such spot it goes underneath everything and the area grows.
        /// </summary>
        public static (Rect Box, Size Canvas) Settle(Rect box, IReadOnlyList<Rect> others, Size canvas)
        {
            if (!others.Any(o => Overlaps(o, box))) return (box, canvas);
            double maxX = canvas.Width - box.Width, maxY = canvas.Height - box.Height;
            var xs = others.SelectMany(o => new[] { o.Left - box.Width, o.Right }).Concat(new[] { box.X, 0, maxX }).Where(x => x >= -0.01 && x <= maxX + 0.01).Distinct().ToList();
            var ys = others.SelectMany(o => new[] { o.Top - box.Height, o.Bottom }).Concat(new[] { box.Y, 0, maxY }).Where(y => y >= -0.01 && y <= maxY + 0.01).Distinct().ToList();

            Rect? best = null;
            double nearest = double.MaxValue;
            foreach (var x in xs)
                foreach (var y in ys)
                {
                    var spot = new Rect(Math.Max(0, x), Math.Max(0, y), box.Width, box.Height);
                    double distance = (spot.Location - box.Location).LengthSquared;
                    if (distance < nearest && !others.Any(o => Overlaps(o, spot))) { best = spot; nearest = distance; }
                }
            if (best is Rect found) return (found, canvas);

            double below = others.Max(o => o.Bottom), width = Math.Max(canvas.Width, box.Width);
            return (new Rect(Math.Min(box.X, width - box.Width), below, box.Width, box.Height), new Size(width, Math.Max(canvas.Height, below + box.Height)));
        }

        /// <summary>A box whose right or bottom side was dragged into another stops at that box's side; of the two ways, the one keeping more of it.</summary>
        public static Rect StopAt(Rect box, IReadOnlyList<Rect> others, ResizeEdge edge)
        {
            foreach (var other in others)
            {
                if (!Overlaps(other, box)) continue;
                Rect? narrower = (edge & ResizeEdge.Right) != 0 && other.Left - box.X >= MinWidth ? new Rect(box.X, box.Y, other.Left - box.X, box.Height) : null;
                Rect? shorter = (edge & ResizeEdge.Bottom) != 0 && other.Top - box.Y >= MinHeight ? new Rect(box.X, box.Y, box.Width, other.Top - box.Y) : null;
                if (narrower is Rect n && (shorter is not Rect s || n.Width * n.Height >= s.Width * s.Height)) box = n;
                else if (shorter is Rect s2) box = s2;
            }
            return box;
        }

        private static double Snap(double v, double step) => Math.Round(v / step) * step;

        private static bool Overlaps(Rect a, Rect b) =>
            Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > 0.5 && Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > 0.5;
    }
}
