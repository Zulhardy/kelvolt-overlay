using System;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>The designs as they were numbered before the lists of 9, 16 and 10. Kept only so saved positions can still be read; nothing draws these.</summary>
    public enum OldDesign { Standard, Dial, Vu, HighLow, Graph, Gap, VuValue, DialPeak, VuPeak, DialGraph, VuGraph, GraphDial, HalfGraphRight, HalfGraphLeft, PinsBars, PinsColumns, PinsVolts, GraphVu, Headline, PinLines, PinBarsGraphRight, PinBarsGraphLeft, Solid, BarGraphRight, BarGraphLeft }

    /// <summary>The old design lists, frozen, and which new design each old one becomes.</summary>
    public static class LegacyDesigns
    {
        public static OldDesign[] Options(string id, int span)
        {
            int size = span >= ComponentCatalog.Columns ? 2 : span >= 6 ? 1 : 0;
            if (id == "ramClock" && size == 2)      // its speed never changes while the PC runs, so a plain number comes before the graphs
                return new[] { OldDesign.Solid, OldDesign.DialPeak, OldDesign.VuPeak, OldDesign.DialGraph, OldDesign.VuGraph, OldDesign.Graph, OldDesign.GraphDial, OldDesign.GraphVu, OldDesign.Dial, OldDesign.Vu, OldDesign.Headline, OldDesign.HalfGraphRight, OldDesign.HalfGraphLeft };
            var own = OwnOptions(id, size);
            if (size != 1) return own;
            var large = OwnOptions(id, 2);          // a medium box also offers every design a large box has, after its own so saved choices keep their place
            var all = own.Concat(large.Where(design => !own.Contains(design)));
            if (id != "pins") all = all.Concat(new[] { OldDesign.BarGraphRight, OldDesign.BarGraphLeft });   // the solid bar and graph at 25/75 (a large box's bar is already that narrow)
            return all.ToArray();
        }

        private static OldDesign[] OwnOptions(string id, int size)
        {
            if (id == "pins")
                return size == 2 ? new[] { OldDesign.Standard, OldDesign.PinsVolts, OldDesign.PinsColumns, OldDesign.PinsBars, OldDesign.PinLines, OldDesign.PinBarsGraphRight, OldDesign.PinBarsGraphLeft }
                    : size == 1 ? new[] { OldDesign.Standard, OldDesign.PinsColumns, OldDesign.PinBarsGraphRight, OldDesign.PinBarsGraphLeft }
                    : new[] { OldDesign.Standard, OldDesign.PinsBars };
            if (ComponentCatalog.IsClock(id))
                return size == 2 ? new[] { OldDesign.DialGraph, OldDesign.VuGraph, OldDesign.DialPeak, OldDesign.VuPeak, OldDesign.Graph, OldDesign.GraphDial, OldDesign.GraphVu, OldDesign.Dial, OldDesign.Vu, OldDesign.Headline, OldDesign.HalfGraphRight, OldDesign.HalfGraphLeft, OldDesign.Solid }
                    : size == 1 ? new[] { OldDesign.DialPeak, OldDesign.VuPeak, OldDesign.Graph, OldDesign.DialGraph, OldDesign.GraphDial, OldDesign.VuGraph, OldDesign.GraphVu }
                    : new[] { OldDesign.Dial, OldDesign.Vu };
            if (size == 2) return id == "gpuHotSpot"
                ? new[] { OldDesign.Graph, OldDesign.VuValue, OldDesign.HighLow, OldDesign.Gap, OldDesign.HalfGraphRight, OldDesign.HalfGraphLeft, OldDesign.Standard, OldDesign.VuGraph, OldDesign.GraphVu, OldDesign.Headline }
                : new[] { OldDesign.Graph, OldDesign.VuValue, OldDesign.HighLow, OldDesign.HalfGraphRight, OldDesign.HalfGraphLeft, OldDesign.Standard, OldDesign.VuGraph, OldDesign.GraphVu, OldDesign.Headline };
            if (size == 1) return id == "gpuHotSpot" ? new[] { OldDesign.HighLow, OldDesign.Gap, OldDesign.Graph, OldDesign.HalfGraphRight, OldDesign.HalfGraphLeft }
                : new[] { OldDesign.HighLow, OldDesign.Graph, OldDesign.HalfGraphRight, OldDesign.HalfGraphLeft };
            return new[] { OldDesign.Standard };
        }

        /// <summary>What a Medium box showing this becomes, and whether its halves change sides to keep the graph where it was.</summary>
        public static (BoxDesign Design, bool Swapped) MapMedium(OldDesign old) => old switch
        {
            OldDesign.HighLow or OldDesign.Gap => (BoxDesign.MFillHighLow, false),
            OldDesign.DialPeak => (BoxDesign.MLightsHighLow, false),
            OldDesign.VuPeak => (BoxDesign.MVuHighLow, false),
            OldDesign.Dial => (BoxDesign.MLightsWide, false),
            OldDesign.Vu or OldDesign.VuValue => (BoxDesign.MVuWide, false),
            OldDesign.DialGraph => (BoxDesign.MLightsGraph, false),
            OldDesign.GraphDial => (BoxDesign.MLightsGraph, true),
            OldDesign.VuGraph => (BoxDesign.MVuGraph, false),
            OldDesign.GraphVu => (BoxDesign.MVuGraph, true),
            OldDesign.HalfGraphRight or OldDesign.PinBarsGraphRight => (BoxDesign.MFillGraph, false),
            OldDesign.HalfGraphLeft or OldDesign.PinBarsGraphLeft => (BoxDesign.MFillGraph, true),
            OldDesign.BarGraphRight => (BoxDesign.MSolidGraph, false),
            OldDesign.BarGraphLeft => (BoxDesign.MSolidGraph, true),
            OldDesign.Graph or OldDesign.PinLines => (BoxDesign.MGraph, false),
            OldDesign.Headline => (BoxDesign.MNumber, false),
            _ => (BoxDesign.MFill, false),
        };

        /// <summary>What a Large box showing this becomes.</summary>
        public static BoxDesign MapLarge(OldDesign old) => old switch
        {
            OldDesign.Standard or OldDesign.Solid or OldDesign.PinsColumns or OldDesign.PinsBars => BoxDesign.LLevel,
            OldDesign.HighLow or OldDesign.Gap or OldDesign.PinsVolts => BoxDesign.LLowNowHigh,
            OldDesign.VuValue or OldDesign.Vu or OldDesign.VuPeak => BoxDesign.LPeakHold,
            OldDesign.Dial or OldDesign.DialPeak => BoxDesign.LRev,
            OldDesign.Headline => BoxDesign.LReadout,
            _ => BoxDesign.LGraphSpent,
        };

        /// <summary>The colour these boxes started with before they turned green; a saved style that still has it was never chosen.</summary>
        public static readonly System.Collections.Generic.IReadOnlyDictionary<string, string> OldColours =
            new System.Collections.Generic.Dictionary<string, string> { ["fps"] = "#FFCA28", ["fpsLow1"] = "#FFD54F", ["fpsLow01"] = "#FFE082", ["avgVoltage"] = "#D99A00" };

        /// <summary>What a Small box showing this becomes.</summary>
        public static BoxDesign MapSmall(OldDesign old) => old switch
        {
            OldDesign.Dial => BoxDesign.SLights,
            OldDesign.Vu => BoxDesign.SVu,
            _ => BoxDesign.SFill,
        };
    }
}
