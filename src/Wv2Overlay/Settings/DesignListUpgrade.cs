using System;
using System.Linq;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// A box's saved design is its position in the list the arrows step through, so taking a design out of that list moves the ones after it.
    /// Each step moves the positions on by one list. Step 6 leaves the lists for each size (<see cref="OldBoxDesigns"/>) for one list, and step 7 gives each reading its own.
    /// </summary>
    public static class DesignListUpgrade
    {
        public static OverlaySettings Apply(OverlaySettings s)
        {
            if (s.DesignList >= OverlaySettings.CurrentDesignList) return s;
            int from = s.DesignList;
            CustomLayoutSettings Steps(CustomLayoutSettings layout)
            {
                if (from < 1) layout = layout with { Items = layout.Items.Select(RemoveSeveralReadings).ToArray() };
                if (from < 2) layout = MoveSmall(layout);
                if (from < 3) layout = MoveMedium(layout);
                if (from < 4) layout = MoveLarge(layout);
                if (from is 3 or 4) layout = MovePins(layout, from);       // the steps above already count in the lists of step 5
                if (from < 6) layout = ToOneList(layout);
                return ToOwnLists(layout);
            }
            return s with
            {
                Custom = s.Custom == null ? null : Steps(s.Custom),
                CustomLayouts = s.CustomLayouts?.Select(l => l with { Layout = Steps(l.Layout) }).ToArray(),
                BoxStyles = from < 2 ? s.BoxStyles?.ToDictionary(p => p.Key, p => Green(p.Key, p.Value)) : s.BoxStyles,
                DesignList = OverlaySettings.CurrentDesignList,
            };
        }

        private static BoxStyle Green(string id, BoxStyle style) =>
            LegacyDesigns.OldColours.TryGetValue(id, out var old) && string.Equals(style.Normal, old, StringComparison.OrdinalIgnoreCase)
                ? style with { Normal = BoxStyles.Default(id).Normal } : style;

        /// <summary>Step 1 to 2: a box drawn Small moves from its old design to the closest of the nine.</summary>
        private static CustomLayoutSettings MoveSmall(CustomLayoutSettings layout) => Move(layout, (item, shown) =>
            shown >= 6 ? item : To(item, shown, LegacyDesigns.MapSmall(Old(item, shown))));

        /// <summary>Step 2 to 3: a box drawn Medium moves to the closest of the sixteen, its halves the way round they were.</summary>
        private static CustomLayoutSettings MoveMedium(CustomLayoutSettings layout) => Move(layout, (item, shown) =>
        {
            if (shown < 6 || shown >= ComponentCatalog.Columns) return item;
            if (WasPinTiles(item, shown)) return To(item, shown, BoxDesign.PinTiles);
            var (design, swapped) = LegacyDesigns.MapMedium(Old(item, shown));
            return To(item, shown, design) with { Swapped = swapped };
        });

        /// <summary>Step 3 to 4: a box drawn Large moves to the closest of the ten.</summary>
        private static CustomLayoutSettings MoveLarge(CustomLayoutSettings layout) => Move(layout, (item, shown) =>
            shown < ComponentCatalog.Columns ? item : To(item, shown, WasPinTiles(item, shown) ? BoxDesign.PinTiles : LegacyDesigns.MapLarge(Old(item, shown))));

        /// <summary>
        /// Step 4 to 5: the pin tiles came first in the Medium and Large lists. Pins still on the first design get them, the new default; a design picked
        /// further on moves along with its place.
        /// </summary>
        private static CustomLayoutSettings MovePins(CustomLayoutSettings layout, int from) => Move(layout, (item, shown) =>
        {
            bool large = shown >= ComponentCatalog.Columns;
            if (item.Id != "pins" || shown < 6 || (large && from < 4) || item.Chosen == 0) return item;
            int next = item.Chosen + 1;
            return At(item, next < OldBoxDesigns.Options(item.Id, shown).Length ? next : 0);      // past the end is where the tiles stood while they were last
        });

        /// <summary>Step 5 to 6: one list for every size. A tile gets the closest design to the one it showed; so do the readings that wait switched off on a bar.</summary>
        private static CustomLayoutSettings ToOneList(CustomLayoutSettings layout) =>
            Move(layout, Newest) with { BarOff = layout.BarOff?.Select(i => Newest(i, i.Span)).ToArray() };

        /// <summary>Step 6 to 7: each reading has the designs its data suits. A tile keeps its design, or gets what takes its place.</summary>
        private static CustomLayoutSettings ToOwnLists(CustomLayoutSettings layout) =>
            Move(layout, Own) with { BarOff = layout.BarOff?.Select(i => Own(i, i.Span)).ToArray() };

        private static LayoutItem Own(LayoutItem item, int shown)
        {
            var before = ListSix(item.Id);
            var design = BoxDesigns.Offered(item.Id, before[Math.Clamp(item.Chosen, 0, before.Length - 1)]);
            return At(item, Array.IndexOf(BoxDesigns.Options(item.Id), design));
        }

        /// <summary>The designs of list 6, one list of fifteen for every reading, after those that only one reading has.</summary>
        private static TileDesign[] ListSix(string id)
        {
            var shared = Enum.GetValues<TileDesign>().Where(d => d <= TileDesign.BehindTheNumber);
            return id switch
            {
                "pins" => shared.Prepend(TileDesign.OriginalPins).ToArray(),
                "pinImbalance" => new[] { TileDesign.Balance, TileDesign.Spread, TileDesign.Ribbon }.Concat(shared).ToArray(),
                "gpuFan" => shared.Prepend(TileDesign.SpinningFan).ToArray(),
                "checks" => new[] { TileDesign.Checks },
                _ => shared.ToArray(),
            };
        }

        private static LayoutItem Newest(LayoutItem item, int shown)
        {
            var old = OldBoxDesigns.For(item.Id, shown, item.Chosen);
            return At(item, Math.Max(0, Array.IndexOf(ListSix(item.Id), OldBoxDesigns.Map(old)))) with { Swapped = item.Swapped && OldBoxDesigns.CouldSwap(old) };
        }

        /// <summary>The pins as six filled tiles, which Medium and Large still offer.</summary>
        private static bool WasPinTiles(LayoutItem item, int shown) => item.Id == "pins" && Old(item, shown) == OldDesign.Standard;

        /// <summary>Changes each item, given the size it is drawn at.</summary>
        private static CustomLayoutSettings Move(CustomLayoutSettings layout, Func<LayoutItem, int, LayoutItem> change)
        {
            var items = layout.Items.ToArray();
            foreach (var piece in items.Select((item, at) => (item, at)).GroupBy(i => i.item.Piece).Select(g => g.ToArray()).ToArray())
            {
                var shape = ShapeOf(layout, piece[0].item.Piece);
                var spans = ShapeLayout.Placed(shape, piece.Select(i => i.item.Span).ToArray());
                for (int n = 0; n < piece.Length; n++)      // in the Free shape a box's width says which size it is drawn at
                    items[piece[n].at] = change(piece[n].item, shape == LayoutShape.Free && piece[n].item.Box is { } box && layout.FreeWidth > 0 ? FreeLayout.SpanFor(box.W * layout.FreeWidth) : spans[n]);
            }
            return layout with { Items = items };
        }

        /// <summary>How the tiles of a piece are arranged: its own way, or that of the layout.</summary>
        private static LayoutShape ShapeOf(CustomLayoutSettings layout, int piece)
        {
            var own = layout.Pieces is { Length: > 1 } pieces && piece >= 0 && piece < pieces.Length ? pieces[piece] : null;
            if (layout.Format.With(own?.Format) is not { ShowAs: ShowAs.Tiles } format) return LayoutShape.Grid;
            return format.Shape == LayoutShape.Grid && own?.Stacks == true ? LayoutShape.Column : format.Shape;
        }

        private static OldDesign Old(LayoutItem item, int shown)
        {
            var old = LegacyDesigns.Options(item.Id, shown);
            return old[Math.Min(item.Chosen, old.Length - 1)];
        }

        private static LayoutItem To(LayoutItem item, int shown, BoxDesign design) => At(item, Math.Max(0, Array.IndexOf(OldBoxDesigns.Options(item.Id, shown), design)));

        private static LayoutItem At(LayoutItem item, int position) => item with { Variant = position, Alt = position == 1 };

        private static LayoutItem RemoveSeveralReadings(LayoutItem item)
        {
            var options = LegacyDesigns.Options(item.Id, item.Span);
            int removed = Array.IndexOf(options, OldDesign.Headline);   // where Several readings was
            if (removed < 0 || item.Chosen < removed) return item;
            int position = item.Chosen == removed ? Array.IndexOf(options, OldDesign.Graph) : item.Chosen - 1;
            return At(item, position);
        }
    }
}
