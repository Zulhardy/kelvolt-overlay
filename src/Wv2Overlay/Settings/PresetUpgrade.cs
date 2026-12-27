using System;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// The saved layouts always hold the presets. A file from when there were fixed layouts (Basic, Power and All) also gets the one that was showing, as a
    /// saved layout of that name, so the overlay keeps its readings where they were. Changes nothing the second time.
    /// </summary>
    public static class PresetUpgrade
    {
        /// <summary>True for a file no version with presets has written yet.</summary>
        public static bool Needed(OverlaySettings s) => s.Layout != OverlayLayout.Custom || s.CustomLayouts?.Any(l => l?.Preset != null) != true;

        public static OverlaySettings Apply(OverlaySettings s)
        {
            var own = (s.Library() ?? Array.Empty<NamedCustomLayout>()).ToList();
            var names = own.Count > 0 ? own[Math.Clamp(s.ActiveCustom, 0, own.Count - 1)].Layout : s.Custom ?? ComponentCatalog.Blank;
            int active = s.ActiveCustom;
            if (s.Layout != OverlayLayout.Custom)
            {
                var layout = Fixed(s.Layout) with { External1Name = names.External1Name, External2Name = names.External2Name };
                own.Add(new NamedCustomLayout(ComponentCatalog.UniqueLayoutName(s.Layout.ToString(), own.Where(l => l.Preset == null).Select(l => l.Name)), layout));
                active = own.Count - 1;
            }
            else if (own.Count == 0) own.Add(new NamedCustomLayout("Custom 1", ComponentCatalog.Default));   // what Custom showed with nothing saved yet
            var (layouts, now) = Presets.Complete(own, active, names.External1Name, names.External2Name);
            return s with { Layout = OverlayLayout.Custom, CustomLayouts = layouts, ActiveCustom = now };
        }

        /// <summary>What a new user starts with: the presets, Gaming showing.</summary>
        public static OverlaySettings FirstStart()
        {
            var (layouts, active) = Presets.Complete(null, 0, ComponentCatalog.DefaultExternal1, ComponentCatalog.DefaultExternal2);
            return OverlaySettings.Default with { Layout = OverlayLayout.Custom, CustomLayouts = layouts, ActiveCustom = active, FirstRunPending = true };
        }

        private static CustomLayoutSettings Fixed(OverlayLayout layout)
        {
            var rows = new (int Span, string[] Ids)[]
            {
                (12, new[] { "pins" }), (4, new[] { "totalCurrent", "totalPower", "avgVoltage" }), (3, new[] { "onboardIn", "onboardOut", "external1", "external2" }),
                (4, new[] { "gpuCore", "gpuHotSpot", "gpuMemory" }), (12, new[] { "checks" }),
            };
            return ComponentCatalog.Blank with
            {
                Items = rows.Take(layout == OverlayLayout.Basic ? 1 : layout == OverlayLayout.Power ? 2 : rows.Length)
                    .SelectMany(r => r.Ids.Select(id => new LayoutItem(id, r.Span))).ToArray(),
            };
        }
    }
}
