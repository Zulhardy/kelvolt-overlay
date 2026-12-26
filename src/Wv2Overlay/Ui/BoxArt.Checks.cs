using System;
using System.Linq;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {
        /// <summary>The narrowest canvas with room for all five checks side by side.</summary>
        private const double FiveChecks = 480;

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

        /// <summary>The WireView's checks: each with its name and state where there is room, else the one word that sums them up.</summary>
        private void Checks(DrawingContext dc, double width)
        {
            var tile = Box!.Tile!;
            if (width < FiveChecks)
            {
                bool named = tile.SubText.Length > 0;
                Text(dc, tile.PinLabel, width / 2, named ? 16 : 20, BoxText.Title, Soft, width - 8);
                if (named) Text(dc, tile.SubText, width / 2, 36, BoxText.Caption, Soft, width - 8);
                Text(dc, tile.ValueText, width / 2, 72, BoxText.Value, tile.Level == BoxLevel.Normal ? Overlay!.ChecksBrush : tile.Accent ?? Red, width - 8);
                return;
            }
            Text(dc, tile.PinLabel, width / 2, 18, BoxText.Title, Soft, width - 24);
            var checks = Overlay!.Faults;
            double each = width / checks.Count;
            for (int i = 0; i < checks.Count; i++)
            {
                double mid = (i + 0.5) * each;
                Text(dc, checks[i].Label, mid, 48, 15, Brushes.White, each - 12);
                Text(dc, checks[i].StateText, mid, 74, 20, checks[i].StateBrush, each - 12);
            }
        }
    }
}
