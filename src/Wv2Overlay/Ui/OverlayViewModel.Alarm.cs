using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The alarm of a single reading: its tile, or its number on a bar or in text, pulses in the warning colour while the overlay is on screen. In alert mode the readings it watches do.</summary>
    public sealed partial class OverlayViewModel
    {
        /// <summary>A moment longer than the reading needs, so one that hovers around its limit does not start a new alarm each time.</summary>
        private readonly AlertMonitor _alarms = new AlertMonitor { Stay = TimeSpan.FromSeconds(1) };

        /// <summary>Seconds from one pulse to the next. Critical is exactly twice as fast, so both are at their brightest together.</summary>
        public const double WarningPulse = 1.6, CriticalPulse = WarningPulse / 2;

        /// <summary>The most a tile's colour changes in one step, so it never jumps when a pulse starts or ends.</summary>
        private const double GlowStep = 0.25;

        private static string CriticalKey(string key) => key + " critical";

        private void UpdateAlarms()
        {
            var readings = new List<AlertReading>();
            if (!AlertsOn)
                foreach (var (id, i, tile, key, limit) in AlarmTiles())
                {
                    var style = StyleOf(id);
                    double value = id == "pins" ? tile.Value : tile.Trend?.Value ?? double.NaN;
                    readings.Add(new AlertReading(key, value, limit, style.HigherIsWorse, BoxStyles.UnitOf(id), TimeSpan.FromSeconds(_alerts.AlarmTimesOf(id).Wait)));
                    if (style.Critical.On)
                        readings.Add(new AlertReading(CriticalKey(key), value, style.Critical.Limit, style.HigherIsWorse, BoxStyles.UnitOf(id), TimeSpan.Zero));
                }
            _alarms.Update(readings, Now());
            ShowAlarms();
        }

        private void ShowAlarms()
        {
            AimAlarms();
            foreach (var (tile, seen) in EveryTile())
                if (!EasesFade || !seen) tile.Glow = GlowGoal(tile);
            if (EveryTile().Any(t => t.Seen && StillMoves(t.Tile))) AlarmStarted?.Invoke();
        }

        /// <summary>The readings of the layout whose alarm is on and that have a limit to be past.</summary>
        private IEnumerable<(string Id, int At, TileViewModel Tile, string Key, double Limit)> AlarmTiles()
        {
            foreach (var id in Custom.Tiles.Select(t => t.Id).Where(id => AlertSettings.CanAlarm(id) && _alerts.AlarmOn(id)).Where(HasPlace))
            {
                if (FirstLimit(id) is not { } limit) continue;
                var tiles = TilesOf(id);
                for (int i = 0; i < tiles.Length; i++) yield return (id, i, tiles[i], SolidKey(id, i, limit), limit);
            }
        }

        private IEnumerable<(TileViewModel Tile, bool Seen)> EveryTile()
        {
            var shown = _visible ? Custom.Tiles.Select(t => t.Id).ToHashSet() : _stripVisible ? AlertBoxes.Select(b => b.Id).ToHashSet() : new HashSet<string>();
            return ComponentCatalog.All.SelectMany(i => TilesOf(i.Id).Select(t => (t, shown.Contains(i.Id))));
        }

        /// <summary>
        /// When an alarm's round started. A new alarm takes the others along, so tiles pulse and rest as a group; one that pulses only once is left alone.
        /// </summary>
        private TimeSpan? RoundStart(string id, string key)
        {
            if (_alarms.Started(key) is not { } own || _alerts.AlarmTimesOf(id).Rest == AlarmTimes.Once) return _alarms.Started(key);
            return AlarmTiles().Select(t => _alarms.Started(t.Key) ?? own).Append(own).Max();
        }

        /// <summary>Where each alarm is in its round now.</summary>
        private void AimAlarms()
        {
            foreach (var (tile, _) in EveryTile()) (tile.Alarm, tile.AlarmCritical) = (AlarmPart.None, false);
            if (AlertsOn) { AimAlerts(); return; }
            foreach (var (id, _, tile, key, _) in AlarmTiles())
            {
                if (RoundStart(id, key) is not { } started)
                {
                    if (_alarms.WaitingSince(key) != null) tile.Alarm = AlarmPart.Wait;
                    continue;
                }
                tile.AlarmCritical = _alarms.Started(CriticalKey(key)) != null;
                tile.Alarm = tile.AlarmCritical ? AlarmPart.Pulse : _alerts.AlarmTimesOf(id).At((Now() - started).TotalSeconds).Part;
                tile.AlarmBrush = Solid(BoxStyles.ColorFor(ShownStyleOf(id), tile.AlarmCritical ? BoxLevel.Critical : BoxLevel.Warning));
            }
        }

        /// <summary>The watched readings that alert and can be seen: in a box of their own, or in an overlay that is on screen.</summary>
        private IEnumerable<string> AlertsInSight() => AlertShowing ? _monitor.Ids.Where(id => AlertBoxesOnly || HasPlace(id) || AlertIn(Custom.PieceOf(id))) : Array.Empty<string>();

        /// <summary>In alert mode the readings that alert pulse, wherever they are shown, so it is always clear which ones set off the sound.</summary>
        private void AimAlerts()
        {
            foreach (var id in AlertsInSight())
            {
                var style = StyleOf(id);
                bool critical = _watchedCritical.Ids.Contains(id);
                var part = critical ? AlarmPart.Pulse : _alerts.AlarmTimesOf(id).At((Now() - (_monitor.Started(id) ?? Now())).TotalSeconds).Part;
                var view = AlertBoxesOnly && AlertBoxes.FirstOrDefault(b => b.Id == id) is { } box ? box.Ink : ViewOf(id);
                foreach (var tile in id == "pins" ? WorstPins(style) : TilesOf(id))
                    (tile.Alarm, tile.AlarmCritical, tile.AlarmBrush) = (part, critical, InkOf(view, id, critical ? BoxLevel.Critical : BoxLevel.Warning));
            }
        }

        /// <summary>The pins past the limit; the highest one while the alert stays up after they are back.</summary>
        private IEnumerable<TileViewModel> WorstPins(BoxStyle style)
        {
            var past = Tiles.Where(t => t.Value > (FirstLimit("pins") ?? style.Warning.Limit)).ToList();
            return past.Count > 0 ? past : Tiles.Where(t => !double.IsNaN(t.Value)).OrderByDescending(t => t.Value).Take(1);
        }

        /// <summary>Something shows its alarm now.</summary>
        public bool AlarmGlows => EveryTile().Any(t => t.Seen && t.Tile.Glow > 0);

        /// <summary>All tiles pulse together, by the same clock. Where nothing moves, because Windows has its animations off, the colour just stays.</summary>
        private double GlowGoal(TileViewModel tile) => tile.Alarm switch
        {
            AlarmPart.Rest => 1,
            AlarmPart.Pulse when EasesFade => 0.5 + 0.5 * Math.Cos(2 * Math.PI * Now().TotalSeconds / (tile.AlarmCritical ? CriticalPulse : WarningPulse)),
            AlarmPart.Pulse => 1,
            _ => 0,
        };

        private bool StillMoves(TileViewModel tile) => EasesFade && (tile.Alarm == AlarmPart.Pulse || tile.Glow != GlowGoal(tile));

        /// <summary>A tile pulses, or its colour is on its way. Can be raised again while it is.</summary>
        public event Action? AlarmStarted;

        /// <summary>Counts the steps of the alarms, so only their own tiles are drawn again.</summary>
        public int AlarmRevision { get => _alarmRevision; private set => Set(ref _alarmRevision, value); }
        private int _alarmRevision;

        /// <summary>One step of every alarm; false when all of them stand still.</summary>
        public bool StepAlarms()
        {
            AimAlarms();
            bool moves = false;
            foreach (var (tile, seen) in EveryTile())
            {
                double goal = GlowGoal(tile);
                tile.Glow = seen ? tile.Glow + Math.Clamp(goal - tile.Glow, -GlowStep, GlowStep) : goal;
                if (Math.Abs(tile.Glow - goal) < 1e-6) tile.Glow = goal;
                moves |= seen && StillMoves(tile);
                ShowContent(tile, tile.FadesContent);
            }
            AlarmRevision++;
            return moves;
        }

        /// <summary>Text and bars that are faded come up with the alarm.</summary>
        private static void ShowContent(TileViewModel tile, bool fades)
        {
            tile.FadesContent = fades;
            tile.ContentOpacity = fades ? tile.BoxOpacity + (1 - tile.BoxOpacity) * tile.Glow : 1.0;
        }

        /// <summary>The tile whose alarm a box shows; for the pins as one tile (null) the most urgent of them.</summary>
        public TileViewModel AlarmTile(TileViewModel? tile) =>
            tile ?? Tiles.OrderByDescending(t => t.AlarmCritical).ThenByDescending(t => t.Alarm).ThenByDescending(t => t.Glow).First();

        /// <summary>Seconds since a reading went past its limit, as its timeline shows them; null when it is not past it.</summary>
        public double? AlarmAt(string id)
        {
            var times = _alerts.AlarmTimesOf(id);
            double? first = null;
            if (!AlertsOn)
                foreach (var (_, _, _, key, _) in AlarmTiles().Where(t => t.Id == id))
                    if ((RoundStart(id, key) is { } on ? times.Wait + times.At((Now() - on).TotalSeconds).Into
                        : _alarms.WaitingSince(key) is { } since ? Math.Min(times.Wait, (Now() - since).TotalSeconds) : (double?)null) is { } at && !(at <= first)) first = at;
            return first;
        }

        public bool HasLimit(string id) => FirstLimit(id) != null;
    }
}
