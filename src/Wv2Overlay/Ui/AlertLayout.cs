using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Where the boxes of an alert go: side by side in the order they came, on a new row once the screen is full (pure, no UI).</summary>
    public static class AlertLayout
    {
        /// <summary>Lays the boxes out within <paramref name="maxWidth"/>. Top right fills each row from the right; top center keeps each row in the middle.</summary>
        public static (IReadOnlyList<Rect> Boxes, Size Total) Arrange(IReadOnlyList<Size> sizes, double maxWidth, AlertPlace place)
        {
            var rows = new List<List<int>>();
            double used = 0;
            for (int i = 0; i < sizes.Count; i++)
            {
                if (rows.Count == 0 || used + sizes[i].Width > maxWidth + 0.01) { rows.Add(new List<int>()); used = 0; }
                rows[^1].Add(i);
                used += sizes[i].Width;
            }
            var widths = rows.Select(row => row.Sum(i => sizes[i].Width)).ToList();
            double total = widths.DefaultIfEmpty(0).Max(), top = 0;
            var boxes = new Rect[sizes.Count];
            for (int r = 0; r < rows.Count; r++)
            {
                bool fromRight = place == AlertPlace.TopRight;
                double x = fromRight ? total : place == AlertPlace.TopCenter ? (total - widths[r]) / 2 : 0;
                foreach (int i in rows[r])
                {
                    if (fromRight) x -= sizes[i].Width;
                    boxes[i] = new Rect(new Point(x, top), sizes[i]);
                    if (!fromRight) x += sizes[i].Width;
                }
                top += rows[r].Max(i => sizes[i].Height);
            }
            return (boxes, new Size(total, top));
        }

        /// <summary>The window's top-left corner on a screen; a spot of the user's own is moved in as far as needed to keep every box on it.</summary>
        public static Point Spot(AlertPlace place, Point? own, Size window, Rect area)
        {
            double right = Math.Max(area.Left, area.Right - window.Width), bottom = Math.Max(area.Top, area.Bottom - window.Height);
            return place switch
            {
                AlertPlace.TopCenter => new Point(Math.Max(area.Left, area.Left + (area.Width - window.Width) / 2), area.Top),
                AlertPlace.TopRight => new Point(right, area.Top),
                AlertPlace.Own when own is Point p => new Point(Math.Clamp(p.X, area.Left, right), Math.Clamp(p.Y, area.Top, bottom)),
                _ => area.TopLeft,
            };
        }
    }
}
