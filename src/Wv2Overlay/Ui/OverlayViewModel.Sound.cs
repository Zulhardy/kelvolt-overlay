using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;
using Wv2Overlay.Sound;

namespace Wv2Overlay.Ui
{
    /// <summary>The sound that goes with an alert on screen: a reading that pulses, or in alert mode a watched reading.</summary>
    public sealed partial class OverlayViewModel
    {
        private readonly ChimeTiming _chimeTiming = new ChimeTiming();

        /// <summary>Which watched readings are past Critical; alert mode itself knows only Warning.</summary>
        private readonly AlertMonitor _watchedCritical = new AlertMonitor { Delay = TimeSpan.Zero, Stay = TimeSpan.FromSeconds(1) };

        /// <summary>A sound is to be played, as chosen on the Alerts page.</summary>
        public event Action<Chime>? ChimeWanted;

        /// <summary>Lets the user hear the chosen sound: Warning and then Critical.</summary>
        public void PreviewSound() => Preview(Chime.Both, PreviewTime);

        /// <summary>Lets the user hear one level, with the alarm held back for that long.</summary>
        public void Preview(Chime chime, TimeSpan hold)
        {
            if (_alerts.Sound == AlarmSound.Off) return;
            _chimeTiming.HoldUntil(Now() + hold);
            ChimeWanted?.Invoke(chime);
        }

        /// <summary>A little longer than the longest sound with both levels.</summary>
        private static readonly TimeSpan PreviewTime = TimeSpan.FromSeconds(4.5);

        private bool _warningHeard, _criticalHeard;

        private void UpdateSound()
        {
            var (warning, critical) = AlertsOn ? AudibleAlerts() : AudibleAlarms();
            (_warningHeard, _criticalHeard) = (warning.Count > 0, critical.Count > 0);
            var now = AlertsOn ? AlertsInSight().ToArray() : AlarmTiles().Where(t => _alarms.Started(t.Key) != null).Select(t => t.Id).Distinct().ToArray();
            if (!now.SequenceEqual(GoingOff)) { GoingOff = now; GoingOffChanged?.Invoke(); }
            StepSound();
        }

        /// <summary>The readings that are past a limit now, with or without a sound: what the Alerts page names as the cause.</summary>
        public IReadOnlyList<string> GoingOff { get; private set; } = Array.Empty<string>();
        public event Action? GoingOffChanged;

        /// <summary>Sounds again when it is time to; false when there is nothing to be heard. Readings come too seldom to keep the beat.</summary>
        public bool StepSound()
        {
            if (_alerts.Sound == AlarmSound.Off || !(_visible || _stripVisible) || !(_warningHeard || _criticalHeard)) return false;
            if (_chimeTiming.Next(_warningHeard, _criticalHeard, Now()) is { } chime) ChimeWanted?.Invoke(chime);
            return true;
        }

        private (HashSet<string> Warning, HashSet<string> Critical) AudibleAlarms()
        {
            var (warning, critical) = (new HashSet<string>(), new HashSet<string>());
            _watchedCritical.Reset();
            if (!_visible) return (warning, critical);
            foreach (var (id, _, tile, key, _) in AlarmTiles())
            {
                if (_alarms.Started(key) == null) continue;
                if (tile.Alarm != AlarmPart.Pulse && _alerts.AlarmTimesOf(id).Rest == AlarmTimes.Once) continue;      // set not to repeat
                warning.Add(id);
                if (_alarms.Started(CriticalKey(key)) != null) critical.Add(id);
            }
            return (warning, critical);
        }

        private (HashSet<string> Warning, HashSet<string> Critical) AudibleAlerts()
        {
            var warning = AlertShowing && (_visible || _stripVisible) ? AlertsInSight().ToHashSet() : new HashSet<string>();
            return (warning, _watchedCritical.Ids.Where(warning.Contains).ToHashSet());
        }
    }
}
