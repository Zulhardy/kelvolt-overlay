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
            return FromCells(SpanLayout.Place(spans, columns), columns, canvas);
        }

        public static IReadOnlyList<Rect> FromCells(IReadOnlyList<(int Row, int Column, int Span)> placed, int columns, Size canvas)
        {
            if (placed.Count == 0) return new List<Rect>();
            double w = canvas.Width / columns, h = canvas.Height / (placed.Max(p => p.Row) + 1);
            return placed.Select(p => new Rect(p.Column * w, p.Row * h, p.Span * w, h)).ToList();
        }

        /// <summary>The box as in a mirror, so that a left side is a right one and a top a bottom. Twice is the box itself.</summary>
        internal static Rect Mirrored(Rect box, ResizeEdge edge) =>
            new Rect((edge & ResizeEdge.Left) != 0 ? -box.Right : box.X, (edge & ResizeEdge.Top) != 0 ? -box.Bottom : box.Y, box.Width, box.Height);

        /// <summary>The same sides in that mirror: only right and bottom.</summary>
        internal static ResizeEdge Mirrored(ResizeEdge edge) =>
            ((edge & (ResizeEdge.Left | ResizeEdge.Right)) != 0 ? ResizeEdge.Right : 0) | ((edge & (ResizeEdge.Top | ResizeEdge.Bottom)) != 0 ? ResizeEdge.Bottom : 0);

        /// <summary>Drags one side or two that meet; the sides across stay. With snap the side goes to where another box begins or ends if that is near, and else to the grid.</summary>
        public static Rect Resize(Rect box, ResizeEdge edge, Vector delta, IReadOnlyList<Rect> others, bool snap)
        {
            if ((edge & (ResizeEdge.Left | ResizeEdge.Top)) != 0)
                return Mirrored(Resize(Mirrored(box, edge), Mirrored(edge), new Vector((edge & ResizeEdge.Left) != 0 ? -delta.X : delta.X, (edge & ResizeEdge.Top) != 0 ? -delta.Y : delta.Y),
                    others.Select(o => Mirrored(o, edge)).ToList(), snap), edge);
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

        /// <summary>True when the boxes cover each other by more than a rounding error.</summary>
        public static bool Overlaps(Rect a, Rect b) =>
            Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > 0.5 && Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > 0.5;
    }
}
