using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Sound
{
    public enum Chime { Warning, Critical, Both }

    /// <summary>
    /// When the alerting readings are heard: once as one goes past Warning, and again and again while one is past Critical. Readings that go off together make
    /// one sound, and one that hovers around its limit is not heard each time.
    /// </summary>
    public sealed class ChimeTiming
    {
        public static readonly TimeSpan Together = TimeSpan.FromSeconds(3);

        /// <summary>From one Critical sound to the next, and how long a reading must be back to normal to be heard as a new one.</summary>
        public static readonly TimeSpan Again = TimeSpan.FromSeconds(10);

        /// <summary>When each reading was last alerting.</summary>
        private readonly Dictionary<(string Id, Chime Level), TimeSpan> _heard = new Dictionary<(string, Chime), TimeSpan>();
        private TimeSpan? _last, _lastCritical;

        /// <summary>The sound to make now; null for none.</summary>
        public Chime? Next(IReadOnlyCollection<string> warning, IReadOnlyCollection<string> critical, TimeSpan now)
        {
            foreach (var old in _heard.Where(h => now - h.Value >= Again).Select(h => h.Key).ToList()) _heard.Remove(old);
            bool warns = Hear(warning, Chime.Warning, now), turnsCritical = Hear(critical, Chime.Critical, now);
            if (critical.Count > 0)
            {
                if (now - _lastCritical < (turnsCritical ? Together : Again)) return null;
                _last = _lastCritical = now;
                return Chime.Critical;
            }
            if (!warns || now - _last < Together) return null;
            _last = now;
            return Chime.Warning;
        }

        /// <summary>True when one of the readings was not alerting shortly before.</summary>
        private bool Hear(IEnumerable<string> ids, Chime level, TimeSpan now)
        {
            bool any = false;
            foreach (var id in ids)
            {
                any |= !_heard.ContainsKey((id, level));
                _heard[(id, level)] = now;
            }
            return any;
        }
    }
}
