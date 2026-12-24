using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One cell of a text line: a name, its value (six of them for the pins in a Row) and the unit. Usual is a value of the length to expect, Widest the longest.</summary>
    public sealed record TextItem(string Id, string Label, IReadOnlyList<(string Text, Brush Ink)> Values, string Unit, string Usual, string Widest, string UnitSlot);

    /// <summary>
    /// Sizes and cells for a layout shown as a text line. A Row puts every reading on one line, each as wide as it needs, its value right beside its name. A Grid
    /// flows them three to a line and a Column one, as a table with the values at the right. A value's place fits its longest reading, so the window never jumps.
    /// </summary>
    public static class TextLineLayout
    {
        public const double GridWidth = 520, ColumnWidth = 220, MinWidth = 150, SidePadding = 12, HeaderAndPadding = 48;
        public const double Pad = 11, LabelGap = 7, ValueGap = 7, UnitGap = 3, LabelSize = 13, ValueSize = 15, UnitSize = 11;
        private const int GridColumns = 3;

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
            _ => GridColumns,
        };

        public static int Lines(LayoutShape shape, int count) => count <= 0 ? 0 : (count + PerLine(shape, count) - 1) / PerLine(shape, count);

        public static double DesignHeight(LayoutShape shape, int count, bool roomy) => HeaderAndPadding + Lines(shape, count) * LineHeight(roomy);

        /// <summary>The window's design width for these readings.</summary>
        public static double DesignWidth(LayoutShape shape, IReadOnlyList<TextItem> items) => SidePadding + Columns(shape, items).Sum();

        /// <summary>The readings a tile makes: one for each pin, except in a Row, where the pins are one reading with six values.</summary>
        public static IReadOnlyList<TextItem> Items(OverlayViewModel vm, IEnumerable<CustomItemViewModel> tiles) => tiles.SelectMany(tile =>
        {
            var readings = TextReadings.Of(vm, tile).ToList();
            var (widest, unit) = BarModel.Widest(tile.Id, vm.Decimals);
            // three-digit temperatures, full loads and pins of 10 A are rare: they borrow from the space after the value
            string usual = tile.Id == "pins" ? widest[1..] : widest.TrimStart('1');
            TextItem Item(string label, IEnumerable<TextReading> of)
            {
                var values = of.Select(r => (Split(tile.Id, r.Value), r.Ink)).ToList();
                return new TextItem(tile.Id, label, values.Select(v => (v.Item1.Value, v.Ink)).ToList(), values.Select(v => v.Item1.Unit).FirstOrDefault(u => u.Length > 0) ?? "", usual, widest, unit);
            }
            return tile.Id == "pins" && vm.Custom.Shape == LayoutShape.Row ? new[] { Item("Pins", readings) } : readings.Select(r => Item(r.Label, new[] { r }));
        }).ToList();

        /// <summary>The number apart from its unit. Frames per second go without: the name says it.</summary>
        private static (string Value, string Unit) Split(string id, string text)
        {
            int space = id == "checks" ? -1 : text.LastIndexOf(' ');
            return space < 0 ? (text, "") : (text[..space], text[(space + 1)..] is var unit && unit == "FPS" ? "" : unit);
        }

        public static double ValueWidth(TextItem item, string value) => BarLayout.Measure(value, ValueSize) * item.Values.Count + ValueGap * (item.Values.Count - 1);
        public static double UnitWidth(string unit) => unit.Length == 0 ? 0 : UnitGap + BarLayout.Measure(unit, UnitSize);

        private static double Needs(LayoutShape shape, TextItem item) => 2 * Pad + BarLayout.Measure(item.Label, LabelSize) + UnitWidth(item.UnitSlot)
            + (shape == LayoutShape.Row ? LabelGap + ValueWidth(item, item.Usual) : 2 * LabelGap + ValueWidth(item, item.Widest));

        /// <summary>The width of each column: what its widest reading needs, and together no less than the shape's usual width.</summary>
        public static IReadOnlyList<double> Columns(LayoutShape shape, IReadOnlyList<TextItem> items)
        {
            int count = PerLine(shape, items.Count);
            var widths = Enumerable.Range(0, count).Select(c => items.Where((_, i) => i % count == c).Select(i => Needs(shape, i)).DefaultIfEmpty(0).Max()).ToArray();
            double least = shape switch { LayoutShape.Row => MinWidth, LayoutShape.Column => ColumnWidth, _ => GridWidth } - SidePadding;
            double spare = Math.Max(0, least - widths.Sum()) / count;
            return widths.Select(w => w + spare).ToArray();
        }

        /// <summary>The rectangle of each reading inside the text area (the window's design width less its side padding).</summary>
        public static IReadOnlyList<Rect> Cells(LayoutShape shape, IReadOnlyList<TextItem> items, bool roomy)
        {
            var widths = Columns(shape, items);
            return items.Select((_, i) => new Rect(widths.Take(i % widths.Count).Sum(), i / widths.Count * LineHeight(roomy), widths[i % widths.Count], LineHeight(roomy))).ToList();
        }
    }
}
