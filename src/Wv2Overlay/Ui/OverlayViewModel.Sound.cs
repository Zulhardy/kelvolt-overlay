using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;
using Wv2Overlay.Sound;

namespace Wv2Overlay.Ui
{
    /// <summary>The sound that goes with an alert on screen: a tile that pulses, or in alert mode a watched reading.</summary>
    public sealed partial class OverlayViewModel
    {
        private readonly ChimeTiming _chimeTiming = new ChimeTiming();

        /// <summary>Which watched readings are past Critical; alert mode itself knows only Warning.</summary>
        private readonly AlertMonitor _watchedCritical = new AlertMonitor { Delay = TimeSpan.Zero, Stay = TimeSpan.FromSeconds(1) };

        /// <summary>A sound is to be played, as chosen on the Alerts page.</summary>
        public event Action<Chime>? ChimeWanted;

        /// <summary>Lets the user hear the chosen sound: Warning and then Critical.</summary>
        public void PreviewSound()
        {
            if (_alerts.Sound != AlarmSound.Off) ChimeWanted?.Invoke(Chime.Both);
        }

        /// <summary>The timing goes on without a sound chosen, so one picked in the middle of an alert does not start as if the alert were new.</summary>
        private void UpdateSound()
        {
            var (warning, critical) = AlertsOn ? AudibleAlerts() : AudibleTiles();
            if (_chimeTiming.Next(warning, critical, Now()) is { } chime && _alerts.Sound != AlarmSound.Off) ChimeWanted?.Invoke(chime);
        }

        private (HashSet<string> Warning, HashSet<string> Critical) AudibleTiles()
        {
            var (warning, critical) = (new HashSet<string>(), new HashSet<string>());
            _watchedCritical.Reset();
            if (!_visible) return (warning, critical);
            foreach (var (id, _, _, key, _) in AlarmTiles())
            {
                if (ViewOf(id) != ReadingView.Tiles || _alarms.Started(key) == null) continue;
                warning.Add(id);
                if (_alarms.Started(CriticalKey(key)) != null) critical.Add(id);
            }
            return (warning, critical);
        }

        private (HashSet<string> Warning, HashSet<string> Critical) AudibleAlerts()
        {
            _watchedCritical.Update(WatchedReadings().Where(r => StyleOf(r.Id).Critical.On).Select(r => r with { Limit = StyleOf(r.Id).Critical.Limit }).ToList(), Now());
            var warning = AlertShowing && (_visible || _stripVisible) ? _monitor.Ids.ToHashSet() : new HashSet<string>();
            return (warning, _watchedCritical.Ids.Where(warning.Contains).ToHashSet());
        }
    }
}
