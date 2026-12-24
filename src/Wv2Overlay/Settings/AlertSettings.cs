using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>What appears when a watched box trips: the whole layout, only that box, or that box and some chosen ones.</summary>
    public enum AlertShow { Everything = 0, Tripped = 1, TrippedAndChosen = 2 }

    /// <summary>Where the boxes of an alert appear: along the top of the screen, or at a spot the user picked.</summary>
    public enum AlertPlace { TopLeft = 0, TopCenter = 1, TopRight = 2, Own = 3 }

    /// <summary>Alert mode: the overlay stays hidden until a watched box reaches its Warning number. A null <see cref="Watched"/> means the usual dangers.</summary>
    public sealed record AlertSettings(bool On = false, AlertShow Show = AlertShow.Tripped, string[]? Watched = null, string[]? Extra = null,
        int PeekSeconds = AlertSettings.DefaultPeek, AlertPlace Place = AlertPlace.TopLeft, double? SpotX = null, double? SpotY = null,
        int DelaySeconds = AlertSettings.DefaultDelay, int StaySeconds = AlertSettings.DefaultStay,
        bool? AsText = null,   // only in files of 1.10.1 and older; AlertLookUpgrade turns it into looks
        Dictionary<string, AlertLook>? Looks = null)   // by reading; one that is not in it alerts as the layout shows it
    {
        /// <summary>How long the corner bell shows the overlay before it hides again, in seconds.</summary>
        public const int DefaultPeek = 5, MinPeek = 3, MaxPeek = 60;

        /// <summary>How long a reading must stay past its Warning number before it alerts, in seconds; 0 alerts at once.</summary>
        public const int DefaultDelay = 0, MaxDelay = 60;

        /// <summary>How long an alert stays on screen after its reading is back to normal, in seconds.</summary>
        public const int DefaultStay = 5, MinStay = 1, MaxStay = 60;

        /// <summary>The user's own spot, once they have picked one.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public System.Windows.Point? OwnSpot => SpotX is double x && SpotY is double y ? new System.Windows.Point(x, y) : null;

        public static System.Collections.Generic.IReadOnlyList<string> DefaultWatched { get; } = new[] { "pins", "pinMax", "pinImbalance", "gpuHotSpot", "gpuMemory" };

        /// <summary>Drops ids that are not boxes, an unknown choice and a spot that is not a place (which could not be saved again).</summary>
        public AlertSettings Clean()
        {
            bool spot = SpotX is double x && SpotY is double y && double.IsFinite(x) && double.IsFinite(y);
            static string[]? Known(string[]? ids) => ids?.Where(id => id != null && ComponentCatalog.Find(id) != null).Distinct().ToArray();
            return new AlertSettings(On, Enum.IsDefined(typeof(AlertShow), Show) ? Show : AlertShow.Tripped, Known(Watched), Known(Extra),
                Math.Clamp(PeekSeconds, MinPeek, MaxPeek),
                Enum.IsDefined(typeof(AlertPlace), Place) ? Place : AlertPlace.TopLeft, spot ? SpotX : null, spot ? SpotY : null,
                Math.Clamp(DelaySeconds, 0, MaxDelay), Math.Clamp(StaySeconds, MinStay, MaxStay), AsText, CleanLooks(Looks));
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
