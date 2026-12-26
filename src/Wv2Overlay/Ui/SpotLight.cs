using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>A bright frame around a line of Settings, to show where a link went. It blinks once, stays a few seconds and fades away.</summary>
    public sealed class SpotLight : Adorner
    {
        /// <summary>Yellow, as everything that can be clicked or is chosen is blue already.</summary>
        private static readonly Color Colour = Color.FromRgb(0xFF, 0xD6, 0x0A);

        /// <summary>Also for the frame around the line, button or switch that was used last, in every window.</summary>
        public static Brush Brush { get; } = FaultViewModel.Frozen("#FFD60A");

        private SpotLight(UIElement line) : base(line) => IsHitTestVisible = false;

        /// <summary>Lights up a line; null when it is not on a page that shows.</summary>
        public static SpotLight? On(UIElement line)
        {
            if (AdornerLayer.GetAdornerLayer(line) is not { } layer) return null;
            var light = new SpotLight(line);
            layer.Add(light);
            var fade = new DoubleAnimationUsingKeyFrames();
            foreach (var (at, value) in new[] { (0.0, 1.0), (0.35, 0.15), (0.7, 1.0), (3.2, 1.0), (4.0, 0.0) })
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(value, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(at))));
            fade.Completed += (_, __) => light.Remove();
            light.BeginAnimation(OpacityProperty, fade);
            return light;
        }

        /// <summary>Puts it out at once.</summary>
        public void Remove() => (VisualTreeHelper.GetParent(this) as AdornerLayer)?.Remove(this);

        protected override void OnRender(DrawingContext dc)
        {
            var frame = Rect.Inflate(new Rect(AdornedElement.RenderSize), 9, 0);      // clear of the words
            dc.DrawRoundedRectangle(new SolidColorBrush(Colour) { Opacity = 0.16 }, new Pen(Brush, 3), frame, 4, 4);
        }
    }
}
