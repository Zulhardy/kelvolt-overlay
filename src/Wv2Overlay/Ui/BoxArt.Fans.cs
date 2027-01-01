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

        private const int Blades = 9;
        private static readonly Geometry FirstBlade = Blade(0), OtherBlades = RestOfTheBlades();

        /// <summary>How far each fan has turned, in whole turns, and when that was worked out.</summary>
        private double[] _turned = Array.Empty<double>();
        private TimeSpan? _turnedAt;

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
        public static double TurnsPerSecond(double rpm) => !(rpm > 0) ? 0 : 0.8 * Math.Pow(Math.Min(1, rpm / FullSpeedRpm), 0.7);

        private const double FullSpeedRpm = 3500;

        /// <summary>A fan known only in percent turns as a card's fan at that share of full speed.</summary>
        private double SpeedOf(Gauge fan) => Box?.Id == "wvFan" && fan.Unit == "%" ? fan.Value / 100 * FullSpeedRpm : fan.Value;

        /// <summary>Turns the fans on by the time since the last picture. After a longer gap they stay where they were: that is Graph motion switched off, or a hidden overlay.</summary>
        private void TurnFans(IReadOnlyList<Gauge> fans)
        {
            if (_turned.Length != fans.Count) _turned = fans.Select((_, i) => i * 0.04).ToArray();      // not all alike
            var now = Overlay!.Now();
            double seconds = _turnedAt is { } last ? (now - last).TotalSeconds : 0;
            _turnedAt = now;
            if (seconds <= 0 || seconds > 0.3) return;
            for (int i = 0; i < fans.Count; i++) _turned[i] = (_turned[i] + TurnsPerSecond(SpeedOf(fans[i])) * seconds) % 1;
        }

        private Gauge FastestFan() => GaugeOf(Box!.Tile!, Box.Tile!.Trend!, Box.Id);

        /// <summary>A gauge for each fan; the reading itself while the driver has not named any.</summary>
        private List<Gauge> FanGauges()
        {
            var fastest = FastestFan();
            if (Box!.Id != "gpuFan" || Overlay!.FanTrends.Count == 0) return new List<Gauge> { fastest };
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

        /// <summary>
        /// Every fan of the card, each with its speed, on a tile that arranges itself; the fastest alone where they do not all fit. The words are about the fastest.
        /// </summary>
        private void PaintSpinningFans(DrawingContext dc, double w, double h)
        {
            var fastest = FastestFan();
            var place = TileLayout.Place(w, h, Swapped);
            if (PictureFor(TileDesign.SpinningFan, fastest, w, h) is not { } at) { PaintSign(dc, TileDesign.SpinningFan, w, h); return; }
            Words(dc, fastest, at.Words);
            var fans = FanGauges();
            FanGroup group;
            bool onCard = Box!.Id == "gpuFan";      // the WireView's fan is not on a graphics card
            if (!onCard) group = FanGroup.Alone(at.Picture);
            else if (place.Shape == TileShape.Compact || TileLayout.Fans(fans.Count, place, h) is not { } onTile)
            {
                fans = new List<Gauge> { fastest };
                group = place.Shape == TileShape.Compact ? FanGroup.Alone(at.Picture) : TileLayout.Fans(1, place, h) ?? FanGroup.Alone(at.Picture);
            }
            else group = onTile;
            var (centres, radius) = (group.Centres, group.Radius);
            if (group.Card is { } card) Card(dc, card);
            if (fans.Count > 1)
                for (int i = 0; i < fans.Count; i++) Write(dc, Number(fans[i].Trend, fans[i].Value), centres[i].X, centres[i].Y + group.SpeedBelow, group.SpeedSize, fans[i].Ink);
            Glide(fans);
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
    }
}
