using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Turns a layout's shape and its boxes' sizes into grid columns, placed sizes and the window's design size (all pure, no UI).</summary>
    public static class ShapeLayout
    {
        /// <summary>The design height a hidden top row gives back: the drawn row, less the padding left in its place.</summary>
        public const double HiddenHeaderSaves = 28, HiddenHeaderPad = 6;
        public const double DesignWidthUnits = 520, RoomyRow = 78, CompactRow = 56, HeaderAndPadding = 48;

        /// <summary>Grid is always 12 columns; a Row is as many columns as its boxes add up to; a Column is as wide as its widest box.</summary>
        public static int Columns(LayoutShape shape, IReadOnlyList<int> spans) => shape switch
        {
            LayoutShape.Row => spans.Count == 0 ? SpanLayout.Columns : spans.Sum(Clamp),
            LayoutShape.Column => spans.Count == 0 ? SpanLayout.Columns : spans.Max(Clamp),
            _ => SpanLayout.Columns,
        };

        /// <summary>The size each box is laid out and drawn at: its own, except in a Column where every box takes the column's width.</summary>
        public static IReadOnlyList<int> Placed(LayoutShape shape, IReadOnlyList<int> spans)
        {
            if (shape != LayoutShape.Column) return spans;
            int width = Columns(shape, spans);
            return spans.Select(_ => width).ToList();
        }

        public static int Rows(LayoutShape shape, IReadOnlyList<int> spans) =>
            SpanLayout.RowCount(Placed(shape, spans), Columns(shape, spans));

        public static double DesignWidth(LayoutShape shape, IReadOnlyList<int> spans) =>
            Columns(shape, spans) * DesignWidthUnits / SpanLayout.Columns;

        /// <summary>A Grid keeps its old height rule (a 150 minimum); a Row or Column is exactly as tall as its lines.</summary>
        public static double DesignHeight(LayoutShape shape, IReadOnlyList<int> spans, bool roomy)
        {
            double unit = roomy ? RoomyRow : CompactRow;
            int rows = Rows(shape, spans);
            return shape == LayoutShape.Grid ? Math.Max(150, 40 + rows * unit + 8) : HeaderAndPadding + rows * unit;
        }

        private static int Clamp(int span) => Math.Min(SpanLayout.Columns, Math.Max(1, span));
    }
}
