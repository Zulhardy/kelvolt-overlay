using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Ui
{
    /// <summary>Greedy left-to-right placement of items with column spans on a 12-column grid.</summary>
    public static class SpanLayout
    {
        public const int Columns = 12;

        public static IReadOnlyList<(int Row, int Column, int Span)> Place(IReadOnlyList<int> spans, int columns = Columns)
        {
            var result = new List<(int, int, int)>(spans.Count);
            int row = 0, col = 0;
            foreach (int raw in spans)
            {
                int span = Math.Min(columns, Math.Max(1, raw));
                if (col + span > columns) { row++; col = 0; }
                result.Add((row, col, span));
                col += span;
            }
            return result;
        }

        public static int RowCount(IReadOnlyList<int> spans, int columns = Columns)
        {
            var placed = Place(spans, columns);
            return placed.Count == 0 ? 0 : placed[placed.Count - 1].Row + 1;
        }

        /// <summary>The same for tiles that have cells (row * 12 + column) of their own. One that does not fit in its cell goes to the first room after it, one without a cell behind all others, and empty rows close.</summary>
        public static IReadOnlyList<(int Row, int Column, int Span)> Place(IReadOnlyList<int> spans, IReadOnlyList<int?>? cells)
        {
            if (cells == null || cells.All(c => c == null)) return Place(spans);
            var placed = new (int Row, int Column, int Span)?[spans.Count];
            int Span(int i) => Math.Min(Columns, Math.Max(1, spans[i]));
            bool Fits((int, int, int) at) => !placed.Any(p => p is { } other && Overlap(other, at));
            for (int i = 0; i < spans.Count; i++)
                if (cells[i] is { } cell && (cell / Columns, Math.Min(cell % Columns, Columns - Span(i)), Span(i)) is var at && Fits(at)) placed[i] = at;
            for (int i = 0; i < spans.Count; i++)
                if (placed[i] == null && cells[i] is { } cell) placed[i] = FirstRoom(cell, i);
            for (int i = 0; i < spans.Count; i++)
                if (placed[i] == null) placed[i] = FirstRoom(placed.Max(p => p is { } o ? o.Row * Columns + o.Column + o.Span : 0), i);
            return WithoutEmptyRows(placed.Select(p => p!.Value).ToList());

            (int, int, int) FirstRoom(int from, int i)
            {
                for (int cell = from; ; cell++)
                    if (cell % Columns + Span(i) <= Columns && (cell / Columns, cell % Columns, Span(i)) is var at && Fits(at)) return at;
            }
        }

        public static IReadOnlyList<(int Row, int Column, int Span)> WithoutEmptyRows(IReadOnlyList<(int Row, int Column, int Span)> tiles)
        {
            var rows = tiles.Select(t => t.Row).Distinct().OrderBy(r => r).ToList();
            return tiles.Select(t => (rows.IndexOf(t.Row), t.Column, t.Span)).ToList();
        }

        private static bool Overlap((int Row, int Column, int Span) a, (int Row, int Column, int Span) b) =>
            a.Row == b.Row && a.Column < b.Column + b.Span && b.Column < a.Column + a.Span;

        /// <summary>
        /// Where a tile lands in a Grid, first, and then the others, which stay where they are. Only one that is in its place goes: to the place the tile came
        /// from if it fits there, and else down, with what is below it. Empty rows are still there.
        /// </summary>
        /// <param name="column">Its left side in columns, as it is held, and its top in rows.</param>
        /// <param name="home">The place it came from, when that is in the same Grid.</param>
        public static IReadOnlyList<(int Row, int Column, int Span)> Drop(double column, double row, int span, IReadOnlyList<(int Row, int Column, int Span)> others, (int Row, int Column, int Span)? home)
        {
            span = Math.Min(Columns, Math.Max(1, span));
            int step = span % 3 == 0 ? 3 : span % 4 == 0 ? 4 : 1;
            int last = Math.Max(home?.Row ?? 0, others.Select(o => o.Row).DefaultIfEmpty(-1).Max()) + 1;      // a new row below all
            // every quarter or third, and against the tiles that stand in between
            var columns = Enumerable.Range(0, Columns).Where(c => c % step == 0).Concat(others.SelectMany(o => new[] { o.Column + o.Span, o.Column - span })).Append(home?.Column ?? 0)
                .Where(c => c >= 0 && c + span <= Columns).Distinct().OrderBy(c => c).ToList();
            IReadOnlyList<(int, int, int)>? best = null;
            double least = double.MaxValue;
            for (int r = 0; r <= last; r++)
                foreach (int c in columns)
                {
                    double away = Math.Sqrt(Math.Pow((c - column) / span, 2) + Math.Pow(r - row, 2));
                    if (away >= least) continue;
                    var (places, pushes) = Put((r, c, span), others, home);
                    away += pushes ? 0.6 : places.Skip(1).SequenceEqual(others) ? 0 : 0.1;      // of two places about as near, the one that moves the least
                    if (away < least) (best, least) = (places, away);
                }
            return best!;
        }

        private static (IReadOnlyList<(int, int, int)> Places, bool Pushes) Put((int Row, int Column, int Span) tile, IReadOnlyList<(int Row, int Column, int Span)> others, (int Row, int Column, int Span)? home)
        {
            var all = others.Prepend(tile).ToArray();
            var covered = Enumerable.Range(1, others.Count).Where(i => Overlap(all[i], tile)).OrderBy(i => all[i].Column).ToList();
            if (covered.Count == 0) return (all, false);
            if (home is { } from)
            {
                int left = from.Column, right = from.Column + from.Span;      // what comes free there
                if (from.Row == tile.Row && tile.Column >= left) right = Math.Min(right, tile.Column);
                else if (from.Row == tile.Row) left = Math.Max(left, tile.Column + tile.Span);
                int wide = covered.Sum(i => all[i].Span);
                if (wide <= right - left)
                {
                    int at = Math.Clamp(left + all[covered[0]].Column - tile.Column, left, right - wide);
                    foreach (int i in covered) { all[i] = (from.Row, at, all[i].Span); at += all[i].Span; }
                    return (all, false);
                }
            }
            var down = new Queue<int>(covered);
            while (down.TryDequeue(out int i))
            {
                all[i].Row++;
                for (int n = 1; n < all.Length; n++) if (n != i && !down.Contains(n) && Overlap(all[n], all[i])) down.Enqueue(n);
            }
            return (all, true);
        }
    }
}
