using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public enum BarKind { Large, Small, Graph, Pins, Button }

    /// <summary>One reading on the bar. Widest is the longest its value is expected to get, so its place never changes size. Ink is the colour of the value.</summary>
    public sealed record BarPart(BarKind Kind, string Id, string Label, string Value, string Unit, string Widest, string UnitSlot, BoxLevel Level, Brush Ink);

    public sealed record BarGroup(string Name, string Colour, IReadOnlyList<BarPart> Parts);

    /// <summary>Gathers the readings added to the Custom layout into the bar's groups. Groups, and the readings in each, run in the layout's bar order.</summary>
    public static class BarModel
    {
        private sealed record Slot(string Id, BarKind Kind, string Label, string Unit, double Most);

        private static readonly (string Name, string Colour, Slot[] Slots)[] Groups =
        {
            ("FPS", "#F2C200", new Slot[] { new("fps", BarKind.Large, "", "FPS", 8888), new("frameTime", BarKind.Graph, "", "ms", 88),
                new("fpsLow1", BarKind.Small, "1%", "FPS", 888), new("fpsLow01", BarKind.Small, "0.1%", "FPS", 888) }),
            ("GPU", "#4ADE80", new Slot[] { new("gpuLoad", BarKind.Large, "", "%", 100), new("gpuCore", BarKind.Large, "", "\u00B0C", 88),
                new("gpuCoreClock", BarKind.Small, "", "MHz", 8888), new("gpuHotSpot", BarKind.Small, "Hot", "\u00B0C", 188), new("gpuMemory", BarKind.Small, "Mem", "\u00B0C", 188),
                new("gpuFan", BarKind.Small, "Fan", "RPM", 8888) }),
            ("CPU", "#FF7B72", new Slot[] { new("cpuLoad", BarKind.Large, "", "%", 100), new("cpuTemp", BarKind.Large, "", "\u00B0C", 88), new("cpuClock", BarKind.Small, "", "MHz", 8888) }),
            ("VRAM", "#B4E45C", new Slot[] { new("vramUsed", BarKind.Large, "", "GB", 88), new("gpuMemoryClock", BarKind.Small, "", "MHz", 8888) }),
            ("RAM", "#FF9C8A", new Slot[] { new("ramUsed", BarKind.Large, "", "GB", 188), new("ramClock", BarKind.Small, "", "MT/s", 8888) }),
            ("PWR", "#FFA726", new Slot[] { new("totalPower", BarKind.Large, "", "W", 1888), new("gpuPower", BarKind.Large, "", "W", 1888), new("totalCurrent", BarKind.Small, "", "A", 88),
                new("avgVoltage", BarKind.Small, "", "V", 88) }),
            ("PINS", "#17A9E1", new Slot[] { new("pins", BarKind.Pins, "", "A", 88), new("pinMax", BarKind.Large, "", "A", 88),
                new("pinImbalance", BarKind.Small, "\u0394", "A", 88), new("checks", BarKind.Small, "Checks", "", 0) }),
            ("TEMP", "#5EEAD4", new Slot[] { new("onboardIn", BarKind.Small, "In", "\u00B0C", 188), new("onboardOut", BarKind.Small, "Out", "\u00B0C", 188),
                new("external1", BarKind.Small, "", "\u00B0C", 188), new("external2", BarKind.Small, "", "\u00B0C", 188),
                new("wvFan", BarKind.Small, "Fan", "%", 100) }),
        };

        /// <summary>The longest value to expect of a reading, without its unit, and the unit. FPS has none: its name says it.</summary>
        public static (string Value, string Unit) Widest(string id, int decimals)
        {
            if (id == "checks") return ("5 faults", "");
            var slot = Groups.SelectMany(g => g.Slots).First(s => s.Id == id);
            return (BoxArt.Format(slot.Unit, decimals, slot.Most), slot.Unit == "FPS" ? "" : slot.Unit);
        }

        /// <summary>The colour a group starts with.</summary>
        public static string DefaultColourOf(string group) => Groups.First(g => g.Name == group).Colour;

        /// <summary>What the FPS group says, as a button, until the one-time permission is given.</summary>
        private const string SetUpFps = "Set up FPS";

        /// <param name="piece">The piece whose readings to show; null for all of them.</param>
        public static IReadOnlyList<BarGroup> Build(OverlayViewModel vm, int? piece = null) =>
            Build(vm, piece is { } p ? vm.Custom.TilesOf(p) : vm.Custom.Tiles, vm.FpsStatus == SetupStatus.NeedsSetup);

        /// <summary>The bar with nothing left out: every tile of the layout, and the FPS readings instead of the button.</summary>
        public static IReadOnlyList<BarGroup> BuildFull(OverlayViewModel vm) => Build(vm, vm.Custom.AllTiles(), setUpFps: false);

        private static IReadOnlyList<BarGroup> Build(OverlayViewModel vm, IReadOnlyCollection<CustomItemViewModel> tiles, bool setUpFps) =>
            vm.Custom.AllOnBar.Join(tiles, id => id, t => t.Id, (_, t) => t).GroupBy(t => BarOrder.GroupOf(t.Id)).Select(added =>
            {
                var (name, _, slots) = Groups.First(g => g.Name == added.Key);
                string colour = vm.GroupColourOf(name);
                if (name == "FPS" && setUpFps)
                    return new BarGroup(name, colour, new[] { new BarPart(BarKind.Button, added.First().Id, "", SetUpFps, "", SetUpFps, "", BoxLevel.Normal, Brushes.White) });
                return new BarGroup(name, colour, added.Select(t => Part(vm, t, slots.First(s => s.Id == t.Id), tiles)).ToList());
            }).ToList();

        private static BarPart Part(OverlayViewModel vm, CustomItemViewModel item, Slot slot, IReadOnlyCollection<CustomItemViewModel> beside)
        {
            string widest = BoxArt.Format(slot.Unit, vm.Decimals, slot.Most);
            if (slot.Kind == BarKind.Pins) return new BarPart(slot.Kind, slot.Id, "", "", slot.Unit, widest, slot.Unit, BoxLevel.Normal, vm.InkOf(ReadingView.Bar, slot.Id, BoxLevel.Normal));
            var reading = TextReadings.Of(vm, item, ReadingView.Bar).First();
            if (slot.Id == "checks") return new BarPart(slot.Kind, slot.Id, slot.Label, reading.Value, "", "5 faults", "", reading.Level, reading.Ink);
            int space = reading.Value.LastIndexOf(' ');
            string value = space < 0 ? reading.Value : reading.Value[..space], unit = space < 0 ? "" : reading.Value[(space + 1)..];
            string symbol = slot.Unit;
            if (slot.Id == "wvFan" && unit == "RPM") (widest, symbol) = ("8888", unit);      // a measured speed takes four figures
            if (value == "\u2014" && unit.Length == 0) unit = symbol;       // a lone dash would not say what is missing
            if (slot.Unit == "FPS") unit = symbol = "";       // the group is already named FPS
            string tool = TextReadings.Tool(slot.Id, item.Tile);
            string label = slot.Id is "external1" or "external2" ? reading.Label : tool.Length > 0 ? tool
                : slot.Id == "gpuPower" && beside.Any(t => t.Id == "totalPower") ? "GPU" : slot.Label;      // two watts side by side need telling apart
            var ink = slot.Kind == BarKind.Graph ? vm.InkOf(ReadingView.Bar, slot.Id, BoxLevel.Normal) : reading.Ink;      // it draws many readings, not one level
            return new BarPart(slot.Kind, slot.Id, label, value, unit, widest, symbol, reading.Level, ink);
        }
    }
}
