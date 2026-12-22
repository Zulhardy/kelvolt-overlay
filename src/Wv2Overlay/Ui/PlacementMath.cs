using System;
using System.Collections.Generic;
using System.Windows;

namespace Wv2Overlay.Ui
{
    [Flags]
    public enum ResizeEdge { None = 0, Left = 1, Right = 2, Top = 4, Bottom = 8, Move = 16 }

    /// <summary>Pure geometry for moving, resizing and keeping the overlay on a monitor (all values in DIPs).</summary>
    public static class PlacementMath
    {
        /// <summary>
        /// Keeps the whole window inside one monitor's working area: the monitor it overlaps most
        /// (or the nearest one if it overlaps none). A window bigger than that area is shrunk to fit.
        /// </summary>
        public static Rect Clamp(Rect window, IReadOnlyList<Rect> workAreas, double minWidth, double minHeight)
        {
            if (workAreas.Count == 0) return window;
            Rect area = PickArea(window, workAreas);
            double width = Math.Min(window.Width, area.Width);
            double height = Math.Min(window.Height, area.Height);
            double left = Math.Max(area.Left, Math.Min(window.Left, area.Right - width));
            double top = Math.Max(area.Top, Math.Min(window.Top, area.Bottom - height));
            return new Rect(left, top, width, height);
        }

        /// <summary>
        /// Where to open the layout editor so all of it is on screen: beside the overlay (right, then left), else below it, else above it,
        /// else tucked into the corner of the overlay's monitor. A Row can span the whole screen, leaving no room beside it.
        /// </summary>
        public static Point EditorSpot(Rect overlay, Size editor, IReadOnlyList<Rect> workAreas)
        {
            const double gap = 12;
            if (workAreas.Count == 0) return new Point(overlay.Right + gap, overlay.Top);
            Rect area = PickArea(overlay, workAreas);
            double h = Math.Min(editor.Height, area.Height), w = Math.Min(editor.Width, area.Width);
            double SlideY(double top) => Math.Max(area.Top, Math.Min(top, area.Bottom - h));
            double SlideX(double left) => Math.Max(area.Left, Math.Min(left, area.Right - w));

            if (overlay.Right + gap + w <= area.Right) return new Point(overlay.Right + gap, SlideY(overlay.Top));
            if (overlay.Left - gap - w >= area.Left) return new Point(overlay.Left - gap - w, SlideY(overlay.Top));
            if (overlay.Bottom + gap + h <= area.Bottom) return new Point(SlideX(overlay.Left), overlay.Bottom + gap);
            if (overlay.Top - gap - h >= area.Top) return new Point(SlideX(overlay.Left), overlay.Top - gap - h);
            return new Point(area.Right - w, area.Top);
        }

        /// <summary>Where on a screen a Free starting shape belongs: its corner, or the middle of its edge.</summary>
        public static Point ShapeSpot(FreeStart start, Size window, Rect area)
        {
            double middleX = area.Left + (area.Width - window.Width) / 2, middleY = area.Top + (area.Height - window.Height) / 2;
            double right = area.Right - window.Width, bottom = area.Bottom - window.Height;
            return start switch
            {
                FreeStart.TriangleTopLeft => area.TopLeft,
                FreeStart.TriangleTopRight => new Point(right, area.Top),
                FreeStart.TriangleBottomLeft => new Point(area.Left, bottom),
                FreeStart.TriangleBottomRight => new Point(right, bottom),
                FreeStart.TopRow => new Point(middleX, area.Top),
                FreeStart.BottomRow => new Point(middleX, bottom),
                FreeStart.LeftColumn => new Point(area.Left, middleY),
                _ => new Point(right, middleY),
            };
        }

        /// <summary>The monitor work area the window overlaps most, or the nearest one if it overlaps none.</summary>
        public static Rect PickArea(Rect window, IReadOnlyList<Rect> workAreas)
        {
            Rect area = workAreas[0];
            double bestOverlap = -1, bestDistance = double.MaxValue;
            foreach (var candidate in workAreas)
            {
                var overlap = Rect.Intersect(window, candidate);
                double overlapArea = overlap.IsEmpty ? 0 : overlap.Width * overlap.Height;
                double distance = Distance(window, candidate);
                if (overlapArea > bestOverlap || (overlapArea == 0 && bestOverlap == 0 && distance < bestDistance))
                {
                    area = candidate; bestOverlap = overlapArea; bestDistance = distance;
                }
            }
            return area;
        }

        /// <summary>New rectangle after dragging an edge/corner (or the whole window) by <paramref name="delta"/> from <paramref name="start"/>.</summary>
        public static Rect Resize(Rect start, ResizeEdge edge, Vector delta, double minWidth, double minHeight)
        {
            if (edge.HasFlag(ResizeEdge.Move))
                return new Rect(start.Left + delta.X, start.Top + delta.Y, start.Width, start.Height);

            double left = start.Left, top = start.Top, right = start.Right, bottom = start.Bottom;
            if (edge.HasFlag(ResizeEdge.Left)) left = Math.Min(start.Left + delta.X, right - minWidth);
            if (edge.HasFlag(ResizeEdge.Right)) right = Math.Max(start.Right + delta.X, left + minWidth);
            if (edge.HasFlag(ResizeEdge.Top)) top = Math.Min(start.Top + delta.Y, bottom - minHeight);
            if (edge.HasFlag(ResizeEdge.Bottom)) bottom = Math.Max(start.Bottom + delta.Y, top + minHeight);
            return new Rect(left, top, right - left, bottom - top);
        }

        private static double Distance(Rect a, Rect b)
        {
            double dx = Math.Max(0, Math.Max(b.Left - a.Right, a.Left - b.Right));
            double dy = Math.Max(0, Math.Max(b.Top - a.Bottom, a.Top - b.Bottom));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
