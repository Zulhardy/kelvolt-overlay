using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// Which readings a Large box's "Several readings" graph draws: at most four, all in one unit so they share a scale, except the one pair that is
    /// drawn on two scales (FPS and frame time). The rules live here so the picker, the saved settings and the drawing all agree.
    /// </summary>
    public static class MultiReadings
    {
        public const int Max = 4;
        private const string Fps = "fps", FrameTime = "frameTime";

        public static IReadOnlyList<(string Name, string[] Ids)> Presets { get; } = new (string, string[])[]
        {
            ("GPU temperatures", new[] { "gpuCore", "gpuHotSpot", "gpuMemory" }),
            ("GPU + Memory clock", new[] { "gpuCoreClock", "gpuMemoryClock" }),
            ("CPU + GPU load", new[] { "cpuLoad", "gpuLoad" }),
            ("FPS + frame time", new[] { Fps, FrameTime }),
        };

        private static bool Known(string? id) => id != null && id != "pins" && ComponentCatalog.Find(id) != null;

        private static bool IsPair(string a, string b) => (a == Fps && b == FrameTime) || (a == FrameTime && b == Fps);

        /// <summary>True for exactly FPS and frame time, in either order: the one set drawn on two scales.</summary>
        public static bool IsDual(IReadOnlyList<string> ids) => ids.Count == 2 && IsPair(ids[0], ids[1]);

        /// <summary>Drops unknown readings, the pin block and repeats; keeps the first four that share the first one's unit (or its FPS and frame time partner).</summary>
        public static string[] Clean(IEnumerable<string?>? ids)
        {
            var kept = new List<string>();
            if (ids == null) return kept.ToArray();
            foreach (var id in ids)
            {
                if (!Known(id) || kept.Contains(id!) || kept.Count >= Max) continue;
                if (kept.Count == 0) { kept.Add(id!); continue; }
                if (kept.Count == 2 && IsDual(kept)) break;
                if (BoxStyles.UnitOf(id!) == BoxStyles.UnitOf(kept[0])) kept.Add(id!);
                else if (kept.Count == 1 && IsPair(kept[0], id!)) kept.Add(id!);
            }
            return kept.ToArray();
        }

        /// <summary>Why a reading cannot be added to the current choice, in words for a tooltip; null when it can.</summary>
        public static string? WhyNot(IReadOnlyList<string> current, string id)
        {
            if (!Known(id)) return "Not available";
            if (current.Contains(id)) return "Already chosen";
            if (!SharesScale(current, id)) return "A different unit, so it cannot share this graph's scale.";
            return current.Count >= Max ? "At most 4 readings" : null;
        }

        /// <summary>True when the reading can be drawn on the scale of the current choice: the same unit, or FPS joining frame time (or the reverse).</summary>
        private static bool SharesScale(IReadOnlyList<string> current, string id) =>
            current.Count == 0 || (!IsDual(current) && (BoxStyles.UnitOf(id) == BoxStyles.UnitOf(current[0]) || (current.Count == 1 && IsPair(current[0], id))));
    }
}
