using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>How a Custom box is drawn. Standard is the fill-bar box (or the six tall pin boxes).</summary>
    public enum BoxDesign { Standard, Dial, Vu, HighLow, Graph, Gap, VuValue, DialPeak, VuPeak, DialGraph, VuGraph, PinsBars, PinsColumns, PinsVolts }

    /// <summary>The box width picks a pair of designs (S under 6 columns, M 6 to 11, L 12); the switch button picks one of the pair.</summary>
    public static class BoxDesigns
    {
        private static (BoxDesign Default, BoxDesign Other) Pair(string id, int span)
        {
            int size = span >= ComponentCatalog.Columns ? 2 : span >= 6 ? 1 : 0;
            if (id == "pins")
                return (BoxDesign.Standard, size == 2 ? BoxDesign.PinsVolts : size == 1 ? BoxDesign.PinsColumns : BoxDesign.PinsBars);
            if (ComponentCatalog.IsClock(id))
                return size == 2 ? (BoxDesign.DialGraph, BoxDesign.VuGraph) : size == 1 ? (BoxDesign.DialPeak, BoxDesign.VuPeak) : (BoxDesign.Dial, BoxDesign.Vu);
            if (size == 2) return (BoxDesign.Graph, BoxDesign.VuValue);
            if (size == 1) return (BoxDesign.HighLow, id == "gpuHotSpot" ? BoxDesign.Gap : BoxDesign.Graph);
            return (BoxDesign.Standard, BoxDesign.Standard);
        }

        public static BoxDesign For(string id, int span, bool alternate) => alternate ? Pair(id, span).Other : Pair(id, span).Default;

        public static bool HasChoice(string id, int span) { var p = Pair(id, span); return p.Default != p.Other; }

        /// <summary>True for the designs painted by <see cref="BoxArt"/>; the others have their own XAML templates.</summary>
        public static bool UsesBoxArt(BoxDesign design) => design != BoxDesign.Standard && design != BoxDesign.Dial && design != BoxDesign.Vu;
    }
}
