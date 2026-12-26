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
    }

    /// <summary>Compact: name, number and a small picture. Tall: the picture below the number. Wide: the picture beside it.</summary>
    public enum TileShape { Compact, Tall, Wide }

    /// <summary>Where the words and the picture of a tile go, and the space it keeps at its edges.</summary>
    public readonly record struct TilePlace(TileShape Shape, double Pad, Rect Words, Rect Picture);

    /// <summary>How a tile arranges itself in the size it has. Draws nothing.</summary>
    public static class TileLayout
    {
        /// <summary>Text smaller than this on the screen cannot be read, so it is left out instead.</summary>
        public const double LeastText = 10.5;

        /// <summary>A tile lower than this has room for one line: the name and the number side by side, or the number alone.</summary>
        public const double OneLineBelow = 39;

        private const double WideFrom = 2.6, TallFrom = 112;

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

        private static Rect Area(double x, double y, double w, double h) => new Rect(x, y, Math.Max(0, w), Math.Max(0, h));

        /// <summary>Whether the highest and lowest have room under the number.</summary>
        public static bool ShowsHighLow(double w, double h) => w > 220 || h > TallFrom;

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
