using System;
using System.Linq;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {

        /// <summary>The least size of a tile that lists the five checks.</summary>
        private const double ListFromWidth = 420, ListFromHeight = 46;

        /// <summary>The WireView's checks on a tile that arranges itself: all five in a wide one, else the word that sums them up and which one it is about.</summary>
        private void PaintChecks(DrawingContext dc, double w, double h)
        {
            var checks = Overlay!.Faults;
            double column = w / checks.Count, larger = Math.Clamp(h / 78, 1, 1.6);
            var (labels, size) = Alike(new[] { checks.Select(c => c.Label).ToArray() }, column - 8, 13 * larger);
            if (w < ListFromWidth || h < ListFromHeight || size < TileLayout.LeastText) { Words(dc, Reading(), PlainArea(w, h), below: true); return; }
            var (name, nameSize) = NameFor(Reading(), w - 24, 12.5 * larger);
            Write(dc, name, w / 2, h * 0.18, nameSize, Soft);
            for (int i = 0; i < checks.Count; i++)
            {
                double x = column * (i + 0.5);
                Write(dc, labels[i], x, h * 0.47, size, Brushes.White);
                Write(dc, checks[i].StateText, x, h * 0.79, Fit("LOGGED", column - 14, 16 * larger), checks[i].StateBrush);
            }
        }
    }
}
