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

        /// <summary>
        /// Where the options of a clicked reading open: beside the overlay, level with the reading (right, left, below, above), clear of Settings if there is
        /// such a spot; else beside the overlay; else beside the reading itself. Always on the reading's own screen.
        /// </summary>
        public static Point PanelSpot(Rect overlay, Rect reading, Size panel, Rect settings, IReadOnlyList<Rect> workAreas)
        {
            const double gap = 8;
            if (workAreas.Count == 0) return new Point(overlay.Right + gap, reading.Top);
            Rect area = PickArea(reading, workAreas);
            var size = new Size(Math.Min(panel.Width, area.Width), Math.Min(panel.Height, area.Height));
            double x = Math.Max(area.Left, Math.Min(reading.Left, area.Right - size.Width)), y = Math.Max(area.Top, Math.Min(reading.Top, area.Bottom - size.Height));
            Rect[] Beside(Rect what) => new[]
            {
                new Rect(new Point(what.Right + gap, y), size), new Rect(new Point(what.Left - gap - size.Width, y), size),
                new Rect(new Point(x, what.Bottom + gap), size), new Rect(new Point(x, what.Top - gap - size.Height), size),
            };
            var spots = Array.FindAll(Beside(overlay), area.Contains);
            foreach (var spot in spots) if (!spot.IntersectsWith(settings)) return spot.TopLeft;
            if (spots.Length > 0) return spots[0].TopLeft;
            foreach (var spot in Beside(reading)) if (area.Contains(spot)) return spot.TopLeft;
            return new Point(area.Right - size.Width, y);
        }

        /// <summary>Where on a screen a Free starting shape belongs: the middle of its edge.</summary>
        public static Point ShapeSpot(FreeStart start, Size window, Rect area)
        {
            double middleX = area.Left + (area.Width - window.Width) / 2, middleY = area.Top + (area.Height - window.Height) / 2;
            double right = area.Right - window.Width, bottom = area.Bottom - window.Height;
            return start switch
            {
                FreeStart.TopRow => new Point(middleX, area.Top),
                FreeStart.BottomRow => new Point(middleX, bottom),
                FreeStart.LeftColumn => new Point(area.Left, middleY),
                _ => new Point(right, middleY),
            };
        }

        /// <summary>Where the eye or bell goes: the top left corner of the monitor that has most of the overlay.</summary>
        public static Point CornerSpot(Rect overlay, IReadOnlyList<Rect> workAreas) => PickArea(overlay, workAreas).TopLeft + new Vector(8, 8);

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
