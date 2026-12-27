using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Wv2Overlay.Ui
{
    /// <summary>The blue and pink ring around what a lesson says to click. Clicks go through it.</summary>
    public sealed class LessonRing : Window
    {
        private const double Out = 6;
        private readonly Rectangle _ring = new Rectangle { StrokeThickness = 3, RadiusX = 8, RadiusY = 8, Margin = new Thickness(1.5) };

        public LessonRing()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Focusable = false; IsHitTestVisible = false; MinWidth = MinHeight = 0;
            Title = "KelVolt lesson ring";
            _ring.Stroke = new LinearGradientBrush(Color.FromRgb(0x4C, 0xC2, 0xFF), Color.FromRgb(0xFF, 0x7A, 0xD9), 45);
            Content = _ring;
        }

        /// <summary>What it goes around, on the screen; empty while it is away.</summary>
        public Rect Around { get; private set; }

        public void Mark(Rect target)
        {
            if (IsVisible && target == Around) return;
            // another thing to click: shown anew, so it is on top of a menu that opened since
            if (IsVisible && !Around.IntersectsWith(target)) Hide();
            Around = target;
            Left = target.X - Out; Top = target.Y - Out; Width = target.Width + 2 * Out; Height = target.Height + 2 * Out;
            if (IsVisible) return;
            Show();
            ClickThrough.Set(this, true);
            _ring.BeginAnimation(OpacityProperty, Motion.On ? new DoubleAnimation(1, 0.35, TimeSpan.FromSeconds(0.7)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever } : null);
        }

        public void Away()
        {
            if (!IsVisible) return;
            _ring.BeginAnimation(OpacityProperty, null);
            Around = Rect.Empty;
            Hide();
        }
    }
}
