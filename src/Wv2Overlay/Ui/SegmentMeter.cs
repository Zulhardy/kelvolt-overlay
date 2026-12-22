using System;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    public enum SegmentState { Off, Lit, Yellow, Red }

    /// <summary>A row of segments that light up with the value; subclasses decide where each segment is drawn.</summary>
    public abstract class SegmentMeter : FrameworkElement
    {
        /// <summary>Where the yellow zone starts when nothing else is said: 72 % of the scale.</summary>
        public const double DefaultYellowFraction = 0.72;

        private static readonly Brush OffBrush = FaultViewModel.Frozen("#0E1B23");
        private static readonly Brush YellowBrush = FaultViewModel.Frozen("#F2C200");
        private static readonly Brush RedBrush = FaultViewModel.Frozen("#E5483B");

        private static DependencyProperty Register<T>(string name, T fallback) => DependencyProperty.Register(
            name, typeof(T), typeof(SegmentMeter), new FrameworkPropertyMetadata(fallback, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ValueProperty = Register("Value", double.NaN);
        public static readonly DependencyProperty MaxProperty = Register("Max", 1.0);
        public static readonly DependencyProperty RedAboveProperty = Register("RedAbove", 1.0);
        public static readonly DependencyProperty LitBrushProperty = Register<Brush>("LitBrush", Brushes.White);
        public static readonly DependencyProperty YellowAboveProperty = Register("YellowAbove", double.NaN);
        public static readonly DependencyProperty WarningBrushProperty = Register<Brush>("WarningBrush", YellowBrush);
        public static readonly DependencyProperty CriticalBrushProperty = Register<Brush>("CriticalBrush", RedBrush);

        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Max { get => (double)GetValue(MaxProperty); set => SetValue(MaxProperty, value); }
        public double RedAbove { get => (double)GetValue(RedAboveProperty); set => SetValue(RedAboveProperty, value); }
        public Brush LitBrush { get => (Brush)GetValue(LitBrushProperty); set => SetValue(LitBrushProperty, value); }

        /// <summary>Where the yellow zone starts, in the same units as <see cref="Max"/>; NaN means <see cref="DefaultYellowFraction"/> of it.</summary>
        public double YellowAbove { get => (double)GetValue(YellowAboveProperty); set => SetValue(YellowAboveProperty, value); }
        public Brush WarningBrush { get => (Brush)GetValue(WarningBrushProperty); set => SetValue(WarningBrushProperty, value); }
        public Brush CriticalBrush { get => (Brush)GetValue(CriticalBrushProperty); set => SetValue(CriticalBrushProperty, value); }

        /// <summary>How segment <paramref name="index"/> of <paramref name="count"/> looks; the colour depends on where it sits, not on the value.</summary>
        public static SegmentState Segment(int index, double value, double max, double redAbove, int count = ShiftLightArc.Segments, double yellowAboveFraction = DefaultYellowFraction)
        {
            if (double.IsNaN(value) || max <= 0) return SegmentState.Off;
            int lit = (int)Math.Round(count * Math.Clamp(value / max, 0, 1), MidpointRounding.AwayFromZero);
            if (index >= lit) return SegmentState.Off;
            double at = (index + 1.0) / count;
            return at > redAbove / max ? SegmentState.Red : at > yellowAboveFraction ? SegmentState.Yellow : SegmentState.Lit;
        }

        protected Brush BrushFor(int index, int count) => Segment(index, Value, Max, RedAbove, count,
            double.IsNaN(YellowAbove) || Max <= 0 ? DefaultYellowFraction : YellowAbove / Max) switch
        {
            SegmentState.Lit => LitBrush,
            SegmentState.Yellow => WarningBrush,
            SegmentState.Red => CriticalBrush,
            _ => OffBrush,
        };
    }
}
