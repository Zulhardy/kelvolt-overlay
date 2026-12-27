using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The six pins on a tile that arranges itself: in every design each pin with its name, its number and its own small picture.</summary>
    public sealed partial class BoxArt
    {
        /// <summary>A name above a number, both at the least size, need this height. The least width of a bar between them.</summary>
        private const double PinWords = 20, PinBar = 24;

        /// <summary>The smallest ring, lights or dial beside or above a pin's number.</summary>
        private const double SmallestPinRound = 10;

        /// <summary>The least height of the row of a pin whose bar lies between its name and its number, and of a line of Lowest, now, highest.</summary>
        private const double PinRow = 14, PinLine = 11;

        /// <summary>True when the tile shows all six pins; the graphs, the history strip and a tile with too little room show the highest one.</summary>
        private bool ShowsSixPins(TileDesign design)
        {
            if (Box!.Tile != null || design is >= TileDesign.Flow and <= TileDesign.BehindTheNumber || design >= TileDesign.Arrow
                && design is not (TileDesign.Peak or TileDesign.Average or TileDesign.Change or TileDesign.ColourTile)) return false;
            var (width, height, _) = Canvas;
            if (HoldsDesign && (design != TileDesign.LowNowHigh || height >= PinLine * 3)) return true;
            if (Box.SizedByBox) (width, height) = TileLayout.WithMargin(width, height, Scale);
            return TileLayout.SixPins(width, height, Box.SizedByBox);
        }

        /// <summary>
        /// How one pin is arranged, seen from the corner of its part of the tile: the middle and the width of its words, how high and at most how large they are,
        /// and the picture, which is empty where it has no room.
        /// </summary>
        private readonly record struct PinPlace(double Middle, double Width, double NameY, double NameSize, double NumberY, double NumberSize, Rect Picture = default, bool Upright = false);

        /// <summary>Six times the same picture, all alike in size, so the pins can be compared.</summary>
        private void PaintPins(DrawingContext dc, TileDesign design, double w, double h)
        {
            var pins = PinGauges();
            Glide(pins);
            var numbers = PinNumbers(pins, design == TileDesign.LowNowHigh);
            double shape = design switch
            {
                TileDesign.Fill or TileDesign.Segments => 0.1,      // columns side by side
                TileDesign.LowNowHigh => 0.5,
                TileDesign.Thermometer or TileDesign.Marker or TileDesign.Headroom or TileDesign.Peak or TileDesign.Average or TileDesign.Change => 0.62,
                TileDesign.Outline => 1.2,
                TileDesign.Ring or TileDesign.Lights or TileDesign.Needle => 1.5,
                _ => TileLayout.PinShape,
            };
            if (design is TileDesign.Fill or TileDesign.Segments && h >= w && PinRows(dc, design, pins, numbers, w, h)) return;
            Rect[] cells = Array.Empty<Rect>();
            string[] texts = Array.Empty<string>();
            PinPlace? place = null;
            foreach (var grid in TileLayout.PinGrids(w, h, shape))      // the picture has room in another grid before it is left out
            {
                Arrange(grid);
                if (design == TileDesign.LowNowHigh && cells[0].Height >= PinLine * 4 && !(HoldsDesign && cells[0].Width < 20)) { PinLines(dc, pins, texts, cells); return; }
                if ((place = PlaceOfPin(design, cells[0].Width, cells[0].Height, texts.Max(WidthOf))) != null) break;
            }
            bool narrow = HoldsDesign && (place == null || cells[0].Width < (design == TileDesign.Fill ? 20 : NarrowPin) && design != TileDesign.Outline);
            if (narrow)      // side by side up to the edges; the name goes before the picture does
            {
                cells = Enumerable.Range(0, 6).Select(i => new Rect(2 + i * (w - 4) / 6, 1, (w - 4) / 6, h - 2)).ToArray();
                (texts, _) = Alike(numbers, cells[0].Width - 1, LargestNumber);
                if (design == TileDesign.LowNowHigh) { PinLines(dc, pins, texts, cells, named: cells[0].Height >= PinLine * 4); return; }
                var (wide, high, most) = (cells[0].Width, cells[0].Height, texts.Max(WidthOf));
                place = (wide >= NarrowPin ? PlaceOfPin(design, wide, high, most) : null) ?? PlaceOfNarrowPin(design, wide, high, most);
            }
            if (place == null) Arrange(TileLayout.PinGrid(w, h));
            double widest = texts.Max(WidthOf);
            bool thin = design is not (TileDesign.Number or TileDesign.ColourTile);
            var at = place ?? NameOverNumber(new Rect(0, 0, cells[0].Width, Math.Max(0, cells[0].Height - (thin ? 3 : 0))), widest);      // a thin bar still fits under them
            var (names, nameSize) = Alike(PinNames(pins), at.Width, at.NameSize);
            double size = Math.Min(at.NumberSize, at.Width / widest);
            for (int i = 0; i < pins.Count; i++)
            {
                var (g, cell) = (pins[i], cells[i]);
                var (soft, ink) = (Soft, g.Ink);
                if (design == TileDesign.ColourTile && !double.IsNaN(g.Value) && cell.Width > 2 && cell.Height > 2)      // the pin's whole part, under its words
                {
                    Lit(dc, g.Look, g.Colour, Rect.Inflate(cell, -1, -1), Math.Min(4, cell.Width / 4));
                    soft = ink = TextOn(g.Colour);
                }
                Write(dc, names[i], cell.X + at.Middle, cell.Y + at.NameY, nameSize, soft);
                Write(dc, texts[i], cell.X + at.Middle, cell.Y + at.NumberY, size, ink);
                if (place == null && thin) ThinBar(dc, g, new Rect(cell.X + Math.Max(0, cell.Width) * 0.14, cell.Bottom - 2, Math.Max(0, cell.Width) * 0.72, 2));
                if (at.Picture.Width > 0) PinPicture(design, g, Rect.Offset(at.Picture, cell.X, cell.Y), at.Upright);
            }

            void Arrange((int Columns, int Rows) grid)
            {
                cells = PinCells(w, h, grid);
                (texts, _) = Alike(numbers, cells[0].Width - 3, LargestNumber);
            }
        }

        /// <summary>A pin narrower than this has no room for a strip of lights or a tube under its name and number.</summary>
        private const double NarrowPin = 28;

        /// <summary>A pin of the smallest Medium tile: its number and, in the rest of the height, its picture. Its name too where that leaves the picture enough, or the picture is only a strip.</summary>
        private static PinPlace PlaceOfNarrowPin(TileDesign design, double w, double h, double widest)
        {
            double strip = design switch { TileDesign.Number or TileDesign.ColourTile => 0, TileDesign.Marker => 9, _ => 7 };
            if (design is TileDesign.Number or TileDesign.ColourTile or TileDesign.Marker or TileDesign.Headroom && h - strip - 1 >= PinWords)
                return NameOverNumber(new Rect(0, 0, w, h - strip - 1), widest) with { Width = w - 1, Picture = strip == 0 ? default : new Rect(1.5, h - strip, w - 3, strip) };
            double frame = w < NarrowPin ? 5 : 10;      // of both sides together
            if (design == TileDesign.Outline && widest * TileLayout.LeastText <= w - frame)      // it goes round the number
                return new PinPlace(w / 2, w - frame, 0, 0, h / 2, Math.Clamp(h - frame, TileLayout.LeastText, 24), new Rect(0.5, 0, w - 1, h));
            double number = Math.Clamp(Math.Min(h * 0.36, (w - 3) / widest), TileLayout.LeastText, 24), room = h - number * 0.95, name = TileLayout.LeastText;
            bool named = room - name * 1.1 >= 22;
            double top = named ? name * 1.1 : 0;
            room -= top;
            double high = Math.Min(room, design switch { TileDesign.Marker => 10, TileDesign.Headroom => 8, _ => room }), wide = Math.Min(w - 3, design == TileDesign.Thermometer && high >= 18 ? 10 : 24);
            return new PinPlace(w / 2, w - 1, name * 0.5, named ? name : 0, h - number * 0.45, number, new Rect((w - wide) / 2, top + (room - high) / 2, wide, high), high >= 18);
        }

        /// <summary>The parts of the tile for the six pins, row by row.</summary>
        private static Rect[] PinCells(double w, double h, (int Columns, int Rows) grid)
        {
            var (columns, rows) = grid;
            double wide = (w - TileLayout.PinEdge * 2) / columns, high = (h - TileLayout.PinEdge * 2) / rows;
            return Enumerable.Range(0, 6).Select(i => new Rect(TileLayout.PinEdge + i % columns * wide, TileLayout.PinEdge + i / columns * high, wide, high)).ToArray();
        }

        private static IEnumerable<string[]> PinNames(IReadOnlyList<Gauge> pins) =>
            new[] { pins.Select(g => g.Names[0]).ToArray(), pins.Select(g => g.Names[^1]).ToArray() };

        /// <summary>The numbers of the pins as they can be written, first in full, then with one decimal less each time. After them the lowest and highest of each, if asked for, and the top of the scale.</summary>
        private IEnumerable<string[]> PinNumbers(IReadOnlyList<Gauge> pins, bool lowAndHigh)
        {
            var all = pins.Select(g => g.Value);
            if (lowAndHigh) all = all.Concat(pins.Select(g => g.Trend.History.Min)).Concat(pins.Select(g => g.Trend.History.Max));
            var values = all.Append(pins[0].High).ToArray();      // room for the largest number, so nothing moves when 9.9 becomes 10.0
            for (int decimals = Overlay!.Decimals; decimals >= 0; decimals--)
            {
                string format = "F" + decimals;
                yield return values.Select(v => double.IsNaN(v) ? "\u2014" : v.ToString(format, CultureInfo.InvariantCulture)).ToArray();
                if (decimals == 1) yield return values.Select(v => double.IsNaN(v) ? "\u2014" : v.ToString(v < 9.95 ? "F1" : "F0", CultureInfo.InvariantCulture)).ToArray();      // 10 is as wide as 9.9
            }
        }

        /// <summary>The first way of writing a row of texts in which all of them can be read at this width, and the size they then share.</summary>
        private (string[] Texts, double Size) Alike(IEnumerable<string[]> ways, double width, double most)
        {
            (string[], double) shown = default;
            foreach (var texts in ways)
            {
                double size = texts.Min(t => Fit(t, width, most));
                shown = (texts, size);
                if (size >= TileLayout.LeastText) break;
            }
            return shown;
        }

        /// <summary>The name above the number, together in the middle of an area.</summary>
        /// <param name="widest">The width of the widest number for each unit of its size.</param>
        private static PinPlace NameOverNumber(Rect area, double widest)
        {
            double name = Math.Clamp(area.Height * 0.3, TileLayout.LeastText, 16), width = Math.Max(area.Width - 7, Math.Min(area.Width - 3, widest * TileLayout.LeastText));      // apart from the next pin where they can be
            double number = Math.Clamp(Math.Min(Math.Min(area.Height * 0.56, (area.Height - name * 1.15) / 1.05), width / widest), TileLayout.LeastText, 30);
            double top = area.Y + (area.Height - name * 1.15 - number * 1.05) / 2;
            return new PinPlace(area.X + area.Width / 2, width, top + name * 0.58, name, top + name * 1.15 + number * 0.52, number);
        }

        /// <summary>Where the words and the picture of a design go in a part of this size; null when the picture has no room beside a readable name and number.</summary>
        private static PinPlace? PlaceOfPin(TileDesign design, double w, double h, double widest)
        {
            double least = widest * TileLayout.LeastText;
            switch (design)
            {
                case TileDesign.Outline:
                {
                    double edge = OutlineWidth(w, h) + 2;
                    var inside = new Rect(edge, edge, Math.Max(0, w - edge * 2), Math.Max(0, h - edge * 2));
                    if (inside.Height < PinWords || inside.Width < least + 3) return null;
                    return NameOverNumber(inside, widest) with { Picture = new Rect(0, 0, w, h) };
                }
                case TileDesign.Marker: return OverStrip(9);
                case TileDesign.Headroom: return OverStrip(Math.Clamp(h * 0.16, 6, 12));
                case TileDesign.Change: return OverStrip(Math.Clamp(h * 0.24, 8, 22));
                case TileDesign.ColourTile: return h >= PinWords && w >= least + 3 ? NameOverNumber(new Rect(0, 0, w, h), widest) : null;
                case TileDesign.Fill or TileDesign.Segments or TileDesign.Thermometer or TileDesign.Peak or TileDesign.Average:
                {
                    double name = Math.Clamp(h * 0.16, TileLayout.LeastText, 16), number = Math.Clamp(Math.Min(h * 0.22, (w - 3) / widest), TileLayout.LeastText, 24);
                    double wide = design switch { TileDesign.Fill => w * 0.76, TileDesign.Segments => w * 0.5, _ => Math.Clamp(w * 0.34, 9, 18) };
                    double top = name * 1.35, high = h - top - number * 1.2;
                    if (high >= (design == TileDesign.Fill ? 10 : 24)) return new PinPlace(w / 2, w - 3, name * 0.6, name, h - number * 0.55, number, new Rect((w - wide) / 2, top, wide, high), true);
                    return design == TileDesign.Fill ? null : OverStrip(8);      // too low for lights or a tube that stand
                }
                case TileDesign.Ring or TileDesign.Lights or TileDesign.Needle: return w > h * 1.25 ? BesideRound() ?? UnderRound() : UnderRound() ?? BesideRound();
                default: return null;
            }

            PinPlace? OverStrip(double high)
            {
                double under = h - high - 3;
                if (under < PinWords) return null;
                return NameOverNumber(new Rect(0, 0, w, under), widest) with { Picture = new Rect(4, h - high - 2, w - 8, high) };
            }

            PinPlace? BesideRound()
            {
                double radius = Math.Min(Math.Min(h * 0.42, w * 0.23), (w - least - 7.5) / 2), left = radius * 2 + 4;
                if (radius < SmallestPinRound) return null;
                return NameOverNumber(new Rect(left, 0, w - left, h), widest) with { Picture = new Rect(2, h / 2 - radius, radius * 2, radius * 2) };
            }

            PinPlace? UnderRound()
            {
                double name = Math.Clamp(h * 0.15, TileLayout.LeastText, 16), number = Math.Clamp(Math.Min(h * 0.25, (w - 3) / widest), TileLayout.LeastText, 26);
                double words = name * 1.1 + number * 1.05, radius = Math.Min(Math.Min(w * 0.36, h * 0.29), (h - words - 4) / 1.8);      // the lowest fifth of these pictures is empty
                if (radius < SmallestPinRound) return null;
                double top = (h - words - radius * 1.8) / 2, under = top + radius * 1.8;
                return new PinPlace(w / 2, w - 3, under + number * 1.05 + name * 0.5, name, under + number * 0.55, number, new Rect(w / 2 - radius, top, radius * 2, radius * 2));
            }
        }

        /// <summary>The meter of one pin, on the layer that glides.</summary>
        private void PinPicture(TileDesign design, Gauge g, Rect r, bool upright) => _meterParts.Add(dc =>
        {
            if (design == TileDesign.ColourTile) return;      // the part is filled, under the words
            if (design is TileDesign.Peak or TileDesign.Average or TileDesign.Change) PinHistory(dc, design, g, r, upright);
            else if (design == TileDesign.Segments) LightRow(dc, g, r, upright);
            else if (design == TileDesign.Thermometer) Tube(dc, g, r, upright);
            else if (design == TileDesign.Fill)
            {
                dc.DrawRoundedRectangle(Track, null, r, 3, 3);
                Lit(dc, g.Look, g.Colour, Along(r, upright, 0, g.Level), 3);
            }
            else if (design == TileDesign.Outline && r.Width < NarrowPin) SmallFrame(dc, g, r);
            else Meter(dc, design, g, r);
        });

        /// <summary>In a tall tile the pins lie below each other: name, bar, number. False when there is no room for that.</summary>
        private bool PinRows(DrawingContext dc, TileDesign design, IReadOnlyList<Gauge> pins, IEnumerable<string[]> numbers, double w, double h)
        {
            double row = (h - TileLayout.PinEdge * 2) / 6, most = Math.Clamp(row * 0.62, TileLayout.LeastText, 20), left = TileLayout.PinEdge + 2, right = w - left;
            if (row < PinRow) return false;
            // the words share the size at which the bar has room; if that is too small to read, a shorter name or number is tried
            var (names, texts, size) = (from n in numbers from name in PinNames(pins) select (name, n, Shared(name, n))).FirstOrDefault(way => way.Item3 >= TileLayout.LeastText);
            if (names == null) return false;
            double from = left + names.Max(WidthOf) * size + 7, to = right - texts.Max(WidthOf) * size - 7, bar = row * 0.56;
            for (int i = 0; i < pins.Count; i++)
            {
                double y = TileLayout.PinEdge + (i + 0.5) * row;
                Write(dc, names[i], left, y, size, Soft, TextAlignment.Left);
                Write(dc, texts[i], right, y, size, pins[i].Ink, TextAlignment.Right);
                PinPicture(design, pins[i], new Rect(from, y - bar / 2, to - from, bar), false);
            }
            return true;

            double Shared(string[] name, string[] number)
            {
                double nameWidth = name.Max(WidthOf), numberWidth = number.Max(WidthOf);
                return new[] { most, w * 0.3 / nameWidth, w * 0.4 / numberWidth, (right - left - 14 - PinBar) / (nameWidth + numberWidth) }.Min();
            }
        }

        /// <summary>Four lines for each pin: its name, the lowest, the number now, the highest.</summary>
        private void PinLines(DrawingContext dc, IReadOnlyList<Gauge> pins, string[] texts, Rect[] cells, bool named = true)
        {
            double line = cells[0].Height / (named ? 4 : 3), width = cells[0].Width - 3;
            double size = Math.Clamp(Math.Min(line * 0.72, width / texts.Max(WidthOf)), TileLayout.LeastText, 17), small = Math.Clamp(size * 0.9, TileLayout.LeastText, 14);
            var (names, nameSize) = Alike(PinNames(pins), width, small);
            for (int i = 0; i < pins.Count; i++)
            {
                double x = cells[i].X + cells[i].Width / 2, y = cells[i].Y + line * (named ? 0.5 : -0.5);
                if (named) Write(dc, names[i], x, y, nameSize, Soft);
                Write(dc, texts[i + 6], x, y + line, small, LowBrush);
                Write(dc, texts[i], x, y + line * 2, size, pins[i].Ink);
                Write(dc, texts[i + 12], x, y + line * 3, small, HighBrush);
            }
        }

        /// <summary>
        /// A tile for each pin, as the app has had from the start: its name at the top, its current at the bottom, and a fill that rises behind them, full at 10 A.
        /// Each has its own background, opacity and alarm. In a tile that is not wide they stand in rows.
        /// </summary>
        private void PaintOriginalPins(DrawingContext dc, double w, double h)
        {
            var pins = PinGauges();
            Glide(pins);
            var (columns, rows) = TileLayout.PinGrid(w, h, 0.85);
            double gap = Math.Min(Math.Min(h, ShapeLayout.RoomyRow) * 6 / CanvasHeight, w / 50), wide = (w - gap * (columns - 1)) / columns, high = (h - gap * (rows - 1)) / rows;
            double unit = high / CanvasHeight, corner = Math.Min(Math.Min(Corner, Corner * unit), wide / 4), room = wide - (HoldsDesign && wide < 24 ? 1 : Math.Clamp(unit * 6, 3, 6));
            bool low = high < 44;      // the name and the number would run together at their old places
            double nameY = high * (low ? 0.22 : 18 / CanvasHeight), numberY = high * (low ? 0.68 : 84 / CanvasHeight);
            var (names, _) = Alike(new[] { Overlay!.Tiles.Select(t => t.PinLabel).ToArray(), pins.Select(g => g.Names[^1]).ToArray() }, room, LargestNumber);
            double nameSize = Math.Max(TileLayout.LeastText, low ? Math.Min(high * 0.3, 13) : unit * BoxText.Title), numberSize = Math.Max(TileLayout.LeastText, low ? high * 0.4 : unit * BoxText.Value);
            var numbers = PinNumbers(pins, false).Select(n => n.Take(6).ToArray());
            var (texts, _) = Alike(numbers.Take(1).Select(n => n.Select((t, i) => double.IsNaN(pins[i].Value) ? t : $"{t} {pins[i].Unit}").ToArray()).Concat(numbers), room, numberSize);

            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));      // the gaps show the panel, but still take the mouse
            for (int i = 0; i < pins.Count; i++)
            {
                var (g, pin, name, text) = (pins[i], Overlay.Tiles[i], names[i], texts[i]);
                var area = new Rect(i % columns * (wide + gap), i / columns * (high + gap), wide, high);
                dc.PushOpacity(pin.BoxOpacity);
                dc.DrawRoundedRectangle(Look == BoxLook.Flat ? BoxBrush : ShadedBox, null, area, corner, corner);
                dc.Pop();
                Glow(dc, pin, area, corner);
                _meterParts.Add(d =>
                {
                    double level = double.IsNaN(g.Shown()) ? 0 : Math.Clamp(g.Shown() / FullPin, 0, 1);
                    var filled = Along(area, true, 0, level);
                    d.PushOpacity(pin.ContentOpacity);
                    d.PushClip(new RectangleGeometry(area, corner, corner));
                    d.PushTransform(new ScaleTransform(unit, unit));      // the light along the edges is as wide as it was
                    Flood(d, g.Look, g.Colour, new Rect(filled.X / unit, filled.Y / unit, filled.Width / unit, filled.Height / unit));
                    d.Pop();
                    // white on the dark tile; where the fill has risen behind the text, the colour that reads on it
                    foreach (var (part, ink) in new[] { (Along(area, true, level, 1), InkOn(pin) ?? Brushes.White), (filled, TextOn(g.Colour)) })
                    {
                        if (part.Height <= 0) continue;
                        d.PushClip(new RectangleGeometry(part));
                        double middle = area.X + wide / 2, small = Fit(name, room, nameSize), large = Fit(text, room, numberSize);
                        Write(d, name, middle, area.Y + nameY + small * MiddleOfLine, small, ink);
                        Write(d, text, middle, area.Y + numberY + large * MiddleOfLine, large, ink);
                        d.Pop();
                    }
                    d.Pop(); d.Pop();
                });
            }
        }

        /// <summary>The current that fills a pin's tile.</summary>
        private const double FullPin = 10;

        /// <summary>How far the middle of the capitals is below the middle of a line, by which the original tiles place their text, for each unit of its size.</summary>
        private const double MiddleOfLine = 0.064;
    }
}
