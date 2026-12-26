using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Ui
{
    /// <summary>A place in a Grid: a row, and a column of which an S tile takes three.</summary>
    public readonly record struct GridCell(int Row, int Column);

    /// <summary>Places tiles that take a number of columns: from left to right in rows of 12, or where the user put them, as wide as that is.</summary>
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

        /// <summary>
        /// The same for tiles that have cells of their own, at any column. Where two cover each other, the one read later goes down. One without a cell goes to the first room
        /// there is, and does not make the Grid wider unless it is wider itself. Empty rows and the empty columns at the sides close.
        /// </summary>
        public static IReadOnlyList<(int Row, int Column, int Span)> Place(IReadOnlyList<int> spans, IReadOnlyList<GridCell?>? cells)
        {
            if (cells == null || cells.All(c => c == null)) return Place(spans);
            return CloseUp(PlaceOpen(spans, cells)).Tiles;
        }

        /// <summary>The same with the empty rows and columns that would close.</summary>
        public static IReadOnlyList<(int Row, int Column, int Span)> PlaceOpen(IReadOnlyList<int> spans, IReadOnlyList<GridCell?> cells)
        {
            var placed = new (int Row, int Column, int Span)?[spans.Count];
            int Span(int i) => Math.Min(Columns, Math.Max(1, spans[i]));
            bool Fits((int, int, int) at) => !placed.Any(p => p is { } other && Overlap(other, at));
            int width = Enumerable.Range(0, spans.Count).Max(i => cells[i] is { } c ? c.Column + Span(i) : 0);
            foreach (int i in Enumerable.Range(0, spans.Count).Where(i => cells[i] != null).OrderBy(i => cells[i]!.Value.Row).ThenBy(i => cells[i]!.Value.Column))
            {
                var at = (cells[i]!.Value.Row, cells[i]!.Value.Column, Span(i));
                while (!Fits(at)) at.Row++;
                placed[i] = at;
            }
            for (int i = 0; i < spans.Count; i++)
                if (placed[i] == null) placed[i] = FirstRoom(i);
            return placed.Select(p => p!.Value).ToList();

            (int, int, int) FirstRoom(int i)
            {
                int step = Step(Span(i)), last = Math.Max(width, Span(i)) - Span(i);
                for (int row = 0; ; row++)
                    for (int column = 0; column <= last; column += step)
                        if (Fits((row, column, Span(i)))) return (row, column, Span(i));
            }
        }

        /// <summary>Whether the tiles stand as they would without cells, in the order they are read in.</summary>
        public static bool IsUsual(IReadOnlyList<int> spans, IReadOnlyList<GridCell?> cells)
        {
            var read = Place(spans, cells).OrderBy(t => t.Row).ThenBy(t => t.Column).ToList();
            return read.SequenceEqual(Place(read.Select(t => t.Span).ToList()));
        }

        /// <summary>How wide the tiles are together, in columns.</summary>
        public static int Width(IReadOnlyList<(int Row, int Column, int Span)> tiles) => tiles.Select(t => t.Column + t.Span).DefaultIfEmpty(0).Max();

        private static IReadOnlyList<(int Row, int Column, int Span)> WithoutEmptyRows(IReadOnlyList<(int Row, int Column, int Span)> tiles)
        {
            var rows = tiles.Select(t => t.Row).Distinct().OrderBy(r => r).ToList();
            return tiles.Select(t => (rows.IndexOf(t.Row), t.Column, t.Span)).ToList();
        }

        /// <summary>Closes empty rows and the empty columns at the left. From is the row and column that come first now, which can be before the first there was.</summary>
        public static (IReadOnlyList<(int Row, int Column, int Span)> Tiles, GridCell From) CloseUp(IReadOnlyList<(int Row, int Column, int Span)> tiles)
        {
            if (tiles.Count == 0) return (tiles, new GridCell(0, 0));
            var from = new GridCell(tiles.Min(t => t.Row), tiles.Min(t => t.Column));
            return (WithoutEmptyRows(tiles.Select(t => (t.Row, t.Column - from.Column, t.Span)).ToList()), from);
        }

        private static bool Overlap((int Row, int Column, int Span) a, (int Row, int Column, int Span) b) =>
            a.Row == b.Row && a.Column < b.Column + b.Span && b.Column < a.Column + a.Span;

        private static int Step(int span) => span % 3 == 0 ? 3 : span % 4 == 0 ? 4 : 1;

        /// <summary>
        /// Where a tile lands in a Grid, first, and then the others, which stay where they are. Only one that is in its place goes: to the place the tile came
        /// from if it fits there, and else down, with what is below it. The tile can land beside, above and below all others, so rows and columns can be
        /// negative; nothing is closed up yet. Null when no place fits.
        /// </summary>
        /// <param name="column">Its left side in columns, as it is held, and its top in rows.</param>
        /// <param name="home">The place it came from, when that is in the same Grid.</param>
        /// <param name="fits">Whether there is room for all of the tiles on the screen.</param>
        public static IReadOnlyList<(int Row, int Column, int Span)>? Drop(double column, double row, int span, IReadOnlyList<(int Row, int Column, int Span)> others,
            (int Row, int Column, int Span)? home, Func<IReadOnlyList<(int Row, int Column, int Span)>, bool>? fits = null)
        {
            span = Math.Min(Columns, Math.Max(1, span));
            int step = Step(span), left, right, top, bottom;
            if (others.Count == 0) (left, right, top, bottom) = home is { } h ? (h.Column, h.Column, h.Row, h.Row) : (0, 0, 0, 0);
            else (left, right, top, bottom) = (others.Min(o => o.Column), Width(others), others.Min(o => o.Row) - 1, Math.Max(home?.Row ?? 0, others.Max(o => o.Row)) + 1);
            var columns = new SortedSet<int> { left - span, right };      // right beside the others, whatever the steps are
            if (others.Count == 0) columns = new SortedSet<int> { left };
            for (int c = left; c <= right; c += step) columns.Add(c);
            foreach (int c in others.SelectMany(o => new[] { o.Column + o.Span, o.Column - span })) if (c > left && c < right) columns.Add(c);      // against one that is not on those steps
            if (home is { } own) columns.Add(own.Column);
            IReadOnlyList<(int, int, int)>? best = null;
            double least = double.MaxValue;
            for (int r = top; r <= bottom; r++)
                foreach (int c in columns)
                {
                    double away = Math.Sqrt(Math.Pow((c - column) / span, 2) + Math.Pow(r - row, 2));
                    if (away >= least) continue;
                    var (places, pushes) = Put((r, c, span), others, home);
                    away += pushes ? 0.6 : places.Skip(1).SequenceEqual(others) ? 0 : 0.1;      // of two places about as near, the one that moves the least
                    if (away < least && fits?.Invoke(places) != false) (best, least) = (places, away);
                }
            return best;
        }

        /// <summary>A tile gets another size where it is, and what it covers goes down. Where that does not fit it goes to the left, as far as the Grid does; if nothing fits it stays.</summary>
        public static IReadOnlyList<(int Row, int Column, int Span)> Resize(int index, int span, IReadOnlyList<(int Row, int Column, int Span)> tiles,
            Func<IReadOnlyList<(int Row, int Column, int Span)>, bool>? fits = null)
        {
            span = Math.Min(Columns, Math.Max(1, span));
            var others = tiles.Where((_, i) => i != index).ToList();
            int left = tiles.Min(t => t.Column);
            IReadOnlyList<(int, int, int)> At(int column)
            {
                var places = Put((tiles[index].Row, column, span), others, null).Places;
                return places.Skip(1).Take(index).Append(places[0]).Concat(places.Skip(index + 1)).ToList();
            }
            var first = At(tiles[index].Column);
            for (int c = tiles[index].Column; ; c = Math.Max(left, c - 3))
            {
                var places = At(c);
                if (fits?.Invoke(places) != false) return places;
                if (c == left) return first;
            }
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
