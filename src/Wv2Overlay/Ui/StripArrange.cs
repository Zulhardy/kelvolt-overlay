using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>A group on a bar or in text: its readings, line by line. Loose when the user put the readings of its one line there, so a bar does not stand small figures two and two.</summary>
    public sealed record StripBlock(string Group, IReadOnlyList<IReadOnlyList<string>> Lines, bool Loose = false);

    /// <summary>A reading as it is drawn, and which line of its group it is on.</summary>
    public sealed record StripReading(string Id, int Line, Rect Place);

    /// <summary>A group as it is drawn: the row it is in, all it covers, and the readings that can be taken hold of.</summary>
    public sealed record StripGroup(string Name, int Row, Rect Area, IReadOnlyList<IReadOnlyList<string>> Lines, IReadOnlyList<StripReading> Readings, bool Loose = false)
    {
        public StripBlock Block => new StripBlock(Name, Lines, Loose);
    }

    /// <summary>What letting go does: the groups in their rows, and where to draw the line that shows it.</summary>
    public sealed record StripDrop(IReadOnlyList<IReadOnlyList<StripBlock>> Rows, Rect Mark);

    /// <summary>
    /// Arranging a bar or text by hand. A group goes left or right of another one, or to a row of its own above or below one. A reading does the same among
    /// the readings of its own group and never leaves it. There are no gaps and no loose places.
    /// </summary>
    public static class StripArrange
    {
        public const double Thick = 3, Reach = 60;

        /// <summary>The rows as they are drawn now.</summary>
        public static IReadOnlyList<IReadOnlyList<StripBlock>> RowsOf(IEnumerable<StripGroup> groups) =>
            groups.GroupBy(g => g.Row).OrderBy(r => r.Key).Select(r => (IReadOnlyList<StripBlock>)r.Select(g => g.Block).ToList()).ToList();

        /// <summary>The same rows and lines, whatever their order: what a bar arranges by itself.</summary>
        public static bool SameShape(IReadOnlyList<IReadOnlyList<StripBlock>> a, IReadOnlyList<IReadOnlyList<StripBlock>> b)
        {
            static string Lines(IReadOnlyList<IReadOnlyList<StripBlock>> rows) => string.Join(" ", rows.SelectMany(r => r).OrderBy(g => g.Group, StringComparer.Ordinal).Select(g => g.Group + g.Loose + string.Join(",", g.Lines.Select(l => l.Count))));
            return a.Select(r => r.Count).SequenceEqual(b.Select(r => r.Count)) && Lines(a) == Lines(b);
        }

        private static string Text(IReadOnlyList<IReadOnlyList<StripBlock>> rows) => string.Join("/", rows.Select(r => string.Join("|", r.Select(g => g.Group + g.Loose + ":" + string.Join(";", g.Lines.Select(l => string.Join(",", l)))))));

        /// <param name="reading">The reading held; null when the whole group is.</param>
        /// <returns>Null when letting go there changes nothing.</returns>
        public static StripDrop? Decide(IReadOnlyList<StripGroup> groups, string group, string? reading, Point at)
        {
            var now = RowsOf(groups);
            var drop = reading == null ? DropGroup(groups, group, at) : DropReading(groups, group, reading, at);
            return drop == null || Text(drop.Rows) == Text(now) ? null : drop;
        }

        /// <summary>Whether a reading is held so far from its group that it does nothing there.</summary>
        public static bool LeavesGroup(IReadOnlyList<StripGroup> groups, string group, Point at) =>
            groups.FirstOrDefault(g => g.Name == group) is { } own && !Rect.Inflate(own.Area, 12, 12).Contains(at);

        private static StripDrop? DropGroup(IReadOnlyList<StripGroup> groups, string held, Point at)
        {
            if (groups.FirstOrDefault(g => g.Name == held) is not { } own) return null;
            var whole = groups.Select(g => g.Area).Aggregate(Rect.Union);
            if (!Rect.Inflate(whole, Reach, Reach).Contains(at)) return null;
            var rows = groups.GroupBy(g => g.Row).OrderBy(r => r.Key).Select(r => r.ToList()).ToList();
            var areas = rows.Select(r => r.Select(g => g.Area).Aggregate(Rect.Union)).ToList();
            // the group nearest to the pointer; its own height counts far more, so the empty end of a short row is still that row
            var next = groups.MinBy(g => Math.Max(0, Math.Max(g.Area.X - at.X, at.X - g.Area.Right)) + 8 * Math.Max(0, Math.Max(g.Area.Y - at.Y, at.Y - g.Area.Bottom)))!;
            int row = rows.FindIndex(r => r.Contains(next));
            var made = rows.Select(r => r.Where(g => g != own).ToList()).ToList();
            Rect mark;
            if (Beyond(next.Area, at) is { } below)
            {
                mark = Across(new Rect(whole.X, areas[row].Y, whole.Width, areas[row].Height), below);
                made.Insert(row + (below ? 1 : 0), new List<StripGroup> { own });
            }
            else
            {
                if (next == own) return null;
                bool right = at.X > next.Area.X + next.Area.Width / 2;
                mark = Down(next.Area, right);
                made[row].Insert(made[row].IndexOf(next) + (right ? 1 : 0), own);
            }
            return new StripDrop(made.Where(r => r.Count > 0).Select(r => (IReadOnlyList<StripBlock>)r.Select(g => g.Block).ToList()).ToList(), mark);
        }

        private static StripDrop? DropReading(IReadOnlyList<StripGroup> groups, string group, string held, Point at)
        {
            if (LeavesGroup(groups, group, at) || groups.First(g => g.Name == group) is not { Readings.Count: > 1 } own) return null;
            var lines = own.Readings.GroupBy(r => r.Line).OrderBy(l => l.Key).Select(l => l.ToList()).ToList();
            var areas = lines.Select(l => l.Select(r => r.Place).Aggregate(Rect.Union)).ToList();
            int line = Nearest(areas, at);
            var made = lines.Select(l => l.Select(r => r.Id).Where(id => id != held).ToList()).ToList();
            // of two small figures above each other on the one line of a bar, each gets its own place once the user puts one somewhere
            bool Stacked(string id) => own.Readings.First(r => r.Id == id) is var a && own.Readings.Any(b => b.Id != id && b.Line == a.Line && Math.Abs(b.Place.X - a.Place.X) < 1);
            bool loose = own.Loose || lines.Count > 1 || Stacked(held);
            Rect mark;
            if (Beyond(areas[line], at) is { } below)
            {
                mark = Across(new Rect(own.Area.X + 4, areas[line].Y, Math.Max(1, own.Area.Width - 8), areas[line].Height), below);
                made.Insert(line + (below ? 1 : 0), new List<string> { held });
            }
            else
            {
                var next = lines[line].MinBy(r => Distance(r.Place, at))!;
                if (next.Id == held) return null;
                bool right = at.X > next.Place.X + next.Place.Width / 2;
                mark = Down(next.Place, right);
                loose |= Stacked(next.Id);
                made[line].Insert(made[line].IndexOf(next.Id) + (right ? 1 : 0), held);
            }
            var changed = made.Where(l => l.Count > 0).Select(l => (IReadOnlyList<string>)l).ToList();
            return new StripDrop(RowsOf(groups.Select(g => g == own ? g with { Lines = changed, Loose = loose && changed.Count == 1 } : g)), mark);
        }

        /// <summary>At the top (false) or the bottom (true) of a row, where a new one begins; null in the middle of it.</summary>
        private static bool? Beyond(Rect row, Point at)
        {
            double zone = Math.Min(8, row.Height * 0.25);
            return at.Y < row.Y + zone ? false : at.Y > row.Bottom - zone ? true : null;
        }

        private static int Nearest(IReadOnlyList<Rect> rows, Point at) => Enumerable.Range(0, rows.Count).MinBy(i => Distance(rows[i], new Point(rows[i].X, at.Y)));
        private static double Distance(Rect r, Point p) => Math.Max(0, Math.Max(r.X - p.X, p.X - r.Right)) + Math.Max(0, Math.Max(r.Y - p.Y, p.Y - r.Bottom));
        private static Rect Across(Rect row, bool below) => new Rect(row.X, (below ? row.Bottom : row.Y) - Thick / 2, row.Width, Thick);
        private static Rect Down(Rect beside, bool right) => new Rect((right ? beside.Right : beside.X) - Thick / 2, beside.Y + 1, Thick, Math.Max(1, beside.Height - 2));
    }
}
