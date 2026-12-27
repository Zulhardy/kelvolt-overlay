using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The pictures of one kind of reading: blocks for memory and load, the 12 V gauge for the voltage, a cable for current and power, a square wave for the clocks,
    /// and bars for the FPS and frame time with their slowest frames.
    /// </summary>
    public sealed partial class BoxArt
    {
        private const int MostBlocks = 32, LoadBlocks = 20;

        /// <summary>One block for each gigabyte, at most 32, beyond that each an equal share; anything else in 20 blocks of 5 %.</summary>
        internal static (int Count, int Lit) Blocks(double value, double total, string unit)
        {
            int count = unit == "GB" ? total >= 1 ? (int)Math.Min(MostBlocks, Math.Round(total)) : MostBlocks : LoadBlocks;
            int lit = double.IsNaN(value) || !(total > 0) ? 0 : (int)Math.Clamp(Math.Round(value / total * count), 0, count);
            return (count, lit);
        }

        /// <summary>The time a frame takes at this many frames a second; NaN without them.</summary>
        internal static double LowFrameMs(double lowFps) => lowFps > 0 ? 1000 / lowFps : double.NaN;

        /// <summary>A cable and a square wave move with flowing graphs, but not the wave of the RAM clock, which never changes.</summary>
        private bool Moving => Flowing && BoxDesigns.Flows(Design) && Box!.Id != "ramClock";

        private double _flow;
        private TimeSpan? _flowedAt;

        /// <summary>How far the dashes or the wave have run: as fans turn, by the time that has passed, so that a new reading changes their speed without a jump.</summary>
        private double Flowed(double rate)
        {
            var now = Overlay!.Now();
            double seconds = _flowedAt is { } last ? (now - last).TotalSeconds : 0;
            _flowedAt = now;
            if (seconds > 0 && seconds <= 0.3) _flow = (_flow + rate * seconds) % 10000;
            return _flow;
        }

        private void PaintKind(DrawingContext dc, TileDesign design, double w, double h)
        {
            var g = Reading();
            Glide(new[] { g });
            if (PictureFor(design, g, w, h) is not { } place) { PaintSign(dc, design, w, h); return; }
            Words(dc, g, place.Words);
            var area = place.Picture;
            switch (design)
            {
                case TileDesign.Blocks: _meterParts.Add(d => BlockWall(d, g, area)); break;
                case TileDesign.VoltGauge: VoltGauge(dc, g, area); break;
                case TileDesign.Cable:
                    var cable = Centred(area, 66);
                    if (Moving) _movingParts.Add(d => Cable(d, g, cable, Flowed((0.3 + g.Level) * 24)));
                    else _meterParts.Add(d => Cable(d, g, cable, 0));
                    break;
                case TileDesign.SquareWave:
                    var wave = Centred(area, 62);
                    int waves = w < 150 ? 5 : w < 300 ? 9 : 14;
                    if (Moving) _movingParts.Add(d => Wave(d, g, wave, waves, Flowed(10)));
                    else _meterParts.Add(d => Wave(d, g, wave, waves, 0));
                    break;
                default: LowBars(dc, design, area); break;
            }
        }

        private static void BlockWall(DrawingContext d, Gauge g, Rect area)
        {
            var (count, lit) = Blocks(g.Shown(), g.High, g.Unit);
            int rows = Math.Clamp((int)Math.Round(Math.Sqrt(count * area.Height / Math.Max(1, area.Width))), 1, 4), columns = (count + rows - 1) / rows;
            double wide = area.Width / columns, high = Math.Min(area.Height / rows, wide * 1.6), top = area.Y + (area.Height - high * rows) / 2;
            if (wide < 2.5 || high < 2.5)      // too many to tell apart
            {
                Pill(d, BoxLook.Flat, Track, area);
                if (lit > 0) FilledTo(d, g, area, area.Width * lit / count);
                return;
            }
            double gap = Math.Min(1.5, wide * 0.2);
            for (int i = 0; i < count; i++)      // from the bottom left
                Lit(d, i < lit ? g.Look : BoxLook.Flat, i < lit ? g.Colour : Track, new Rect(area.X + i % columns * wide, top + (rows - 1 - i / columns) * high, wide - gap, Math.Max(1, high - gap)), 1.5);
        }

        /// <summary>12 V in the middle and 11.4 to 12.6 at the ends, further out when the reading is; yellow and red where the limits are.</summary>
        private void VoltGauge(DrawingContext dc, Gauge g, Rect area)
        {
            double half = double.IsNaN(g.Value) ? 0.6 : Math.Max(0.6, Math.Abs(g.Value - 12)), low = 12 - half, high = 12 + half;
            double At(double volts) => Math.Clamp((volts - low) / (high - low), 0, 1);
            bool labelled = area.Height >= LabelRoom + 10;
            var track = Centred(new Rect(area.X, area.Y, area.Width, area.Height - (labelled ? LabelRoom : 0)), 28);
            if (labelled)
            {
                double y = track.Bottom + LabelRoom * 0.6;
                Label(dc, "12 V", track.X + track.Width / 2, y, LabelSize, Soft, area);
                string from = low.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), to = high.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                if ((WidthOf(from) + WidthOf("12 V") + WidthOf(to)) * 12 + 16 <= track.Width)
                {
                    Write(dc, from, track.X, y, 11, Dim, TextAlignment.Left);
                    Write(dc, to, track.Right, y, 11, Dim, TextAlignment.Right);
                }
            }
            var zones = MeterMath.Zones(g.Style.Warning.On ? g.Style.Warning.Limit : null, g.Style.Critical.On ? g.Style.Critical.Limit : null, g.Style.HigherIsWorse, low, high);
            _meterParts.Add(d =>
            {
                d.DrawRectangle(Track, null, track);
                foreach (var (from, to, level) in zones)
                    if (level != ZoneLevel.Normal && to > from) d.DrawRectangle(g.ZoneColour(level), null, new Rect(track.X + from * track.Width, track.Y, (to - from) * track.Width, track.Height));
                double middle = track.X + track.Width / 2;
                d.DrawLine(new Pen(Soft, 1.5) { DashStyle = DashStyles.Dash }, new Point(middle, track.Y - 3), new Point(middle, track.Bottom + 3));
                double volts = g.Shown();
                if (double.IsNaN(volts)) return;
                double x = track.X + At(volts) * track.Width, tip = track.Y + track.Height / 2 + 2, wing = Math.Min(6, track.Width / 10);
                var marker = new StreamGeometry();
                using (var path = marker.Open())
                {
                    path.BeginFigure(new Point(x, tip), true, true);
                    path.LineTo(new Point(x - wing, track.Y - Math.Min(7, wing + 1)), true, false);
                    path.LineTo(new Point(x + wing, track.Y - Math.Min(7, wing + 1)), true, false);
                }
                marker.Freeze();
                d.DrawGeometry(Brushes.White, new Pen(Track, 1), marker);
            });
        }

        /// <summary>A cable with a plug at each end, thicker and warmer the more goes through it, with dashes that run along it.</summary>
        private static void Cable(DrawingContext d, Gauge g, Rect r, double run)
        {
            double plug = Math.Clamp(r.Width * 0.08, 3, 22), middle = r.Y + r.Height / 2, level = g.Level;
            double thick = Math.Max(2, r.Height * 0.8 * (0.2 + 0.8 * level)), head = Math.Max(thick, r.Height);
            bool read = !double.IsNaN(g.Value);
            var wire = new Rect(r.X + plug, middle - thick / 2, Math.Max(0, r.Width - plug * 2), thick);
            Lit(d, read ? g.Look : BoxLook.Flat, read ? g.Colour : Track, wire);
            if (read && wire.Width > 4)
            {
                double width = Math.Max(1.5, thick * 0.12), dash = 4 / width, apart = Math.Max(6, 26 - level * 18) / width;
                d.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(0xD8, 0xFF, 0xFF, 0xFF)), width) { DashStyle = new DashStyle(new[] { dash, apart }, -run / width) },
                    new Point(wire.X, middle), new Point(wire.Right, middle));
            }
            foreach (double x in new[] { r.X, r.Right - plug }) d.DrawRoundedRectangle(Soft, null, new Rect(x, middle - head / 2, plug, head), 3, 3);
        }

        /// <summary>A clock signal: the higher the clock, the closer the waves.</summary>
        private static void Wave(DrawingContext d, Gauge g, Rect r, int most, double run)
        {
            if (r.Width < 6 || r.Height < 4) return;
            bool read = !double.IsNaN(g.Value);
            double long_ = r.Width / (1.5 + g.Level * most), thick = Math.Min(2.5, r.Height / 3), high = r.Height - thick, top = r.Y + thick / 2;
            var wave = new StreamGeometry();
            using (var path = wave.Open())
            {
                double x = r.X - run % long_ - long_;
                path.BeginFigure(new Point(x, top + high), false, false);
                for (; x < r.Right + long_; x += long_)
                {
                    path.LineTo(new Point(x, top), true, true);
                    path.LineTo(new Point(x + long_ / 2, top), true, true);
                    path.LineTo(new Point(x + long_ / 2, top + high), true, true);
                    path.LineTo(new Point(x + long_, top + high), true, true);
                }
            }
            wave.Freeze();
            d.PushClip(new RectangleGeometry(r));
            d.DrawGeometry(null, new Pen(read ? g.Colour : Track, thick) { LineJoin = PenLineJoin.Round }, wave);
            d.Pop();
        }

        private static readonly string[] LowNames = { "Now", "1% low", "0.1%" };

        /// <summary>The readings of the FPS and its slowest frames, as FPS or as the time each frame takes.</summary>
        private (double Value, Brush Colour, Brush Ink, string Text)[] Lows(TileDesign design)
        {
            Gauge Of(string id) => Overlay!.TileOf(id) is var tile && tile!.Trend is { } trend ? GaugeOf(tile, trend, id) : Reading();
            var rows = new[] { "fps", "fpsLow1", "fpsLow01" }.Select(Of).ToArray();
            if (design == TileDesign.FpsBars) return rows.Select(g => (g.Value, g.Colour, g.Ink, double.IsNaN(g.Value) ? "\u2014" : Number(g.Trend, g.Value))).ToArray();
            var frame = Of("frameTime");
            return new[] { frame.Value, LowFrameMs(rows[1].Value), LowFrameMs(rows[2].Value) }.Select(ms =>
            {
                var rule = BoxStyles.Classify(frame.Style, ms) switch { BoxLevel.Critical => frame.Style.Critical, BoxLevel.Warning => frame.Style.Warning, _ => null };
                return (ms, Cached(rule?.Color ?? frame.Style.Normal), rule == null ? Brushes.White : (Brush)Cached(rule.Color), double.IsNaN(ms) ? "\u2014" : Number(frame.Trend, ms));
            }).ToArray();
        }

        /// <summary>The length of the bars: the reading's scale, for the FPS widened to the largest of the three.</summary>
        private double LowTop(TileDesign design, (double Value, Brush, Brush, string)[] rows)
        {
            var trend = Overlay!.TileOf(design == TileDesign.FpsBars ? "fps" : "frameTime")!.Trend!;
            double top = trend.MeterHigh;
            if (design == TileDesign.FpsBars)
                foreach (var row in rows) if (row.Value > top) top = row.Value;
            return top > 0 ? top : 1;
        }

        private void LowBars(DrawingContext dc, TileDesign design, Rect area)
        {
            var rows = Lows(design);
            double top = LowTop(design, rows), each = area.Height / 3;
            double names = LowNames.Max(WidthOf) * 12 + 6, values = rows.Max(r => WidthOf(r.Text)) * 13 + 6;
            bool labelled = each >= 14 && area.Width >= names + values + 30;
            var bars = labelled ? new Rect(area.X + names, area.Y, area.Width - names - values, area.Height) : area;
            if (labelled)
                for (int i = 0; i < 3; i++)
                {
                    double y = area.Y + each * (i + 0.5);
                    Write(dc, LowNames[i], area.X, y, 12, Dim, TextAlignment.Left);
                    Write(dc, rows[i].Text, area.Right, y, 13, i == 0 ? rows[i].Ink : Soft, TextAlignment.Right);
                }
            double thick = Math.Max(2, each - (labelled ? 6 : 1.5));
            _meterParts.Add(d => ThreeBars(d, rows.Select(r => (r.Value / top, r.Colour)).ToArray(), bars, thick));
        }

        private static void ThreeBars(DrawingContext d, (double Share, Brush Colour)[] rows, Rect area, double thick)
        {
            double each = area.Height / rows.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                var bar = new Rect(area.X, area.Y + each * i + (each - thick) / 2, area.Width, thick);
                Lit(d, BoxLook.Flat, Track, bar, Math.Min(3, thick / 2));
                if (!(rows[i].Share > 0)) continue;
                if (i > 0) d.PushOpacity(0.75 - i * 0.15);
                Lit(d, BoxLook.Flat, rows[i].Colour, new Rect(bar.X, bar.Y, bar.Width * Math.Min(1, rows[i].Share), bar.Height), Math.Min(3, thick / 2));
                if (i > 0) d.Pop();
            }
        }

        /// <summary>The pictures above made small, for a tile without room for them.</summary>
        private void KindSign(DrawingContext dc, TileDesign design, Gauge g, Rect r)
        {
            switch (design)
            {
                case TileDesign.Blocks:      // six blocks, lit from the bottom left
                    _meterParts.Add(d =>
                    {
                        int lit = (int)Math.Round(g.Level * 6);
                        for (int i = 0; i < 6; i++)
                            Lit(d, BoxLook.Flat, i < lit ? g.Colour : Track, new Rect(r.X + i % 3 * r.Width / 3, r.Y + (1 - i / 3) * r.Height / 2, Math.Max(1, r.Width / 3 - 1), Math.Max(1, r.Height / 2 - 1)), 1);
                    });
                    break;
                case TileDesign.VoltGauge:
                    _meterParts.Add(d =>
                    {
                        var track = Centred(r, Math.Max(3, r.Height * 0.4));
                        ThinBar(d, g, track);
                        d.DrawRectangle(Brushes.White, null, new Rect(r.X + r.Width / 2 - 0.5, track.Y - 2, 1, track.Height + 4));
                    });
                    break;
                case TileDesign.Cable: _meterParts.Add(d => Cable(d, g, Centred(r, r.Height * 0.8), 0)); break;
                case TileDesign.SquareWave: _meterParts.Add(d => Wave(d, g, Centred(r, r.Height * 0.8), 2, 0)); break;
                default:
                    var rows = Lows(design);
                    double top = LowTop(design, rows);
                    _meterParts.Add(d => ThreeBars(d, rows.Select(row => (row.Value / top, row.Colour)).ToArray(), r, Math.Max(1.5, r.Height / 3 - 1)));
                    break;
            }
        }

        /// <summary>What the bars of the FPS and frame times depend on beside the reading of this tile.</summary>
        private string KindShowing(TileDesign design) =>
            design is TileDesign.FpsBars or TileDesign.FrameBars ? string.Join(";", Lows(design).Select(r => r.Text + r.Value)) : "";
    }
}
