using System;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The designs a reading can have, in the order the arrows step through them. The list is the same at every size, so a tile keeps its design when it is
    /// resized. A reading is offered only the designs its data gives something to show.
    /// </summary>
    public static class BoxDesigns
    {
        private static readonly TileDesign[] Before = { TileDesign.Fill, TileDesign.Number, TileDesign.Outline, TileDesign.Segments },
            After = { TileDesign.Marker, TileDesign.Headroom, TileDesign.Ring, TileDesign.Lights, TileDesign.Needle, TileDesign.LowNowHigh,
                TileDesign.Flow, TileDesign.WakesUp, TileDesign.LimitInSight, TileDesign.BehindTheNumber },
            Five = { TileDesign.Peak, TileDesign.Average, TileDesign.Change, TileDesign.HistoryStrip, TileDesign.ColourTile };

        private static TileDesign[] List(params TileDesign[] last) => Before.Concat(After).Concat(Five).Concat(last).ToArray();

        private static readonly TileDesign[] Temperature = Before.Append(TileDesign.Thermometer).Concat(After).Concat(Five).ToArray(), Plain = List(),
            Filled = List(TileDesign.Blocks), Volts = List(TileDesign.VoltGauge), Current = List(TileDesign.Cable), Clock = List(TileDesign.SquareWave),
            Frames = List(TileDesign.FpsBars), FrameTimes = List(TileDesign.FrameBars), Checks = { TileDesign.Checks },
            RamClock = { TileDesign.Number, TileDesign.SquareWave, TileDesign.ColourTile },      // the value never changes, so what shows movement says nothing
            Pins = Plain.Prepend(TileDesign.OriginalPins).ToArray(), Fan = Plain.Prepend(TileDesign.SpinningFan).ToArray(),
            Imbalance = new[] { TileDesign.Balance, TileDesign.Spread, TileDesign.Ribbon }.Concat(Before).Concat(After)
                .Concat(new[] { TileDesign.SixBars, TileDesign.TwoPins, TileDesign.Connector }).ToArray();

        /// <summary>The WireView checks are words, not a number, so they have a look of their own and nothing to choose.</summary>
        public static TileDesign[] Options(string id) => id switch
        {
            "gpuLoad" or "cpuLoad" or "vramUsed" or "ramUsed" => Filled,
            "avgVoltage" => Volts,
            "totalCurrent" or "pinMax" or "totalPower" or "gpuPower" => Current,
            "gpuCoreClock" or "gpuMemoryClock" or "cpuClock" => Clock,
            "fps" or "fpsLow1" or "fpsLow01" => Frames,
            "frameTime" => FrameTimes,
            "ramClock" => RamClock,
            "pins" => Pins,
            "pinImbalance" => Imbalance,
            "gpuFan" or "wvFan" => Fan,
            "checks" => Checks,
            _ => BoxStyles.IsTemperature(id) ? Temperature : Plain,
        };

        /// <summary>The design itself when the reading has it, else the one that takes its place.</summary>
        public static TileDesign Offered(string id, TileDesign design)
        {
            var options = Options(id);
            if (options.Contains(design)) return design;
            if (design != TileDesign.Thermometer || id is "ramClock" or "checks") return options[0];
            return id switch { "pinImbalance" => TileDesign.SixBars, "pins" or "gpuFan" or "wvFan" => TileDesign.Fill, _ => options[^1] };
        }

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
            TileDesign.OriginalPins => "Six tiles", TileDesign.SpinningFan => "Spinning fans", TileDesign.TrafficLight => "Traffic light",
            TileDesign.Average => "Against average", TileDesign.HistoryStrip => "History strip", TileDesign.ColourTile => "Colour tile", TileDesign.VoltGauge => "12 V gauge",
            TileDesign.SquareWave => "Square wave", TileDesign.FpsBars => "FPS bars", TileDesign.FrameBars => "Frame bars", TileDesign.SixBars => "Six bars",
            TileDesign.TwoPins => "Two pins", _ => design.ToString(),
        };

        public static int Count(string id) => Options(id).Length;

        public static bool HasChoice(string id) => Count(id) > 1;

        /// <summary>True for the designs that draw a graph, which the overlay redraws many times a second so the line glides.</summary>
        public static bool ShowsGraph(TileDesign design) => design is >= TileDesign.Flow and <= TileDesign.BehindTheNumber or TileDesign.Ribbon;

        /// <summary>True for the cable and the square wave, which run while graphs flow.</summary>
        public static bool Flows(TileDesign design) => design is TileDesign.Cable or TileDesign.SquareWave;

        /// <summary>True for the design with spinning fans, which move between readings too.</summary>
        public static bool ShowsFans(TileDesign design) => design == TileDesign.SpinningFan;

        /// <summary>True for a design with a picture beside its words, which can change sides.</summary>
        public static bool HasPicture(TileDesign design) => design is not (TileDesign.Fill or TileDesign.Number or TileDesign.Outline or TileDesign.LowNowHigh or TileDesign.BehindTheNumber
            or TileDesign.OriginalPins or TileDesign.Checks or TileDesign.Arrow or TileDesign.Steps or TileDesign.TrafficLight
            or TileDesign.ColourTile or TileDesign.SixBars);
    }
}
