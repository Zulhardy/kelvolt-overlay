using System;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>What appears when a watched box trips: the whole layout, only that box, or that box and some chosen ones.</summary>
    public enum AlertShow { Everything = 0, Tripped = 1, TrippedAndChosen = 2 }

    /// <summary>Alert mode: the overlay stays hidden until a watched box reaches its Warning number. A null <see cref="Watched"/> means the usual dangers.</summary>
    public sealed record AlertSettings(bool On = false, AlertShow Show = AlertShow.Everything, string[]? Watched = null, string[]? Extra = null)
    {
        public static System.Collections.Generic.IReadOnlyList<string> DefaultWatched { get; } = new[] { "pins", "pinMax", "pinImbalance", "gpuHotSpot", "gpuMemory" };

        /// <summary>Drops ids that are not boxes and an unknown choice.</summary>
        public AlertSettings Clean()
        {
            static string[]? Known(string[]? ids) => ids?.Where(id => id != null && ComponentCatalog.Find(id) != null).Distinct().ToArray();
            return new AlertSettings(On, Enum.IsDefined(typeof(AlertShow), Show) ? Show : AlertShow.Everything, Known(Watched), Known(Extra));
        }
    }
}
