using System;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>How a Custom box is drawn: the nine designs of a Small box, the sixteen of a Medium one, the ten of a Large one, the pin tiles, and the spinning fans of the GPU Fan.</summary>
    public enum BoxDesign { SFill, SLights, SVu, SGauge, SRing, SMonitor, STrace, SNeedle, SPlain,
        MFill, MFillHighLow, MLightsHighLow, MVuHighLow, MGaugeHighLow, MRingHighLow, MNeedleHighLow, MMonitorGraph, MFillGraph, MSolidGraph, MLightsGraph, MVuGraph, MGraph, MNumber, MLightsWide, MVuWide,
        LLevel, LRev, LPeakHold, LGauge, LRings, LTuner, LReadout, LColumns, LGraphSpent, LLowNowHigh,
        PinTiles,
        SFan, MFan, LFan }

    /// <summary>The box width picks a list of designs (S under 6 columns, M 6 to 11, L 12); the arrows step through it.</summary>
    public static class BoxDesigns
    {
        private static BoxDesign[] From(BoxDesign first, BoxDesign last) => Enum.GetValues<BoxDesign>().Where(d => d >= first && d <= last).ToArray();

        private static readonly BoxDesign[] Small = From(BoxDesign.SFill, BoxDesign.SPlain), Medium = From(BoxDesign.MFill, BoxDesign.MVuWide),
            Large = From(BoxDesign.LLevel, BoxDesign.LLowNowHigh), Checks = { BoxDesign.SPlain },
            SmallFan = Small.Where(d => d != BoxDesign.SGauge).Prepend(BoxDesign.SFan).ToArray(),
            MediumFan = Medium.Where(d => d != BoxDesign.MGaugeHighLow).Prepend(BoxDesign.MFan).ToArray(),
            LargeFan = Large.Where(d => d is not (BoxDesign.LGauge or BoxDesign.LRings)).Prepend(BoxDesign.LFan).ToArray(),
            MediumPins = Medium.Prepend(BoxDesign.PinTiles).ToArray(), LargePins = Large.Prepend(BoxDesign.PinTiles).ToArray();

        /// <summary>
        /// The designs a box of this size offers, the same for every reading, in the order the arrows step through them. The WireView checks are words, not a
        /// number, so they have a look of their own and nothing to choose. Medium and Large Pins start with a tile for each pin.
        /// GPU Fan starts with spinning fans. They stand in for the gauges, which look like thermometers; Large leaves out the four rings too, which look like four fans.
        /// </summary>
        public static BoxDesign[] Options(string id, int span) => id == "checks" ? Checks
            : id == "gpuFan" ? (span >= ComponentCatalog.Columns ? LargeFan : span >= 6 ? MediumFan : SmallFan)
            : span >= ComponentCatalog.Columns ? (id == "pins" ? LargePins : Large) : span >= 6 ? (id == "pins" ? MediumPins : Medium) : Small;

        /// <summary>True for the Medium designs made of two halves, which can change sides.</summary>
        public static bool CanSwap(BoxDesign design) => design is >= BoxDesign.MFillHighLow and <= BoxDesign.MVuGraph;

        public static BoxDesign For(string id, int span, bool alternate) => For(id, span, alternate ? 1 : 0);

        /// <summary>The design at this position in <see cref="Options"/>; a position the size does not have falls back to its last design.</summary>
        public static BoxDesign For(string id, int span, int variant)
        {
            var options = Options(id, span);
            return options[Math.Max(0, Math.Min(variant, options.Length - 1))];
        }

        /// <summary>True for the designs that draw a graph, which the overlay redraws many times a second so the line glides.</summary>
        public static bool ShowsGraph(BoxDesign design) => design is BoxDesign.MMonitorGraph or BoxDesign.MFillGraph or BoxDesign.MSolidGraph
            or BoxDesign.MLightsGraph or BoxDesign.MVuGraph or BoxDesign.MGraph or BoxDesign.LReadout or BoxDesign.LGraphSpent;

        /// <summary>True for the designs with spinning fans, which move between readings too.</summary>
        public static bool ShowsFans(BoxDesign design) => design is BoxDesign.SFan or BoxDesign.MFan or BoxDesign.LFan;

        /// <summary>True for the designs of a Small box.</summary>
        public static bool IsSmall(BoxDesign design) => design <= BoxDesign.SPlain || design == BoxDesign.SFan;

        public static int Count(string id, int span) => Options(id, span).Length;

        public static bool HasChoice(string id, int span) => Options(id, span).Length > 1;
    }
}
