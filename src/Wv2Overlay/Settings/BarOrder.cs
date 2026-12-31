using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// The places of the groups on the bar and of the readings in each group, kept as one list of every reading, group after group. A reading has its place
    /// whether it is shown or not, so switching it off and on again never moves it.
    /// </summary>
    public static class BarOrder
    {
        /// <summary>The order everyone starts with, the most important first.</summary>
        public static readonly IReadOnlyList<(string Name, string[] Ids)> Groups = new[]
        {
            ("FPS", new[] { "fps", "fpsLow1", "fpsLow01", "frameTime" }),
            ("GPU", new[] { "gpuLoad", "gpuCore", "gpuCoreClock", "gpuHotSpot", "gpuMemory", "gpuFan" }),
            ("CPU", new[] { "cpuLoad", "cpuTemp", "cpuClock" }),
            ("VRAM", new[] { "vramUsed", "gpuMemoryClock" }),
            ("RAM", new[] { "ramUsed", "ramClock" }),
            ("PWR", new[] { "totalPower", "gpuPower", "totalCurrent", "avgVoltage" }),
            ("PINS", new[] { "pins", "pinMax", "pinImbalance", "checks" }),
            ("TEMP", new[] { "onboardIn", "onboardOut", "external1", "external2", "wvFan" }),
        };

        public static readonly string[] Default = Groups.SelectMany(g => g.Ids).ToArray();

        private static readonly Dictionary<string, string> GroupById = Groups.SelectMany(g => g.Ids.Select(id => (id, g.Name))).ToDictionary(p => p.id, p => p.Name);

        /// <summary>The name of the group a reading sits in.</summary>
        public static string GroupOf(string id) => GroupById[id];

        /// <summary>Every reading once, group after group: unknown and repeated ones are dropped, and missing ones follow in the starting order.</summary>
        public static string[] Clean(IEnumerable<string?> ids)
        {
            var known = ids.OfType<string>().Where(GroupById.ContainsKey).Distinct().ToList();
            return known.Concat(Default.Except(known)).GroupBy(GroupOf).SelectMany(g => g).ToArray();
        }

        /// <summary>
        /// The order of a layout that has none saved. A bar from before there was one keeps its groups as its readings have them; the readings in each get
        /// the starting order. Anything else starts with the starting order.
        /// </summary>
        public static string[] Unsaved(bool bar, IEnumerable<LayoutItem> items)
        {
            if (!bar) return Default;
            var groups = items.Select(i => GroupOf(i.Id)).Concat(Groups.Select(g => g.Name)).Distinct();
            return groups.SelectMany(name => Groups.First(g => g.Name == name).Ids).ToArray();
        }

        /// <summary>What to save for an order: nothing when the layout would open with it anyway.</summary>
        public static string[]? ToSave(string[] order, bool bar, IEnumerable<LayoutItem> items) => order.SequenceEqual(Unsaved(bar, items)) ? null : order;
    }
}
