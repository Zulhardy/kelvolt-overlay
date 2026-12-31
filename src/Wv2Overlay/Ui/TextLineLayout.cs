using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One cell of a text line: a name, its value (six of them for the pins) and the unit. Usual is a value of the length to expect, Widest the longest.</summary>
    public sealed record TextItem(string Id, string Label, IReadOnlyList<(string Text, Brush Ink)> Values, string Unit, string Usual, string Widest, string UnitSlot);

    /// <summary>Where everything of a text line goes, in design units: a cell for each reading, the group names of a Grid or Column, and the lines between columns. Across: on one line, a value right beside its name.</summary>
    public sealed record TextPlan(bool Across, IReadOnlyList<TextItem> Items, IReadOnlyList<Rect> Cells, IReadOnlyList<(string Name, Rect Place)> Heads, IReadOnlyList<double> Dividers, Size Size)
    {
        /// <summary>Text the user arranged has some of each: whether a value is right beside its name, whether a group's name is in front of its readings, and the lines between groups.</summary>
        public IReadOnlyList<bool>? Beside { get; init; }
        public IReadOnlyList<bool>? InFront { get; init; }
        public IReadOnlyList<Rect> Rules { get; init; } = System.Array.Empty<Rect>();
    }

    /// <summary>
    /// Sizes and cells for a layout shown as a text line. A Row puts every reading on one line, each as wide as it needs, its value right beside its name. A
    /// Grid and a Column gather them in the bar's groups, each a small list under its name: a Grid in up to three columns, a Column in one. A value's place
    /// fits its longest reading, so the window never jumps. One of several pieces of a Grid is a stack where it stands up, and one line with the name of each
    /// group in front where it runs across.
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

        /// <summary>The same for one of several pieces, which has as much room above as below.</summary>
        public static Size PieceSize(TextPlan plan) => new Size(SidePadding + plan.Size.Width, ShapeLayout.HiddenHeaderSaves + 2 * ShapeLayout.HiddenHeaderPad + plan.Size.Height);

        /// <summary>The readings to write, the pins as one with six values. A Grid and a Column have them in the bar's order.</summary>
        public static IReadOnlyList<TextItem> Items(OverlayViewModel vm, IEnumerable<CustomItemViewModel> tiles, LayoutShape? shape = null) => Ordered(vm.Custom, tiles, shape ?? vm.Custom.Shape).Where(tile => tile.Id == "pins" || tile.Tile != null).Select(tile =>
        {
            var readings = TextReadings.Of(vm, tile).ToList();
            var (widest, unit) = BarModel.Widest(tile.Id, vm.Decimals);
            // three-digit temperatures, full loads and pins of 10 A are rare: they borrow from the space after the value
            string usual = tile.Id == "pins" ? widest[1..] : widest.TrimStart('1');
            TextItem Item(string label)
            {
                var values = readings.Select(r => (Split(tile.Id, r.Value), r.Ink)).ToList();
                if (tile.Id == "wvFan" && values.Any(v => v.Item1.Unit == "RPM")) (usual, widest, unit) = ("8888", "8888", "RPM");
                return new TextItem(tile.Id, label, values.Select(v => (v.Item1.Value, v.Ink)).ToList(), values.Select(v => v.Item1.Unit).FirstOrDefault(u => u.Length > 0) ?? "", usual, widest, unit);
            }
            bool grouped = (shape ?? vm.Custom.Shape) != LayoutShape.Row;
            if (tile.Id == "pins") return Item(grouped ? "" : "Pins");
            string tool = TextReadings.Tool(tile.Id, tile.Tile);
            return Item(grouped && !vm.Custom.IsRenamed(tile.Id) && ShortNames.TryGetValue(tile.Id, out var name) ? tool.Length > 0 ? $"{name} ({tool})" : name : readings[0].Label);
        }).ToList();

        private static IEnumerable<CustomItemViewModel> Ordered(CustomLayoutViewModel layout, IEnumerable<CustomItemViewModel> tiles, LayoutShape shape) =>
            shape != LayoutShape.Row ? layout.AllOnBar.Join(tiles, id => id, t => t.Id, (_, t) => t) : tiles;

        /// <summary>What a reading is called below its group's name. One the user renamed keeps that name.</summary>
        private static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string>
        {
            ["gpuLoad"] = "Load", ["gpuCore"] = "Temp", ["gpuCoreClock"] = "Clock", ["gpuHotSpot"] = "Hot Spot", ["gpuMemory"] = "RAM Temp", ["gpuFan"] = "Fan",
            ["cpuLoad"] = "Load", ["cpuTemp"] = "Temp", ["cpuClock"] = "Clock", ["vramUsed"] = "Used", ["gpuMemoryClock"] = "Clock", ["ramUsed"] = "Used", ["ramClock"] = "Clock",
            ["totalPower"] = "Total", ["gpuPower"] = "GPU", ["totalCurrent"] = "Current", ["avgVoltage"] = "Voltage",
            ["pinMax"] = "Max", ["checks"] = "Checks", ["onboardIn"] = "Onboard In", ["onboardOut"] = "Onboard Out", ["wvFan"] = "Fan",
        };

        /// <summary>The number apart from its unit. Frames per second go without: the name says it.</summary>
        private static (string Value, string Unit) Split(string id, string text)
        {
            int space = id == "checks" ? -1 : text.LastIndexOf(' ');
            return space < 0 ? (text, "") : (text[..space], text[(space + 1)..] is var unit && unit == "FPS" ? "" : unit);
        }

        public static double ValueWidth(TextItem item, string value) => BarLayout.Measure(value, ValueSize) * item.Values.Count + ValueGap * (item.Values.Count - 1);
        public static double UnitWidth(string unit) => unit.Length == 0 ? 0 : UnitGap + BarLayout.Measure(unit, UnitSize);

        private static double Needs(bool across, TextItem item) => 2 * Pad + BarLayout.Measure(item.Label, LabelSize) + UnitWidth(item.UnitSlot)
            + (item.Label.Length == 0 ? ValueWidth(item, item.Usual) : across ? LabelGap + ValueWidth(item, item.Usual) : 2 * LabelGap + ValueWidth(item, item.Widest));

        /// <param name="piece">The piece whose readings to write; null for all of them. A piece has no top row, so it may be as narrow as its readings.</param>
        public static TextPlan Plan(OverlayViewModel vm, int? piece)
        {
            var custom = vm.Custom;
            int p = piece ?? 0;
            var format = custom.FormatOf(p);
            double least = piece == null ? LeastWidth - SidePadding : 0;
            if (custom.StripRows(p) is { } rows) return Arranged(Items(vm, custom.TilesOf(p), LayoutShape.Grid), rows, format.Roomy, least);
            if (piece == null) return Plan(format.Shape, Items(vm, custom.Tiles, format.Shape), format.Roomy);
            var items = Items(vm, custom.TilesOf(p), format.Shape);
            if (items.Count > 0 && custom.StripStands(p)) return Blocks(items, format.Roomy, 1, 0);
            return Line(items, LineHeight(format.Roomy), named: format.Shape != LayoutShape.Row, 0);
        }

        public static TextPlan Plan(LayoutShape shape, IReadOnlyList<TextItem> items, bool roomy)
        {
            double line = LineHeight(roomy), least = LeastWidth - SidePadding;
            if (shape != LayoutShape.Row && items.Count > 0) return Blocks(items, roomy, shape == LayoutShape.Grid ? MostColumns : 1, least);
            return Line(items, line, named: false, least);
        }

        /// <summary>The groups in the rows the user put them in. A group on one line has its name in front; one with more lines is a list under its name.</summary>
        public static TextPlan Arranged(IReadOnlyList<TextItem> items, IReadOnlyList<IReadOnlyList<StripBlock>> rows, bool roomy, double least)
        {
            double single = LineHeight(roomy), line = roomy ? 24 : 20, head = line + 3, gap = roomy ? 10 : 5, y = 0, widest = least;
            var placed = new List<TextItem>();
            var cells = new List<Rect>();
            var heads = new List<(string, Rect)>();
            List<bool> beside = new(), inFront = new();
            var rules = new List<Rect>();
            var between = new List<double>();
            foreach (var row in rows)
            {
                double x = 0, tall = 0;
                var starts = new List<double>();
                foreach (var block in row)
                {
                    var lines = block.Lines.Select(ids => items.Where(i => ids.Contains(i.Id)).ToList()).Where(l => l.Count > 0).ToList();
                    if (lines.Count == 0) continue;
                    if (x > 0) starts.Add(x);
                    if (lines.Count == 1)
                    {
                        double name = Pad + BarLayout.Measure(block.Group, HeadSize);
                        heads.Add((block.Group, new Rect(x, y, name, single)));
                        inFront.Add(true);
                        x += name;
                        foreach (var item in lines[0]) x += Put(item.Label == block.Group ? item with { Label = "" } : item, x, y, single, null);
                        tall = Math.Max(tall, single);
                        continue;
                    }
                    bool list = lines.All(l => l.Count == 1);      // the values line up at the right
                    double width = Math.Max(2 * Pad + BarLayout.Measure(block.Group, HeadSize), lines.Max(l => l.Sum(i => Needs(!list, i))));
                    heads.Add((block.Group, new Rect(x, y, width, line)));
                    inFront.Add(false);
                    double top = y + head;
                    foreach (var own in lines)
                    {
                        double at = x;
                        foreach (var item in own) at += Put(item, at, top, line, list ? width : null);
                        top += line;
                    }
                    x += width;
                    tall = Math.Max(tall, top - y);
                }
                if (tall == 0) continue;
                rules.AddRange(starts.Select(at => new Rect(at, y + 3, 1, tall - 6)));
                widest = Math.Max(widest, x);
                y += tall + gap;
                between.Add(y - gap / 2);
            }
            rules.AddRange(between.SkipLast(1).Select(at => new Rect(Pad, at, Math.Max(1, widest - 2 * Pad), 1)));
            return new TextPlan(false, placed, cells, heads, System.Array.Empty<double>(), new Size(widest, Math.Max(single, y - gap))) { Beside = beside, InFront = inFront, Rules = rules };

            double Put(TextItem item, double x, double top, double height, double? width)
            {
                double own = width ?? Needs(true, item);
                placed.Add(item);
                cells.Add(new Rect(x, top, own, height));
                beside.Add(width == null);
                return own;
            }
        }

        /// <summary>Every reading on one line.</summary>
        /// <param name="named">With the name of a group in front of its readings, and lines only between the groups.</param>
        private static TextPlan Line(IReadOnlyList<TextItem> items, double line, bool named, double least)
        {
            if (named) items = items.Select(i => i.Label == BarOrder.GroupOf(i.Id) ? i with { Label = "" } : i).ToList();      // not "FPS FPS 144"
            var cells = new List<Rect>();
            var heads = new List<(string, Rect)>();
            var dividers = new List<double>();
            double x = 0;
            string? group = null;
            foreach (var item in items)
            {
                string own = BarOrder.GroupOf(item.Id);
                if (x > 0 && (!named || own != group)) dividers.Add(x);
                if (named && own != group)
                {
                    double name = Pad + BarLayout.Measure(own, HeadSize);
                    heads.Add((own, new Rect(x, 0, name, line)));
                    x += name;
                    group = own;
                }
                double width = Needs(true, item);
                cells.Add(new Rect(x, 0, width, line));
                x += width;
            }
            return new TextPlan(true, items, cells, heads, dividers, new Size(Math.Max(least, x), line));
        }

        /// <summary>The groups one after another down each column, the columns as even in height as they can be.</summary>
        private static TextPlan Blocks(IReadOnlyList<TextItem> items, bool roomy, int most, double least)
        {
            double line = roomy ? 24 : 20, head = line + 3, gap = roomy ? 10 : 5;
            var groups = items.GroupBy(i => BarOrder.GroupOf(i.Id)).ToList();
            double Tall(IEnumerable<IGrouping<string, TextItem>> column) => column.Sum(g => head + g.Count() * line + gap) - gap;
            var columns = Split(groups, most).OrderBy(split => split.Max(Tall)).ThenBy(split => split.Sum(c => Tall(c) * Tall(c))).First();
            var widths = columns.Select(c => c.SelectMany(g => g).Select(i => Needs(false, i)).Max()).ToList();
            double spare = Math.Max(0, least - widths.Sum()) / columns.Count, x = 0;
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
            return new TextPlan(false, placed, cells, heads, dividers, new Size(x, columns.Max(Tall)));
        }

        /// <summary>Every way to cut the groups, kept in order, into as many columns as there can be.</summary>
        private static IEnumerable<IReadOnlyList<IReadOnlyList<T>>> Split<T>(IReadOnlyList<T> groups, int most)
        {
            if (most == 1) { yield return new[] { groups }; yield break; }
            if (groups.Count <= MostColumns) { yield return groups.Select(g => new[] { g }).ToList(); yield break; }
            for (int a = 1; a < groups.Count - 1; a++)
                for (int b = a + 1; b < groups.Count; b++)
                    yield return new[] { groups.Take(a).ToList(), groups.Skip(a).Take(b - a).ToList(), groups.Skip(b).ToList() };
        }
    }
}
