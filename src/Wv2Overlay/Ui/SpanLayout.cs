using System;
using System.Collections.Generic;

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
    }
}
