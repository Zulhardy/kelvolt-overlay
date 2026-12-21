using System;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    public enum SegmentState { Off, Lit, Yellow, Red }

    /// <summary>Race-dash rev counter: a 240 degree arc of segments that light up with the value. Draws in a fixed 144 x 111 box.</summary>
    public sealed class ShiftLightArc : FrameworkElement
    {
        public const int Segments = 24;
        private const double CentreX = 72, CentreY = 72, Radius = 66, Thickness = 12;
        private const double StartDeg = -120, SweepDeg = 240, GapDeg = 3, YellowAbove = 0.72;

        private static readonly Brush OffBrush = FaultViewModel.Frozen("#0E1B23");
        private static readonly Brush YellowBrush = FaultViewModel.Frozen("#F2C200");
        private static readonly Brush RedBrush = FaultViewModel.Frozen("#E5483B");

        private static DependencyProperty Register<T>(string name, T fallback) => DependencyProperty.Register(
            name, typeof(T), typeof(ShiftLightArc), new FrameworkPropertyMetadata(fallback, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ValueProperty = Register("Value", double.NaN);
        public static readonly DependencyProperty MaxProperty = Register("Max", 1.0);
        public static readonly DependencyProperty RedAboveProperty = Register("RedAbove", 1.0);
        public static readonly DependencyProperty LitBrushProperty = Register<Brush>("LitBrush", Brushes.White);

        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Max { get => (double)GetValue(MaxProperty); set => SetValue(MaxProperty, value); }
        public double RedAbove { get => (double)GetValue(RedAboveProperty); set => SetValue(RedAboveProperty, value); }
        public Brush LitBrush { get => (Brush)GetValue(LitBrushProperty); set => SetValue(LitBrushProperty, value); }

        /// <summary>How segment <paramref name="index"/> looks; the colour depends on where it sits, not on the value.</summary>
        public static SegmentState Segment(int index, double value, double max, double redAbove)
        {
            if (double.IsNaN(value) || max <= 0) return SegmentState.Off;
            int lit = (int)Math.Round(Segments * Math.Clamp(value / max, 0, 1), MidpointRounding.AwayFromZero);
            if (index >= lit) return SegmentState.Off;
            double at = (index + 1.0) / Segments;
            return at > redAbove / max ? SegmentState.Red : at > YellowAbove ? SegmentState.Yellow : SegmentState.Lit;
        }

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
                var brush = Segment(i, Value, Max, RedAbove) switch
                {
                    SegmentState.Lit => LitBrush,
                    SegmentState.Yellow => YellowBrush,
                    SegmentState.Red => RedBrush,
                    _ => OffBrush,
                };
                dc.DrawGeometry(null, new Pen(brush, Thickness), arc);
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
