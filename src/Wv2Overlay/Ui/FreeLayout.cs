using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>The "Start from a shape" arrangements of the Free layout.</summary>
    public enum FreeStart { Triangle, DiagonalSteps, TopRow, LeftColumn }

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

        /// <summary>Arranges boxes of the given sizes in a starting shape; the canvas is exactly what they cover.</summary>
        public static (IReadOnlyList<Rect> Boxes, Size Canvas) Arrange(FreeStart start, IReadOnlyList<Size> sizes)
        {
            var boxes = new List<Rect>();
            if (sizes.Count == 0) return (boxes, Empty);
            double x = 0, y = 0;
            if (start == FreeStart.Triangle)
            {
                var lines = new List<List<Size>>();
                for (int i = 0; i < sizes.Count; i += lines.Count) lines.Add(sizes.Skip(i).Take(lines.Count + 1).ToList());
                double widest = lines.Max(l => l.Sum(s => s.Width));
                foreach (var line in lines)
                {
                    x = (widest - line.Sum(s => s.Width)) / 2;
                    foreach (var size in line) { boxes.Add(new Rect(new Point(x, y), size)); x += size.Width; }
                    y += line.Max(s => s.Height);
                }
            }
            else
                foreach (var size in sizes)
                {
                    boxes.Add(new Rect(new Point(x, y), size));
                    if (start == FreeStart.TopRow) x += size.Width;
                    else if (start == FreeStart.LeftColumn) y += size.Height;
                    else { x += size.Width / 2; y += size.Height; }
                }
            return (boxes, new Size(boxes.Max(b => b.Right), boxes.Max(b => b.Bottom)));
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
