using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>Attached properties used by the tile gauge: a rounded clip and an animated bottom-up fill.</summary>
    public static class GaugeBehavior
    {
        private static readonly Duration AnimTime = new Duration(TimeSpan.FromMilliseconds(300));

        // ---- RoundClip: clips the element to a rounded rectangle of its own size ----
        public static readonly DependencyProperty RoundClipProperty = DependencyProperty.RegisterAttached(
            "RoundClip", typeof(double), typeof(GaugeBehavior), new PropertyMetadata(0.0, OnRoundClipChanged));

        public static double GetRoundClip(DependencyObject d) => (double)d.GetValue(RoundClipProperty);
        public static void SetRoundClip(DependencyObject d, double v) => d.SetValue(RoundClipProperty, v);

        private static void OnRoundClipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement fe) return;
            fe.SizeChanged -= UpdateClip;
            fe.SizeChanged += UpdateClip;
            UpdateClip(fe, null);
        }

        private static void UpdateClip(object sender, SizeChangedEventArgs? _)
        {
            var fe = (FrameworkElement)sender;
            double r = GetRoundClip(fe);
            fe.Clip = new RectangleGeometry(new Rect(0, 0, fe.ActualWidth, fe.ActualHeight), r, r);
        }

        // ---- Fill: animates the element's vertical scale (anchored at the bottom) to 0..1 ----
        public static readonly DependencyProperty FillProperty = DependencyProperty.RegisterAttached(
            "Fill", typeof(double), typeof(GaugeBehavior), new PropertyMetadata(0.0, OnFillChanged));

        public static double GetFill(DependencyObject d) => (double)d.GetValue(FillProperty);
        public static void SetFill(DependencyObject d, double v) => d.SetValue(FillProperty, v);

        private static void OnFillChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement fe) return;
            if (fe.RenderTransform is not ScaleTransform scale || scale.IsFrozen)
            {
                scale = new ScaleTransform(1, 0);
                fe.RenderTransformOrigin = new Point(0, 1);
                fe.RenderTransform = scale;
            }
            double target = Math.Max(0, Math.Min(1, (double)e.NewValue));
            if (!fe.IsLoaded)
            {
                scale.ScaleY = target;
                return;
            }
            var rise = new DoubleAnimation(target, AnimTime) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            Timeline.SetDesiredFrameRate(rise, 30);      // otherwise it runs at the screen's full rate, up to 240 times a second
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, rise);
        }
    }
}
