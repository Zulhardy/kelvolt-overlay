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

        /// <summary>What the title row inside an overlay takes on screen beyond the room above the readings. It grows with the overlay only up to its usual size.</summary>
        public static double RowSaves(double scale) => scale <= 1 ? HiddenHeaderSaves * scale : Math.Max(0, HiddenHeaderPad + HiddenHeaderSaves - HiddenHeaderPad * scale);

        /// <summary>The height on screen of an overlay with its title row, from its design height, which counts the row in full.</summary>
        public static double WholeHeight(double scale, double designHeight) => (designHeight - HiddenHeaderSaves) * scale + RowSaves(scale);

        /// <summary>The scale at which an overlay with its title row is that high.</summary>
        public static double ScaleForHeight(double height, double designHeight)
        {
            double full = HiddenHeaderPad + HiddenHeaderSaves;
            return height <= designHeight || designHeight <= full ? height / designHeight : (height - full) / (designHeight - full);
        }
        public const double DesignWidthUnits = 520, RoomyRow = 78, CompactRow = 56, HeaderAndPadding = 48;

        /// <summary>Grid is as wide as its widest row: rows of up to 12 columns, or where the user put its tiles; a Row is as many columns as its boxes add up to; a Column is as wide as its widest box.</summary>
        public static int Columns(LayoutShape shape, IReadOnlyList<int> spans, IReadOnlyList<GridCell?>? cells = null) => shape switch
        {
            LayoutShape.Row => spans.Count == 0 ? SpanLayout.Columns : spans.Sum(Clamp),
            LayoutShape.Column => spans.Count == 0 ? SpanLayout.Columns : spans.Max(Clamp),
            _ => spans.Count == 0 ? SpanLayout.Columns : SpanLayout.Width(SpanLayout.Place(spans, cells)),
        };

        /// <summary>The size each box is laid out and drawn at: its own, except in a Column where every box takes the column's width.</summary>
        public static IReadOnlyList<int> Placed(LayoutShape shape, IReadOnlyList<int> spans)
        {
            if (shape != LayoutShape.Column) return spans;
            int width = Columns(shape, spans);
            return spans.Select(_ => width).ToList();
        }

        public static int Rows(LayoutShape shape, IReadOnlyList<int> spans, IReadOnlyList<GridCell?>? cells = null) =>
            shape == LayoutShape.Grid && cells != null ? SpanLayout.Place(spans, cells).Select(p => p.Row + 1).DefaultIfEmpty(0).Max() : SpanLayout.RowCount(Placed(shape, spans), shape == LayoutShape.Grid ? SpanLayout.Columns : Columns(shape, spans));

        public static double DesignWidth(LayoutShape shape, IReadOnlyList<int> spans, IReadOnlyList<GridCell?>? cells = null) =>
            shape == LayoutShape.Grid ? GridSize(Columns(shape, spans, cells), 0, true).Width : Columns(shape, spans, cells) * DesignWidthUnits / SpanLayout.Columns;

        /// <summary>Exactly as tall as its lines.</summary>
        public static double DesignHeight(LayoutShape shape, IReadOnlyList<int> spans, bool roomy, IReadOnlyList<GridCell?>? cells = null) =>
            shape == LayoutShape.Grid ? GridSize(0, Rows(shape, spans, cells), roomy).Height : HeaderAndPadding + Rows(shape, spans, cells) * (roomy ? RoomyRow : CompactRow);

        /// <summary>
        /// A Grid with its top row and the space around its tiles. A tile is as wide and as high in every Grid, so the others stay where they are when columns and rows
        /// come and go. In the other shapes the lines share 12 of <see cref="HeaderAndPadding"/>; here a row has 4 of its own, which is the same with three rows.
        /// </summary>
        public static System.Windows.Size GridSize(int columns, int rows, bool roomy) =>
            new System.Windows.Size(FreeLayout.Framed(new System.Windows.Size(columns * DesignWidthUnits / SpanLayout.Columns, 0)).Width, HeaderAndPadding - 12 + rows * ((roomy ? RoomyRow : CompactRow) + 4));

        private static int Clamp(int span) => Math.Min(SpanLayout.Columns, Math.Max(1, span));
    }
}
