using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    /// <summary>One reading of a text line: what it is, its value as text, and its level (with the colour that level has on its box).</summary>
    public sealed record TextReading(string Label, string Value, BoxLevel Level, Brush? Accent);

    /// <summary>Turns the boxes ticked in the Custom layout into the readings a text line shows, in layout order.</summary>
    public static class TextReadings
    {
        public const int PinCount = 6;

        /// <summary>How many readings the ticked boxes make: the pin box is one per pin.</summary>
        public static int Count(IEnumerable<string> ids) => ids.Sum(id => id == "pins" ? PinCount : 1);

        public static IReadOnlyList<TextReading> Build(OverlayViewModel vm)
        {
            var result = new List<TextReading>();
            foreach (var item in vm.Custom.Tiles) result.AddRange(Of(vm, item));
            return result;
        }

        /// <summary>The readings of one box: one per pin for the pin box.</summary>
        public static IEnumerable<TextReading> Of(OverlayViewModel vm, CustomItemViewModel item) =>
            item.Id == "pins" ? vm.Tiles.Select(pin => Of(pin, vm.Decimals)) : item.Tile != null ? new[] { Named(item.Id, item.Tile, vm.Decimals) } : Enumerable.Empty<TextReading>();

        /// <summary>The tool a total comes from while the WireView is not detected; empty otherwise.</summary>
        public static string Tool(string id, TileViewModel? tile) =>
            id is "totalCurrent" or "totalPower" or "avgVoltage" && tile?.SubText is { } s && s.StartsWith("via ", System.StringComparison.Ordinal) ? s[4..] : "";

        private static TextReading Named(string id, TileViewModel tile, int decimals)
        {
            var reading = Of(tile, decimals);
            string tool = Tool(id, tile);
            return tool.Length == 0 ? reading : reading with { Label = $"{reading.Label} ({tool})" };
        }

        private static TextReading Of(TileViewModel tile, int decimals)
        {
            // a clock has no value text of its own: its speed is the trend's latest reading
            string value = tile is ClockTileViewModel && tile.Trend is { } trend
                ? (double.IsNaN(trend.Value) ? "\u2014" : BoxArt.Format(trend.Unit, decimals, trend.Value) + " " + trend.Unit)
                : tile.ValueText;
            return new TextReading(tile.PinLabel, value, tile.Level, tile.Accent);
        }
    }
}
