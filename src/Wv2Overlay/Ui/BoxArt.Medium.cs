using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {
        /// <summary>The Small design on one side of each two-half design; the other side is the highest and lowest, or a graph.</summary>
        private static BoxDesign SideOf(BoxDesign design) => design switch
        {
            BoxDesign.MLightsHighLow or BoxDesign.MLightsGraph => BoxDesign.SLights,
            BoxDesign.MVuHighLow or BoxDesign.MVuGraph => BoxDesign.SVu,
            BoxDesign.MGaugeHighLow => BoxDesign.SGauge,
            BoxDesign.MRingHighLow => BoxDesign.SRing,
            BoxDesign.MNeedleHighLow => BoxDesign.SNeedle,
            BoxDesign.MMonitorGraph => BoxDesign.SMonitor,
            _ => BoxDesign.SFill,
        };

        /// <summary>The narrowest canvas a graph can be read in; a box with less for it shows the reading alone.</summary>
        private const double GraphRoom = 90;

        /// <summary>The sixteen designs of a Medium box.</summary>
        private void PaintMedium(DrawingContext dc, double width)
        {
            var tile = Box!.Tile;
            switch (Design)
            {
                case BoxDesign.MFill: PaintPanel(BoxDesign.SFill, 0, width, width); break;
                case BoxDesign.MLightsWide: PaintPanel(BoxDesign.SLights, 0, width, width); break;
                case BoxDesign.MVuWide: PaintPanel(BoxDesign.SVu, 0, width, width); break;
                case BoxDesign.MGraph:
                    if (tile?.Trend is { } graphed)
                    {
                        Graph(dc, Title(tile), graphed, 0, width, 0);
                        PinNames(dc, width - 44, 34, width - 60, rightAligned: true);
                    }
                    else PinLines(dc, width, 0, 0, width);
                    break;
                case BoxDesign.MNumber:
                    if (tile?.Trend is { } big)
                    {
                        Headline(dc, tile, big, width, 0);
                        PinNames(dc, width / 2, 31, width - 16);
                    }
                    else PaintPanel(BoxDesign.SPlain, 0, width, width);
                    break;
                case BoxDesign.MSolidGraph: SolidAndGraph(dc, width); break;
                default:
                {
                    double half = width / 2, side = Swapped ? width - half : 0, other = Swapped ? 0 : half;
                    if (half < GraphRoom && BoxDesigns.ShowsGraph(Design))
                    {
                        PaintPanel(SideOf(Design), 0, width, width);
                        break;
                    }
                    PaintPanel(SideOf(Design), side, half, width);
                    if (BoxDesigns.ShowsGraph(Design)) SideGraph(dc, other, half);
                    else HighestAndLowest(dc, other + half / 2, half);
                    break;
                }
            }
        }

        /// <summary>The last minute beside a reading that already shows its value.</summary>
        private void SideGraph(DrawingContext dc, double left, double width)
        {
            if (Box!.Tile?.Trend is { } trend) Graph(dc, "", trend, left, width, 0, compact: true);
            else if (Box.Tile == null) PinLines(dc, width, 0, left, width);
        }

        /// <summary>Which graph extras a tile shows as it is now: the limit lines, and the stats strip with the status timeline, which need a wide graph.</summary>
        public static (bool Lines, bool StripAndTimeline) ExtrasOf(CustomItemViewModel tile)
        {
            if (!BoxStyles.HasGraph(tile.Id)) return (false, false);
            if (tile.Design == BoxDesign.LGraphSpent) return (true, true);
            if (tile.Design != BoxDesign.MSolidGraph) return (false, false);
            bool stretched = tile.Free is { Height: > 0 } box && CanvasHeight * box.Width / box.Height * 0.75 >= CompactBelow;      // only a Freeform tile gets that wide
            return (true, stretched);
        }

        /// <summary>The solid fill bar, a quarter wide, beside a graph with the graph extras; the pins keep their six bars.</summary>
        private void SolidAndGraph(DrawingContext dc, double width)
        {
            var t = Box!.Tile;
            double panel = t == null ? width / 2 : Math.Min(width / 2, Math.Max(70, width / 4)), graph = width - panel;
            if (graph < GraphRoom) { panel = width; graph = 0; }
            double side = Swapped ? graph : 0, other = Swapped ? 0 : panel;
            if (t == null)
            {
                dc.PushTransform(new TranslateTransform(side, 0));
                PinsBars(dc, panel, 0);
                dc.Pop();
                if (graph > 0) PinLines(dc, width, 0, other, graph);
                return;
            }
            Half(dc, t, panel, 0, side);
            if (graph <= 0 || t.Trend is not { } trend) return;
            var extras = BoxStyles.HasGraph(Box.Id) ? Overlay!.StyleOf(Box.Id) : null;
            Graph(dc, t.PinLabel, trend, other, graph, 0, compact: graph < CompactBelow, extras: extras);
            PinNames(dc, other + graph / 2, 27, graph - 8);
        }

        private void HighestAndLowest(DrawingContext dc, double x, double width)
        {
            var trends = Box!.Tile?.Trend is { } own ? new[] { own } : Box.Tile == null ? Overlay!.PinTrends.ToArray() : null;
            if (trends == null) return;
            // for the pins: the most and the least any pin carried
            var highs = trends.Select(t => t.History.Max).Where(v => !double.IsNaN(v)).ToArray();
            var lows = trends.Select(t => t.History.Min).Where(v => !double.IsNaN(v)).ToArray();
            Text(dc, "HIGHEST", x, 17, BoxText.Caption, Dim);
            Text(dc, WithUnit(trends[0], highs.Length > 0 ? highs.Max() : double.NaN), x, 36, Second, Brushes.White, width - 8);
            Text(dc, "LOWEST", x, 57, BoxText.Caption, Dim);
            Text(dc, WithUnit(trends[0], lows.Length > 0 ? lows.Min() : double.NaN), x, 76, Second, Brushes.White, width - 8);
            if (Box.Id != "gpuHotSpot") return;
            var gap = Overlay!.HotSpotGap;
            Text(dc, Signed(gap.Samples.Count > 0 ? gap.Samples[^1].Value : double.NaN) + " over GPU Core", x, 95, 11, Soft, width - 8);
        }

        /// <summary>On the Pin Imbalance, where no half names them: the two pins being compared.</summary>
        private void PinNames(DrawingContext dc, double x, double y, double maxWidth, bool rightAligned = false, bool leftAligned = false)
        {
            if (Box!.Id != "pinImbalance") return;
            var amps = Overlay!.Tiles.Select(t => t.Value).ToArray();
            var (high, low) = Display.MeterMath.PinExtremes(amps);
            if (high < 0 || low < 0) return;
            Text(dc, $"High P{high + 1} {Format("A", Overlay.Decimals, amps[high])} A \u00B7 Low P{low + 1} {Format("A", Overlay.Decimals, amps[low])} A", x, y, 11, Soft, Math.Max(1, maxWidth), leftAligned, rightAligned);
        }
    }
}
