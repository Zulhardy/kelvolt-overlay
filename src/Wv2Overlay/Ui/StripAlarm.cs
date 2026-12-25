using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The alarms of a bar or a text line, on a layer of their own: a block in the alarm's colour behind each value past its limit, which pulses as a tile does.
    /// Only this is drawn again on each step of a pulse, not the whole line.
    /// </summary>
    public sealed class StripAlarm : DrawingVisual
    {
        private const double Corner = 3;
        private readonly List<(string Id, int At, Rect Place, double Glow)> _lit = new();

        /// <summary>What was drawn last: the reading (and which pin), its block in the line's own units, and how bright it is.</summary>
        public IReadOnlyList<(string Id, int At, Rect Place, double Glow)> Lit => _lit;

        /// <summary>Starts again with nothing lit.</summary>
        public DrawingContext Begin()
        {
            _lit.Clear();
            return RenderOpen();
        }

        /// <summary>One block, with what stands on it; nothing for a tile whose alarm does not show.</summary>
        /// <param name="write">Draws the value again. It is given what turns a colour of the line into the one that reads on the block as bright as it is now.</param>
        public void Add(DrawingContext dc, string id, int at, TileViewModel tile, Rect area, double scale, Action<Func<Brush, Brush>> write)
        {
            if (tile.Glow <= 0 || tile.AlarmBrush is not { } colour) return;
            _lit.Add((id, at, new Rect(area.X * scale, area.Y * scale, area.Width * scale, area.Height * scale), tile.Glow));
            dc.PushOpacity(tile.Glow);
            dc.DrawRoundedRectangle(colour, null, area, Corner, Corner);
            dc.Pop();
            write(from => InkOn(colour, from, tile.Glow));
        }

        /// <summary>
        /// The colour of a text on a block of this brightness. It goes to white first, as the warning's own colour cannot be read on itself, and on a light colour
        /// to dark once the block is bright enough. The text never fades: halfway it would be gone.
        /// </summary>
        public static Brush InkOn(Brush block, Brush from, double glow) =>
            glow > 0.55 && BoxArt.TextOn(block) is var ink && ink != Brushes.White ? ink : ToWhite(from, glow);

        /// <summary>A colour on its way to white, which it is from a third of the glow on.</summary>
        public static Brush ToWhite(Brush from, double glow)
        {
            if (from is not SolidColorBrush { Color: var c }) return Brushes.White;
            double part = Math.Clamp(glow * 3, 0, 1);
            byte Mix(byte v) => (byte)Math.Round(v + (255 - v) * part);
            var brush = new SolidColorBrush(Color.FromRgb(Mix(c.R), Mix(c.G), Mix(c.B)));
            brush.Freeze();
            return brush;
        }
    }
}
