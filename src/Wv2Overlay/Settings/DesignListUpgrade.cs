using System;
using System.Linq;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// A box's saved design is its position in the list the arrows step through, so taking a design out of that list moves the ones after it.
    /// Several readings stood just before the headline number: a box that showed it gets the plain graph, and later positions move down one.
    /// </summary>
    public static class DesignListUpgrade
    {
        public static OverlaySettings Apply(OverlaySettings s)
        {
            if (s.DesignList >= OverlaySettings.CurrentDesignList) return s;
            return s with
            {
                Custom = s.Custom == null ? null : Upgrade(s.Custom),
                CustomLayouts = s.CustomLayouts?.Select(l => l with { Layout = Upgrade(l.Layout) }).ToArray(),
                DesignList = OverlaySettings.CurrentDesignList,
            };
        }

        private static CustomLayoutSettings Upgrade(CustomLayoutSettings layout) => layout with { Items = layout.Items.Select(Upgrade).ToArray() };

        private static LayoutItem Upgrade(LayoutItem item)
        {
            var options = BoxDesigns.Options(item.Id, item.Span);
            int removed = Array.IndexOf(options, BoxDesign.Headline);   // where Several readings was
            if (removed < 0 || item.Chosen < removed) return item;
            int position = item.Chosen == removed ? Array.IndexOf(options, BoxDesign.Graph) : item.Chosen - 1;
            return item with { Variant = position, Alt = position == 1 };
        }
    }
}
