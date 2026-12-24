using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One reading of a text line: what it is, its value as text, its level and the colour of its value.</summary>
    public sealed record TextReading(string Label, string Value, BoxLevel Level, Brush Ink);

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
        public static IEnumerable<TextReading> Of(OverlayViewModel vm, CustomItemViewModel item, ReadingView view = ReadingView.Text) =>
            item.Id == "pins" ? vm.Tiles.Select(pin => Of(vm, view, item.Id, pin)) : item.Tile != null ? new[] { Named(vm, view, item.Id, item.Tile) } : Enumerable.Empty<TextReading>();

        /// <summary>The checks are words in fixed colours, and a clock's limits are zones on its dial, not a warning, unless the user asked for an alert on it.</summary>
        private static Brush InkOf(OverlayViewModel vm, ReadingView view, string id, TileViewModel tile) =>
            id == "checks" ? tile.Level != BoxLevel.Normal && tile.Accent != null ? tile.Accent : Brushes.White
            : vm.InkOf(view, id, tile.ColourByLevel || vm.AlertsOn && vm.IsWatched(id) ? tile.Level : BoxLevel.Normal);

        /// <summary>The tool a total comes from while the WireView is not detected; empty otherwise.</summary>
        public static string Tool(string id, TileViewModel? tile) =>
            id is "totalCurrent" or "totalPower" or "avgVoltage" && tile?.SubText is { } s && s.StartsWith("via ", System.StringComparison.Ordinal) ? s[4..] : "";

        private static TextReading Named(OverlayViewModel vm, ReadingView view, string id, TileViewModel tile)
        {
            var reading = Of(vm, view, id, tile);
            string tool = Tool(id, tile);
            return tool.Length == 0 ? reading : reading with { Label = $"{reading.Label} ({tool})" };
        }

        private static TextReading Of(OverlayViewModel vm, ReadingView view, string id, TileViewModel tile)
        {
            // a clock has no value text of its own: its speed is the trend's latest reading
            string value = tile is ClockTileViewModel && tile.Trend is { } trend
                ? (double.IsNaN(trend.Value) ? "\u2014" : BoxArt.Format(trend.Unit, vm.Decimals, trend.Value) + " " + trend.Unit)
                : tile.ValueText;
            return new TextReading(tile.PinLabel, value, tile.Level, InkOf(vm, view, id, tile));
        }
    }
}
