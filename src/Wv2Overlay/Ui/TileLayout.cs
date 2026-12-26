using System;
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
    }
}
