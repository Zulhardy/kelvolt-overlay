using System;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>Counts whole seconds down after the corner button brought the overlay back in alert mode; at the end the overlay hides again.</summary>
    public sealed class HideCountdown
    {
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

        public HideCountdown() => _timer.Tick += (_, __) => Step();

        /// <summary>Seconds left; 0 while nothing is being counted.</summary>
        public int Left { get; private set; }

        public event Action? Changed;
        public event Action? Ended;

        public void Start(int seconds) { _timer.Stop(); _timer.Start(); Set(seconds); }

        public void Stop() { _timer.Stop(); Set(0); }

        /// <summary>One second has passed.</summary>
        public void Step()
        {
            if (Left == 0) return;
            if (Left > 1) { Set(Left - 1); return; }
            Stop();
            Ended?.Invoke();
        }

        private void Set(int left)
        {
            if (left == Left) return;
            Left = left;
            Changed?.Invoke();
        }
    }
}
