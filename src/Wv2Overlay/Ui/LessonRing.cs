using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The blue and pink ring around what a lesson says to click. It rushes in onto it from all round, flashes and holds, again and again until the step is done.
    /// Clicks go through it.
    /// </summary>
    public sealed class LessonRing : Window
    {
        /// <summary>How far outside its resting place it starts, and how close around the target it rests.</summary>
        public const double Reach = 70;
        private const double Out = 6;
        private static readonly TimeSpan Beat = TimeSpan.FromSeconds(1.8);
        private static readonly Brush Colours = Frozen(new LinearGradientBrush(Color.FromRgb(0x4C, 0xC2, 0xFF), Color.FromRgb(0xFF, 0x7A, 0xD9), 45));
        private readonly Rectangle _ring = new Rectangle { Stroke = Colours, StrokeThickness = 4, RadiusX = 9, RadiusY = 9 };
        private readonly Rectangle _glow = new Rectangle { Stroke = Colours, StrokeThickness = 10, RadiusX = 12, RadiusY = 12 };

        public LessonRing()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Focusable = false; IsHitTestVisible = false; MinWidth = MinHeight = 0;
            Title = "KelVolt lesson ring";
            Content = new Grid { Children = { _glow, _ring } };
        }

        /// <summary>What it goes around, on the screen; empty while it is away.</summary>
        public Rect Around { get; private set; } = Rect.Empty;

        public void Mark(Rect target)
        {
            if (IsVisible && target == Around) { ClickThrough.BringToFront(this); return; }      // a menu may have opened over it since
            // another thing to click is zoomed in on anew; one that only slid a little is not
            bool anew = !IsVisible || (target.TopLeft - Around.TopLeft).Length > 8 || Math.Abs(target.Width - Around.Width) > 8;
            Around = target;
            double edge = Out + Reach;
            Left = target.X - edge; Top = target.Y - edge; Width = target.Width + 2 * edge; Height = target.Height + 2 * edge;
            if (!IsVisible) { Show(); ClickThrough.Set(this, true); }
            ClickThrough.BringToFront(this);
            if (anew) Play();
        }

        public void Away()
        {
            if (!IsVisible) return;
            Still();
            Around = Rect.Empty;
            Hide();
        }

        private void Play()
        {
            Still();
            if (!Motion.On) return;      // Windows animations are off: it stands around the target, with its glow
            var zoom = new ThicknessAnimationUsingKeyFrames { Duration = Beat, RepeatBehavior = RepeatBehavior.Forever };
            void At(double part, double inset) => zoom.KeyFrames.Add(new LinearThicknessKeyFrame(new Thickness(inset), KeyTime.FromPercent(part)));
            At(0, 0); At(0.30, Reach + 3); At(0.38, Reach - 4); At(0.45, Reach); At(1, Reach);
            var seen = new DoubleAnimationUsingKeyFrames { Duration = Beat, RepeatBehavior = RepeatBehavior.Forever };
            seen.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            seen.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(0.08)));
            seen.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromPercent(1)));
            var flash = new DoubleAnimationUsingKeyFrames { Duration = Beat, RepeatBehavior = RepeatBehavior.Forever };
            flash.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0)));
            flash.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromPercent(0.28)));
            flash.KeyFrames.Add(new LinearDoubleKeyFrame(0.8, KeyTime.FromPercent(0.34)));
            flash.KeyFrames.Add(new LinearDoubleKeyFrame(0.25, KeyTime.FromPercent(1)));
            _ring.BeginAnimation(MarginProperty, zoom);
            _ring.BeginAnimation(OpacityProperty, seen);
            _glow.BeginAnimation(OpacityProperty, flash);
        }

        /// <summary>At rest around the target.</summary>
        private void Still()
        {
            _ring.BeginAnimation(MarginProperty, null);
            _ring.BeginAnimation(OpacityProperty, null);
            _glow.BeginAnimation(OpacityProperty, null);
            _ring.Margin = new Thickness(Reach);
            _glow.Margin = new Thickness(Reach - 3);
            _glow.Opacity = 0.35;
        }

        private static Brush Frozen(Brush brush) { brush.Freeze(); return brush; }
    }
}
