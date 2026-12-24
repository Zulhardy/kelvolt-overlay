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

    /// <summary>Where everything of a text line goes, in design units: a cell for each reading, a Grid's group names, and the lines between columns.</summary>
    public sealed record TextPlan(IReadOnlyList<TextItem> Items, IReadOnlyList<Rect> Cells, IReadOnlyList<(string Name, Rect Place)> Heads, IReadOnlyList<double> Dividers, Size Size);

    /// <summary>
    /// Sizes and cells for a layout shown as a text line. A Row puts every reading on one line, each as wide as it needs, its value right beside its name. A
    /// Column gives each a line. A Grid gathers them in the bar's groups, each a small list under its name, in up to three columns. A value's place fits its
    /// longest reading, so the window never jumps.
    /// </summary>
    public static class TextLineLayout
    {
        public const double LeastWidth = 220, SidePadding = 12, HeaderAndPadding = 48;
        public const double Pad = 11, LabelGap = 7, ValueGap = 7, UnitGap = 3, LabelSize = 13, ValueSize = 15, UnitSize = 11, HeadSize = 14;
        private const int MostColumns = 3;

        /// <summary>One reading of an alert written as text; the pins go three to a line.</summary>
        public const double AlertCellWidth = 170;
        public const int AlertPerLine = 3;

        public static Size AlertSize(int count, bool roomy) =>
            new Size(Math.Min(count, AlertPerLine) * AlertCellWidth, (count + AlertPerLine - 1) / AlertPerLine * LineHeight(roomy));

        public static double LineHeight(bool roomy) => roomy ? 28 : 22;

        /// <summary>The window's design size for a plan.</summary>
        public static Size DesignSize(TextPlan plan) => new Size(SidePadding + plan.Size.Width, HeaderAndPadding + plan.Size.Height);

        /// <summary>The readings to write: one for each pin in a Column, and otherwise the pins as one with six values. A Grid has them in the bar's order.</summary>
        public static IReadOnlyList<TextItem> Items(OverlayViewModel vm, IEnumerable<CustomItemViewModel> tiles) => Ordered(vm.Custom, tiles).SelectMany(tile =>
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
            bool grouped = vm.Custom.Shape == LayoutShape.Grid;
            if (tile.Id == "pins" && vm.Custom.Shape != LayoutShape.Column) return new[] { Item(grouped ? "" : "Pins", readings) };
            string tool = TextReadings.Tool(tile.Id, tile.Tile);
            return readings.Select(r => Item(grouped && ShortNames.TryGetValue(tile.Id, out var name) ? tool.Length > 0 ? $"{name} ({tool})" : name : r.Label, new[] { r }));
        }).ToList();

        private static IEnumerable<CustomItemViewModel> Ordered(CustomLayoutViewModel layout, IEnumerable<CustomItemViewModel> tiles) =>
            layout.Shape == LayoutShape.Grid ? layout.AllOnBar.Join(tiles, id => id, t => t.Id, (_, t) => t) : tiles;

        /// <summary>What a reading is called below its group's name. The probes keep the names the user gave them.</summary>
        private static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string>
        {
            ["gpuLoad"] = "Load", ["gpuCore"] = "Core Temp", ["gpuCoreClock"] = "Clock", ["gpuHotSpot"] = "Hot Spot", ["gpuMemory"] = "RAM Temp",
            ["cpuLoad"] = "Load", ["cpuClock"] = "Clock", ["vramUsed"] = "Used", ["gpuMemoryClock"] = "Clock", ["ramUsed"] = "Used", ["ramClock"] = "Clock",
            ["totalPower"] = "Total", ["gpuPower"] = "GPU", ["totalCurrent"] = "Current", ["avgVoltage"] = "Voltage",
            ["pinMax"] = "Max", ["checks"] = "Checks", ["onboardIn"] = "Onboard In", ["onboardOut"] = "Onboard Out",
        };

        /// <summary>The number apart from its unit. Frames per second go without: the name says it.</summary>
        private static (string Value, string Unit) Split(string id, string text)
        {
            int space = id == "checks" ? -1 : text.LastIndexOf(' ');
            return space < 0 ? (text, "") : (text[..space], text[(space + 1)..] is var unit && unit == "FPS" ? "" : unit);
        }

        public static double ValueWidth(TextItem item, string value) => BarLayout.Measure(value, ValueSize) * item.Values.Count + ValueGap * (item.Values.Count - 1);
        public static double UnitWidth(string unit) => unit.Length == 0 ? 0 : UnitGap + BarLayout.Measure(unit, UnitSize);

        private static double Needs(LayoutShape shape, TextItem item) => 2 * Pad + BarLayout.Measure(item.Label, LabelSize) + UnitWidth(item.UnitSlot)
            + (shape == LayoutShape.Row ? LabelGap + ValueWidth(item, item.Usual) : item.Label.Length == 0 ? ValueWidth(item, item.Usual) : 2 * LabelGap + ValueWidth(item, item.Widest));

        public static TextPlan Plan(LayoutShape shape, IReadOnlyList<TextItem> items, bool roomy)
        {
            double line = LineHeight(roomy), least = LeastWidth - SidePadding;
            var heads = new List<(string, Rect)>();
            if (shape == LayoutShape.Grid && items.Count > 0) return Blocks(items, roomy);
            var cells = new List<Rect>();
            if (shape == LayoutShape.Row)
            {
                double x = 0;
                foreach (var item in items) { double width = Needs(shape, item); cells.Add(new Rect(x, 0, width, line)); x += width; }
                return new TextPlan(items, cells, heads, cells.Skip(1).Select(r => r.X).ToList(), new Size(Math.Max(least, x), line));
            }
            double wide = items.Select(i => Needs(shape, i)).Append(least).Max();
            for (int i = 0; i < items.Count; i++) cells.Add(new Rect(0, i * line, wide, line));
            return new TextPlan(items, cells, heads, Array.Empty<double>(), new Size(wide, Math.Max(1, items.Count) * line));
        }

        /// <summary>The groups one after another down each column, the columns as even in height as they can be.</summary>
        private static TextPlan Blocks(IReadOnlyList<TextItem> items, bool roomy)
        {
            double line = roomy ? 24 : 20, head = line + 3, gap = roomy ? 10 : 5;
            var groups = items.GroupBy(i => BarOrder.GroupOf(i.Id)).ToList();
            double Tall(IEnumerable<IGrouping<string, TextItem>> column) => column.Sum(g => head + g.Count() * line + gap) - gap;
            var columns = Split(groups).OrderBy(split => split.Max(Tall)).ThenBy(split => split.Sum(c => Tall(c) * Tall(c))).First();
            var widths = columns.Select(c => c.SelectMany(g => g).Select(i => Needs(LayoutShape.Grid, i)).Max()).ToList();
            double spare = Math.Max(0, LeastWidth - SidePadding - widths.Sum()) / columns.Count, x = 0;
            var placed = new List<TextItem>();
            var cells = new List<Rect>();
            var heads = new List<(string, Rect)>();
            var dividers = new List<double>();
            for (int c = 0; c < columns.Count; c++)
            {
                double y = 0, width = widths[c] + spare;
                if (c > 0) dividers.Add(x);
                foreach (var group in columns[c])
                {
                    heads.Add((group.Key, new Rect(x, y, width, line)));
                    y += head;
                    foreach (var item in group) { placed.Add(item); cells.Add(new Rect(x, y, width, line)); y += line; }
                    y += gap;
                }
                x += width;
            }
            return new TextPlan(placed, cells, heads, dividers, new Size(x, columns.Max(Tall)));
        }

        /// <summary>Every way to cut the groups, kept in order, into as many columns as there can be.</summary>
        private static IEnumerable<IReadOnlyList<IReadOnlyList<T>>> Split<T>(IReadOnlyList<T> groups)
        {
            if (groups.Count <= MostColumns) { yield return groups.Select(g => new[] { g }).ToList(); yield break; }
            for (int a = 1; a < groups.Count - 1; a++)
                for (int b = a + 1; b < groups.Count; b++)
                    yield return new[] { groups.Take(a).ToList(), groups.Skip(a).Take(b - a).ToList(), groups.Skip(b).ToList() };
        }
    }
}
