using System;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>How a Custom box is drawn. Standard is the fill-bar box (or the six tall pin boxes).</summary>
    public enum BoxDesign { Standard, Dial, Vu, HighLow, Graph, Gap, VuValue, DialPeak, VuPeak, DialGraph, VuGraph, GraphDial, HalfGraphRight, HalfGraphLeft, PinsBars, PinsColumns, PinsVolts, GraphVu, Headline, PinLines, PinBarsGraphRight, PinBarsGraphLeft, Solid, BarGraphRight, BarGraphLeft,
        SFill, SLights, SVu, SGauge, SRing, SMonitor, STrace, SNeedle, SPlain }

    /// <summary>The box width picks a pair of designs (S under 6 columns, M 6 to 11, L 12); the switch button picks one of the pair.</summary>
    public static class BoxDesigns
    {
        /// <summary>
        /// The designs a box's size offers, in the order the switch button cycles through them. Medium boxes also offer a graph beside the reading, on the
        /// right and then on the left (for an overlay at the right of the screen); medium clocks offer it beside the dial and then beside the VU meter.
        /// A Large box keeps its own designs first and then offers every medium and small design too, drawn across the full width. New designs go last so
        /// saved choices keep their place.
        /// </summary>
        public static BoxDesign[] Options(string id, int span)
        {
            int size = span >= ComponentCatalog.Columns ? 2 : span >= 6 ? 1 : 0;
            if (id == "ramClock" && size == 2)      // its speed never changes while the PC runs, so a plain number comes before the graphs
                return new[] { BoxDesign.Solid, BoxDesign.DialPeak, BoxDesign.VuPeak, BoxDesign.DialGraph, BoxDesign.VuGraph, BoxDesign.Graph, BoxDesign.GraphDial, BoxDesign.GraphVu, BoxDesign.Dial, BoxDesign.Vu, BoxDesign.Headline, BoxDesign.HalfGraphRight, BoxDesign.HalfGraphLeft };
            var own = OwnOptions(id, size);
            if (size != 1) return own;
            var large = OwnOptions(id, 2);          // a medium box also offers every design a large box has, after its own so saved choices keep their place
            var all = own.Concat(large.Where(design => !own.Contains(design)));
            if (id != "pins") all = all.Concat(new[] { BoxDesign.BarGraphRight, BoxDesign.BarGraphLeft });   // the solid bar and graph at 25/75 (a large box's bar is already that narrow)
            return all.ToArray();
        }

        /// <summary>A Small box of every reading offers the same nine.</summary>
        private static readonly BoxDesign[] Small = { BoxDesign.SFill, BoxDesign.SLights, BoxDesign.SVu, BoxDesign.SGauge, BoxDesign.SRing, BoxDesign.SMonitor, BoxDesign.STrace, BoxDesign.SNeedle, BoxDesign.SPlain };

        private static BoxDesign[] OwnOptions(string id, int size)
        {
            if (size == 0) return Small;
            if (id == "pins")
                return size == 2 ? new[] { BoxDesign.Standard, BoxDesign.PinsVolts, BoxDesign.PinsColumns, BoxDesign.PinsBars, BoxDesign.PinLines, BoxDesign.PinBarsGraphRight, BoxDesign.PinBarsGraphLeft }
                    : new[] { BoxDesign.Standard, BoxDesign.PinsColumns, BoxDesign.PinBarsGraphRight, BoxDesign.PinBarsGraphLeft };
            if (ComponentCatalog.IsClock(id))
                return size == 2 ? new[] { BoxDesign.DialGraph, BoxDesign.VuGraph, BoxDesign.DialPeak, BoxDesign.VuPeak, BoxDesign.Graph, BoxDesign.GraphDial, BoxDesign.GraphVu, BoxDesign.Dial, BoxDesign.Vu, BoxDesign.Headline, BoxDesign.HalfGraphRight, BoxDesign.HalfGraphLeft, BoxDesign.Solid }
                    : new[] { BoxDesign.DialPeak, BoxDesign.VuPeak, BoxDesign.Graph, BoxDesign.DialGraph, BoxDesign.GraphDial, BoxDesign.VuGraph, BoxDesign.GraphVu };
            if (size == 2) return id == "gpuHotSpot"
                ? new[] { BoxDesign.Graph, BoxDesign.VuValue, BoxDesign.HighLow, BoxDesign.Gap, BoxDesign.HalfGraphRight, BoxDesign.HalfGraphLeft, BoxDesign.Standard, BoxDesign.VuGraph, BoxDesign.GraphVu, BoxDesign.Headline }
                : new[] { BoxDesign.Graph, BoxDesign.VuValue, BoxDesign.HighLow, BoxDesign.HalfGraphRight, BoxDesign.HalfGraphLeft, BoxDesign.Standard, BoxDesign.VuGraph, BoxDesign.GraphVu, BoxDesign.Headline };
            return id == "gpuHotSpot" ? new[] { BoxDesign.HighLow, BoxDesign.Gap, BoxDesign.Graph, BoxDesign.HalfGraphRight, BoxDesign.HalfGraphLeft }
                : new[] { BoxDesign.HighLow, BoxDesign.Graph, BoxDesign.HalfGraphRight, BoxDesign.HalfGraphLeft };
        }

        public static BoxDesign For(string id, int span, bool alternate) => For(id, span, alternate ? 1 : 0);

        /// <summary>The design at this position in <see cref="Options"/>; a position the size does not have falls back to its last design.</summary>
        public static BoxDesign For(string id, int span, int variant)
        {
            var options = Options(id, span);
            return options[Math.Max(0, Math.Min(variant, options.Length - 1))];
        }

        /// <summary>True for the designs that draw a graph, which the overlay redraws many times a second so the line glides.</summary>
        public static bool ShowsGraph(BoxDesign design) => design is BoxDesign.Graph or BoxDesign.DialGraph or BoxDesign.VuGraph or BoxDesign.GraphDial
            or BoxDesign.GraphVu or BoxDesign.HalfGraphRight or BoxDesign.HalfGraphLeft or BoxDesign.PinLines or BoxDesign.PinBarsGraphRight or BoxDesign.PinBarsGraphLeft or BoxDesign.BarGraphRight or BoxDesign.BarGraphLeft;

        /// <summary>True for the nine designs of a Small box.</summary>
        public static bool IsSmall(BoxDesign design) => design is >= BoxDesign.SFill and <= BoxDesign.SPlain;

        public static int Count(string id, int span) => Options(id, span).Length;

        public static bool HasChoice(string id, int span) => Options(id, span).Length > 1;

        /// <summary>True for the designs painted by <see cref="BoxArt"/>; the others have their own XAML templates.</summary>
        public static bool UsesBoxArt(BoxDesign design) => design != BoxDesign.Standard && design != BoxDesign.Dial && design != BoxDesign.Vu;
    }
}
