using System;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The sparks around the real pointer, in a window of their own that catches no click and takes no focus.</summary>
    public sealed class SparkWindow : Window
    {
        public SparkWindow()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Focusable = false; IsHitTestVisible = false;
            Width = Height = PointerSparks.Side;
            Title = "KelVolt pointer sparks";
            Content = Sparks;
        }

        public PointerSparks Sparks { get; } = new PointerSparks();

        /// <summary>A wait is on: at <paramref name="progress"/> of <paramref name="wake"/>, with the pointer at <paramref name="at"/>.</summary>
        public void Follow(Point at, double progress, TimeSpan wake)
        {
            Left = at.X - Width / 2;
            Top = at.Y - Height / 2;
            bool fresh = !IsVisible;
            if (fresh) { Show(); ClickThrough.Set(this, true); }
            if (!Motion.On) Sparks.At = progress;      // Windows animations are off: it steps along with the wait
            else if (fresh) Sparks.Play(progress, wake * (1 - progress), Hide);
        }

        /// <summary>The wait was given up.</summary>
        public void Drop()
        {
            if (!IsVisible) return;
            Sparks.Stop();
            Hide();
        }

        /// <summary>The wait is over: the flash plays out by itself, or there is nothing to play.</summary>
        public void Finish()
        {
            if (!Motion.On) Drop();
        }
    }
}
