using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The wait for the bar, drawn around the pointer: a blue and a pink spark that spiral in faster and faster and meet in a flash.
    /// The same drawing on the real pointer and in the picture that teaches it.
    /// </summary>
    public sealed class PointerSparks : FrameworkElement
    {
        public const double Side = 84, Burst = 1.25;
        private static readonly Color Blue = Color.FromRgb(0x4C, 0xC2, 0xFF), Pink = Color.FromRgb(0xFF, 0x7A, 0xD9);

        /// <summary>0 for nothing; up to 1 the sparks close in; from there to <see cref="Burst"/> the flash.</summary>
        public static readonly DependencyProperty AtProperty = DependencyProperty.Register(nameof(At), typeof(double), typeof(PointerSparks),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public double At { get => (double)GetValue(AtProperty); set => SetValue(AtProperty, value); }

        public PointerSparks()
        {
            Width = Height = Side;
            IsHitTestVisible = false;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double at = At;
            var centre = new Point(Side / 2, Side / 2);
            if (at <= 0 || at >= Burst) return;
            if (at < 1)
            {
                double turned = 900 * at * at, radius = 10 + 25 * (1 - at);
                foreach (var (colour, start) in new[] { (Blue, -90.0), (Pink, 90.0) })
                {
                    var dark = new Pen(new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)), 1);      // seen on a bright picture too
                    for (int i = 6; i >= 0; i--)      // the trail, fading behind
                    {
                        double angle = (start + turned - i * (6 + 6 * at)) * Math.PI / 180;
                        var spot = centre + new Vector(Math.Cos(angle), Math.Sin(angle)) * radius;
                        var brush = new SolidColorBrush(colour) { Opacity = i == 0 ? 1 : 0.55 * (1 - i / 7.0) };
                        dc.DrawEllipse(brush, i == 0 ? dark : null, spot, 4.5 - i * 0.45, 4.5 - i * 0.45);
                    }
                }
                return;
            }
            double flash = (at - 1) / (Burst - 1);
            var ray = new Pen(new SolidColorBrush(Colors.White) { Opacity = 1 - flash * flash }, 3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            for (int i = 0; i < 8; i++)
            {
                var way = new Vector(Math.Cos(i * Math.PI / 4), Math.Sin(i * Math.PI / 4));
                dc.DrawLine(ray, centre + way * (8 + 16 * flash), centre + way * (18 + 20 * flash));
            }
        }

        /// <summary>Runs from where it is to the flash: <paramref name="left"/> is the wait still to go.</summary>
        public void Play(double from, TimeSpan left, Action done)
        {
            var run = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            run.KeyFrames.Add(new LinearDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            run.KeyFrames.Add(new LinearDoubleKeyFrame(1, KeyTime.FromTimeSpan(left)));
            run.KeyFrames.Add(new LinearDoubleKeyFrame(Burst, KeyTime.FromTimeSpan(left + TimeSpan.FromMilliseconds(250))));
            run.Completed += (_, __) => done();
            BeginAnimation(AtProperty, run);
        }

        public void Stop()
        {
            BeginAnimation(AtProperty, null);
            At = 0;
        }
    }
}
