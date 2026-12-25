using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>The "Start from a shape" arrangements of the Free layout.</summary>
    public enum FreeStart { TopRow, BottomRow, LeftColumn, RightColumn }

    /// <summary>Pure geometry of the Free layout, in design units (a Small box is 520/3 wide, a roomy row 78 tall).</summary>
    public static class FreeLayout
    {
        public const double StepX = ShapeLayout.DesignWidthUnits / 24, StepY = 13;   // the "Snap to grid" grid; it matches the Grid shape's places
        public const double MinWidth = 60, MinHeight = 39;
        /// <summary>The panel around the readings, and how much narrower than their design width they are drawn: as they are in a Grid as wide as the overlay starts.</summary>
        public const double Pad = 6, DrawnX = (ShapeLayout.DesignWidthUnits - 2 * Pad) / ShapeLayout.DesignWidthUnits;

        /// <summary>The area of a layout without readings, which has the size of its text.</summary>
        public static readonly Size Empty = new Size(260, ShapeLayout.RoomyRow);

        /// <summary>The design size of a window with this area in it and the top row above.</summary>
        public static Size Framed(Size area) => new Size(area.Width * DrawnX + 2 * Pad, area.Height + 2 * Pad + ShapeLayout.HiddenHeaderSaves);

        /// <summary>The area that looks the same as an area did in version 1.11 in a window of this size, at a scale: it was squeezed between the borders, below the top row.</summary>
        public static Size FromWhole(Size window, double scale, double header = 34) =>
            new Size((window.Width - 2 - 2 * Pad * scale) / (scale * DrawnX), (window.Height - 2 - header * scale) / scale);

        /// <summary>The size to stretch an area to; a side that is within a hundredth of it stays the round number it is.</summary>
        public static Size Fit(Size area, Size wanted) => new Size(
            wanted.Width <= 0 || Math.Abs(wanted.Width / area.Width - 1) < 0.01 ? area.Width : wanted.Width,
            wanted.Height <= 0 || Math.Abs(wanted.Height / area.Height - 1) < 0.01 ? area.Height : wanted.Height);

        /// <summary>The boxes of a Grid, Row or Column at the places they are drawn now; the rows share the canvas height.</summary>
        public static IReadOnlyList<Rect> FromSpans(IReadOnlyList<int> spans, int columns, Size canvas)
        {
            var placed = SpanLayout.Place(spans, columns);
            if (placed.Count == 0) return new List<Rect>();
            double w = canvas.Width / columns, h = canvas.Height / (placed[placed.Count - 1].Row + 1);
            return placed.Select(p => new Rect(p.Column * w, p.Row * h, p.Span * w, h)).ToList();
        }

        /// <summary>Drags the right and/or bottom side; the top-left corner stays. With snap the side goes to where another box begins or ends if that is near, and else to the grid.</summary>
        public static Rect Resize(Rect box, ResizeEdge edge, Vector delta, IReadOnlyList<Rect> others, bool snap)
        {
            double w = box.Width, h = box.Height;
            if ((edge & ResizeEdge.Right) != 0) w = Side(w + delta.X, StepX, MinWidth, others.SelectMany(o => new[] { o.Left - box.X, o.Right - box.X }));
            if ((edge & ResizeEdge.Bottom) != 0) h = Side(h + delta.Y, StepY, MinHeight, others.SelectMany(o => new[] { o.Top - box.Y, o.Bottom - box.Y }));
            return new Rect(box.X, box.Y, w, h);

            double Side(double wanted, double step, double least, IEnumerable<double> lines)
            {
                if (!snap) return Math.Max(least, wanted);
                double line = lines.Where(v => v >= least).DefaultIfEmpty(double.MaxValue).MinBy(v => Math.Abs(v - wanted));
                return Math.Abs(line - wanted) <= StepY / 2 ? line : Math.Max(least, Math.Round(wanted / step) * step);
            }
        }

        /// <summary>Which size's designs a box of this width offers: Small, Medium or Large.</summary>
        public static int SpanFor(double width) => width < 217 ? 4 : width < 390 ? 6 : SpanLayout.Columns;

        /// <summary>
        /// Arranges boxes of the given sizes in a starting shape; the canvas is exactly what they cover and the result is in the order given.
        /// Rows and columns line up along the screen edge they are meant for.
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
                default:
                    for (int i = 0; i < sizes.Count; y += sizes[i].Height, i++)
                        boxes[i] = new Rect(new Point(start == FreeStart.LeftColumn ? 0 : widest - sizes[i].Width, y), sizes[i]);
                    break;
            }
            return (boxes, new Size(boxes.Max(b => b.Right), boxes.Max(b => b.Bottom)));
        }

        /// <summary>True when the boxes cover each other by more than a rounding error.</summary>
        public static bool Overlaps(Rect a, Rect b) =>
            Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > 0.5 && Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > 0.5;
    }
}
