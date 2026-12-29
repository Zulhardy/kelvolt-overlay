using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The words on a tile that arranges itself. What does not fit at a readable size is left out: first the unit, then the highest and lowest, then the name.
    /// </summary>
    public sealed partial class BoxArt
    {
        /// <summary>The largest number on a tile, and the size from which a number gives up its unit rather than shrink further.</summary>
        private const double LargestNumber = 88, NumberWithUnit = 24;

        /// <summary>The least height for a name above a number.</summary>
        private const double TwoLines = 33;

        /// <summary>The least height for the highest and lowest under those; with less the number would get small.</summary>
        private const double ThreeLines = 56;

        /// <summary>For the tests, which draw on several threads at once: keeps <see cref="Written"/> of what this thread draws.</summary>
        [field: ThreadStatic]
        internal static bool RecordText { get; set; }

        /// <summary>Every text of the last drawing, with the area its letters cover and its size, in pixels on the screen. Empty unless <see cref="RecordText"/> is on.</summary>
        internal IReadOnlyList<(string Text, Rect Area, double Size)> Written => _written.SelectMany(layer => layer).ToList();

        private readonly List<(string Text, Rect Area, double Size)>[] _written = { new(), new(), new() };      // the box itself, the meters, the moving lines
        private int _layer;

        private void StartLayer(int layer)
        {
            _layer = layer;
            _written[layer].Clear();
        }

        private readonly Dictionary<(string, double, Brush, Brush?, double), FormattedText> _laidOut = new();
        private readonly Dictionary<string, double> _widths = new();

        /// <summary>
        /// Text with its capitals centred on <paramref name="y"/>, in the size asked for or, below <see cref="TileLayout.LeastText"/>, not at all.
        /// The place is on the tile itself: with a transform of your own around it, <see cref="Written"/> would be wrong.
        /// </summary>
        /// <param name="first">The colour of the first letter, for the arrow before a number.</param>
        private void Write(DrawingContext dc, string text, double x, double y, double size, Brush brush, TextAlignment side = TextAlignment.Center, Brush? first = null)
        {
            if (text.Length == 0 || !(size >= TileLayout.LeastText)) return;
            var key = (text, size, brush, first, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            if (!_laidOut.TryGetValue(key, out var f))
            {
                f = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, brush, key.PixelsPerDip);
                if (first != null) f.SetForegroundBrush(first, 0, 1);
                if (_laidOut.Count >= 600) _laidOut.Clear();
                _laidOut[key] = f;
            }
            var at = new Point(side == TextAlignment.Left ? x : side == TextAlignment.Right ? x - f.Width : x - f.Width / 2, y + size * 0.35 - f.Baseline);
            dc.DrawText(f, at);
            if (!RecordText) return;
            double zoom = Canvas.Zoom, bottom = at.Y + f.Height + f.OverhangAfter;
            var letters = new Rect(at.X + f.OverhangLeading, bottom - f.Extent, Math.Max(0, f.Width - f.OverhangLeading - f.OverhangTrailing), f.Extent);
            letters.Scale(zoom, zoom);
            if (_written[_layer].Any(t => t.Text == text && (t.Area.TopLeft - letters.TopLeft).Length < 0.01)) return;      // once, also when two clips each show a part of it
            _written[_layer].Add((text, letters, size * zoom));
        }

        /// <summary>How wide a text is for each unit of its size.</summary>
        private double WidthOf(string text)
        {
            if (!_widths.TryGetValue(text, out double width))
            {
                if (_widths.Count >= 600) _widths.Clear();
                _widths[text] = width = BarLayout.Measure(text, 100) / 100;
            }
            return width;
        }

        /// <summary>The size at which a text fits a width, and no larger than <paramref name="most"/>.</summary>
        private double Fit(string text, double width, double most) => text.Length == 0 ? most : Math.Min(most, width / WidthOf(text));

        /// <summary>The names a tile can show, the fullest first. A name the user gave is never swapped for a short one.</summary>
        private IReadOnlyList<string> NamesOf(TileViewModel t, string id)
        {
            if (id == "gpuFan" && Overlay!.FanStopped) return new[] { t.SubText, "Stopped" };      // more important than the name
            var names = new List<string> { t.PinLabel };
            int pin = id == "pinMax" ? PinStats.Of(Overlay!.Tiles.Select(p => p.Value).ToList()).MaxIndex : -1;
            if (pin >= 0) names.Insert(0, $"{t.PinLabel} \u00B7 P{pin + 1}");
            if (ComponentCatalog.Find(id) is { } info && t.PinLabel == info.Title && info.Short != info.Title)
            {
                if (pin >= 0) names.Add($"{info.Short} \u00B7 P{pin + 1}");      // the short name keeps the pin too
                names.Add(info.Short);
            }
            return names;
        }

        /// <summary>The reading of this tile; for the pins that of the highest one.</summary>
        private Gauge Reading()
        {
            if (Box!.Tile is { Trend: { } trend } tile) return GaugeOf(tile, trend, Box.Id);
            var pins = PinGauges();
            int highest = PinStats.Of(pins.Select(p => p.Value).ToList()).MaxIndex;
            if (highest >= 0) return pins[highest];
            var all = ComponentCatalog.Find("pins")!;
            pins[0].Names = new[] { all.Title, all.Short };
            return pins[0];
        }

        /// <summary>Where the words go on a tile that has nothing else, or has it behind them.</summary>
        private static Rect PlainArea(double w, double h)
        {
            double pad = TileLayout.Place(w, h, false).Pad;
            return new Rect(pad, pad * 0.4, Math.Max(0, w - pad * 2), Math.Max(0, h - pad * 0.8));
        }

        /// <summary>The name, the number, and under them the highest and lowest where the tile has room, as large as the area lets them.</summary>
        /// <param name="ink">One colour for every word, for those on a fill; left out, each has its own.</param>
        /// <param name="below">With the line under the number in a small tile too, where that says more than a highest and lowest.</param>
        private void Words(DrawingContext dc, Gauge g, Rect area, Brush? ink = null, bool below = false)
        {
            var soft = ink ?? Soft;
            var (width, height, _) = Canvas;
            double block = Math.Min(area.Height, Math.Max(72, area.Width * 0.8) + 16), strip = Math.Clamp(block * 0.15, 16, 24);
            if (area.Height < ThreeLines || !below && !TileLayout.ShowsHighLow(width, height) || LineBelow(g, area.Width, strip * 0.78) is not { } line)
            {
                NameAndNumber(dc, g, area, ink ?? g.Ink, soft);
                return;
            }
            double top = area.Y + (area.Height - block) / 2, middle = area.X + area.Width / 2, y = top + block - strip / 2;
            if (!NameAndNumber(dc, g, new Rect(area.X, top, area.Width, block - strip), ink ?? g.Ink, soft)) return;
            if (line.Low.Length == 0) { Write(dc, line.Text, middle, y, line.Size, soft); return; }
            double left = middle - (WidthOf(line.Text) + BetweenEnds + WidthOf(line.Low)) * line.Size / 2;
            Write(dc, line.Text, left, y, line.Size, soft, TextAlignment.Left, ink ?? HighBrush);
            Write(dc, line.Low, left + (WidthOf(line.Text) + BetweenEnds) * line.Size, y, line.Size, soft, TextAlignment.Left, ink ?? LowBrush);
        }

        /// <summary>The words of a tile without a picture. In a low wide one the highest and lowest are on the right, so that the number keeps the height.</summary>
        private void WordsAlone(DrawingContext dc, Gauge g, Rect area, Brush? ink = null)
        {
            var (width, height, _) = Canvas;
            if (height > TileLayout.TallFrom || !TileLayout.HasRoomBeside(width, height) || LineBelow(g, area.Width, 12) is not { Low.Length: > 0 } ends) { Words(dc, g, area, ink); return; }
            // as wide as they get, so that nothing moves when 99 becomes 100
            double end = Math.Max(WidthOf("\u25B2 " + Number(g.Trend, g.High)), Math.Max(WidthOf(ends.Text), WidthOf(ends.Low))), size = Math.Min(LargestEnds(width, height), area.Height / 2.5);
            var name = NameIn(g, area);
            double above = name.Size * 1.25, middle = area.Y + area.Height / 2;
            Rect rest;
            if (OneLine(area))
            {
                rest = new Rect(area.X, area.Y, Math.Max(0, area.Width - end * size - BesideNumber), area.Height);
                var beside = NameIn(g, rest);
                if (WidthOf(beside.Text) * beside.Size + NameGap + Widest(g) * NumberBesideName > rest.Width) size = 0;
            }
            else
            {
                var number = NumberFor(g, area.Width, Math.Min((area.Height - above) * 0.95, LargestNumber), 0);
                double wide = (Widest(g) + SpaceBefore(number.Unit)) * number.Size + WidthOf(number.Unit) * number.UnitSize;
                size = Math.Min(size, Math.Max(TileLayout.LeastText, (area.Width - wide - BesideNumber) / end));
                double room = Math.Max(0, area.Width - end * size - BesideNumber);
                if (room < wide * 0.85) size = 0;      // the number may get a little smaller, no more
                rest = new Rect(area.X, area.Y, Math.Clamp((room - wide / 2) * 2, room, area.Width), area.Height);
                if (NameIn(g, rest) is var own && rest.Width / 2 + WidthOf(own.Text) * own.Size / 2 > room) rest.Width = room;
                middle = Math.Min(middle + above / 2, area.Bottom - size * 1.3);      // level with the number, as far as there is room
            }
            if (size < TileLayout.LeastText || !KeepsName(g, rest, area)) { Words(dc, g, area, ink); return; }
            NameAndNumber(dc, g, rest, ink ?? g.Ink, ink ?? Soft);
            WriteEnds(dc, ends, area.Right - end * size, middle, size, ink);
        }

        /// <summary>The space between the number and the highest and lowest beside it.</summary>
        private const double BesideNumber = 10;

        /// <summary>How large the highest above the lowest can be in a tile, so that they stay small beside the number.</summary>
        private static double LargestEnds(double width, double height) => Math.Min(TileLayout.IsLarge(width, height) ? Math.Clamp(height * 0.24, 12, 17) : 12, (height - 4) / 2.1);

        /// <summary>The highest above the lowest, from this left side and around this height.</summary>
        private void WriteEnds(DrawingContext dc, (string Text, string Low, double Size) ends, double left, double middle, double size, Brush? ink = null)
        {
            Write(dc, ends.Text, left, middle - size * 0.68, size, ink ?? Soft, TextAlignment.Left, ink ?? HighBrush);
            Write(dc, ends.Low, left, middle + size * 0.68, size, ink ?? Soft, TextAlignment.Left, ink ?? LowBrush);
        }

        /// <summary><see cref="AlarmFace"/> for a tile that arranges itself; for the pins, those of the pin that alarms.</summary>
        private void AlarmWords(DrawingContext dc, TileViewModel alarm, Rect area)
        {
            double shown = Math.Clamp(2 * alarm.Glow - 1, 0, 1);
            if (shown <= 0 || alarm.AlarmBrush == null) return;
            var ink = TextOn(alarm.AlarmBrush);
            dc.PushOpacity(shown);
            NameAndNumber(dc, Box!.Tile != null ? Reading() : PinGauges()[Overlay!.Tiles.ToList().IndexOf(alarm)], area, ink, ink);
            dc.Pop();
        }

        /// <summary>The space between the highest and the lowest, for each unit of their size.</summary>
        private const double BetweenEnds = 0.8;

        /// <summary>What stands under the number: the highest and lowest, or why there is no number, or which check fails. Null when there is nothing, or no room.</summary>
        private (string Text, string Low, double Size)? LineBelow(Gauge g, double width, double most)
        {
            if (double.IsNaN(g.Value) || g.Trend == Overlay!.Checks.Trend)
            {
                var (note, size) = Shortened(g.Caption, width, most);
                return note.Length > 0 ? (note, "", size) : null;
            }
            foreach (var (high, low) in Ends(g))
            {
                double size = Math.Min(most, width / (WidthOf(high) + BetweenEnds + WidthOf(low)));
                if (size >= TileLayout.LeastText) return (high, low, size);
            }
            return null;
        }

        /// <summary>The highest and lowest as they are written, the fullest first; for the imbalance they are its two pins.</summary>
        private IEnumerable<(string High, string Low)> Ends(Gauge g)
        {
            if (g.Trend == Overlay!.PinImbalance.Trend)
            {
                var pins = PinStats.Of(Overlay.Tiles.Select(t => t.Value).ToList());
                if (pins.MaxIndex < 0) yield break;
                string high = $"\u25B2 P{pins.MaxIndex + 1}", low = $"\u25BC P{pins.MinIndex + 1}";
                yield return ($"{high} {Number(g.Trend, pins.MaxA)}", $"{low} {Number(g.Trend, pins.MinA)}");
                yield return (high, low);
            }
            else if (!double.IsNaN(g.Trend.History.Max))
                yield return ("\u25B2 " + Number(g.Trend, g.Trend.History.Max), "\u25BC " + Number(g.Trend, g.Trend.History.Min));
        }

        /// <summary>The name above the number, or on one line with it in a low area. The number alone where the name does not fit, and nothing, and false, where the number does not.</summary>
        private bool NameAndNumber(DrawingContext dc, Gauge g, Rect area, Brush ink, Brush soft)
        {
            var (name, nameSize) = NameIn(g, area);
            double w = area.Width, h = area.Height, middle = area.X + w / 2, spare = Math.Max(0, Math.Min(area.X, Canvas.Width - area.Right) - 1);
            if (OneLine(area))
            {
                double most = Math.Clamp(h * 0.95, 12, 26), y = area.Y + h / 2;
                var beside = name.Length == 0 ? NumberFor(g, w, most, spare) : NumberFor(g, w - WidthOf(name) * nameSize - NameGap, most, 0);
                if (name.Length == 0) WriteNumber(dc, beside, middle, y, TextAlignment.Center, ink, soft);
                else
                {
                    Write(dc, name, area.X, y, nameSize, soft, TextAlignment.Left);
                    WriteNumber(dc, beside, area.Right, y, TextAlignment.Right, ink, soft);
                }
                return beside.Text.Length > 0;
            }
            double above = nameSize * 1.25;
            var number = NumberFor(g, w, Math.Min((h - above) * 0.95, LargestNumber), spare);
            if (number.Text.Length == 0) return false;
            double tall = number.Size * 1.02, top = area.Y + (h - above - tall) / 2;
            Write(dc, name, middle, top + nameSize * 0.6, nameSize, soft);
            WriteNumber(dc, number, middle, top + above + tall / 2, TextAlignment.Center, ink, soft);
            return true;
        }

        /// <summary>On one line: the least space between the name and the number, and the size of the number that the name leaves room for.</summary>
        private const double NameGap = 8, NumberBesideName = 13;

        /// <summary>The most of a line that a name takes beside its number.</summary>
        private const double NamePart = 0.56;

        private bool OneLine(Rect area) => area.Height < TwoLines || Canvas.Height < TileLayout.OneLineBelow;

        /// <summary>The name as it is written in an area. On one line it shrinks, and is then left out, to leave the number its room.</summary>
        private (string Text, double Size) NameIn(Gauge g, Rect area)
        {
            double w = area.Width, h = area.Height;
            if (!OneLine(area)) return NameFor(g, w, Math.Clamp(h * 0.2, 11.5, 20));
            double number = WidthOf(g.Number);
            var (text, size) = NameFor(g, Math.Min(w * NamePart, w - NameGap - number * NumberBesideName), Math.Clamp(h * 0.62, 11, 16));
            return (text, Math.Min(size, Math.Max(TileLayout.LeastText, (w - NameGap) / (WidthOf(text) + number))));      // never larger than the number
        }

        /// <summary>Whether the name is as complete here as in the other area; a full name and a short one count the same.</summary>
        private bool KeepsName(Gauge g, Rect area, Rect other)
        {
            string here = NameIn(g, area).Text, there = NameIn(g, other).Text;
            return g.Names.Contains(here) || !g.Names.Contains(there) && (here.Length > 0 || there.Length == 0);
        }

        /// <summary>The fullest name that fits at a comfortable size, else at the least one, else cut short; empty when not even that fits.</summary>
        private (string Text, double Size) NameFor(Gauge g, double width, double most)
        {
            foreach (double least in new[] { Math.Min(most, 12), TileLayout.LeastText })
                foreach (string name in g.Names)
                    if (Fit(name, width, most) is var size && size >= least) return (name, size);
            return Shortened(g.Names[^1], width, most);
        }

        /// <summary>A text as large as fits, or cut short with "…" when it would get too small; empty when fewer than three letters would be left.</summary>
        private (string Text, double Size) Shortened(string text, double width, double most)
        {
            double size = Fit(text, width, most);
            if (size >= TileLayout.LeastText) return (text, size);
            for (int letters = text.Length - 1; letters >= 3; letters--)
            {
                string cut = text[..letters].TrimEnd() + "\u2026";
                if (WidthOf(cut) * TileLayout.LeastText <= width) return (cut, TileLayout.LeastText);
            }
            return ("", 0);
        }

        /// <summary>
        /// A number as it fits: with its unit, with just the degree sign, without; then closer to the edges, and with fewer decimals. Empty when not even that is readable.
        /// </summary>
        /// <param name="spare">What the tile keeps free on either side of the width, for a number that would be left out without it.</param>
        private (string Text, string Unit, double Size, double UnitSize) NumberFor(Gauge g, double width, double most, double spare)
        {
            double number = WidthOf(g.Number);
            bool measured = !double.IsNaN(g.Value) && g.Unit.Length > 0 && g.Unit != g.Names[0];      // the unit of FPS is its name
            if (measured)
                foreach (string unit in g.Unit == "\u00B0C" ? new[] { "\u00B0C", Degree } : new[] { g.Unit })
                {
                    double share = unit == Degree ? 0.8 : 0.55, space = SpaceBefore(unit), wide = WidthOf(unit), limit = unit == g.Unit ? most : Math.Min(most, NumberWithUnit);
                    double size = Math.Min(limit, width / (number + space + share * wide));
                    if (size * share < TileLayout.LeastText) size = Math.Min(limit, (width - TileLayout.LeastText * wide) / (number + space));      // the unit shrinks no further
                    if (size >= Math.Min(most, NumberWithUnit)) return (g.Number, unit, size, Math.Max(size * share, TileLayout.LeastText));
                }
            if (measured) most = Math.Min(most, NumberWithUnit);
            foreach (string text in Shorter(g))
                foreach (double room in new[] { width, width + spare * 2 })
                    if (Fit(text, room, most) is var size && size >= TileLayout.LeastText) return (text, "", size, 0);
            return ("", "", 0, 0);
        }

        /// <summary>The number, then with one decimal less each time; of "2 faults" just how many, and "Log" for "Logged".</summary>
        private static IEnumerable<string> Shorter(Gauge g)
        {
            yield return g.Number;
            for (int decimals = g.Number.Length - g.Number.IndexOf('.') - 2; g.Number.Contains('.') && decimals >= 0; decimals--)
                yield return g.Value.ToString("F" + decimals, CultureInfo.InvariantCulture);
            if (g.Number.Contains(' ')) yield return g.Number.Split(' ')[0];
            if (g.Number == "Logged") yield return "Log";
        }

        private const string Degree = "\u00B0";

        /// <summary>The space between a number and its unit, for each unit of the number's size.</summary>
        private static double SpaceBefore(string unit) => unit is Degree or "" ? 0 : 0.1;

        private void WriteNumber(DrawingContext dc, (string Text, string Unit, double Size, double UnitSize) shown, double x, double y, TextAlignment side, Brush ink, Brush soft)
        {
            var (text, unit, size, unitSize) = shown;
            double number = WidthOf(text) * size, space = SpaceBefore(unit) * size, all = number + space + WidthOf(unit) * unitSize;
            double left = side == TextAlignment.Right ? x - all : x - all / 2;
            Write(dc, text, left, y, size, ink, TextAlignment.Left);
            double unitY = unit == Degree ? y - size * 0.08 : y + (size - unitSize) * 0.35;      // the degree sign hangs high, any other unit stands on the number's line
            Write(dc, unit, left + number + space, unitY, unitSize, unit == Degree ? ink : soft, TextAlignment.Left);
        }
    }
}
