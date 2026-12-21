using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>Audio-style level meter: a horizontal row of bars. Draws in a fixed 185.5 x 30 box.</summary>
    public sealed class VuMeter : SegmentMeter
    {
        public const int Bars = 22;
        private const double Pitch = 8.5, BarWidth = 6.5, BarHeight = 30;

        protected override void OnRender(DrawingContext dc)
        {
            for (int i = 0; i < Bars; i++)
                dc.DrawRoundedRectangle(BrushFor(i, Bars), null, new Rect(i * Pitch, 0, BarWidth, BarHeight), 1.5, 1.5);
        }
    }
}
