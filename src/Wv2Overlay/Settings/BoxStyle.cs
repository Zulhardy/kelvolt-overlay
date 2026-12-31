using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Wv2Overlay.Display;

namespace Wv2Overlay.Settings
{
    /// <summary>One level of a box (Warning or Critical): whether it is used, the number it starts at and its colour (<c>#RRGGBB</c>).</summary>
    public sealed record LevelRule(bool On, double Limit, string Color);

    /// <summary>What shows the readings; each has its own colours for them.</summary>
    public enum ReadingView { Tiles, Bar, Text }

    /// <summary>A reading's colours on the bar or in the text line (<c>#RRGGBB</c>), apart from those of its tile.</summary>
    public sealed record TextColours(string Normal, string Warning, string Critical);

    /// <summary>
    /// A box's colours and limits. <see cref="HigherIsWorse"/> belongs to the box (FPS and voltage are the other way round) and is not chosen by the user.
    /// <see cref="Bar"/> and <see cref="Text"/> hold the reading's own colours there once they differ from what those start with; the limits are shared.
    /// </summary>
    public sealed record BoxStyle(string Normal, LevelRule Warning, LevelRule Critical, bool HigherIsWorse = true,
        TextColours? Bar = null, TextColours? Text = null,
        bool Percent = false);      // the WireView's fan: written in percent although its speed is measured

    public enum StylePreset { Default, ColourBlindSafe, SingleColour }

    /// <summary>What each box starts with, which level a reading is in, and the helpers the colour window needs.</summary>
    public static class BoxStyles
    {
        private const string WarningColour = "#F2C200", CriticalColour = "#E5483B", PinBlue = "#0FA0D8";

        private sealed record Entry(string Normal, double Warning, double Critical, string Unit, bool HigherIsWorse = true, bool On = true);

        private static readonly Dictionary<string, Entry> Table = new Dictionary<string, Entry>
        {
            ["pins"] = new Entry(PinBlue, 9.5, 10, "A", On: true),
            ["pinMax"] = new Entry(PinBlue, 9.5, 10, "A", On: true),
            ["pinImbalance"] = new Entry("#EC407A", 1.5, 2.5, "A"),
            ["totalCurrent"] = new Entry("#00A8E8", 40, 50, "A"),
            ["totalPower"] = new Entry("#7E4AC8", 500, 600, "W"),
            ["avgVoltage"] = new Entry("#2ECC71", 11.8, 11.4, "V", HigherIsWorse: false),
            ["onboardIn"] = new Entry("#2196F3", 60, 70, "\u00B0C"),
            ["onboardOut"] = new Entry("#43A047", 60, 70, "\u00B0C"),
            ["external1"] = new Entry("#FB8C00", 60, 70, "\u00B0C"),
            ["external2"] = new Entry("#E5483B", 60, 70, "\u00B0C"),
            ["wvFan"] = new Entry("#FFB74D", 80, 100, "%", On: false),
            ["gpuCore"] = new Entry("#26A69A", 80, 90, "\u00B0C"),
            ["gpuHotSpot"] = new Entry("#EF6C00", 85, 95, "\u00B0C"),
            ["gpuMemory"] = new Entry("#AB47BC", 90, 100, "\u00B0C"),
            ["gpuLoad"] = new Entry("#29B6F6", 90, 99, "%"),
            ["cpuLoad"] = new Entry("#66BB6A", 90, 99, "%"),
            ["cpuTemp"] = new Entry("#FF7B72", 85, 95, "\u00B0C"),
            ["vramUsed"] = VramUsed(0),
            ["gpuPower"] = new Entry("#FF8A65", 500, 600, "W"),
            ["gpuFan"] = new Entry("#4DD0E1", 2500, 3000, "RPM", On: false),      // a fast fan is only doing its job
            ["ramUsed"] = RamUsed(Hardware.SystemMemory.TotalGB),
            ["ramClock"] = new Entry("#5C9DED", 0.72 * 10000, 9000, "MT/s", On: true),
            // The dials' yellow zone starts at 72 % of the scale and the red zone at the dial's own limit: today's look.
            ["gpuCoreClock"] = new Entry("#26A69A", 0.72 * 3500, 3100, "MHz", On: true),
            ["gpuMemoryClock"] = MemoryClock(Hardware.GpuCards.Current?.Brand ?? Hardware.GpuBrand.Nvidia),
            ["cpuClock"] = new Entry("#66BB6A", 0.72 * 6000, 5500, "MHz", On: true),
            ["fps"] = new Entry("#2ECC71", 60, 30, "FPS", HigherIsWorse: false),
            ["fpsLow1"] = new Entry("#2ECC71", 45, 25, "FPS", HigherIsWorse: false),
            ["fpsLow01"] = new Entry("#2ECC71", 30, 20, "FPS", HigherIsWorse: false),
            ["checks"] = new Entry("#2ECC71", 0.5, 0.5, ""),       // the reading is how many of the five are failing, so one is enough
            ["frameTime"] = new Entry("#FFA000", 25, 40, "ms"),
        };

