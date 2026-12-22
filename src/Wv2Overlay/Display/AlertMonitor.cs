using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Display
{
    /// <summary>One watched box's reading and the Warning number it is held against.</summary>
    public sealed record AlertReading(string Id, double Value, double Limit, bool HigherIsWorse, string Unit);

    /// <summary>
    /// Which watched readings are past their limit. A reading clears only once it is a little inside the limit again, and an alert
    /// stays up at least <see cref="MinShown"/>, so the overlay does not flicker.
    /// </summary>
    public sealed class AlertMonitor
    {
        public static readonly TimeSpan MinShown = TimeSpan.FromSeconds(5);

        private readonly HashSet<string> _tripped = new HashSet<string>();
        private string[] _ids = Array.Empty<string>();
        private TimeSpan _since;

        public bool Showing { get; private set; }

        /// <summary>The readings that are tripped; while an alert is only being held up, the last ones that were.</summary>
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
            "MHz" => 100,
            "FPS" => 5,
            "ms" => 2,
            _ => 0,
        };

        /// <summary>Takes the latest readings; true when what is showing changed.</summary>
        public bool Update(IEnumerable<AlertReading> readings, TimeSpan now)
        {
            var still = new HashSet<string>();
            foreach (var r in readings)
            {
                if (double.IsNaN(r.Value)) continue;
                double limit = _tripped.Contains(r.Id) ? r.Limit + (r.HigherIsWorse ? -Margin(r.Unit) : Margin(r.Unit)) : r.Limit;
                if (r.HigherIsWorse ? r.Value > limit : r.Value < limit) still.Add(r.Id);
            }
            _tripped.Clear();
            _tripped.UnionWith(still);

            bool showing = Showing;
            var ids = _ids;
            if (still.Count > 0)
            {
                if (!showing) _since = now;
                showing = true;
                ids = still.OrderBy(i => i, StringComparer.Ordinal).ToArray();
            }
            else if (showing && now - _since >= MinShown)
            {
                showing = false;
                ids = Array.Empty<string>();
            }
            bool changed = showing != Showing || !ids.SequenceEqual(_ids);
            Showing = showing;
            _ids = ids;
            return changed;
        }

        public void Reset()
        {
            _tripped.Clear();
            _ids = Array.Empty<string>();
            Showing = false;
        }
    }

    /// <summary>What the user last asked of the overlay: leave it to alert mode, keep it up, or keep it away.</summary>
    public enum VisibleChoice { Auto, Shown, Hidden }

    /// <summary>The small button left in the screen's corner while the overlay is off screen.</summary>
    public enum CornerMark { None, Eye, Alert }

    public static class AlertVisibility
    {
        public static bool Wanted(VisibleChoice choice, bool alertMode, bool tripped, bool editing) =>
            editing || choice == VisibleChoice.Shown || (choice == VisibleChoice.Auto && (!alertMode || tripped));

        /// <summary>Closing the layout editor in alert mode goes back to waiting, even if the overlay had been shown or hidden by hand.</summary>
        public static VisibleChoice AfterEditor(VisibleChoice choice, bool alertMode) => alertMode ? VisibleChoice.Auto : choice;

        /// <summary>An overlay the user hid leaves the eye; one that alert mode is holding back leaves the ! mark.</summary>
        public static CornerMark Mark(bool overlayVisible, VisibleChoice choice, bool alertMode) =>
            overlayVisible ? CornerMark.None : choice == VisibleChoice.Hidden ? CornerMark.Eye : alertMode ? CornerMark.Alert : CornerMark.None;

        /// <summary>The show/hide key: showing keeps it up; hiding goes back to waiting, or, with an alert on screen or alert mode off, keeps it away.</summary>
        public static VisibleChoice Toggle(bool visibleNow, bool alertMode, bool tripped) =>
            !visibleNow ? VisibleChoice.Shown : alertMode && !tripped ? VisibleChoice.Auto : VisibleChoice.Hidden;
    }
}
