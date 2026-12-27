using System;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>What a reading's alert is drawn as: a tile of one of the three sizes, a strip like the bar's, or text.</summary>
    public enum AlertShape { Small = 0, Medium = 1, Large = 2, Bar = 3, Text = 4 }

    /// <summary>
    /// The look the user chose for a reading's alert. A reading without one alerts as the layout shows it. Design is the name of a <see cref="TileDesign"/>,
    /// so a design added to the list later cannot shift it; null is the first one. A name from version 1.11 or older counts as the design it became.
    /// </summary>
    public sealed record AlertLook(AlertShape Shape, string? Design = null)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsTile => Shape is AlertShape.Small or AlertShape.Medium or AlertShape.Large;

        /// <summary>The columns a tile of this size takes.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public int Span => Shape switch { AlertShape.Large => ComponentCatalog.Columns, AlertShape.Medium => 6, _ => ComponentCatalog.Small };

        /// <summary>The design's position among those the reading has; that of the one which takes its place when the reading does not have it, else the first.</summary>
        public int Variant(string id) => IsTile && Saved is { } design ? Array.IndexOf(BoxDesigns.Options(id), BoxDesigns.Offered(id, design)) : 0;

        private TileDesign? Saved => Enum.TryParse(Design, out TileDesign design) && Enum.IsDefined(design) && design.ToString() == Design ? design : OldBoxDesigns.Named(Design);

        /// <summary>The same look with a design this reading has; null for a shape that does not exist.</summary>
        public AlertLook? For(string id) => !Enum.IsDefined(Shape) ? null
            : IsTile ? new AlertLook(Shape, BoxDesigns.For(id, Variant(id)).ToString()) : new AlertLook(Shape);

        public static AlertShape ShapeOf(int span) => span >= ComponentCatalog.Columns ? AlertShape.Large : span >= 6 ? AlertShape.Medium : AlertShape.Small;
    }
}