        /// <summary>PCs have very different amounts of memory, so the limits are a share of this one's: 85 % and 95 %.</summary>
        private static Entry RamUsed(double totalGB)
        {
            double total = totalGB > 0 ? totalGB : 32;
            return new Entry("#5C9DED", Math.Round(total * 0.85, 1), Math.Round(total * 0.95, 1), "GB");
        }

        /// <summary>The scale of the GPU RAM clock and where its yellow and red begin. AMD and Intel count the clock differently: about 2500 MHz is normal there, while NVIDIA cards stay under 2000.</summary>
        public static (double Top, double Warning, double Critical) MemoryClockRange(Hardware.GpuBrand brand) =>
            brand is Hardware.GpuBrand.Amd or Hardware.GpuBrand.Intel ? (3500, 2700, 3200) : (2500, 2100, 2300);      // a GDDR7 card at its usual speed shows 1750 to 1875, overclocked about 2000

        private static Entry MemoryClock(Hardware.GpuBrand brand)
        {
            var (_, warning, critical) = MemoryClockRange(brand);
            return new Entry("#AB47BC", warning, critical, "MHz", On: true);
        }

        /// <summary>The limits for a graphics card with this much memory, 87.5 % and 93.75 % of it: 7 and 7.5 on an 8 GB card, 28 and 30 on a 32 GB one. 0 is a card not read yet.</summary>
        private static Entry VramUsed(double cardGB)
        {
            double total = cardGB > 0 ? cardGB : 32;
            return new Entry("#4FC3F7", Math.Round(total * 0.875, 1, MidpointRounding.AwayFromZero), Math.Round(total * 0.9375, 1, MidpointRounding.AwayFromZero), "GB");
        }

        private static readonly Entry Fallback = new Entry(PinBlue, 0, 0, "", On: false);   // not a box: no limits

        private static readonly HashSet<string> Temperatures = new HashSet<string>
            { "onboardIn", "onboardOut", "external1", "external2", "gpuCore", "gpuHotSpot", "gpuMemory", "cpuTemp" };

        public static IReadOnlyList<string> Swatches { get; } = new[]
        {
            "#0FA0D8", "#2ECC71", "#F2C200", "#E5483B", "#FB8C00", "#AB47BC",
            "#26A69A", "#EC407A", "#7E4AC8", "#66BB6A", "#8FA3B8", "#FFFFFF",
        };

        public static bool IsTemperature(string id) => Temperatures.Contains(id);

        public static string UnitOf(string id) => Table.TryGetValue(id, out var e) ? e.Unit : "";

        /// <summary>The style a box starts with: its colour, and Warning and Critical switched on at a prefilled number. GPU RAM Used needs the card's memory for its numbers.</summary>
        public static BoxStyle Default(string id, double cardGB = 0)
        {
            var e = id == "vramUsed" ? VramUsed(cardGB) : Table.TryGetValue(id, out var found) ? found : Fallback;
            return new BoxStyle(e.Normal, new LevelRule(e.On, e.Warning, WarningColour), new LevelRule(e.On, e.Critical, CriticalColour), e.HigherIsWorse);
        }

        /// <summary>A style is saved whole, so a new colour also kept the usual GPU RAM Clock limits of older versions, which a card at its usual speed passes. Those become today's.</summary>
        public static BoxStyle Upgrade(string id, BoxStyle style) =>
            id == "gpuMemoryClock" && style is { Warning.Limit: 1440, Critical.Limit: 1800 } && Default(id) is var now
                ? style with { Warning = style.Warning with { Limit = now.Warning.Limit }, Critical = style.Critical with { Limit = now.Critical.Limit } } : style;

        /// <summary>Repairs a style read from a file: a missing style or rule, a bad colour or a limit that is not a number gives the default's value; the direction always comes from the box.</summary>
        public static BoxStyle Clean(string id, BoxStyle? style, double cardGB = 0)
        {
            var def = Default(id, cardGB);
            if (style == null) return def;
            var clean = new BoxStyle(
                TryParseColor(style.Normal, out var normal) ? normal : def.Normal,
                CleanRule(style.Warning, def.Warning),
                CleanRule(style.Critical, def.Critical),
                def.HigherIsWorse, Percent: style.Percent && id == "wvFan");
            return clean with { Bar = CleanColours(style.Bar, In(ReadingView.Bar, id, clean)), Text = CleanColours(style.Text, In(ReadingView.Text, id, clean)) };
        }

        /// <summary>Null when they are what the view starts with.</summary>
        private static TextColours? CleanColours(TextColours? colours, BoxStyle start)
        {
            if (colours == null) return null;
            static string Read(string? text, string fallback) => TryParseColor(text, out var hex) ? hex : fallback;
            var clean = new TextColours(Read(colours.Normal, start.Normal), Read(colours.Warning, start.Warning.Color), Read(colours.Critical, start.Critical.Color));
            return clean == ColoursOf(start) ? null : clean;
        }

