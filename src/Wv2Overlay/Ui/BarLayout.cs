using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>Sizes and places for the bar. Every value has a slot wide enough for its longest reading, so the window never jumps.</summary>
    public static class BarLayout
    {
        public const double Height = 30, DesignHeight = 70, SidePadding = 12, MinWidth = 180;      // the window goes no narrower
        public const double GroupPad = 9, Gap = 7, NameSize = 15, LargeSize = 18, SmallSize = 10, UnitSize = 9, GraphWidth = 56, PinWidth = 6, PinGap = 2;

        public static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        public static double Measure(string text, double size) => text.Length == 0 ? 0 :
            new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, Brushes.White, 1.0).WidthIncludingTrailingWhitespace;

        /// <summary>One thing across a group: a large reading, the pin bars, the frame-time graph, or a column of up to two small figures.</summary>
        public sealed record Block(double X, double Width, BarPart? Large, BarPart? Pins, BarPart? Graph, IReadOnlyList<BarPart> Small);

        public sealed record Placed(BarGroup Group, double X, double Width, IReadOnlyList<Block> Blocks);

        public static double LabelWidth(BarPart p) => p.Label.Length == 0 ? 0 : Measure(p.Label, SmallSize) + 3;
        private static double SmallWidth(BarPart p) => LabelWidth(p) + Measure(p.Widest, SmallSize) + 2 + Measure(p.UnitSlot, SmallSize);

        public static IReadOnlyList<Placed> Place(IReadOnlyList<BarGroup> groups)
        {
            var placed = new List<Placed>();
            double x = 0;
            foreach (var group in groups)
            {
                var blocks = new List<Block>();
                double at = x + GroupPad + Measure(group.Name, NameSize);
                void Add(double width, BarPart? large = null, BarPart? pins = null, BarPart? graph = null, IReadOnlyList<BarPart>? small = null)
                {
                    at += Gap;
                    blocks.Add(new Block(at, width, large, pins, graph, small ?? System.Array.Empty<BarPart>()));
                    at += width;
                }
                for (int i = 0; i < group.Parts.Count; i++)
                {
                    var p = group.Parts[i];
                    if (p.Kind == BarKind.Pins) Add(6 * PinWidth + 5 * PinGap, pins: p);
                    else if (p.Kind == BarKind.Large) Add(Measure(p.Widest, LargeSize) + 1 + Measure(p.UnitSlot, UnitSize), large: p);
                    else
                    {
                        // small figures share a column two at a time; the frame time's graph follows its column
                        var pair = new List<BarPart> { p };
                        if (i + 1 < group.Parts.Count && group.Parts[i + 1].Kind is BarKind.Small or BarKind.Graph) pair.Add(group.Parts[++i]);
                        Add(pair.Max(SmallWidth), small: pair);
                        if (pair.FirstOrDefault(s => s.Kind == BarKind.Graph) is { } graphed) Add(GraphWidth, graph: graphed);
                    }
                }
                double width = at + GroupPad - x;
                placed.Add(new Placed(group, x, width, blocks));
                x += width;
            }
            return placed;
        }

        /// <summary>Where each reading can be taken hold of, in design units. A group's name stands for its first reading.</summary>
        public static IEnumerable<(string Id, Rect Area)> Spots(IReadOnlyList<Placed> placed)
        {
            foreach (var group in placed)
            {
                if (group.Blocks.Count > 0) yield return (group.Group.Parts[0].Id, new Rect(group.X, 0, group.Blocks[0].X - group.X, Height));
                foreach (var block in group.Blocks)
                {
                    if ((block.Large ?? block.Pins ?? block.Graph) is { } one) yield return (one.Id, new Rect(block.X, 0, block.Width, Height));
                    else
                        for (int i = 0; i < block.Small.Count; i++)
                            yield return (block.Small[i].Id, new Rect(block.X, i * Height / block.Small.Count, block.Width, Height / block.Small.Count));
                }
            }
        }

        /// <summary>The window's design width for these groups.</summary>
        public static double Width(IReadOnlyList<BarGroup> groups) =>
            System.Math.Max(MinWidth, SidePadding + (Place(groups) is { Count: > 0 } placed ? placed[^1].X + placed[^1].Width : 0));
    }
}
