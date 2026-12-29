using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// The presets of earlier versions, kept to know which saved ones were never touched. Only the Temperatures mark stays on a kept one, unseen: its
    /// WireView tiles are left out while there is no WireView.
    /// </summary>
    public static class Presets
    {
        public const string Gaming = "gaming", WireView = "wireview", Temperatures = "temperatures";

        /// <summary>As the app makes them, in the order they are listed.</summary>
        public static IReadOnlyList<NamedCustomLayout> All { get; } = new[]
        {
            // the sizes only show when someone switches it from Bar to Tiles
            new NamedCustomLayout("Gaming", Layout(("fps", 3), ("fpsLow1", 3), ("frameTime", 6), ("gpuLoad", 3), ("gpuCore", 3), ("cpuLoad", 3), ("vramUsed", 3), ("ramUsed", 6), ("gpuPower", 6)) with { Bar = true }, Gaming),
            new NamedCustomLayout("WireView Pro 2", Layout(("pins", 12), ("totalPower", 3), ("totalCurrent", 3), ("avgVoltage", 3), ("pinImbalance", 3)), WireView),
            new NamedCustomLayout("Temperatures", Layout(("gpuCore", 4), ("gpuHotSpot", 4), ("gpuMemory", 4), ("onboardIn", 3), ("onboardOut", 3), ("external1", 3), ("external2", 3)), Temperatures),
        };

        private static CustomLayoutSettings Layout(params (string Id, int Span)[] items) => ComponentCatalog.Blank with
        {
            Items = items.Select(i => new LayoutItem(i.Id, i.Span,
                Variant: i.Id switch
                {
                    "frameTime" => Array.IndexOf(BoxDesigns.Options(i.Id), TileDesign.Flow),
                    "pinImbalance" => Array.IndexOf(BoxDesigns.Options(i.Id), TileDesign.Fill),      // like the tiles beside it
                    _ => 0,
                })).ToArray(),
        };

        public static NamedCustomLayout? Find(string? mark) => All.FirstOrDefault(p => p.Preset == mark);

        /// <summary>
        /// The library without the presets. One the user changed, one with a game or the Everyday mark, and the one that is showing stay, as their own;
        /// the others go. <paramref name="active"/> moves along with the layout it points at.
        /// </summary>
        public static (NamedCustomLayout[] Layouts, int Active) Retire(IReadOnlyList<NamedCustomLayout> saved, int active)
        {
            var result = new List<NamedCustomLayout>();
            int at = 0;
            for (int i = 0; i < saved.Count; i++)
            {
                var l = saved[i];
                if (Find(l.Preset) is { } preset && i != active && l.Tied.Count == 0 && !l.Everyday && Untouched(l, preset)) continue;
                if (i == active) at = result.Count;
                if (l.Preset != null)
                {
                    var others = saved.Where(o => o.Preset == null).Concat(result).Select(o => o.Name);
                    l = l with { Name = ComponentCatalog.UniqueLayoutName(l.Name, others), Preset = l.Preset == Temperatures ? Temperatures : null };
                }
                result.Add(l);
            }
            return (result.ToArray(), at);
        }

        /// <summary>The same readings in the same way. Where it stood on the screen and what the probes are called do not count.</summary>
        private static bool Untouched(NamedCustomLayout saved, NamedCustomLayout preset)
        {
            static string Look(CustomLayoutSettings s) => JsonSerializer.Serialize(ComponentCatalog.Sanitize(s) with
            {
                External1Name = "", External2Name = "", Pieces = null, Place = null, FreeWidth = 0, FreeHeight = 0,
                Items = ComponentCatalog.Sanitize(s).Items.Select(i => i with { Box = null }).ToArray(),
            });
            return saved.Layout.Names is not { Count: > 0 } && Look(saved.Layout) == Look(preset.Layout);
        }
    }
}
