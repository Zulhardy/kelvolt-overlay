using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>What a tile looks like. Every design fits every size.</summary>
    public enum TileDesign
    {
        Fill, Number, Outline, Segments, Thermometer, Marker, Headroom, Ring, Lights, Needle, LowNowHigh,
        Flow, WakesUp, LimitInSight, BehindTheNumber, OriginalPins, Balance, Spread, Ribbon, SpinningFan, Checks,
        Arrow, Steps, TrafficLight,      // what the first three graphs are in a small tile
        Peak, Average, Change, HistoryStrip, ColourTile,      // what any reading's past and limits can show
        Blocks, VoltGauge, Cable, SquareWave, FpsBars, FrameBars,      // pictures of one kind of reading
        SixBars, TwoPins, Connector,      // and of the six pins
    }

    /// <summary>Compact: name, number and a small picture. Tall: the picture below the number. Wide: the picture beside it.</summary>
    public enum TileShape { Compact, Tall, Wide }

    /// <summary>Where the words and the picture of a tile go, and the space it keeps at its edges.</summary>
    public readonly record struct TilePlace(TileShape Shape, double Pad, Rect Words, Rect Picture);

    /// <summary>Where the fans of a graphics card stand, how far below the middle of each its speed is written and how large, and the card they sit on, if any.</summary>
    public readonly record struct FanGroup(IReadOnlyList<Point> Centres, double Radius, double SpeedBelow, double SpeedSize, Rect? Card)
    {
        /// <summary>One fan as large as the area.</summary>
        public static FanGroup Alone(Rect r) => new(new[] { new Point(r.X + r.Width / 2, r.Y + r.Height / 2) }, Math.Min(r.Width, r.Height) / 2, 0, 0, null);
    }

    /// <summary>How a tile arranges itself in the size it has. Draws nothing.</summary>
    public static class TileLayout
    {
        /// <summary>Text smaller than this on the screen cannot be read, so it is left out instead.</summary>
        public const double LeastText = 10.5;

        /// <summary>Digits of <see cref="LeastText"/> are 7.4 high, so a lower tile shows only its background. A tile is that low for a moment while its overlay changes.</summary>
        public const double LeastHeight = 8;

        /// <summary>A tile lower than this has room for one line: the name and the number side by side, or the number alone.</summary>
        public const double OneLineBelow = 39;

        private const double WideFrom = 2.6;

        /// <summary>A higher tile has room for a picture under its number.</summary>
        public const double TallFrom = 112;

        /// <summary>A tile this much wider than high is a large one, in an overlay of any size.</summary>
        public static bool IsLarge(double w, double h) => w / h > 6.3;

        /// <summary>Whether the highest and lowest can stand beside the number: in any tile but a small one.</summary>
        public static bool HasRoomBeside(double w, double h) => w / h > 3 || ShowsHighLow(w, h);

        /// <summary>
        /// The size a tile is laid out in, and how much that is enlarged. A larger overlay shows the same tile, larger; a smaller one gives it less room.
        /// </summary>
        public static (double Width, double Height, double Zoom) Canvas(double actualWidth, double actualHeight, double scale) =>
            scale > 1 ? (actualWidth / scale, actualHeight / scale, scale) : (actualWidth, actualHeight, 1);

        /// <param name="swapped">The picture of a wide tile is on the left.</param>
        public static TilePlace Place(double w, double h, bool swapped)
        {
            double pad = Math.Clamp(Math.Min(w, h) * 0.1, 4, 14);
            if (w / h > WideFrom)
            {
                double words = w * (w > 420 ? 0.27 : 0.42), picture = w - words - pad * 3.2;
                return new TilePlace(TileShape.Wide, pad, Area(swapped ? w - pad - words : pad, pad * 0.4, words, h - pad * 0.8),
                    Area(swapped ? pad : words + pad * 2.2, pad, picture, h - pad * 2));
            }
            if (h > TallFrom)
                return new TilePlace(TileShape.Tall, pad, Area(pad, pad, w - pad * 2, h * 0.5 - pad), Area(pad, h * 0.54, w - pad * 2, h * 0.46 - pad));
            double strip = h >= 60 ? 14 : 6;
            return new TilePlace(TileShape.Compact, pad, Area(pad, pad * 0.4, w - pad * 2, h - strip - pad * 1.6), Area(pad, h - pad - strip, w - pad * 2, strip));
        }

        /// <summary>Whether this design has its picture beside the words in a tile of this size, so that they can change sides. The scales go there sooner.</summary>
        public static bool IsBeside(TileDesign design, double w, double h) => BoxDesigns.HasPicture(design) && w / h > (design == TileDesign.Balance ? 1.6 : WideFrom);

        private static Rect Area(double x, double y, double w, double h) => new Rect(x, y, Math.Max(0, w), Math.Max(0, h));

        /// <summary>Whether the highest and lowest have room under the number.</summary>
        public static bool ShowsHighLow(double w, double h) => w > 220 || h > TallFrom;

        /// <summary>The smallest fan, the least width of a picture of a graphics card, and the width of a speed of four digits for each unit of its size.</summary>
        private const double SmallestFan = 10, CardFrom = 230, FourDigits = 2.31;

        /// <summary>How many of a graphics card's fans a tile shows: all of them, or the fastest one.</summary>
        public static int FansShown(int fans, double w, double h) => Place(w, h, false) is { Shape: not TileShape.Compact } place && Fans(fans, place, h) != null ? fans : 1;

        /// <summary>Where this many fans go in a tile of this height that is not compact: on a card where the picture is wide enough. Null when they do not all fit with their speeds.</summary>
        public static FanGroup? Fans(int fans, TilePlace place, double h)
        {
            double edge = h < 100 ? 4 : place.Pad;      // in a row the fans need all the height there is
            var area = place.Shape == TileShape.Wide ? new Rect(place.Picture.X, edge, place.Picture.Width, Math.Max(0, h - edge * 2)) : place.Picture;
            return place.Shape == TileShape.Wide && area.Width >= CardFrom && OnCard(fans, area) is { } card ? card : InRows(fans, area);
        }

        private static FanGroup? OnCard(int fans, Rect area)
        {
            double tall = Math.Min(area.Height, area.Width * 0.36), body = tall - 5, speeds = fans > 1 ? Math.Clamp(body * 0.22, 13, 20) : 0;
            double most = (area.Width - 26) / fans, radius = Math.Min((body - speeds - 8) / 2, most / 2 - 3), step = Math.Min(most, radius * 2 + Math.Max(30, radius * 0.8));
            if (radius < SmallestFan || fans > 1 && step < FourDigits * LeastText + 4) return null;
            double wide = fans * step + 16, x = area.X + (area.Width - wide - 7) / 2 + 7, y = area.Y + (area.Height - tall) / 2;
            return new FanGroup(Enumerable.Range(0, fans).Select(i => new Point(x + 8 + (i + 0.5) * step, y + 4 + radius)).ToArray(), radius,
                radius + 4 + speeds * 0.42, Math.Clamp(Math.Min(speeds * 0.8, (step - 4) / FourDigits), LeastText, 15), new Rect(x, y, wide, body));
        }

        private static FanGroup? InRows(int fans, Rect area)
        {
            if (fans == 1) return Math.Min(area.Width, area.Height) / 2 >= SmallestFan ? FanGroup.Alone(area) : null;
            const double speeds = 15, need = FourDigits * LeastText + 4;
            var (columns, rows, radius) = (0, 0, 0.0);
            for (int c = 1; c <= fans; c++)
            {
                int r = (fans + c - 1) / c;
                double fits = Math.Min(area.Width / c / 2 - 2, (area.Height / r - speeds) / 2);
                if (columns == 0 || fits > radius + 0.5) (columns, rows, radius) = (c, r, fits);
            }
            if (radius < SmallestFan || area.Width / columns < need) return null;
            double across = Math.Min(area.Width / columns, radius * 2 + Math.Max(16, need - radius * 2)), down = Math.Min(area.Height / rows, radius * 2 + speeds + 4);
            Point At(int i)
            {
                int row = i / columns, inRow = row == rows - 1 ? fans - row * columns : columns;
                return new Point(area.X + area.Width / 2 + (i % columns - (inRow - 1) / 2.0) * across, area.Y + area.Height / 2 + (row - (rows - 1) / 2.0) * down - 7);
            }
            return new FanGroup(Enumerable.Range(0, fans).Select(At).ToArray(), radius, radius + 8, Math.Clamp(Math.Min(radius * 0.55, (across - 4) / FourDigits), LeastText, 15), null);
        }

        /// <summary>The space around the six pins, and the least width and height one of them needs for its name above its number.</summary>
        public const double PinEdge = 4;
        private const double PinWidth = 24, PinHeight = 24;

        /// <summary>The width of a pin's part for each unit of its height that suits a name above a number.</summary>
        public const double PinShape = 1.05;

        /// <summary>
        /// Whether a tile shows all six pins; if not, it shows the highest one. The same for every design. In Freeform, where a tile can get much smaller, it changes sooner;
        /// there the size is that of the tile with its margin (<see cref="WithMargin"/>).
        /// </summary>
        public static bool SixPins(double w, double h, bool free) => free ? !(w < 100 || h < 50 || w < 165 && h < 115) : PinGrids(w, h).Any();

        /// <summary>
        /// The least a Medium tile is painted at in the smallest overlay. From here on a Medium or Large tile shows what its design is called: all six pins, and graphs in place of signs.
        /// </summary>
        private const double MediumWidth = 102, MediumHeight = 23;
        public static bool HoldsDesign(double w, double h, int span) => span >= 6 && w >= MediumWidth && h >= MediumHeight;

        /// <summary>The size of a tile in the layout, from what is painted of it: with the margin of BoxTemplates.xaml, which shrinks with a smaller overlay.</summary>
        public static (double Width, double Height) WithMargin(double w, double h, double scale)
        {
            double shrunk = Math.Min(scale, 1);
            return ((w + 6 * shrunk) / FreeLayout.DrawnX, h + 8 * shrunk);
        }

        /// <summary>The columns and rows in which the pins get the most room.</summary>
        /// <param name="shape">The width for each unit of height that a pin's part should have.</param>
        public static (int Columns, int Rows) PinGrid(double w, double h, double shape = PinShape) => PinGrids(w, h, shape)[0];

        /// <summary>Every way to lay out the pins that gives each its name and number, the one with the most room first.</summary>
        public static IReadOnlyList<(int Columns, int Rows)> PinGrids(double w, double h, double shape) => PinGrids(w, h).DefaultIfEmpty((Columns: 6, Rows: 1))
            .OrderByDescending(g => Math.Min((w - PinEdge * 2) / g.Columns / shape, (h - PinEdge * 2) / g.Rows)).ToArray();

        private static IEnumerable<(int Columns, int Rows)> PinGrids(double w, double h) => new[] { (Columns: 6, Rows: 1), (Columns: 3, Rows: 2), (Columns: 2, Rows: 3) }
            .Where(g => (w - PinEdge * 2) / g.Columns >= PinWidth && (h - PinEdge * 2) / g.Rows >= PinHeight);
    }
}
