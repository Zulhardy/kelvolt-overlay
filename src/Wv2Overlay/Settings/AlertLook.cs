using System;
using Wv2Overlay.Ui;

namespace Wv2Overlay.Settings
{
    /// <summary>What a reading's alert is drawn as: a tile of one of the three sizes, a strip like the bar's, or text.</summary>
    public enum AlertShape { Small = 0, Medium = 1, Large = 2, Bar = 3, Text = 4 }

    /// <summary>
    /// The look the user chose for a reading's alert. A reading without one alerts as the layout shows it. Design is the name of a <see cref="BoxDesign"/>,
    /// so a design added to a list later cannot shift it; null is the first of that size.
    /// </summary>
    public sealed record AlertLook(AlertShape Shape, string? Design = null)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsTile => Shape is AlertShape.Small or AlertShape.Medium or AlertShape.Large;

        /// <summary>The columns a tile of this size takes.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public int Span => Shape switch { AlertShape.Large => ComponentCatalog.Columns, AlertShape.Medium => 6, _ => ComponentCatalog.Small };

        /// <summary>The design's position among those the reading has at this size; the first when it does not have it.</summary>
        public int Variant(string id) => IsTile ? Math.Max(0, Array.FindIndex(BoxDesigns.Options(id, Span), d => d.ToString() == Design)) : 0;

        /// <summary>The same look with a design this reading has; null for a shape that does not exist.</summary>
        public AlertLook? For(string id) => !Enum.IsDefined(Shape) ? null
            : IsTile ? new AlertLook(Shape, BoxDesigns.For(id, Span, Variant(id)).ToString()) : new AlertLook(Shape);

        public static AlertShape ShapeOf(int span) => span >= ComponentCatalog.Columns ? AlertShape.Large : span >= 6 ? AlertShape.Medium : AlertShape.Small;
    }
}
