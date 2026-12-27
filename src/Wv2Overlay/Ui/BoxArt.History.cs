using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Peak, Against average, Change, History strip and Colour tile: what the last minute and the limits of any reading show.</summary>
    public sealed partial class BoxArt
    {
        /// <summary>Against average is full this part of the scale away from the average; Change is steady under this part of it.</summary>
        private const double AverageReach = 0.2, ChangeSteady = 0.01;

        /// <summary>The average of the numbers in the history; NaN when there are none.</summary>
        internal static double Average(ReadingHistory history)
        {
            double sum = 0;
            int count = 0;
            foreach (var (_, value) in history.Samples)
                if (!double.IsNaN(value)) { sum += value; count++; }
            return count > 0 ? sum / count : double.NaN;
        }

        /// <summary>The newest number less the newest one at least 15 seconds older, else less the oldest; NaN with fewer than two numbers.</summary>
        internal static double ChangeOver(ReadingHistory history)
        {
            var seen = history.Samples.Where(s => !double.IsNaN(s.Value)).ToList();
            if (seen.Count < 2) return double.NaN;
            var then = seen[^1].At - TimeSpan.FromSeconds(ArrowSeconds);
            int from = Math.Clamp(seen.FindLastIndex(s => s.At <= then), 0, seen.Count - 2);
            return seen[^1].Value - seen[from].Value;
        }

        private static double ScaleSpan(Gauge g) => g.High > g.Low ? g.High - g.Low : 1;

        /// <summary>"+3 °C", for how far a reading is from another.</summary>
        private string Signed(Gauge g, double difference) => (difference >= 0 ? "+" : "\u2212") + Number(g.Trend, Math.Abs(difference)) + " " + g.Unit;

        private void PaintHistoryDesign(DrawingContext dc, TileDesign design, double w, double h)
        {
            var g = Reading();
            Glide(new[] { g });
            if (design == TileDesign.ColourTile) { _wordsOnly = true; ColourTile(dc, g, w, h); return; }
            if (PictureFor(design, g, w, h) is not { } place) { PaintSign(dc, design, w, h); return; }
            Words(dc, g, place.Words);
            var area = place.Picture;
            switch (design)
            {
                case TileDesign.Peak: PeakBar(dc, g, area); break;
                case TileDesign.Average: AverageBar(dc, g, area); break;
                case TileDesign.Change: ChangePill(dc, g, area); break;
                default: Strip(dc, g, area); break;
            }
        }

        /// <summary>A label in the middle around this place, kept inside an area; nothing when it does not fit.</summary>
        private void Label(DrawingContext dc, string text, double x, double y, double size, Brush brush, Rect area)
        {
            size = Fit(text, area.Width, size);
            if (size < TileLayout.LeastText) return;
            double half = WidthOf(text) * size / 2;
            Write(dc, text, Math.Max(area.X + half, Math.Min(x, area.Right - half)), y, size, brush);      // as wide as the area: no Clamp, which throws on a rounding
        }

        private const double LabelSize = 12, LabelRoom = 16;

        /// <summary>A bar for now with a mark at the highest since the last reset.</summary>
        private void PeakBar(DrawingContext dc, Gauge g, Rect area)
        {
            double peak = g.Trend.History.Max;
            bool labelled = area.Height >= LabelRoom + 8 && !double.IsNaN(peak);
            var track = Centred(new Rect(area.X, area.Y, area.Width, area.Height - (labelled ? LabelRoom : 0)), 46);
            if (labelled) Label(dc, "Peak " + Number(g.Trend, peak), track.X + track.Width * g.Fraction(peak), track.Bottom + LabelRoom * 0.6, LabelSize, Soft, area);
            _meterParts.Add(d => PeakTrack(d, g, track, peak));
        }

        private static void PeakTrack(DrawingContext d, Gauge g, Rect track, double peak)
        {
            double round = Math.Min(5, track.Height / 2);
            Lit(d, BoxLook.Flat, Track, track, round);
            if (g.Level > 0) Lit(d, g.Look, g.Colour, new Rect(track.X, track.Y, track.Width * g.Level, track.Height), round);
            if (double.IsNaN(peak) || double.IsNaN(g.Value)) return;
            double x = track.X + track.Width * g.Fraction(peak), over = Math.Min(3, track.Height * 0.25);
            d.DrawRectangle(Brushes.White, null, new Rect(Math.Clamp(x - 1.5, track.X, Math.Max(track.X, track.Right - 3)), track.Y - over, 3, track.Height + over * 2));
        }

        /// <summary>The line in the middle is the average of the last minute; the bar shows how far above or below it the reading is now.</summary>
        private void AverageBar(DrawingContext dc, Gauge g, Rect area)
        {
            double average = Average(g.Trend.History);
            bool known = !double.IsNaN(average) && !double.IsNaN(g.Value), labelled = known && area.Height >= LabelRoom * 2 + 8;
            var track = Centred(labelled ? new Rect(area.X, area.Y + LabelRoom, area.Width, area.Height - LabelRoom * 2) : area, 40);
            if (labelled)
            {
                double middle = track.X + track.Width / 2, off = g.Value - average;
                Label(dc, "Average " + Number(g.Trend, average), middle, track.Y - LabelRoom * 0.6, LabelSize, Soft, area);
                Label(dc, Signed(g, off), middle, track.Bottom + LabelRoom * 0.6, 13, off >= 0 ? HighBrush : LowBrush, area);
            }
            _meterParts.Add(d => AverageTrack(d, g, track, average));
        }

        private static void AverageTrack(DrawingContext d, Gauge g, Rect track, double average)
        {
            Lit(d, BoxLook.Flat, Track, track, Math.Min(4, track.Height / 2));
            double middle = track.X + track.Width / 2, off = g.Shown() - average;
            if (!double.IsNaN(off))
            {
                double length = Math.Clamp(off / (ScaleSpan(g) * AverageReach), -1, 1) * track.Width / 2;
                Lit(d, g.Look, off >= 0 ? HighBrush : LowBrush, new Rect(Math.Min(middle, middle + length), track.Y, Math.Abs(length), track.Height), 2);
            }
            double over = Math.Min(4, track.Height * 0.3);
            d.DrawRectangle(Brushes.White, null, new Rect(middle - 1, track.Y - over, 2, track.Height + over * 2));
        }

        /// <summary>▲ and how much the reading moved in the last 15 seconds.</summary>
        private (string Text, int Direction)? ChangeWords(Gauge g)
        {
            double change = ChangeOver(g.Trend.History);
            if (double.IsNaN(change) || double.IsNaN(g.Value)) return null;
            int direction = Math.Abs(change) < ScaleSpan(g) * ChangeSteady ? 0 : Math.Sign(change);
            return ((direction > 0 ? "\u25B2 " : direction < 0 ? "\u25BC " : "\u25AC ") + Signed(g, change), direction);
        }

        private void ChangePill(DrawingContext dc, Gauge g, Rect area)
        {
            var words = ChangeWords(g);
            double size = words is { } w ? Fit(w.Text, area.Width - 12, 40) : 0;
            bool labelled = words != null && area.Height >= LabelRoom * 2 + 8;
            double high = area.Height - (labelled ? LabelRoom : 0);
            var pill = Centred(new Rect(area.X, area.Y, area.Width, high), Math.Max(12, Math.Min(high, size * 1.7)));
            var colour = words?.Direction > 0 ? HighBrush : words?.Direction < 0 ? LowBrush : Dim;
            if (g.Look == BoxLook.Glow) dc.DrawRoundedRectangle(Halo(words?.Direction is > 0 or < 0 ? colour : g.Colour), null, Rect.Inflate(pill, 2.5, 2.5), pill.Height / 2 + 2.5, pill.Height / 2 + 2.5);
            Pill(dc, BoxLook.Flat, Track, pill);
            if (words is not { } said) return;
            if (Math.Min(size, pill.Height * 0.75) is var fits && fits >= TileLayout.LeastText) Write(dc, said.Text, pill.X + pill.Width / 2, pill.Y + pill.Height / 2, fits, colour);
            else Arrow(dc, g, new Rect(pill.X + pill.Width / 2 - pill.Height / 2, pill.Y, pill.Height, pill.Height), said.Direction);
            if (labelled) Label(dc, "in 15 seconds", pill.X + pill.Width / 2, pill.Bottom + LabelRoom * 0.6, LabelSize, Dim, area);
        }

        /// <summary>
        /// The last minute in cells, the newest on the right: each the worst level the reading had in its slice of time, so that a short peak stays until
        /// it leaves the minute, and within the limits brighter the higher it was, in ten steps. A space stands for a time without a reading.
        /// </summary>
        internal static string Cells(ReadingHistory history, BoxStyle style, Func<double, double> fraction, int count)
        {
            var samples = history.Samples;
            var cells = new StringBuilder(count);
            if (samples.Count == 0) return new string(' ', count);
            double each = ReadingHistory.Window.TotalSeconds / count;
            long Slice(TimeSpan at) => (long)Math.Floor(at.TotalSeconds / each + 1e-6);      // by the clock, so a sample stays in its cell as newer ones arrive
            long newest = Slice(samples[^1].At);
            int at = 0;
            double held = double.NaN;
            for (int i = 0; i < count; i++)
            {
                long slice = newest - (count - 1 - i);
                while (at < samples.Count && Slice(samples[at].At) < slice) held = samples[at++].Value;
                bool sampled = at < samples.Count && Slice(samples[at].At) == slice;
                var level = BoxLevel.Normal;
                double highest = double.NaN;
                void Take(double value)
                {
                    if (double.IsNaN(value)) return;
                    var of = BoxStyles.Classify(style, value);
                    if (of == BoxLevel.Critical || of == BoxLevel.Warning && level == BoxLevel.Normal) level = of;
                    if (!(highest >= value)) highest = value;
                }
                if (!sampled) Take(held);      // a reading slower than the slices stands until the next one
                while (at < samples.Count && Slice(samples[at].At) == slice) Take(held = samples[at++].Value);
                cells.Append(double.IsNaN(highest) ? ' ' : level switch
                {
                    BoxLevel.Critical => 'C', BoxLevel.Warning => 'W', _ => (char)('0' + (int)Math.Round(fraction(highest) * 9)),
                });
            }
            return cells.ToString();
        }

        private static string Cells(Gauge g, int count) => Cells(g.Trend.History, g.Style, g.Fraction, count);

        private static int CellsFor(double width) => width < 150 ? 20 : width < 300 ? 30 : 60;

        private void Strip(DrawingContext dc, Gauge g, Rect area)
        {
            bool labelled = area.Height >= LabelRoom + 8;
            var track = Centred(new Rect(area.X, area.Y, area.Width, area.Height - (labelled ? LabelRoom : 0)), 54);
            if (labelled && (WidthOf("1 min ago") + WidthOf("now")) * 11 + 8 <= track.Width)
            {
                Write(dc, "1 min ago", track.X, track.Bottom + LabelRoom * 0.6, 11, Dim, TextAlignment.Left);
                Write(dc, "now", track.Right, track.Bottom + LabelRoom * 0.6, 11, Dim, TextAlignment.Right);
            }
            Band(dc, g, track, Cells(g, CellsFor(track.Width)));
        }

        private void Band(DrawingContext dc, Gauge g, Rect track, string cells)
        {
            if (g.Look == BoxLook.Glow) dc.DrawRoundedRectangle(Halo(g.Colour), null, Rect.Inflate(track, 2.5, 2.5), 3, 3);
            dc.DrawRectangle(Track, null, track);
            double wide = track.Width / cells.Length;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i] == ' ') continue;
                var colour = cells[i] switch { 'C' => Cached(g.Style.Critical.Color), 'W' => Cached(g.Style.Warning.Color), _ => g.Normal };
                if (char.IsDigit(cells[i])) dc.PushOpacity(0.35 + 0.55 * (cells[i] - '0') / 9.0);
                dc.DrawRectangle(colour, null, new Rect(track.X + i * wide, track.Y, Math.Min(wide + 0.5, track.Right - track.X - i * wide), track.Height));
                if (char.IsDigit(cells[i])) dc.Pop();
            }
        }

        /// <summary>What a level is called; null where no limit is on, or there is no reading.</summary>
        private static string? LevelWord(Gauge g) => double.IsNaN(g.Value) || !g.Style.Warning.On && !g.Style.Critical.On ? null
            : BoxStyles.Classify(g.Style, g.Value) switch { BoxLevel.Critical => "Critical", BoxLevel.Warning => "Warning", _ => "OK" };

        /// <summary>The whole tile in the colour of its level, so that a problem is seen from across the room.</summary>
        private void ColourTile(DrawingContext dc, Gauge g, double w, double h)
        {
            var all = PlainArea(w, h);
            Brush ink = Brushes.White;
            if (!double.IsNaN(g.Value))
            {
                var colour = g.Colour;
                Flood(dc, g.Look, colour, new Rect(0, 0, w, h));      // Glow lights its edge: a light around it would be clipped away
                ink = TextOn(colour);
            }
            var word = h >= 64 ? LevelWord(g) : null;
            double strip = word == null ? 0 : LabelRoom + 2;
            WordsAlone(dc, g, new Rect(all.X, all.Y, all.Width, Math.Max(0, all.Height - strip)), ink);
            if (word != null) Label(dc, word, w / 2, all.Bottom - strip / 2, 13, ink, all);
        }

        /// <summary>Peak, Against average and Change for one pin: a column that stands, or where it is low the same lying down.</summary>
        private static void PinHistory(DrawingContext d, TileDesign design, Gauge g, Rect r, bool upright)
        {
            if (design == TileDesign.Change) { Arrow(d, g, r, double.IsNaN(g.Value) ? null : Direction(g)); return; }
            if (design == TileDesign.Peak)
            {
                double peak = g.Trend.History.Max;
                if (!upright) { PeakTrack(d, g, r, peak); return; }
                d.DrawRoundedRectangle(Track, null, r, 3, 3);
                if (g.Level > 0) Lit(d, g.Look, g.Colour, Along(r, true, 0, g.Level), 3);
                if (!double.IsNaN(peak) && !double.IsNaN(g.Value))
                    d.DrawRectangle(Brushes.White, null, new Rect(r.X - 1, Math.Max(r.Y, r.Bottom - r.Height * g.Fraction(peak) - 1), r.Width + 2, 2));
                return;
            }
            double average = Average(g.Trend.History);
            if (!upright) { AverageTrack(d, g, r, average); return; }
            d.DrawRoundedRectangle(Track, null, r, 3, 3);
            double middle = r.Y + r.Height / 2, off = g.Shown() - average;
            if (!double.IsNaN(off))
            {
                double length = Math.Clamp(off / (ScaleSpan(g) * AverageReach), -1, 1) * r.Height / 2;
                Lit(d, g.Look, off >= 0 ? HighBrush : LowBrush, new Rect(r.X, Math.Min(middle, middle - length), r.Width, Math.Abs(length)), 2);
            }
            d.DrawRectangle(Brushes.White, null, new Rect(r.X - 2, middle - 1, r.Width + 4, 2));
        }

        /// <summary>The designs above made small, for a tile without room for them.</summary>
        private void HistorySign(DrawingContext dc, TileDesign design, Gauge g, Rect r)
        {
            switch (design)
            {
                case TileDesign.Peak: _meterParts.Add(d => PeakTrack(d, g, Centred(r, Math.Max(3, r.Height * 0.45)), g.Trend.History.Max)); break;
                case TileDesign.Average: _meterParts.Add(d => AverageTrack(d, g, Centred(r, Math.Max(3, r.Height * 0.55)), Average(g.Trend.History))); break;
                case TileDesign.Change: Arrow(dc, g, r, double.IsNaN(g.Value) ? null : Direction(g)); break;
                default: Band(dc, g, Centred(r, Math.Max(4, r.Height * 0.7)), Cells(g, 6)); break;
            }
        }

        /// <summary>What the picture of one of these designs depends on beside the reading itself.</summary>
        private string HistoryShowing(TileDesign design)
        {
            if (design is not (TileDesign.Average or TileDesign.Change or TileDesign.HistoryStrip)) return "";
            var all = Box!.Tile == null ? PinGauges() : new List<Gauge> { Reading() };
            return string.Join(";", all.Select(g => HistoryShowing(design, g)));
        }

        private string HistoryShowing(TileDesign design, Gauge g)
        {
            var history = g.Trend.History;
            switch (design)
            {
                case TileDesign.Average:
                    double average = Average(history);
                    return Number(g.Trend, average) + " " + Math.Round((g.Value - average) / (ScaleSpan(g) * AverageReach) * 100);
                case TileDesign.Change:
                    return ChangeWords(g)?.Text + Direction(g);
                default:
                    return Cells(g, 6) + Cells(g, 20) + Cells(g, 30) + Cells(g, 60);
            }
        }
    }
}
