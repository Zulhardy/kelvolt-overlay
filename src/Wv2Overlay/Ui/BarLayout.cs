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

        /// <summary>One thing in a group: a button in place of all of it, a large reading, the pin bars, the frame-time graph, or a column of up to two small figures.
        /// It is drawn in the middle of its height as on a bar that runs across.</summary>
        public sealed record Block(double X, double Width, BarPart? Large, BarPart? Pins, BarPart? Graph, IReadOnlyList<BarPart> Small, BarPart? Button = null, double Top = 0, double Tall = Height)
        {
            /// <summary>Where the row it is drawn in begins; that is always as high as the bar.</summary>
            public double Row => Top + (Tall - Height) / 2;
        }

        public sealed record Placed(BarGroup Group, double X, double Width, IReadOnlyList<Block> Blocks, double Top = 0, double Tall = Height, bool Above = false)
        {
            /// <summary>Whether a block is the only one on its line below the name, where it has the whole width.</summary>
            public bool IsAlone(Block block) => Above && Blocks.Count(b => b.Top == block.Top) == 1;

            public Rect Area => new Rect(X, Top, Width, Tall);
        }

        public static double LabelWidth(BarPart p) => p.Label.Length == 0 ? 0 : Measure(p.Label, SmallSize) + 3;
        private static double SmallWidth(BarPart p) => LabelWidth(p) + Measure(p.Widest, SmallSize) + 2 + Measure(p.UnitSlot, SmallSize);

        private static readonly IReadOnlyList<BarPart> None = System.Array.Empty<BarPart>();

        /// <summary>What a group has, one thing after another, without their places.</summary>
        /// <param name="apart">Every reading in a place of its own, as the user put them; otherwise small figures stand two and two.</param>
        private static List<Block> Blocks(BarGroup group, bool apart = false)
        {
            var blocks = new List<Block>();
            if (group.Parts is [{ Kind: BarKind.Button } button])
            {
                blocks.Add(new Block(0, Measure(button.Value, LabelSize) + 2 * ButtonPad, null, null, null, None, button));
                return blocks;
            }
            for (int i = 0; i < group.Parts.Count; i++)
            {
                var p = group.Parts[i];
                if (p.Kind == BarKind.Pins) blocks.Add(new Block(0, 6 * PinWidth + 5 * PinGap, null, p, null, None));
                else if (p.Kind == BarKind.Large) blocks.Add(new Block(0, LabelWidth(p) + Measure(p.Widest, LargeSize) + 1 + Measure(p.UnitSlot, UnitSize), p, null, null, None));
                else
                {
                    // small figures share a column two at a time; the frame time's graph follows its column
                    var pair = new List<BarPart> { p };
                    if (!apart && i + 1 < group.Parts.Count && group.Parts[i + 1].Kind is BarKind.Small or BarKind.Graph) pair.Add(group.Parts[++i]);
                    blocks.Add(new Block(0, pair.Max(SmallWidth), null, null, null, pair));
                    if (pair.FirstOrDefault(s => s.Kind == BarKind.Graph) is { } graphed) blocks.Add(new Block(0, GraphWidth, null, null, graphed, None));
                }
            }
            return blocks;
        }

        /// <param name="rows">The rows the user put the groups in; null for a bar that arranges itself.</param>
        /// <param name="stands">The groups below each other, as at the left or right side of the screen; otherwise the bar runs across.</param>
        public static IReadOnlyList<Placed> Place(IReadOnlyList<BarGroup> groups, bool stands = false, IReadOnlyList<IReadOnlyList<StripBlock>>? rows = null, bool apart = false)
        {
            if (rows != null) return Arranged(groups, rows);
            if (stands) return Stand(groups);
            var placed = new List<Placed>();
            double x = 0;
            foreach (var group in groups)
            {
                var blocks = Blocks(group, apart);
                bool button = blocks is [{ Button: not null }];      // it says the group's name itself
                double at = x + GroupPad + (button ? -Gap : Measure(group.Name, NameSize));
                for (int i = 0; i < blocks.Count; i++)
                {
                    blocks[i] = blocks[i] with { X = at + Gap };
                    at += Gap + blocks[i].Width;
                }
                placed.Add(new Placed(group, x, at + GroupPad - x, blocks));
                x = at + GroupPad;
            }
            return placed;
        }

        /// <summary>On a standing bar: the size of a group's name, the height of its line, and the room above and below a group.</summary>
        public const double StandNameSize = 13, StandName = 18, StandPad = 4;

        private static IReadOnlyList<Placed> Stand(IReadOnlyList<BarGroup> groups)
        {
            var all = groups.Select(g => (Group: g, Blocks: Blocks(g))).ToList();
            double width = all.Select(g => System.Math.Max(Measure(g.Group.Name, StandNameSize), g.Blocks.Max(b => b.Width))).DefaultIfEmpty().Max() + 2 * GroupPad, y = 0;
            return all.Select(g =>
            {
                double top = y;
                y += StandPad + (g.Blocks is [{ Button: not null }] ? 0 : StandName);
                var blocks = g.Blocks.Select(b =>
                {
                    var at = b with { X = GroupPad, Top = y, Tall = TallOf(b) };
                    y += at.Tall;
                    return at;
                }).ToList();
                y += StandPad;
                return new Placed(g.Group, 0, width, blocks, top, y - top, Above: true);
            }).ToList();
        }

        /// <summary>Rows of groups. A group on one line has its name in front; one with more lines has it above them, as on a standing bar.</summary>
        private static IReadOnlyList<Placed> Arranged(IReadOnlyList<BarGroup> groups, IReadOnlyList<IReadOnlyList<StripBlock>> rows)
        {
            var all = new List<Placed>();
            double y = 0;
            foreach (var row in rows)
            {
                double x = 0;
                var own = new List<Placed>();
                foreach (var block in row)
                {
                    if (groups.FirstOrDefault(g => g.Name == block.Group) is not { } group) continue;
                    var lines = block.Lines.Select(ids => group.Parts.Where(p => ids.Contains(p.Id)).ToList()).Where(l => l.Count > 0).ToList();
                    Placed placed;
                    if (lines.Count < 2 || group.Parts is [{ Kind: BarKind.Button }])
                    {
                        var one = Place(new[] { group }, apart: block.Loose)[0];
                        placed = one with { X = x, Top = y, Blocks = one.Blocks.Select(b => b with { X = x + b.X, Top = y }).ToList() };
                    }
                    else
                    {
                        double top = y + StandPad + StandName, widest = Measure(group.Name, StandNameSize);
                        var blocks = new List<Block>();
                        foreach (var line in lines)
                        {
                            var made = Blocks(group with { Parts = line }, apart: true);
                            double tall = made.Max(TallOf), at = x + GroupPad;
                            foreach (var b in made) { blocks.Add(b with { X = at, Top = top, Tall = tall }); at += b.Width + Gap; }
                            widest = System.Math.Max(widest, at - Gap - x - GroupPad);
                            top += tall;
                        }
                        placed = new Placed(group, x, widest + 2 * GroupPad, blocks, y, top + StandPad - y, Above: true);
                    }
                    own.Add(placed);
                    x += placed.Width;
                }
                if (own.Count == 0) continue;
                double high = own.Max(p => p.Tall);
                all.AddRange(own.Select(p => p with { Tall = high }));
                y += high;
            }
            return all;
        }

        private static double TallOf(Block b) => b.Large != null ? 23 : b.Small.Count == 1 ? 14 : 26;

        /// <summary>The size of everything placed.</summary>
        public static Size Extent(IReadOnlyList<Placed> placed) => placed.Count == 0 ? new Size() : new Size(placed.Max(p => p.Area.Right), placed.Max(p => p.Area.Bottom));

        /// <summary>The window's design size for one of several bars. It has no top row, so it may be as narrow as its readings.</summary>
        public static Size WindowSize(IReadOnlyList<BarGroup> groups, bool stands, IReadOnlyList<IReadOnlyList<StripBlock>>? rows = null)
        {
            var size = Extent(Place(groups, stands, rows));
            return new Size(SidePadding + size.Width, DesignHeight - Height + size.Height);
        }

        /// <summary>The window's design size for the bar of a layout in one piece.</summary>
        public static Size WholeSize(IReadOnlyList<BarGroup> groups, IReadOnlyList<IReadOnlyList<StripBlock>>? rows)
        {
            var size = Extent(Place(groups, rows: rows));
            return new Size(System.Math.Max(MinWidth, SidePadding + size.Width), DesignHeight - Height + System.Math.Max(Height, size.Height));
        }

        /// <summary>The window's design width for these groups.</summary>
        public static double Width(IReadOnlyList<BarGroup> groups) => System.Math.Max(MinWidth, SidePadding + Extent(Place(groups)).Width);
    }
}
