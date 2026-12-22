using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>Shows and hides a window, either at once or gently, so an alert does not snap onto the screen and off again.</summary>
    public sealed class WindowFade
    {
        private readonly Window _window;
        private readonly TimeSpan _in, _out;
        private int _run;   // an animation that has been replaced must not finish the job

        public WindowFade(Window window, TimeSpan? fadeIn = null, TimeSpan? fadeOut = null)
        {
            _window = window;
            _in = fadeIn ?? TimeSpan.FromMilliseconds(500);
            _out = fadeOut ?? TimeSpan.FromMilliseconds(800);
        }

        /// <summary>True while the window is still on screen but fading away.</summary>
        public bool Leaving { get; private set; }

        public void Show(bool fade)
        {
            bool wasLeaving = Leaving;
            Leaving = false;
            if (_window.IsVisible && !wasLeaving) return;   // already there, or already on its way in
            _run++;
            double from = _window.IsVisible ? _window.Opacity : 0;
            Settle(fade ? from : 1);
            _window.Show();
            if (fade) Animate(from, 1, _in, () => Settle(1));
        }

        public void Hide(bool fade)
        {
            if (!_window.IsVisible || (fade && Leaving)) return;
            _run++;
            if (!fade) { Finish(); return; }
            Leaving = true;
            double from = _window.Opacity;
            Settle(from);
            Animate(from, 0, _out, Finish);
        }

        private void Finish()
        {
            Leaving = false;
            _window.Hide();
            Settle(1);
        }

        /// <summary>Drops any animation and leaves the window at this opacity.</summary>
        private void Settle(double opacity)
        {
            _window.BeginAnimation(UIElement.OpacityProperty, null);
            _window.Opacity = opacity;
        }

        private void Animate(double from, double to, TimeSpan length, Action done)
        {
            int run = _run;
            var animation = new DoubleAnimation(from, to, length);
            animation.Completed += (_, __) => { if (run == _run) done(); };
            _window.BeginAnimation(UIElement.OpacityProperty, animation);
        }
    }
}
