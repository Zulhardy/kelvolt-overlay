using System;

namespace Wv2Overlay.Sound
{
    public enum Chime { Warning, Critical, Both }

    /// <summary>When an alert is heard: at once, and again and again until every reading is back to normal. However many readings alert, they make one sound.</summary>
    public sealed class ChimeTiming
    {
        /// <summary>From the start of one sound to the start of the next.</summary>
        public TimeSpan WarningEvery { get; set; } = TimeSpan.FromSeconds(Settings.AlertSettings.DefaultRepeat);
        public TimeSpan CriticalEvery { get; set; } = TimeSpan.FromSeconds(Settings.AlertSettings.DefaultRepeat);

        /// <summary>A sound this little late does not move the ones after it, so the beat stays even.</summary>
        private static readonly TimeSpan Late = TimeSpan.FromSeconds(0.5);

        private TimeSpan _due;
        private Chime _last = Chime.Warning;

        /// <summary>The sound to make now; null for none. Critical does not wait for the beat of Warning.</summary>
        public Chime? Next(bool warning, bool critical, TimeSpan now)
        {
            if (!warning && !critical) return null;
            var chime = critical ? Chime.Critical : Chime.Warning;
            var every = critical ? CriticalEvery : WarningEvery;
            if (_last != Chime.Both && _due - now > every) _due = now + every;      // made shorter meanwhile
            if (now < _due && (_last == Chime.Both || chime != Chime.Critical || _last == Chime.Critical)) return null;
            _due = now >= _due && now - _due < Late ? _due + every : now + every;
            _last = chime;
            return chime;
        }

        /// <summary>Nothing cuts off a sound the user is listening to.</summary>
        public void HoldUntil(TimeSpan time) => (_due, _last) = (time, Chime.Both);
    }
}
