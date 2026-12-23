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
        public const double GroupPad = 9, Gap = 7, NameSize = 15, LargeSize = 18, SmallSize = 10, UnitSize = 9, LabelSize = 12, GraphWidth = 56, PinWidth = 6, PinGap = 2;

        public static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        public static double Measure(string text, double size) => text.Length == 0 ? 0 :
            new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, Brushes.White, 1.0).WidthIncludingTrailingWhitespace;

        /// <summary>The room a button has on either side of its words.</summary>
        public const double ButtonPad = 8;

        /// <summary>One thing across a group: a button in place of all of it, a large reading, the pin bars, the frame-time graph, or a column of up to two small figures.</summary>
        public sealed record Block(double X, double Width, BarPart? Large, BarPart? Pins, BarPart? Graph, IReadOnlyList<BarPart> Small, BarPart? Button = null);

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
                if (group.Parts is [{ Kind: BarKind.Button } button])
                {
                    double wide = Measure(button.Value, LabelSize) + 2 * ButtonPad;
                    blocks.Add(new Block(x + GroupPad, wide, null, null, null, System.Array.Empty<BarPart>(), button));
                    placed.Add(new Placed(group, x, wide + 2 * GroupPad, blocks));
                    x += wide + 2 * GroupPad;
                    continue;
                }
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
                    else if (p.Kind == BarKind.Large) Add(LabelWidth(p) + Measure(p.Widest, LargeSize) + 1 + Measure(p.UnitSlot, UnitSize), large: p);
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

        /// <summary>The window's design width for these groups.</summary>
        public static double Width(IReadOnlyList<BarGroup> groups) =>
            System.Math.Max(MinWidth, SidePadding + (Place(groups) is { Count: > 0 } placed ? placed[^1].X + placed[^1].Width : 0));
    }
}
