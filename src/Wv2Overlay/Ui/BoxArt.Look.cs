using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// Flat, Depth and Glow. Depth shades whatever is filled or stroked in a colour; Glow also lays a wider see-through copy under it.
    /// Plain brushes and shapes only: no blur effect, which would be far too slow on the processor.
    /// </summary>
    public sealed partial class BoxArt
    {
        private BoxLook Look => Overlay!.Look;

        private static readonly Dictionary<Color, Brush> Shades = new(), Halos = new();
        private static readonly Brush ShadedBox = Gradient(Color.FromRgb(0x2A, 0x4E, 0x63), Color.FromRgb(0x13, 0x28, 0x36));

        private static Brush Gradient(Color top, Color bottom)
        {
            var brush = new LinearGradientBrush(top, bottom, 90);
            brush.Freeze();
            return brush;
        }

        /// <summary>A flat colour as the style draws it: lighter at the top and darker at the bottom for Depth and Glow.</summary>
        private static Brush Shade(BoxLook look, Brush flat)
        {
            if (look == BoxLook.Flat || flat is not SolidColorBrush { Color: var c }) return flat;
            if (!Shades.TryGetValue(c, out var shaded))
            {
                Color Mix(double toWhite, double keep) => Color.FromArgb(c.A, (byte)((c.R + (255 - c.R) * toWhite) * keep),
                    (byte)((c.G + (255 - c.G) * toWhite) * keep), (byte)((c.B + (255 - c.B) * toWhite) * keep));
                Shades[c] = shaded = Gradient(Mix(0.3, 1), Mix(0, 0.72));
            }
            return shaded;
        }

        private static Brush Halo(Brush flat)
        {
            var c = flat is SolidColorBrush s ? s.Color : Colors.White;
            if (!Halos.TryGetValue(c, out var halo))
            {
                halo = new SolidColorBrush(Color.FromArgb(0x40, c.R, c.G, c.B));
                halo.Freeze();
                Halos[c] = halo;
            }
            return halo;
        }

        /// <summary>A filled shape in a reading's colour.</summary>
        private static void Lit(DrawingContext dc, BoxLook look, Brush brush, Rect r, double radius = 0)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            if (look == BoxLook.Glow) dc.DrawRoundedRectangle(Halo(brush), null, Rect.Inflate(r, 2.5, 2.5), radius + 2.5, radius + 2.5);
            dc.DrawRoundedRectangle(Shade(look, brush), null, r, radius, radius);
        }

        private static readonly Brush Rim = FaultViewModel.Frozen("#48FFFFFF");

        /// <summary>A fill that spans its box. A light around it would be clipped away, so Glow lights its edge from inside.</summary>
        private static void Flood(DrawingContext dc, BoxLook look, Brush brush, Rect r, bool edge = true)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            dc.DrawRectangle(Shade(look, brush), null, r);
            if (edge) Edge(dc, look, r);
        }

        private static void Edge(DrawingContext dc, BoxLook look, Rect r)
        {
            if (look == BoxLook.Glow && r.Width > 6 && r.Height > 6) dc.DrawRectangle(null, new Pen(Rim, 5), Rect.Inflate(r, -2.5, -2.5));
        }

        /// <summary>A line or arc in a reading's colour.</summary>
        private static void Stroke(DrawingContext dc, BoxLook look, Geometry shape, Pen pen, Brush? light = null)
        {
            if (look == BoxLook.Glow)
                dc.DrawGeometry(null, new Pen(Halo(light ?? pen.Brush), pen.Thickness * 2.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, shape);
            dc.DrawGeometry(null, pen, shape);
        }

        private static void Stroke(DrawingContext dc, BoxLook look, Brush brush, double thickness, Point from, Point to) =>
            Stroke(dc, look, new LineGeometry(from, to), new Pen(brush, thickness));

        /// <summary>One segment of a meter: shaded once the reading reaches it, plain and faint until then.</summary>
        private static void MeterCell(DrawingContext dc, Gauge g, int i, int count, Rect r, double radius = 0)
        {
            var brush = Segment(g, i, count);
            if (i < g.Level * count) Lit(dc, g.Look, brush, r, radius);
            else dc.DrawRoundedRectangle(brush, null, r, radius, radius);
        }
    }
}
