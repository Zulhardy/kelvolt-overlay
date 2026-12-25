using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>
    /// One separate piece of a layout: where it is on the screen, whether it was put at the left or right side (a Grid piece stacks its tiles there) or at the
    /// top or bottom, both away from the corners, and how far the user stretched it out of proportion. Scale is the size of its text and tiles; 0 is the size
    /// the overlay has.
    /// </summary>
    public sealed record LayoutPiece(double Left, double Top, bool Stands = false, double StretchX = 1, double StretchY = 1, double Scale = 0, bool Lies = false);

    /// <summary>The rules for the pieces of a saved layout. Every reading has the number of its piece; a layout with one piece saves no places, it opens where the overlay is.
    /// A Freeform layout in one piece has one without a place, which says that its area is no more than its readings cover. Up to version 1.11 there could be room around them.</summary>
    public static class LayoutPieces
    {
        public const int Max = 4;
        private const double Farthest = 100000, LeastStretch = 0.25, MostStretch = 4, LeastScale = 0.5, MostScale = 20;

        /// <summary>
        /// Numbers the pieces 0, 1, 2... without gaps and gives each a place. Pieces past the fourth join the fourth. A switched-off reading whose piece is
        /// gone belongs to the first.
        /// </summary>
        public static (LayoutItem[] Items, LayoutItem[]? Off, LayoutPiece[]? Pieces) Repair(IReadOnlyList<LayoutItem> items, IReadOnlyList<LayoutItem>? off, IReadOnlyList<LayoutPiece?>? pieces)
        {
            var used = items.Select(i => Math.Max(0, i.Piece)).Distinct().OrderBy(p => p).ToList();
            int Number(int piece) => Math.Min(Max - 1, used.IndexOf(Math.Max(0, piece)));
            int count = Math.Min(Max, used.Count);
            return (items.Select(i => i with { Piece = Number(i.Piece) }).ToArray(),
                off?.Select(i => i with { Piece = Math.Max(0, Number(i.Piece)) }).ToArray(),
                count < 2 ? null : used.Take(count).Select(p => Clean(pieces != null && p < pieces.Count ? pieces[p] : null)).ToArray());
        }

        private static LayoutPiece Clean(LayoutPiece? p) => p == null ? new LayoutPiece(0, 0) : p with
        {
            Left = Place(p.Left), Top = Place(p.Top), StretchX = Stretch(p.StretchX), StretchY = Stretch(p.StretchY),
            Scale = double.IsFinite(p.Scale) && p.Scale > 0 ? Math.Clamp(p.Scale, LeastScale, MostScale) : 0,
        };

        private static double Place(double v) => double.IsFinite(v) ? Math.Clamp(v, -Farthest, Farthest) : 0;
        private static double Stretch(double v) => double.IsFinite(v) ? Math.Clamp(v, LeastStretch, MostStretch) : 1;
    }
}
