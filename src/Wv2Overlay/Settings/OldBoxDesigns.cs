using System;
using System.Linq;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>The designs up to version 1.11, which had a list of their own for each size. Kept only so saved positions and names can still be read; nothing draws these.</summary>
    public enum BoxDesign { SFill, SLights, SVu, SGauge, SRing, SMonitor, STrace, SNeedle, SPlain,
        MFill, MFillHighLow, MLightsHighLow, MVuHighLow, MGaugeHighLow, MRingHighLow, MNeedleHighLow, MMonitorGraph, MFillGraph, MSolidGraph, MLightsGraph, MVuGraph, MGraph, MNumber, MLightsWide, MVuWide,
        LLevel, LRev, LPeakHold, LGauge, LRings, LTuner, LReadout, LColumns, LGraphSpent, LLowNowHigh,
        PinTiles,
        SFan, MFan, LFan }

    /// <summary>Those lists, frozen, and which design each of them becomes.</summary>
    public static class OldBoxDesigns
    {
        private static BoxDesign[] From(BoxDesign first, BoxDesign last) => Enum.GetValues<BoxDesign>().Where(d => d >= first && d <= last).ToArray();

        private static readonly BoxDesign[] Small = From(BoxDesign.SFill, BoxDesign.SPlain), Medium = From(BoxDesign.MFill, BoxDesign.MVuWide),
            Large = From(BoxDesign.LLevel, BoxDesign.LLowNowHigh), Checks = { BoxDesign.SPlain },
            SmallFan = Small.Where(d => d != BoxDesign.SGauge).Prepend(BoxDesign.SFan).ToArray(),
            MediumFan = Medium.Where(d => d != BoxDesign.MGaugeHighLow).Prepend(BoxDesign.MFan).ToArray(),
            LargeFan = Large.Where(d => d is not (BoxDesign.LGauge or BoxDesign.LRings)).Prepend(BoxDesign.LFan).ToArray(),
            MediumPins = Medium.Prepend(BoxDesign.PinTiles).ToArray(), LargePins = Large.Prepend(BoxDesign.PinTiles).ToArray();

        /// <summary>The designs a tile of this width in columns offered, in order.</summary>
        public static BoxDesign[] Options(string id, int span) => id == "checks" ? Checks
            : id == "gpuFan" ? (span >= ComponentCatalog.Columns ? LargeFan : span >= 6 ? MediumFan : SmallFan)
            : span >= ComponentCatalog.Columns ? (id == "pins" ? LargePins : Large) : span >= 6 ? (id == "pins" ? MediumPins : Medium) : Small;

        /// <summary>The design at this position; the last one where the list is shorter.</summary>
        public static BoxDesign For(string id, int span, int position) => Options(id, span) is var options ? options[Math.Clamp(position, 0, options.Length - 1)] : default;

        /// <summary>The designs that had two halves, which could change sides.</summary>
        public static bool CouldSwap(BoxDesign old) => old is >= BoxDesign.MFillHighLow and <= BoxDesign.MVuGraph;

        public static TileDesign Map(BoxDesign old) => old switch
        {
            BoxDesign.SLights or BoxDesign.MLightsHighLow or BoxDesign.MLightsWide => TileDesign.Lights,
            BoxDesign.SVu or BoxDesign.MVuHighLow or BoxDesign.MVuWide or BoxDesign.LRev or BoxDesign.LPeakHold => TileDesign.Segments,
            BoxDesign.SGauge or BoxDesign.SMonitor or BoxDesign.MGaugeHighLow or BoxDesign.LLevel or BoxDesign.LGauge => TileDesign.Thermometer,
            BoxDesign.SRing or BoxDesign.MRingHighLow or BoxDesign.LRings => TileDesign.Ring,
            BoxDesign.SNeedle or BoxDesign.MNeedleHighLow => TileDesign.Needle,
            BoxDesign.LTuner => TileDesign.Marker,
            BoxDesign.SPlain => TileDesign.Number,
            BoxDesign.MNumber => TileDesign.BehindTheNumber,
            BoxDesign.LLowNowHigh => TileDesign.LowNowHigh,
            BoxDesign.STrace or BoxDesign.MMonitorGraph or BoxDesign.MFillGraph or BoxDesign.MSolidGraph or BoxDesign.MLightsGraph or BoxDesign.MVuGraph or BoxDesign.MGraph
                or BoxDesign.LReadout or BoxDesign.LColumns or BoxDesign.LGraphSpent => TileDesign.Flow,
            BoxDesign.PinTiles => TileDesign.OriginalPins,
            BoxDesign.SFan or BoxDesign.MFan or BoxDesign.LFan => TileDesign.SpinningFan,
            _ => TileDesign.Fill,
        };

        /// <summary>What the design of this name became; null for a name that was never one.</summary>
        public static TileDesign? Named(string? name) => Enum.TryParse(name, out BoxDesign old) && Enum.IsDefined(old) && old.ToString() == name ? Map(old) : null;
    }
}
