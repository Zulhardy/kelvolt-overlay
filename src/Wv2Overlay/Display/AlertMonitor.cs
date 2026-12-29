using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Display
{
    /// <summary>One watched box's reading and the Warning number it is held against, with a delay of its own where it has one.</summary>
    public sealed record AlertReading(string Id, double Value, double Limit, bool HigherIsWorse, string Unit, TimeSpan? Delay = null);

    /// <summary>
    /// Which watched readings are alerting. A reading alerts once it has been past its limit for <see cref="Delay"/> without a break. It is back to normal
    /// only when a little inside the limit again, and its alert stays up for <see cref="Stay"/> after that, so the overlay does not flicker.
    /// </summary>
    public sealed class AlertMonitor
    {
        /// <summary>How long a reading must stay past its limit before it alerts; zero alerts at once.</summary>
        public TimeSpan Delay { get; set; } = TimeSpan.FromSeconds(Settings.AlertSettings.DefaultDelay);

        /// <summary>How long an alert stays up after its reading was last past the limit.</summary>
        public TimeSpan Stay { get; set; } = TimeSpan.FromSeconds(Settings.AlertSettings.DefaultStay);

        /// <summary>When each reading that is past its limit, but not alerting yet, went past it.</summary>
        private readonly Dictionary<string, TimeSpan> _waiting = new Dictionary<string, TimeSpan>();
        /// <summary>When each alerting reading was last past its limit.</summary>
        private readonly Dictionary<string, TimeSpan> _lastOver = new Dictionary<string, TimeSpan>();
        private readonly Dictionary<string, TimeSpan> _started = new Dictionary<string, TimeSpan>();
        private string[] _ids = Array.Empty<string>();

        /// <summary>When a reading started to alert; null when it does not.</summary>
        public TimeSpan? Started(string id) => _lastOver.ContainsKey(id) ? _started[id] : null;

        /// <summary>Since when a reading has been past its limit without alerting yet; null when it is not.</summary>
        public TimeSpan? WaitingSince(string id) => _waiting.TryGetValue(id, out var since) ? since : null;

        public bool Showing => _ids.Length > 0;

        /// <summary>The readings that are alerting, in the order they went off.</summary>
        public IReadOnlyList<string> Ids => _ids;

        /// <summary>How far inside its limit a reading must be to clear.</summary>
        public static double Margin(string unit) => unit switch
        {
            "A" => 0.3,
            "\u00B0C" => 3,
            "%" => 3,
            "W" => 20,
            "V" => 0.1,
            "GB" => 0.5,
            "MHz" or "MT/s" or "RPM" => 100,
            "FPS" => 5,
            "ms" => 2,
            _ => 0,
        };

        /// <summary>Takes the latest readings; true when what is showing changed.</summary>
        public bool Update(IEnumerable<AlertReading> readings, TimeSpan now)
        {
            var watched = new HashSet<string>();
            var started = new List<string>();
            foreach (var r in readings)
            {
                watched.Add(r.Id);
                bool up = _lastOver.ContainsKey(r.Id);
                double limit = up ? r.Limit + (r.HigherIsWorse ? -Margin(r.Unit) : Margin(r.Unit)) : r.Limit;
                bool over = r.HigherIsWorse ? r.Value > limit : r.Value < limit;      // never for a missing reading (NaN)
                if (up)
                {
                    if (over) _lastOver[r.Id] = now;
                    else if (now - _lastOver[r.Id] >= Stay) _lastOver.Remove(r.Id);
                }
                else if (!over) _waiting.Remove(r.Id);
                else
                {
                    if (!_waiting.TryGetValue(r.Id, out var since)) _waiting[r.Id] = since = now;
                    if (now - since < (r.Delay ?? Delay)) continue;
                    _waiting.Remove(r.Id);
                    _lastOver[r.Id] = _started[r.Id] = now;
                    started.Add(r.Id);
                }
            }
            // a box that is no longer watched, or no longer in the layout, has nothing to show
            foreach (var id in _lastOver.Keys.Where(i => !watched.Contains(i)).ToList()) _lastOver.Remove(id);
            foreach (var id in _waiting.Keys.Where(i => !watched.Contains(i)).ToList()) _waiting.Remove(id);

            var ids = _ids.Where(i => _lastOver.ContainsKey(i) && !started.Contains(i)).Concat(started).ToArray();
            bool changed = !ids.SequenceEqual(_ids);
            _ids = ids;
            return changed;
        }

        public void Reset()
        {
            _waiting.Clear();
            _lastOver.Clear();
            _ids = Array.Empty<string>();
        }
    }

    /// <summary>What the user last asked of the overlay: leave it to alert mode, keep it up, or keep it away.</summary>
    public enum VisibleChoice { Auto, Shown, Hidden }

    /// <summary>The small button left in the screen's corner while the overlay is off screen.</summary>
    public enum CornerMark { None, Eye, Alert }

    public static class AlertVisibility
    {
        /// <param name="gameHidden">A game choice keeps the overlay off the screen; an alert still comes.</param>
        public static bool Wanted(VisibleChoice choice, bool alertMode, bool tripped, bool editing, bool gameHidden = false) =>
            editing || choice == VisibleChoice.Shown || (choice == VisibleChoice.Auto && (gameHidden ? alertMode && tripped : !alertMode || tripped));

        /// <summary>Closing Settings in alert mode goes back to waiting, even if the overlay had been shown or hidden by hand. With a reading to watch, a countdown comes first.</summary>
        public static VisibleChoice AfterEditor(VisibleChoice choice, bool alertMode) => alertMode ? VisibleChoice.Auto : choice;

        /// <summary>An overlay the user hid leaves the eye; one that alert mode is holding back leaves the ! mark.</summary>
        public static CornerMark Mark(bool overlayVisible, VisibleChoice choice, bool alertMode, bool gameHidden = false) =>
            overlayVisible || (gameHidden && choice == VisibleChoice.Auto) ? CornerMark.None : choice == VisibleChoice.Hidden ? CornerMark.Eye : alertMode ? CornerMark.Alert : CornerMark.None;

        /// <summary>The show/hide key: showing keeps it up; hiding goes back to waiting, or, with an alert on screen or alert mode off, keeps it away.</summary>
        public static VisibleChoice Toggle(bool visibleNow, bool alertMode, bool tripped) =>
            !visibleNow ? VisibleChoice.Shown : alertMode && !tripped ? VisibleChoice.Auto : VisibleChoice.Hidden;
    }
}
