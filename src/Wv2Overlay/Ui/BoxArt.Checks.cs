using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public sealed partial class BoxArt
    {
        /// <summary>The narrowest canvas with room for all five checks side by side.</summary>
        private const double FiveChecks = 480;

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
