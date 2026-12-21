using System;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    public enum SegmentState { Off, Lit, Yellow, Red }

    /// <summary>A row of segments that light up with the value; subclasses decide where each segment is drawn.</summary>
    public abstract class SegmentMeter : FrameworkElement
    {
        private const double YellowAbove = 0.72;

        private static readonly Brush OffBrush = FaultViewModel.Frozen("#0E1B23");
        private static readonly Brush YellowBrush = FaultViewModel.Frozen("#F2C200");
        private static readonly Brush RedBrush = FaultViewModel.Frozen("#E5483B");

        private static DependencyProperty Register<T>(string name, T fallback) => DependencyProperty.Register(
            name, typeof(T), typeof(SegmentMeter), new FrameworkPropertyMetadata(fallback, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ValueProperty = Register("Value", double.NaN);
        public static readonly DependencyProperty MaxProperty = Register("Max", 1.0);
        public static readonly DependencyProperty RedAboveProperty = Register("RedAbove", 1.0);
        public static readonly DependencyProperty LitBrushProperty = Register<Brush>("LitBrush", Brushes.White);

        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Max { get => (double)GetValue(MaxProperty); set => SetValue(MaxProperty, value); }
        public double RedAbove { get => (double)GetValue(RedAboveProperty); set => SetValue(RedAboveProperty, value); }
        public Brush LitBrush { get => (Brush)GetValue(LitBrushProperty); set => SetValue(LitBrushProperty, value); }

        /// <summary>How segment <paramref name="index"/> of <paramref name="count"/> looks; the colour depends on where it sits, not on the value.</summary>
        public static SegmentState Segment(int index, double value, double max, double redAbove, int count = ShiftLightArc.Segments)
        {
            if (double.IsNaN(value) || max <= 0) return SegmentState.Off;
            int lit = (int)Math.Round(count * Math.Clamp(value / max, 0, 1), MidpointRounding.AwayFromZero);
            if (index >= lit) return SegmentState.Off;
            double at = (index + 1.0) / count;
            return at > redAbove / max ? SegmentState.Red : at > YellowAbove ? SegmentState.Yellow : SegmentState.Lit;
        }

        protected Brush BrushFor(int index, int count) => Segment(index, Value, Max, RedAbove, count) switch
        {
            SegmentState.Lit => LitBrush,
            SegmentState.Yellow => YellowBrush,
            SegmentState.Red => RedBrush,
            _ => OffBrush,
        };
    }
}
