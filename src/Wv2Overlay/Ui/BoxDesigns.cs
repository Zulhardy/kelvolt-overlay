using System;
using System.Linq;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The designs a reading can have, in the order the arrows step through them. The list is the same at every size, so a tile keeps its design when it is
    /// resized, and the same for every reading but for the designs that only one has, which come first.
    /// </summary>
    public static class BoxDesigns
    {
        private static readonly TileDesign[] Shared = Enum.GetValues<TileDesign>().Where(d => d <= TileDesign.BehindTheNumber).ToArray(), Checks = { TileDesign.Checks },
            Pins = Shared.Prepend(TileDesign.OriginalPins).ToArray(), Fan = Shared.Prepend(TileDesign.SpinningFan).ToArray(),
            Imbalance = new[] { TileDesign.Balance, TileDesign.Spread, TileDesign.Ribbon }.Concat(Shared).ToArray();

        /// <summary>The WireView checks are words, not a number, so they have a look of their own and nothing to choose.</summary>
        public static TileDesign[] Options(string id) => id switch { "pins" => Pins, "pinImbalance" => Imbalance, "gpuFan" => Fan, "checks" => Checks, _ => Shared };

        /// <summary>The design at this position in <see cref="Options"/>; the last one for a position past the end.</summary>
        public static TileDesign For(string id, int variant) => Options(id) is var options ? options[Math.Clamp(variant, 0, options.Length - 1)] : default;

        /// <summary>What a design is drawn as: a small tile has no room for a graph beside its words, so it has a sign in that place.</summary>
        /// <param name="span">The size the tile is laid out at.</param>
        public static TileDesign At(TileDesign design, int span) => span >= 6 ? design : Sign(design) ?? design;

        /// <summary>The sign that stands in for a graph; null for any other design.</summary>
        public static TileDesign? Sign(TileDesign design) => design switch
        {
            TileDesign.Flow => TileDesign.Arrow, TileDesign.WakesUp => TileDesign.Steps, TileDesign.LimitInSight => TileDesign.TrafficLight, _ => null,
        };

        /// <summary>What the menus call a design.</summary>
        public static string Name(TileDesign design) => design switch
        {
            TileDesign.LowNowHigh => "Lowest, now, highest", TileDesign.WakesUp => "Wakes up", TileDesign.LimitInSight => "Limit in sight", TileDesign.BehindTheNumber => "Behind the number",
            TileDesign.OriginalPins => "Six tiles", TileDesign.SpinningFan => "Spinning fans", TileDesign.TrafficLight => "Traffic light", _ => design.ToString(),
        };

        public static int Count(string id) => Options(id).Length;

        public static bool HasChoice(string id) => Count(id) > 1;

        /// <summary>True for the designs that draw a graph, which the overlay redraws many times a second so the line glides.</summary>
        public static bool ShowsGraph(TileDesign design) => design is >= TileDesign.Flow and <= TileDesign.BehindTheNumber or TileDesign.Ribbon;

        /// <summary>True for the design with spinning fans, which move between readings too.</summary>
        public static bool ShowsFans(TileDesign design) => design == TileDesign.SpinningFan;

        /// <summary>True for a design with a picture beside its words, which can change sides.</summary>
        public static bool HasPicture(TileDesign design) => design is not (TileDesign.Fill or TileDesign.Number or TileDesign.Outline or TileDesign.LowNowHigh or TileDesign.BehindTheNumber
            or TileDesign.OriginalPins or TileDesign.Checks or >= TileDesign.Arrow);
    }
}
