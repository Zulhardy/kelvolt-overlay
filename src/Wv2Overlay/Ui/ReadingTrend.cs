using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    /// <summary>What a graph or meter needs to know about one reading: its history, unit, fixed scales and line colour.</summary>
    public sealed class ReadingTrend
    {
        public ReadingTrend(string unit, double low, double high, string color, double? meterLow = null, double? meterHigh = null)
        {
            Unit = unit;
            Low = low;
            High = high;
            MeterLow = meterLow ?? low;
            MeterHigh = meterHigh ?? high;
            Line = FaultViewModel.Frozen(color);
        }

        public ReadingHistory History { get; } = new ReadingHistory();
        public string Unit { get; }

        /// <summary>Graph scale; widened when the data goes outside it.</summary>
        public double Low { get; }
        public double High { get; }

        /// <summary>VU meter ends (voltage zooms in, or the bars would hardly move).</summary>
        public double MeterLow { get; }
        public double MeterHigh { get; }

        public Brush Line { get; }

        /// <summary>A second reading drawn on the same graph as a thinner dashed line (the 1% low under FPS, the average under the slowest frame); null for none.</summary>
        public ReadingTrend? Secondary { get; set; }

        /// <summary>The newest value; NaN when unavailable.</summary>
        public double Value => History.Samples.Count > 0 ? History.Samples[^1].Value : double.NaN;
    }
}
