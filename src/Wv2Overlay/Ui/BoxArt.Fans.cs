using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {
        /// <summary>The narrowest canvas the Medium and Large fans are laid out for; a narrower box gets the same design, smaller.</summary>
        private const double NarrowestFans = 230;

        private const int Blades = 9;
        private static readonly Geometry FirstBlade = Blade(0), OtherBlades = RestOfTheBlades();

        /// <summary>How far each fan has turned, in whole turns, and when that was worked out.</summary>
        private double[] _turned = Array.Empty<double>();
        private TimeSpan? _turnedAt;

        /// <summary>True when the design has a part for each fan of a card with several.</summary>
        private bool FansApart => Box!.Id == "gpuFan" && Overlay!.FanTrends.Count > 1
            && Design is BoxDesign.MFill or BoxDesign.MVuWide or BoxDesign.LLevel or BoxDesign.LPeakHold;

        /// <summary>One blade of a fan with a radius of 50 around 0,0.</summary>
        private static Geometry Blade(int i)
        {
            var blade = Geometry.Parse("M0,-12 C10,-19 19,-29 17,-41 A44.5,44.5 0 0 0 -4,-44 C-2,-33 -5,-22 -9,-9 Z").Clone();
            blade.Transform = new RotateTransform(i * 360.0 / Blades);
            blade.Freeze();
            return blade;
        }

        private static Geometry RestOfTheBlades()
        {
            var group = new GeometryGroup { FillRule = FillRule.Nonzero };
            for (int i = 1; i < Blades; i++) group.Children.Add(Blade(i));
            group.Freeze();
            return group;
        }

        /// <summary>
        /// Turns a second to draw for a fan speed. Real fans turn 20 to 60 times a second, which would only flicker at the 16 pictures a second the overlay
        /// draws; at this pace a blade never moves half way to the next one between two pictures, so the fan cannot seem to run backwards.
        /// </summary>
        public static double TurnsPerSecond(double rpm) => !(rpm > 0) ? 0 : 0.8 * Math.Pow(Math.Min(1, rpm / 3500), 0.7);

        /// <summary>Turns the fans on by the time since the last picture. After a longer gap they stay where they were: that is Graph motion switched off, or a hidden overlay.</summary>
        private void TurnFans(IReadOnlyList<Gauge> fans)
        {
            if (_turned.Length != fans.Count) _turned = fans.Select((_, i) => i * 0.04).ToArray();      // not all alike
            var now = Overlay!.Now();
            double seconds = _turnedAt is { } last ? (now - last).TotalSeconds : 0;
            _turnedAt = now;
            if (seconds <= 0 || seconds > 0.3) return;
            for (int i = 0; i < fans.Count; i++) _turned[i] = (_turned[i] + TurnsPerSecond(fans[i].Value) * seconds) % 1;
        }

        private Gauge FastestFan() => GaugeOf(Box!.Tile!, Box.Tile!.Trend!, Box.Id);

        /// <summary>A gauge for each fan; the reading itself while the driver has not named any.</summary>
        private List<Gauge> FanGauges()
        {
            var fastest = FastestFan();
            if (Overlay!.FanTrends.Count == 0) return new List<Gauge> { fastest };
            string word = Overlay.Custom.IsRenamed(Box!.Id) ? fastest.Name : "Fan";
            return Overlay.FanTrends.Select((trend, i) => new Gauge
            {
                Name = $"{word} {i + 1}",
                Value = trend.Value,
                ValueText = WithUnit(trend, trend.Value),
                Low = fastest.Low,
                High = fastest.High,
                Style = fastest.Style,
                Trend = trend,
                Look = Look,
            }).ToList();
        }

        private void AimFans(List<Gauge> fans)
        {
            Aim(fans.Select(f => f.Value).ToArray());
            for (int i = 0; i < fans.Count; i++) { int at = i; fans[i].Shown = () => _glide!.At(at, Step); }
        }

        /// <summary>Where the fans of a design stand, and how big they are.</summary>
        private static (Point[] Centres, double Radius) FanPlaces(BoxDesign design, int count, double w)
        {
            if (design == BoxDesign.SFan) return (new[] { new Point(w * 0.27, 68) }, Math.Min(31, w * 0.23));
            double left = design == BoxDesign.MFan ? 92 : 20, room = design == BoxDesign.MFan ? w - left - 4 : Math.Min(count * 88, w * 0.52), step = room / count;
            double radius = design == BoxDesign.MFan ? Math.Min(34, step / 2 - 1.5) : Math.Min(32, step / 2 - 4);
            return (Enumerable.Range(0, count).Select(i => new Point(left + (i + 0.5) * step, design == BoxDesign.MFan ? 41 : 42)).ToArray(), radius);
        }

        /// <summary>The spinning fans: the fastest in a Small box, all of them in a Medium one, and the card with its fans in a Large one.</summary>
        private void PaintFans(double width)
        {
            var (design, fastest, fans) = (Design, FastestFan(), FanGauges());
            if (design == BoxDesign.SFan) fans = new List<Gauge> { fastest };
            AimFans(fans);
            double narrowest = design == BoxDesign.SFan ? Narrowest : design == BoxDesign.LFan ? NarrowestLarge : NarrowestFans;
            double shrink = Math.Min(1, width / narrowest), w = Math.Max(width, narrowest);
            var (centres, radius) = FanPlaces(design, fans.Count, w);
            void Fitted(DrawingContext dc, Action draw)
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, CanvasHeight), Corner, Corner));
                dc.PushTransform(new TranslateTransform(0, CanvasHeight * (1 - shrink) / 2));
                dc.PushTransform(new ScaleTransform(shrink, shrink));
                draw();
                dc.Pop(); dc.Pop(); dc.Pop();
            }
            _meterParts.Add(dc => Fitted(dc, () =>
            {
                if (design == BoxDesign.LFan) Card(dc, centres, radius);
                for (int i = 0; i < fans.Count; i++) FanRing(dc, fans[i], centres[i], radius);
                FanWords(dc, design, fastest, fans, centres, w);
            }));
            _movingParts.Add(dc => Fitted(dc, () =>
            {
                TurnFans(fans);
                for (int i = 0; i < fans.Count; i++) FanBlades(dc, fans[i], centres[i], radius, _turned[i]);
            }));
        }

        /// <summary>
        /// Every fan of the card, each with its speed, on a tile that arranges itself; the fastest alone where they do not all fit. The words are about the fastest.
        /// </summary>
        private void PaintSpinningFans(DrawingContext dc, double w, double h)
        {
            var fastest = FastestFan();
            var place = TileLayout.Place(w, h, Swapped);
            if (PictureFor(TileDesign.SpinningFan, fastest, w, h) is not { } at) { Words(dc, fastest, PlainArea(w, h)); return; }
            Words(dc, fastest, at.Words);
            var fans = FanGauges();
            if (place.Shape == TileShape.Compact || TileLayout.Fans(fans.Count, place, h) is not { } group)
            {
                fans = new List<Gauge> { fastest };
                group = place.Shape == TileShape.Compact ? FanGroup.Alone(at.Picture) : TileLayout.Fans(1, place, h) ?? FanGroup.Alone(at.Picture);
            }
            var (centres, radius) = (group.Centres, group.Radius);
            if (group.Card is { } card) Card(dc, card);
            if (fans.Count > 1)
                for (int i = 0; i < fans.Count; i++) Write(dc, Number(fans[i].Trend, fans[i].Value), centres[i].X, centres[i].Y + group.SpeedBelow, group.SpeedSize, fans[i].Ink);
            AimFans(fans);
            _meterParts.Add(d => { for (int i = 0; i < fans.Count; i++) FanRing(d, fans[i], centres[i], radius); });
            _movingParts.Add(d =>
            {
                TurnFans(fans);
                for (int i = 0; i < fans.Count; i++) FanBlades(d, fans[i], centres[i], radius, _turned[i]);
            });
        }

        /// <summary>The graphics card the fans sit on: its bracket, its contacts and the shroud.</summary>
        private static void Card(DrawingContext dc, Rect body)
        {
            dc.DrawRoundedRectangle(Bracket, null, new Rect(body.X - 7, body.Y + 2, 5, body.Height + 3), 1, 1);
            dc.DrawRectangle(Contacts, null, new Rect(body.X + body.Width * 0.12, body.Bottom - 1, Math.Min(body.Width * 0.55, 110), 6));
            dc.DrawRoundedRectangle(Shroud, ShroudEdge, body, 7, 7);
        }

        /// <summary>The dark well a fan sits in, with a ring round it that fills with the speed.</summary>
        private static void FanRing(DrawingContext dc, Gauge fan, Point centre, double radius)
        {
            double thickness = radius * 0.1, ring = radius - thickness / 2;
            dc.DrawEllipse(Track, null, centre, ring, ring);
            foreach (var (from, to, level) in fan.Zones)
                Arc(dc, centre, ring, from * 359.9, to * 359.9, level == ZoneLevel.Normal ? GridBrush : fan.Faint(level), thickness);
            Arc(dc, centre, ring, 0, fan.Level * 359.9, fan.Colour, thickness, fan.Look);
        }

        private static void FanBlades(DrawingContext dc, Gauge fan, Point centre, double radius, double turned)
        {
            double scale = radius / 54;
            dc.PushTransform(new TranslateTransform(centre.X, centre.Y));
            dc.PushTransform(new ScaleTransform(scale, scale));
            dc.PushTransform(new RotateTransform(turned * 360));
            dc.DrawGeometry(fan.Colour, null, FirstBlade);      // one brighter blade shows the turning
            dc.PushOpacity(0.72);
            dc.DrawGeometry(fan.Colour, null, OtherBlades);
            dc.Pop();
            dc.DrawEllipse(BoxBrush, new Pen(fan.Colour, 2.5), new Point(), 13, 13);
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        private static readonly Brush Bracket = FaultViewModel.Frozen("#5C7185"), Shroud = FaultViewModel.Frozen("#16293A"), Contacts = FaultViewModel.Frozen("#C9A24B");
        private static readonly Pen ShroudEdge = Fixed(new Pen(FaultViewModel.Frozen("#4C6579"), 1.5));

        /// <summary>The graphics card the fans sit on.</summary>
        private static void Card(DrawingContext dc, Point[] centres, double radius)
        {
            var body = new Rect(new Point(14, 5), new Point(centres[^1].X + radius + 7, 94));
            dc.DrawRectangle(Contacts, null, new Rect(body.X + body.Width * 0.12, body.Bottom, Math.Min(92, body.Width * 0.6), 6));
            dc.DrawRectangle(Bracket, null, new Rect(8, 8, 6, 88));
            dc.DrawRoundedRectangle(Shroud, ShroudEdge, body, 7, 7);
        }

        private void FanWords(DrawingContext dc, BoxDesign design, Gauge fastest, List<Gauge> fans, Point[] centres, double w)
        {
            var history = fastest.Trend.History;
            string Bare(Gauge g) => Number(g.Trend, g.Value);
            if (design == BoxDesign.SFan)
            {
                double x = w * 0.73;
                bool named = fastest.Caption.Length > 0;
                Text(dc, fastest.Name, w / 2, named ? 12 : 15, BoxText.Title, Brushes.White, w - 8);
                if (named) Text(dc, fastest.Caption, w / 2, 27, BoxText.Caption, Soft, w - 8);
                Text(dc, Bare(fastest), x, 63, BoxText.Value, fastest.Ink, w * 0.44);
                Text(dc, fastest.Trend.Unit, x, 84, 12, Soft, w * 0.44);
                return;
            }
            for (int i = 0; i < fans.Count; i++) Text(dc, Bare(fans[i]), centres[i].X, design == BoxDesign.MFan ? 90 : 84, design == BoxDesign.MFan ? 16 : 14, fans[i].Ink, 60);
            if (design == BoxDesign.MFan)
            {
                LargeHead(dc, fastest, 82);
                Text(dc, "HIGHEST", 8, 45, 9.5, Dim, 82, leftAligned: true);
                Text(dc, Write(fastest, history.Max), 8, 58, 13, Brushes.White, 82, leftAligned: true);
                Text(dc, "LOWEST", 8, 77, 9.5, Dim, 82, leftAligned: true);
                Text(dc, Write(fastest, history.Min), 8, 90, 13, Brushes.White, 82, leftAligned: true);
                return;
            }
            double left = centres[^1].X + 32 + 7 + 18, right = w - 98;
            Text(dc, fastest.Name, left, 14, 15, Brushes.White, right - left, leftAligned: true);
            if (fastest.Caption.Length > 0) Text(dc, fastest.Caption, left, 29, 11, Soft, right - left, leftAligned: true);
            Text(dc, fastest.ValueText, left, 68, 35, fastest.Ink, right - left, leftAligned: true);
            Text(dc, "HIGHEST", w - 10, 20, 10, Dim, 88, rightAligned: true);
            Text(dc, Write(fastest, history.Max), w - 10, 36, 16, Brushes.White, 88, rightAligned: true);
            Text(dc, "LOWEST", w - 10, 62, 10, Dim, 88, rightAligned: true);
            Text(dc, Write(fastest, history.Min), w - 10, 78, 16, Brushes.White, 88, rightAligned: true);
        }

        private Rect[] FanTileAreas(double width)
        {
            int count = Overlay!.FanTrends.Count;
            double gap = Math.Min(6, width / 50), tile = (width - (count - 1) * gap) / count;
            return Enumerable.Range(0, count).Select(i => new Rect(i * (tile + gap), 0, tile, CanvasHeight)).ToArray();
        }

        /// <summary>A fill, a row of bars or a level for each fan of a card with several. On a card with one, these designs are the same as for any other reading.</summary>
        private void PaintEachFan(double width)
        {
            var (design, fastest, fans) = (Design, FastestFan(), FanGauges());
            AimFans(fans);
            if (design == BoxDesign.MFill)
            {
                var areas = FanTileAreas(width);
                _meterParts.Add(dc =>
                {
                    for (int i = 0; i < fans.Count; i++)
                    {
                        dc.PushClip(new RectangleGeometry(areas[i], Corner, Corner));
                        dc.PushTransform(new TranslateTransform(areas[i].X, 0));
                        Small(dc, fans[i], BoxDesign.SFill, areas[i].Width, CanvasHeight);
                        dc.Pop(); dc.Pop();
                    }
                });
                return;
            }
            bool medium = design == BoxDesign.MVuWide;
            double narrowest = medium ? NarrowestFans : NarrowestLarge, shrink = Math.Min(1, width / narrowest), w = Math.Max(width, narrowest);
            _meterParts.Add(dc =>
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, CanvasHeight), Corner, Corner));
                dc.PushTransform(new TranslateTransform(0, CanvasHeight * (1 - shrink) / 2));
                dc.PushTransform(new ScaleTransform(shrink, shrink));
                double top = 38;
                if (medium)
                {
                    Text(dc, fastest.Name, 8, 16, 15, Brushes.White, w * 0.4, leftAligned: true);
                    Text(dc, fastest.Caption, 8 + Math.Min(w * 0.4, fastest.Name.Length * 8.6) + 10, 17, 11, Soft, w * 0.3, leftAligned: true);
                    top = 32;
                }
                else LargeHead(dc, fastest);
                Text(dc, fastest.Trend.Unit, w - 8, medium ? 17 : 14, 11, Soft, rightAligned: true);
                double row = (100 - top) / fans.Count, tall = Math.Min(28, row - 4), x = medium ? 22 : 50, wide = w - x - 58;
                for (int i = 0; i < fans.Count; i++)
                {
                    double y = top + i * row + (row - tall) / 2, middle = y + tall / 2;
                    var bar = new Rect(x, y, wide, tall);
                    Text(dc, medium ? $"{i + 1}" : fans[i].Name, 8, middle, Math.Min(12, row), Soft, x - 10, leftAligned: true);
                    if (medium) Segments(dc, fans[i], bar, 30);
                    else if (design == BoxDesign.LLevel) Bar(dc, fans[i], bar);
                    else Held(dc, fans[i], bar, 56, fans[i].Trend.History.Max > 0 ? fans[i].Trend.History.Max : double.NaN);
                    Text(dc, Number(fans[i].Trend, fans[i].Value), w - 8, middle, Math.Min(16, row), fans[i].Ink, 48, rightAligned: true);
                }
                dc.Pop(); dc.Pop(); dc.Pop();
            });
        }
    }
}
