using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    [Flags]
    public enum ResizeEdge { None = 0, Left = 1, Right = 2, Top = 4, Bottom = 8, Move = 16 }

    /// <summary>Pure geometry for moving, resizing and keeping the overlay on a monitor (all values in DIPs).</summary>
    public static class PlacementMath
    {
        /// <summary>
        /// Where overlays go when they are deployed: one in the middle of the screen, several two by two in their order, with room between the rows
        /// for a title bar. On a screen too small for that they overlap rather than leave it.
        /// </summary>
        public static IReadOnlyList<Point> DeploySpots(IReadOnlyList<Size> sizes, Rect area)
        {
            const double across = 24, down = 54;
            int columns = sizes.Count < 2 ? 1 : 2, rows = sizes.Count > 2 ? 2 : 1;
            double width = sizes.Max(s => s.Width), height = sizes.Max(s => s.Height);
            double left = area.X + (area.Width - columns * width - (columns - 1) * across) / 2;
            double top = area.Y + (area.Height - rows * height - (rows - 1) * down) / 2;
            static double Inside(double at, double size, double from, double to) => System.Math.Max(from, System.Math.Min(at, to - size));
            return sizes.Select((size, i) => new Point(
                Inside(left + i % columns * (width + across) + (width - size.Width) / 2, size.Width, area.Left, area.Right),
                Inside(top + i / columns * (height + down) + (height - size.Height) / 2, size.Height, area.Top, area.Bottom))).ToList();
        }

        /// <summary>Where the title bar of a piece stands: above it whenever it can, if need be a little to the side of another piece there. Below only when there is no room above.</summary>
        /// <param name="held">While the piece is moved by its bar: whether the bar is below now. Then it changes sides as little as it can, since the pointer has to go along. Null at rest.</param>
        public static Point TitleSpot(Rect piece, Size bar, Rect area, IReadOnlyList<Rect> others, bool? held = null)
        {
            const double gap = 4, away = 8;
            double x = Math.Max(area.Left, Math.Min(piece.Left, area.Right - bar.Width));
            var above = new Rect(new Point(x, piece.Top - gap - bar.Height), bar);
            var below = new Rect(new Point(x, piece.Bottom + gap), bar);
            bool fitsAbove = above.Top >= area.Top, fitsBelow = below.Bottom <= area.Bottom;
            if (!fitsAbove && !fitsBelow) return new Point(x, area.Top);      // the piece is as tall as the screen
            if (!fitsAbove) return below.TopLeft;
            if (!fitsBelow) return (Clear(above) ?? above).TopLeft;
            if (held == false) return above.TopLeft;
            if (held == true) return above.Top >= area.Top + away && !others.Any(above.IntersectsWith) ? above.TopLeft : below.TopLeft;
            return (Clear(above) ?? Clear(below) ?? above).TopLeft;

            // the nearest place at this height that covers no other piece, with at least half of the bar still beside its own
            Rect? Clear(Rect at) => others.SelectMany(o => new[] { o.Left - gap - bar.Width, o.Right + gap }).Append(x)
                .Where(left => Math.Abs(left - x) <= bar.Width / 2 && left >= area.Left && left + bar.Width <= area.Right)
                .OrderBy(left => Math.Abs(left - x))
                .Select(left => (Rect?)new Rect(new Point(left, at.Y), bar))
                .FirstOrDefault(r => !others.Any(r!.Value.IntersectsWith));
        }

        /// <summary>
        /// Keeps the whole window inside one monitor's working area: the monitor it overlaps most
        /// (or the nearest one if it overlaps none). A window bigger than that area is shrunk to fit.
        /// </summary>
        /// <param name="minWidth">Windows shows it at least this large, whatever size it asks for. That counts for its place; the size it asks for stays.</param>
        public static Rect Clamp(Rect window, IReadOnlyList<Rect> workAreas, double minWidth, double minHeight)
        {
            if (workAreas.Count == 0) return window;
            Rect area = PickArea(window, workAreas);
            double width = Math.Min(window.Width, area.Width);
            double height = Math.Min(window.Height, area.Height);
            double left = Math.Max(area.Left, Math.Min(window.Left, area.Right - Math.Max(width, minWidth)));
            double top = Math.Max(area.Top, Math.Min(window.Top, area.Bottom - Math.Max(height, minHeight)));
            return new Rect(left, top, width, height);
        }

        /// <summary>
        /// Where Settings opens: as near to the pointer as it can be without covering the pointer or anything of the overlay, all of it on the overlay's
        /// screen. With no such spot (a Row can span the whole screen) it covers as little as possible.
        /// </summary>
        /// <param name="overlay">The windows of the overlay, the one to edit first.</param>
        /// <param name="pointer">Null, or on another screen or the taskbar: then it opens beside the overlay.</param>
        public static Point EditorSpot(IReadOnlyList<Rect> overlay, Size editor, IReadOnlyList<Rect> workAreas, Point? pointer = null)
        {
            const double gap = 12, reach = 16, growing = 300;
            if (workAreas.Count == 0) return new Point(overlay[0].Right + gap, overlay[0].Top);
            Rect area = PickArea(overlay[0], workAreas);
            var size = new Size(Math.Min(editor.Width, area.Width), Math.Min(editor.Height, area.Height));
            bool pointed = pointer is { } p && area.Contains(p);
            var near = pointed ? pointer!.Value : overlay[0].TopRight;
            var hand = new Rect(near.X - reach, near.Y - reach, 2 * reach, 2 * reach);
            var clear = pointed ? overlay.Append(hand).ToList() : overlay;

            var lefts = clear.SelectMany(r => new[] { r.Right + gap, r.Left - gap - size.Width }).Append(near.X - size.Width / 2).Append(area.Left).Append(area.Right - size.Width);
            var tops = clear.SelectMany(r => new[] { r.Bottom + gap, r.Top - gap - size.Height }).Append(near.Y).Append(area.Top).Append(area.Bottom - size.Height).ToList();
            // an overlay grows downward while it is edited: beside it is better than below, unless that is far away
            var under = new Rect(overlay[0].Left, overlay[0].Bottom, overlay[0].Width, Math.Max(0, area.Bottom - overlay[0].Bottom));
            double Covered(Rect spot, Rect what) { what.Intersect(spot); return what.IsEmpty ? 0 : what.Width * what.Height; }
            double Way(Rect spot) => new Vector(Math.Max(0, Math.Max(spot.Left - near.X, near.X - spot.Right)), Math.Max(0, Math.Max(spot.Top - near.Y, near.Y - spot.Bottom))).Length;
            return lefts.SelectMany(x => tops.Select(y => new Rect(new Point(
                    Math.Max(area.Left, Math.Min(x, area.Right - size.Width)), Math.Max(area.Top, Math.Min(y, area.Bottom - size.Height))), size)))
                .OrderBy(r => pointed && r.IntersectsWith(hand))
                .ThenBy(r => Math.Round(overlay.Sum(o => Covered(r, o))))
                .ThenBy(r => Math.Round(overlay.Sum(o => Covered(r, Rect.Inflate(o, gap - 2, gap - 2)))))      // not right up against it either
                .ThenBy(r => Math.Round(Way(r) + (r.IntersectsWith(under) ? growing : 0)))
                .ThenBy(r => Math.Abs(r.Top - near.Y) + Math.Abs(r.Left + r.Width / 2 - near.X))
                .First().TopLeft;
        }

        /// <summary>
        /// Where the options of a clicked reading open: beside the overlay, level with the reading (right, left, below, above); else beside the
        /// reading itself. Always on the reading's own screen.
        /// </summary>
        /// <param name="keepOff">A window that stays as it is, such as Settings. The options stand at its side where there is room for that, and else cover neither it nor the overlay where they can.</param>
        public static Point PanelSpot(Rect overlay, Rect reading, Size panel, IReadOnlyList<Rect> workAreas, Rect? keepOff = null)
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
            var spots = Beside(overlay).Concat(Beside(reading)).ToList();
            if (keepOff is { } window)
            {
                double Near(Rect s) => Math.Abs(s.Left + s.Width / 2 - (reading.Left + reading.Width / 2));
                bool Free(Rect s) => area.Contains(s) && !s.IntersectsWith(window) && !s.IntersectsWith(overlay);
                // side by side with it, level with its top, or below the overlay where that is in the way
                var sides = new[] { window.Right + gap, window.Left - gap - size.Width }
                    .SelectMany(left => new[] { window.Top, overlay.Bottom + gap }
                        .Select(top => new Rect(new Point(left, Math.Max(area.Top, Math.Min(top, area.Bottom - size.Height))), size))
                        .Where(Free).Take(1));
                if (sides.OrderBy(Near).FirstOrDefault() is { Width: > 0 } side) return side.TopLeft;
                if (spots.Concat(Beside(window)).Where(Free).OrderBy(Near).FirstOrDefault() is { Width: > 0 } clear) return clear.TopLeft;
            }
            foreach (var spot in spots) if (area.Contains(spot)) return spot.TopLeft;
            return new Point(area.Right - size.Width, y);
        }

        /// <summary>
        /// Where an overlay's menu opens, and where Settings goes if it is in the way. The menu stands at its overlay: below it, above it at the bottom of the
        /// screen, beside a tall column. Settings that is close moves side by side with the menu, on the side it was nearer, lined up along the same edge.
        /// </summary>
        /// <param name="settings">The Settings window, or null when there is none to mind.</param>
        /// <returns>The menu's place, its height the most it can have there; whether it stands on its lower edge; and where Settings moves to, null to stay.</returns>
        public static (Rect Menu, bool Low, Point? Settings) MenuSpot(Rect overlay, Size menu, Rect area, Rect? settings)
        {
            const double gap = 8, close = 40, trim = 100;
            double w = Math.Min(menu.Width, area.Width), full = Math.Min(menu.Height, area.Height);
            var spots = new List<(Rect Menu, bool Low)>();
            void Add(double x, double y, double h, bool low)
            {
                var spot = new Rect(x, y, w, h);
                if (area.Contains(spot)) spots.Add((spot, low));
            }
            double aligned = Math.Max(area.Left, Math.Min(overlay.Left, area.Right - w));
            var along = new List<double> { aligned };      // under or over the overlay it may slide, while still touching it, to leave room for Settings
            if (settings is { } s0)
                along.AddRange(new[] { area.Right - s0.Width - gap - w, area.Left + s0.Width + gap }
                    .Select(x => Math.Max(area.Left, Math.Min(x, area.Right - w))).Where(x => x < overlay.Right && x + w > overlay.Left));
            void Under()
            {
                double y = Math.Max(area.Top, overlay.Bottom + gap), h = Math.Min(full, area.Bottom - y);
                if (h >= full - trim) foreach (var x in along) Add(x, y, h, false);
            }
            void Over()
            {
                double foot = Math.Min(overlay.Top - gap, area.Bottom);
                foreach (var x in along) Add(x, foot - full, full, true);
            }
            void Side()
            {
                bool low = overlay.Top + full > area.Bottom;
                double y = Math.Max(area.Top, low ? Math.Min(overlay.Bottom, area.Bottom) - full : overlay.Top);
                double right = overlay.Right + gap, left = overlay.Left - gap - w;
                bool onLeft = overlay.Left + overlay.Width / 2 < area.Left + area.Width / 2;
                Add(onLeft ? right : left, y, full, low);
                Add(onLeft ? left : right, y, full, low);
            }
            if (overlay.Height > overlay.Width) { Side(); Under(); Over(); }
            else { Under(); Over(); Side(); }
            if (spots.Count == 0) spots.Add((new Rect(area.Right - w, area.Top, w, full), false));
            if (settings is not { } window) return (spots[0].Menu, spots[0].Low, null);

            foreach (var (spot, low) in spots)
            {
                double apartX = Math.Max(0, Math.Max(spot.Left - window.Right, window.Left - spot.Right));
                double apartY = Math.Max(0, Math.Max(spot.Top - window.Bottom, window.Top - spot.Bottom));
                if (!Overlaps(spot, window) && Math.Sqrt(apartX * apartX + apartY * apartY) > close)
                {
                    if (spot != spots[0].Menu && Overlaps(spots[0].Menu, window)) continue;      // better to bring Settings to the first place
                    return (spot, low, null);
                }
                double top = Math.Max(area.Top, Math.Min(low ? spot.Bottom - window.Height : spot.Top, area.Bottom - window.Height));
                var sides = new[] { spot.Right + gap, spot.Left - gap - window.Width };
                if (window.Left + window.Width / 2 < spot.Left + spot.Width / 2) Array.Reverse(sides);
                foreach (var x in sides)
                    if (x >= area.Left && x + window.Width <= area.Right) return (spot, low, new Point(x, top));
            }
            return (spots[0].Menu, spots[0].Low, null);
        }

        private static bool Overlaps(Rect a, Rect b) => a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;      // touching is not

        /// <summary>Where another overlay starts: beside the one it was asked for at (right, left, below, above), or else beside any other, where it covers none. With no room at all it goes in the middle.</summary>
        public static Point NewSpot(Rect from, Size size, IReadOnlyList<Rect> all, IReadOnlyList<Rect> workAreas)
        {
            const double gap = 54;      // the title bar, or the number and wrench, fit between
            if (workAreas.Count == 0) return new Point(from.Right + gap, from.Top);
            Rect area = PickArea(from, workAreas);
            IEnumerable<Point> Beside(Rect r) => new[]
            {
                new Point(r.Right + gap, r.Top), new Point(r.Left - gap - size.Width, r.Top), new Point(r.Left, r.Bottom + gap), new Point(r.Left, r.Top - gap - size.Height),
            };
            foreach (var at in all.Prepend(from).SelectMany(Beside).Select(p => new Rect(p, size)))
                if (area.Contains(at) && !all.Append(from).Any(at.IntersectsWith)) return at.TopLeft;
            return new Point(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2);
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

        /// <summary>The middle of the side of the screen a starting layout is for; null where it stays.</summary>
        public static Point? StartPlace(Settings.StartSpot spot, Size window, Rect area) => spot switch
        {
            Settings.StartSpot.Top => ShapeSpot(FreeStart.TopRow, window, area),
            Settings.StartSpot.Left => ShapeSpot(FreeStart.LeftColumn, window, area),
            Settings.StartSpot.Right => ShapeSpot(FreeStart.RightColumn, window, area),
            _ => null,
        };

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

        /// <summary>
        /// A piece that changes size by itself: it stays at the edges of the screen it touches. One at the top or bottom, away from the corners, grows to both
        /// sides, and so does one at the left or right.
        /// </summary>
        public static Rect Resized(Rect piece, Size size, Rect area)
        {
            bool left = Math.Abs(piece.Left - area.Left) < 2, right = Math.Abs(piece.Right - area.Right) < 2;
            bool top = Math.Abs(piece.Top - area.Top) < 2, bottom = Math.Abs(piece.Bottom - area.Bottom) < 2;
            double x = left ? piece.Left : right ? piece.Right - size.Width : top || bottom ? piece.Left + (piece.Width - size.Width) / 2 : piece.Left;
            double y = top ? piece.Top : bottom ? piece.Bottom - size.Height : left || right ? piece.Top + (piece.Height - size.Height) / 2 : piece.Top;
            return new Rect(new Point(x, y), size);
        }

        /// <summary>At the left or right side of the screen, away from the corners. One as wide as the screen is at neither.</summary>
        public static bool IsAtSide(Rect piece, Rect area)
        {
            var (left, right, top, bottom) = Touches(piece, area);
            return left != right && top == bottom;
        }

        /// <summary>At the top or bottom of the screen, away from the corners.</summary>
        public static bool IsAtTopOrBottom(Rect piece, Rect area)
        {
            var (left, right, top, bottom) = Touches(piece, area);
            return top != bottom && left == right;
        }

        /// <summary>One that was put at a side of the screen is right against it, also when it now has another size than it was put there with.</summary>
        /// <param name="was">Where it was before it got its size; that says which side.</param>
        public static Rect AgainstSide(Rect piece, Rect was, Settings.LayoutPiece place, Rect area)
        {
            if (place.Stands) piece.X = area.Right - was.Right < was.Left - area.Left ? area.Right - piece.Width : area.Left;
            else if (place.Lies) piece.Y = area.Bottom - was.Bottom < was.Top - area.Top ? area.Bottom - piece.Height : area.Top;
            return piece;
        }

        private static (bool Left, bool Right, bool Top, bool Bottom) Touches(Rect piece, Rect area)
        {
            const double near = 8;
            return (piece.Left - area.Left < near, area.Right - piece.Right < near, piece.Top - area.Top < near, area.Bottom - piece.Bottom < near);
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
