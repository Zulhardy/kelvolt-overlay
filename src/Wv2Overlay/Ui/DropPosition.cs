using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>Works out where a dragged tile would land from the pointer, in reading order (row by row, left to right).</summary>
    public static class DropPosition
    {
        public const double IndicatorWidth = 4;

        /// <summary>Index in the list of the OTHER tiles at which the dragged tile would be inserted.</summary>
        /// <param name="column">The tiles stand one above the other, so the upper and the lower half count.</param>
        public static int InsertIndex(IReadOnlyList<Rect> others, Point p, bool column = false)
        {
            if (column) return others.Count(t => p.Y > t.Top + t.Height / 2);
            int index = 0;
            foreach (var t in others)
            {
                bool rowAbove = t.Bottom <= p.Y;
                bool sameRowLeft = p.Y >= t.Top && p.Y < t.Bottom && p.X > t.Left + t.Width / 2;
                if (rowAbove || sameRowLeft) index++;
            }
            return index;
        }

        /// <summary>A thin bar marking the insertion point: after the previous tile when the pointer is in its row, else before the next one. In a column it lies above or below a tile.</summary>
        public static Rect IndicatorRect(IReadOnlyList<Rect> others, int index, Point p, bool column = false)
        {
            if (others.Count == 0) return Rect.Empty;
            if (column)
            {
                var beside = others[Math.Max(0, index - 1)];
                return new Rect(beside.Left, index > 0 ? beside.Bottom + 1 : beside.Top - IndicatorWidth - 1, beside.Width, IndicatorWidth);
            }
            if (index > 0)
            {
                var prev = others[index - 1];
                bool inPrevRow = p.Y >= prev.Top && p.Y < prev.Bottom;
                if (index == others.Count || inPrevRow)
                    return new Rect(prev.Right + 1, prev.Top, IndicatorWidth, prev.Height);
            }
            var next = others[index];
            return new Rect(next.Left - IndicatorWidth - 1, next.Top, IndicatorWidth, next.Height);
        }
    }
}