        private static TextColours ColoursOf(BoxStyle style) => new TextColours(style.Normal, style.Warning.Color, style.Critical.Color);

        /// <summary>The style as a view shows it. Text is white (the bar's pins, which are filled, take the tile's colour) until the user picks another colour there.</summary>
        public static BoxStyle In(ReadingView view, string id, BoxStyle style) => view == ReadingView.Tiles ? style
            : Coloured(style, (view == ReadingView.Bar ? style.Bar : style.Text)
                ?? ColoursOf(style) with { Normal = view == ReadingView.Bar && id == "pins" ? style.Normal : "#FFFFFF" });

        private static BoxStyle Coloured(BoxStyle style, TextColours colours) => style with
        {
            Normal = colours.Normal, Warning = style.Warning with { Color = colours.Warning }, Critical = style.Critical with { Color = colours.Critical },
        };

        /// <summary>
        /// Takes a change made to the style as a view shows it. The limits are shared; the other views keep the colours they had, and the tile what its graph adds.
        /// </summary>
        public static BoxStyle Change(ReadingView view, string id, BoxStyle before, BoxStyle after)
        {
            if (view == ReadingView.Tiles)
                return after with { Bar = ColoursOf(In(ReadingView.Bar, id, before)), Text = ColoursOf(In(ReadingView.Text, id, before)) };
            var kept = Coloured(before with { Warning = after.Warning, Critical = after.Critical }, ColoursOf(before));
            return view == ReadingView.Bar ? kept with { Bar = ColoursOf(after) } : kept with { Text = ColoursOf(after) };
        }

        private static LevelRule CleanRule(LevelRule? rule, LevelRule fallback)
        {
            if (rule == null) return fallback;
            return new LevelRule(rule.On, double.IsFinite(rule.Limit) ? rule.Limit : fallback.Limit,
                TryParseColor(rule.Color, out var colour) ? colour : fallback.Color);
        }

        /// <summary>Normal until a switched-on limit is passed (strictly), Critical before Warning; a missing reading is always Normal.</summary>
        public static BoxLevel Classify(BoxStyle style, double value)
        {
            if (double.IsNaN(value)) return BoxLevel.Normal;
            bool Beyond(LevelRule rule) => rule.On && (style.HigherIsWorse ? value > rule.Limit : value < rule.Limit);
            if (Beyond(style.Critical)) return BoxLevel.Critical;
            if (Beyond(style.Warning)) return BoxLevel.Warning;
            return BoxLevel.Normal;
        }

        public static string ColorFor(BoxStyle style, BoxLevel level) =>
            level == BoxLevel.Critical ? style.Critical.Color : level == BoxLevel.Warning ? style.Warning.Color : style.Normal;

        /// <summary>Accepts <c>#RGB</c>, <c>#RRGGBB</c> and the same without the hash; gives <c>#RRGGBB</c> in capitals.</summary>
        public static bool TryParseColor(string? text, out string hex)
        {
            hex = "";
            if (text == null) return false;
            var t = text.Trim().TrimStart('#');
            if (t.Length != 3 && t.Length != 6) return false;
            if (!t.All(Uri.IsHexDigit)) return false;
            if (t.Length == 3) t = string.Concat(t.Select(c => new string(c, 2)));
            hex = "#" + t.ToUpperInvariant();
            return true;
        }

        /// <summary>Mixes the colour towards white by <paramref name="amount"/> (0 to 1).</summary>
        public static string Lighten(string hex, double amount = 0.25)
        {
            if (!TryParseColor(hex, out var full)) return hex;
            int Channel(int at)
            {
                int c = int.Parse(full.Substring(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return (int)Math.Round(c + (255 - c) * Math.Clamp(amount, 0, 1), MidpointRounding.AwayFromZero);
            }
            return $"#{Channel(1):X2}{Channel(3):X2}{Channel(5):X2}";
        }

        /// <summary>Changes the colours only; whether each level is on, and its number, stay as they are.</summary>
        public static BoxStyle Apply(StylePreset preset, BoxStyle style, string id)
        {
            switch (preset)
            {
                case StylePreset.ColourBlindSafe:
                    return style with { Normal = "#0072B2", Warning = style.Warning with { Color = "#E69F00" }, Critical = style.Critical with { Color = "#D55E00" } };
                case StylePreset.SingleColour:
                    return style with { Warning = style.Warning with { Color = style.Normal }, Critical = style.Critical with { Color = style.Normal } };
                default:
                    var def = Default(id);
                    return style with { Normal = def.Normal, Warning = style.Warning with { Color = def.Warning.Color }, Critical = style.Critical with { Color = def.Critical.Color } };
            }
        }

        /// <summary>Takes the Warning and Critical levels from <paramref name="from"/>; the box keeps its own Normal colour and direction.</summary>
        public static BoxStyle CopyLevels(BoxStyle from, BoxStyle to) => to with { Warning = from.Warning, Critical = from.Critical };
    }
}
