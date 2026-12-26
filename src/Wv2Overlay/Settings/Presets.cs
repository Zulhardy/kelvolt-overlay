using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>The ready-made layouts. They are ordinary saved layouts with a mark, so they can be changed; the mark, not the name, says which one it is.</summary>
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
        /// The saved layouts with every preset there, first and in order. One that is missing is added as the app makes it, with these probe names; one the
        /// user changed stays as it is. <paramref name="active"/> moves along with the layout it points at, and is Gaming when nothing was saved.
        /// </summary>
        public static (NamedCustomLayout[] Layouts, int Active) Complete(IReadOnlyList<NamedCustomLayout>? saved, int active, string probe1, string probe2)
        {
            saved ??= Array.Empty<NamedCustomLayout>();
            var result = All.Select(p => saved.FirstOrDefault(l => l.Preset == p.Preset)
                ?? p with { Layout = p.Layout with { External1Name = probe1, External2Name = probe2 } }).ToList();
            result.AddRange(saved.Where(l => l.Preset == null));
            int at = active >= 0 && active < saved.Count ? result.FindIndex(l => ReferenceEquals(l, saved[active])) : 0;
            return (result.ToArray(), Math.Max(0, at));
        }
    }
}
