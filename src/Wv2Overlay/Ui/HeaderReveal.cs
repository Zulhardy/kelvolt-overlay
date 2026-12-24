using System;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// When the faded top row comes back: the pointer has to rest on the overlay for <see cref="Wake"/>, so that a flick or a camera turn
    /// passing over does nothing. It goes again <see cref="Linger"/> after the pointer leaves.
    /// </summary>
    public sealed class HeaderReveal
    {
        public static readonly TimeSpan Linger = TimeSpan.FromSeconds(2);
        public TimeSpan Wake { get; set; } = TimeSpan.FromSeconds(1);
        public bool Shown { get; private set; }
        /// <summary>How much of the wake delay has passed, 0 to 1; 0 when nothing is waking.</summary>
        public double Progress { get; private set; }

        private TimeSpan? _restingSince, _leftAt;

        /// <summary>True when <see cref="Shown"/> or <see cref="Progress"/> changed. Held keeps the row up: a drag, the menu, the editor or the countdown to hiding.</summary>
        public bool Tick(TimeSpan now, bool over, bool held)
        {
            bool shown = Shown;
            double progress = Progress;
            if (Shown)
            {
                if (over || held) _leftAt = null;
                else if (now - (_leftAt ??= now) >= Linger) Reset();
            }
            else if (held) { Shown = true; _restingSince = null; _leftAt = null; Progress = 0; }
            else if (!over) { _restingSince = null; Progress = 0; }
            else
            {
                double passed = (now - (_restingSince ??= now)) / Wake;
                if (passed >= 1 - 1e-9) { Shown = true; _restingSince = null; _leftAt = null; Progress = 0; }
                else Progress = passed;
            }
            return Shown != shown || Progress != progress;
        }

        /// <summary>Hidden, with nothing waking.</summary>
        public void Reset()
        {
            Shown = false; Progress = 0;
            _restingSince = _leftAt = null;
        }
    }
}
