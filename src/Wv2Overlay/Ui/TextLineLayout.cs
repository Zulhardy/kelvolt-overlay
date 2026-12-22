using System;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// Sizes and cells for a layout shown as a text line: every reading is one fixed-width cell ("GPU Core Temp   58.1 °C"). A Grid flows the cells
    /// three to a line, a Row puts them all on one line and a Column puts one on each line. Fixed cells keep the window from changing size as values change.
    /// </summary>
    public static class TextLineLayout
    {
        public const double CellWidth = 150, GridWidth = 520, ColumnWidth = 220, SidePadding = 12, HeaderAndPadding = 48;

        /// <summary>One reading of an alert written as text; the pins go three to a line.</summary>
        public const double AlertCellWidth = 170;
        public const int AlertPerLine = 3;

        public static Size AlertSize(int count, bool roomy) =>
            new Size(Math.Min(count, AlertPerLine) * AlertCellWidth, (count + AlertPerLine - 1) / AlertPerLine * LineHeight(roomy));

        public static double LineHeight(bool roomy) => roomy ? 28 : 22;

        public static int PerLine(LayoutShape shape, int count) => shape switch
        {
            LayoutShape.Row => Math.Max(1, count),
            LayoutShape.Column => 1,
            _ => Math.Max(1, (int)(GridWidth / CellWidth)),
        };

        public static int Lines(LayoutShape shape, int count) => count <= 0 ? 0 : (count + PerLine(shape, count) - 1) / PerLine(shape, count);

        public static double DesignWidth(LayoutShape shape, int count) => shape switch
        {
            LayoutShape.Row => Math.Max(CellWidth, count * CellWidth),
            LayoutShape.Column => ColumnWidth,
            _ => GridWidth,
        };

        public static double DesignHeight(LayoutShape shape, int count, bool roomy) => HeaderAndPadding + Lines(shape, count) * LineHeight(roomy);

        /// <summary>The rectangle of reading <paramref name="index"/> inside the text area (the window's design width less its side padding).</summary>
        public static Rect Cell(LayoutShape shape, int count, int index, bool roomy)
        {
            int perLine = PerLine(shape, count);
            double width = (DesignWidth(shape, count) - SidePadding) / perLine;
            return new Rect((index % perLine) * width, (index / perLine) * LineHeight(roomy), width, LineHeight(roomy));
        }
    }
}
