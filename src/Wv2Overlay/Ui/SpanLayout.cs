using System;
using System.Collections.Generic;

namespace Wv2Overlay.Ui
{
    /// <summary>Greedy left-to-right placement of items with column spans on a 12-column grid.</summary>
    public static class SpanLayout
    {
        public const int Columns = 12;

        public static IReadOnlyList<(int Row, int Column, int Span)> Place(IReadOnlyList<int> spans)
        {
            var result = new List<(int, int, int)>(spans.Count);
            int row = 0, col = 0;
            foreach (int raw in spans)
            {
                int span = Math.Min(Columns, Math.Max(1, raw));
                if (col + span > Columns) { row++; col = 0; }
                result.Add((row, col, span));
                col += span;
            }
            return result;
        }

        public static int RowCount(IReadOnlyList<int> spans)
        {
            var placed = Place(spans);
            return placed.Count == 0 ? 0 : placed[placed.Count - 1].Row + 1;
        }
    }
}
