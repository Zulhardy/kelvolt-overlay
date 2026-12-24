using System;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>Counts whole seconds down after the corner button brought the overlay back in alert mode, Settings closed, or the app started; at the end the overlay hides again.
    /// It does not count while the pointer is on the overlay, and starts from the top once the pointer has been away for <see cref="AwayFor"/>.</summary>
    public sealed class HideCountdown
    {
        /// <summary>How long the pointer must be off the overlay before the countdown starts.</summary>
        public static readonly TimeSpan AwayFor = TimeSpan.FromSeconds(3);

        private int _seconds;            // the length asked for; 0 while the overlay is not to hide by itself
        private bool _waiting;           // the pointer is on the overlay, or has not been away for long enough
        private TimeSpan? _awaySince;

        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };

        public HideCountdown() => _timer.Tick += (_, __) => Step();

        /// <summary>Seconds left; 0 while nothing is being counted.</summary>
        public int Left { get; private set; }

        public event Action? Changed;
        public event Action? Ended;

        /// <summary>Counting, or waiting for the pointer to leave.</summary>
        public bool Active => _seconds > 0;

        public void Start(int seconds) { _seconds = seconds; _waiting = false; _timer.Stop(); _timer.Start(); Set(seconds); }

        /// <summary>As if the pointer had just left the overlay: the countdown starts after <see cref="AwayFor"/>.</summary>
        public void StartLater(int seconds) { _seconds = seconds; _waiting = true; _awaySince = null; _timer.Stop(); Set(0); }

        public void Stop() { _seconds = 0; _waiting = false; _timer.Stop(); Set(0); }

        /// <summary>Where the pointer is now; called all the time while <see cref="Active"/>.</summary>
        public void Follow(bool onOverlay, TimeSpan now)
        {
            if (!Active) return;
            if (onOverlay)
            {
                _waiting = true;
                _awaySince = null;
                _timer.Stop();
                Set(0);
            }
            else if (_waiting)
            {
                _awaySince ??= now;
                if (now - _awaySince > AwayFor) Start(_seconds);
            }
        }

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
