using System;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// Brings an older file up to date. A file from when there were fixed layouts (Basic, Power and All) gets the one that was showing, as a saved
    /// layout of that name, so the overlay keeps its readings where they were. The presets of earlier versions are no longer listed: one that is in
    /// use or was changed becomes the user's own (see <see cref="Presets.Retire"/>). Changes nothing the second time.
    /// </summary>
    public static class PresetUpgrade
    {
        public static bool Needed(OverlaySettings s) => s.Layout != OverlayLayout.Custom || !s.PresetsGone;

        public static OverlaySettings Apply(OverlaySettings s)
        {
            if (!Needed(s)) return s;
            var own = (s.Library() ?? Array.Empty<NamedCustomLayout>()).ToList();
            var names = own.Count > 0 ? own[Math.Clamp(s.ActiveCustom, 0, own.Count - 1)].Layout : s.Custom ?? ComponentCatalog.Blank;
            int active = s.ActiveCustom;
            if (s.Layout != OverlayLayout.Custom)
            {
                var layout = Fixed(s.Layout) with { External1Name = names.External1Name, External2Name = names.External2Name };
                own.Add(new NamedCustomLayout(ComponentCatalog.UniqueLayoutName(s.Layout.ToString(), own.Select(l => l.Name)), layout));
                active = own.Count - 1;
            }
            else if (own.Count == 0) own.Add(new NamedCustomLayout("Custom 1", ComponentCatalog.Default));   // what Custom showed with nothing saved yet
            var (layouts, now) = Presets.Retire(own, Math.Clamp(active, 0, own.Count - 1));
            return s with { Layout = OverlayLayout.Custom, CustomLayouts = layouts, ActiveCustom = now, PresetsGone = true };
        }

        /// <summary>What a new user starts with: the ready-made overlay at the left side of the screen.</summary>
        public static OverlaySettings FirstStart()
        {
            var start = StartLayout.Left;
            var layouts = new[] { new NamedCustomLayout(start.Name, ComponentCatalog.Sanitize(start.Layout)) };
            return OverlaySettings.Default with { Layout = OverlayLayout.Custom, CustomLayouts = layouts, ActiveCustom = 0, FirstRunPending = true, PresetsGone = true };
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
