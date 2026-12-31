using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>What appears when a watched box trips: the whole layout, only that box, or that box and some chosen ones.</summary>
    public enum AlertShow { Everything = 0, Tripped = 1, TrippedAndChosen = 2 }

    /// <summary>Where the boxes of an alert appear: along the top of the screen, or at a spot the user picked.</summary>
    public enum AlertPlace { TopLeft = 0, TopCenter = 1, TopRight = 2, Own = 3 }

    /// <summary>Alert mode: the overlay stays hidden until a watched box reaches its Warning number. A reading with its alarm on is one alert mode watches.</summary>
    public sealed record AlertSettings(bool On = false, AlertShow Show = AlertShow.Tripped, string[]? Watched = null, string[]? Extra = null,   // Watched: only in files of 1.11.1 and older; Clean turns it into alarms
        int PeekSeconds = AlertSettings.DefaultPeek, AlertPlace Place = AlertPlace.TopLeft, double? SpotX = null, double? SpotY = null,
        int DelaySeconds = AlertSettings.DefaultDelay, int StaySeconds = AlertSettings.DefaultStay,
        bool? AsText = null,   // only in files of 1.10.1 and older; AlertLookUpgrade turns it into looks
        Dictionary<string, AlertLook>? Looks = null,   // by reading; one that is not in it alerts as the layout shows it
        AlarmTimes? Alarm = null,   // of every tile without times of its own; absent means the usual ones
        Dictionary<string, TileAlarm>? TileAlarms = null,   // by reading, what it has of its own
        AlarmSound Sound = AlarmSound.Off, int SoundVolume = AlertSettings.DefaultVolume, int WarningRepeat = AlertSettings.DefaultRepeat, int CriticalRepeat = AlertSettings.DefaultRepeat,   // of tile alarms and alert mode alike
        Dictionary<string, double>? Sizes = null,   // by reading, how large its alert is on screen; one that is not in it is as large as the overlay
        AlarmSound LastSound = AlarmSound.Off)   // what was selected before the sound was turned off
    {
        public AlertSettings WithSound(AlarmSound sound) => this with { Sound = sound, LastSound = sound == AlarmSound.Off && Sound != AlarmSound.Off ? Sound : LastSound };

        /// <summary>Off, or back on as it was last selected.</summary>
        public AlertSettings ToggleSound() => WithSound(Sound != AlarmSound.Off ? AlarmSound.Off : LastSound != AlarmSound.Off ? LastSound : AlarmSound.GlassChime);

        /// <summary>How long the corner bell shows the overlay before it hides again, in seconds.</summary>
        public const int DefaultPeek = 5, MinPeek = 3, MaxPeek = 60;

        /// <summary>How long a reading must stay past its Warning number before it alerts, in seconds; 0 alerts at once.</summary>
        public const int DefaultDelay = 0, MaxDelay = 60;

        /// <summary>How long an alert stays on screen after its reading is back to normal, in seconds.</summary>
        public const int DefaultStay = 5, MinStay = 1, MaxStay = 60;

        /// <summary>How loud the alarm sound is, in percent. Not down to 0: an alarm that is on but silent would be trusted.</summary>
        public const int DefaultVolume = 50, MinVolume = 5, MaxVolume = 100;

        /// <summary>From the start of one alarm sound to the start of the next, in seconds.</summary>
        public const int DefaultRepeat = 2, MinRepeat = 1, MaxRepeat = 10;

        /// <summary>The size of an alert, where 1 is 100%.</summary>
        public const double MinSize = 0.5, MaxSize = 4;

        /// <summary>The user's own spot, once they have picked one.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public System.Windows.Point? OwnSpot => SpotX is double x && SpotY is double y ? new System.Windows.Point(x, y) : null;

        /// <summary>Drops ids that are not boxes, an unknown choice and a spot that is not a place (which could not be saved again).</summary>
        public AlertSettings Clean()
        {
            bool spot = SpotX is double x && SpotY is double y && double.IsFinite(x) && double.IsFinite(y);
            static string[]? Known(string[]? ids) => ids?.Where(id => id != null && ComponentCatalog.Find(id) != null).Distinct().ToArray();
            return new AlertSettings(On, Enum.IsDefined(typeof(AlertShow), Show) ? Show : AlertShow.Tripped, null, Known(Extra),
                Math.Clamp(PeekSeconds, MinPeek, MaxPeek),
                Enum.IsDefined(typeof(AlertPlace), Place) ? Place : AlertPlace.TopLeft, spot ? SpotX : null, spot ? SpotY : null,
                Math.Clamp(DelaySeconds, 0, MaxDelay), Math.Clamp(StaySeconds, MinStay, MaxStay), AsText, CleanLooks(Looks),
                Alarm?.Clean() is { } times && times != new AlarmTimes() ? times : null, CleanAlarms(WatchedAsAlarms()),
                Enum.IsDefined(typeof(AlarmSound), Sound) ? Sound : AlarmSound.Off, Math.Clamp(SoundVolume, MinVolume, MaxVolume),
                Math.Clamp(WarningRepeat, MinRepeat, MaxRepeat), Math.Clamp(CriticalRepeat, MinRepeat, MaxRepeat), CleanSizes(Sizes),
                Enum.IsDefined(typeof(AlarmSound), LastSound) ? LastSound : AlarmSound.Off);
        }

        /// <summary>The usual dangers have their alarm on from the start: an overloaded pin can damage the connector, and a graphics card can overheat.</summary>
        private static bool AlarmsAtFirst(string id) => id is "pins" or "pinMax" or "pinImbalance" or "gpuHotSpot" or "gpuMemory";

        /// <summary>Older files listed apart what alert mode watched. Each of those gets its alarm, so nothing that was watched is lost;
        /// the graphics card's two that were taken off that list stay quiet.</summary>
        private Dictionary<string, TileAlarm>? WatchedAsAlarms()
        {
            if (Watched is not { } watched) return TileAlarms;
            var alarms = new Dictionary<string, TileAlarm>(TileAlarms ?? new Dictionary<string, TileAlarm>());
            foreach (var id in watched.Where(id => id != null)) alarms[id] = AlarmOf(id) with { On = true };
            foreach (var id in new[] { "gpuHotSpot", "gpuMemory" })
                if (!watched.Contains(id) && AlarmOf(id).On == null) alarms[id] = AlarmOf(id) with { On = false };
            return alarms;
        }

        /// <summary>Whether the reading's tile can pulse: the checks are words, without a limit to be past.</summary>
        public static bool CanAlarm(string id) => id != "checks" && ComponentCatalog.Find(id) != null;

        public TileAlarm AlarmOf(string id) => TileAlarms != null && TileAlarms.TryGetValue(id, out var own) ? own : new TileAlarm();

        /// <summary>The reading's one switch: its tile pulses past its limit, and with alert mode on it pops up then. The checks only pop up.</summary>
        public bool AlarmOn(string id) => ComponentCatalog.Find(id) != null && (AlarmOf(id).On ?? AlarmsAtFirst(id));

        /// <summary>The times of every reading that has none of its own.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public AlarmTimes SharedAlarm => Alarm ?? new AlarmTimes();

        public AlarmTimes AlarmTimesOf(string id)
        {
            var (own, shared) = (AlarmOf(id), SharedAlarm);
            return new AlarmTimes(own.Wait ?? shared.Wait, own.Pulse ?? shared.Pulse, own.Rest ?? shared.Rest);
        }

        public AlertSettings WithAlarm(string id, TileAlarm alarm) =>
            this with { TileAlarms = new Dictionary<string, TileAlarm>(TileAlarms ?? new Dictionary<string, TileAlarm>()) { [id] = alarm } };

        /// <summary>Every tile's alarm on or off; their own times stay.</summary>
        public AlertSettings WithAllAlarms(bool on)
        {
            var all = this;
            foreach (var info in ComponentCatalog.All) if (CanAlarm(info.Id)) all = all.WithAlarm(info.Id, AlarmOf(info.Id) with { On = on });
            return all;
        }

        private static Dictionary<string, TileAlarm>? CleanAlarms(Dictionary<string, TileAlarm>? alarms)
        {
            if (alarms == null) return null;
            var kept = new Dictionary<string, TileAlarm>();
            foreach (var (id, own) in alarms)
            {
                if (own == null || ComponentCatalog.Find(id) == null) continue;
                static int? Within(int? value, int least, int most) => value is int v ? Math.Clamp(v, least, most) : null;
                var clean = new TileAlarm(own.On == AlarmsAtFirst(id) ? null : own.On,
                    Within(own.Wait, 0, AlarmTimes.Most), Within(own.Pulse, 1, AlarmTimes.Most), Within(own.Rest, 0, AlarmTimes.Once));
                if (clean != new TileAlarm()) kept[id] = clean;
            }
            return kept.Count == 0 ? null : kept;
        }

        /// <summary>The look chosen for a reading's alert; null for as in the layout.</summary>
        public AlertLook? LookOf(string id) => Looks != null && Looks.TryGetValue(id, out var look) ? look : null;

        /// <summary>These settings with another look for one reading; null puts it back to as in the layout.</summary>
        public AlertSettings WithLook(string id, AlertLook? look)
        {
            var looks = Looks == null ? new Dictionary<string, AlertLook>() : new Dictionary<string, AlertLook>(Looks);
            if (look?.For(id) is { } known) looks[id] = known; else looks.Remove(id);
            return this with { Looks = looks.Count == 0 ? null : looks };
        }

        /// <summary>The size the user gave a reading's alert; null while it follows the overlay.</summary>
        public double? SizeOf(string id) => Sizes != null && Sizes.TryGetValue(id, out double size) ? size : null;

        /// <summary>These settings with another size for one reading's alert; null lets it follow the overlay again.</summary>
        public AlertSettings WithSize(string id, double? size)
        {
            var sizes = Sizes == null ? new Dictionary<string, double>() : new Dictionary<string, double>(Sizes);
            if (size is { } s) sizes[id] = s; else sizes.Remove(id);
            return this with { Sizes = CleanSizes(sizes) };
        }

        private static Dictionary<string, double>? CleanSizes(Dictionary<string, double>? sizes)
        {
            var kept = sizes?.Where(s => ComponentCatalog.Find(s.Key) != null && double.IsFinite(s.Value)).ToDictionary(s => s.Key, s => Math.Round(Math.Clamp(s.Value, MinSize, MaxSize), 2));
            return kept is { Count: > 0 } ? kept : null;
        }

        private static Dictionary<string, AlertLook>? CleanLooks(Dictionary<string, AlertLook>? looks)
        {
            if (looks == null) return null;
            var kept = new Dictionary<string, AlertLook>();
            foreach (var (id, look) in looks)
                if (ComponentCatalog.Find(id) != null && look?.For(id) is { } known) kept[id] = known;
            return kept.Count == 0 ? null : kept;
        }
    }
}
