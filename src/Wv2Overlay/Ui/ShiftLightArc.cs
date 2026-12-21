using System;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>Race-dash rev counter: a 240 degree arc of segments. Draws in a fixed 144 x 111 box.</summary>
    public sealed class ShiftLightArc : SegmentMeter
    {
        public const int Segments = 24;
        private const double CentreX = 72, CentreY = 72, Radius = 66, Thickness = 12;
        private const double StartDeg = -120, SweepDeg = 240, GapDeg = 3;

        protected override void OnRender(DrawingContext dc)
        {
            const double step = SweepDeg / Segments;
            for (int i = 0; i < Segments; i++)
            {
                double from = StartDeg + i * step + GapDeg / 2;
                var arc = new StreamGeometry();
                using (var g = arc.Open())
                {
                    g.BeginFigure(PointAt(from), false, false);
                    g.ArcTo(PointAt(from + step - GapDeg), new Size(Radius, Radius), 0, false, SweepDirection.Clockwise, true, false);
                }
                arc.Freeze();
                dc.DrawGeometry(null, new Pen(BrushFor(i, Segments), Thickness), arc);
            }
        }

        /// <summary>0 degrees is straight up, positive is clockwise.</summary>
        private static Point PointAt(double degrees)
        {
            double a = (degrees - 90) * Math.PI / 180;
            return new Point(CentreX + Radius * Math.Cos(a), CentreY + Radius * Math.Sin(a));
        }
    }
}
