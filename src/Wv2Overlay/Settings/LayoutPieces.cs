using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Settings
{
    /// <summary>What one overlay looks like: tiles in a shape, a bar or lines of text. FreeTiles: a bar or text whose tiles were in Free, which they go back to.</summary>
    public sealed record PieceFormat(LayoutShape Shape = LayoutShape.Grid, ShowAs ShowAs = ShowAs.Tiles, bool Roomy = true, bool FreeTiles = false)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsFree => Shape == LayoutShape.Free;

        /// <summary>Its tiles have places in Free, also while they show as something else.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool HasFreeTiles => IsFree || FreeTiles;

        /// <summary>This, with what an overlay has for itself.</summary>
        public PieceFormat With(OwnFormat? own)
        {
            var (shape, shows) = (own?.Shape ?? (HasFreeTiles ? LayoutShape.Free : Shape), own?.ShowAs ?? ShowAs);
            bool waits = shape == LayoutShape.Free && shows != ShowAs.Tiles;      // its tiles have free places, but it is a bar or text now
            return new PieceFormat(waits ? LayoutShape.Grid : shape, shows, own?.Roomy ?? Roomy, waits);
        }

        /// <summary>Only what goes together: a bar and text cannot be placed freely.</summary>
        public PieceFormat Clean()
        {
            var shape = Enum.IsDefined(Shape) ? Shape : LayoutShape.Grid;
            var shows = Enum.IsDefined(ShowAs) && shape != LayoutShape.Free ? ShowAs : ShowAs.Tiles;
            return new PieceFormat(shape, shows, Roomy, FreeTiles && shape == LayoutShape.Grid && shows != ShowAs.Tiles);
        }
    }

    /// <summary>What one overlay has for itself; null follows the global setting. A file from before there was one has all of Shape, ShowAs and Roomy for every overlay, and FreeTiles.</summary>
    public sealed record OwnFormat(LayoutShape? Shape = null, ShowAs? ShowAs = null, bool? Roomy = null, bool FreeTiles = false)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public OwnFormat? OrNull => this == new OwnFormat() ? null : this;

        public OwnFormat? Clean(PieceFormat usual)
        {
            var shape = Shape is { } s && Enum.IsDefined(s) ? (FreeTiles ? LayoutShape.Free : s) : (LayoutShape?)null;
            var shows = ShowAs is { } a && Enum.IsDefined(a) ? a : (ShowAs?)null;
            var roomy = Roomy;
            if (roomy != null && shape != null && shows != null)      // such a file: what is the same as the others is no choice of the user's
            {
                if (shape == (usual.HasFreeTiles ? LayoutShape.Free : usual.Shape)) shape = null;
                if (shows == usual.ShowAs) shows = null;
                if (roomy == usual.Roomy) roomy = null;
            }
            return new OwnFormat(shape, shows, roomy).OrNull;
        }
    }

    /// <summary>
    /// One separate piece of a layout: where it is on the screen, whether it was put at the left or right side (a Grid piece stacks its tiles there) or at the
    /// top or bottom, both away from the corners, and how far the user stretched it out of proportion. Scale is the size of its text and tiles; 0 is the size
    /// the overlay has. Format is what the piece has for itself; without, it looks as the layout says.
    /// Opacity is the piece's own for its background; without, it follows the setting for all overlays. Hidden: the user put it away, and it keeps its place and size.
    /// StaysGrid: the user kept the Grid at the side of the screen instead of a column.
    /// </summary>
    public sealed record LayoutPiece(double Left, double Top, bool Stands = false, double StretchX = 1, double StretchY = 1, double Scale = 0, bool Lies = false, OwnFormat? Format = null, double? Opacity = null, bool Hidden = false, bool StaysGrid = false)
    {
        /// <summary>A Grid here has its tiles one above the other.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool Stacks => Stands && !StaysGrid;
    }

    /// <summary>The rules for the pieces of a saved layout. Every reading has the number of its piece; a layout with one piece saves no places, it opens where the overlay is.
    /// A Freeform layout in one piece has one without a place, which says that its area is no more than its readings cover. Up to version 1.11 there could be room around them.</summary>
    public static class LayoutPieces
    {
        public const int Max = 4;
        private const double Farthest = 100000, LeastStretch = 0.25, MostStretch = 1000 /* only keeps nonsense out: a small overlay can be made as large as the screen */, LeastScale = 0.5, MostScale = 20;

        /// <summary>
        /// Numbers the pieces 0, 1, 2... without gaps and gives each a place. Pieces past the fourth join the fourth. A switched-off reading whose piece is
        /// gone belongs to the first.
        /// </summary>
        /// <param name="usual">What the layout says, for the pieces without a format of their own.</param>
        public static (LayoutItem[] Items, LayoutItem[]? Off, LayoutPiece[]? Pieces) Repair(IReadOnlyList<LayoutItem> items, IReadOnlyList<LayoutItem>? off, IReadOnlyList<LayoutPiece?>? pieces, PieceFormat? usual = null)
        {
            var used = items.Select(i => Math.Max(0, i.Piece)).Distinct().OrderBy(p => p).ToList();
            int Number(int piece) => Math.Min(Max - 1, used.IndexOf(Math.Max(0, piece)));
            int count = Math.Min(Max, used.Count);
            var places = count < 2 ? null : used.Take(count).Select(p => Clean(pieces != null && p < pieces.Count ? pieces[p] : null)).ToArray();
            if (places != null) places = places.Select(p => p with { Format = p.Format?.Clean(usual ?? new PieceFormat()) }).ToArray();
            if (places != null && places.All(p => p.Hidden)) places[0] = places[0] with { Hidden = false };      // one always stays on screen
            return (items.Select(i => i with { Piece = Number(i.Piece) }).ToArray(),
                off?.Select(i => i with { Piece = Math.Max(0, Number(i.Piece)) }).ToArray(),
                places);
        }

        public static LayoutPiece Clean(LayoutPiece? p) => p == null ? new LayoutPiece(0, 0) : p with
        {
            Left = Place(p.Left), Top = Place(p.Top), StretchX = Stretch(p.StretchX), StretchY = Stretch(p.StretchY),
            Scale = double.IsFinite(p.Scale) && p.Scale > 0 ? Math.Clamp(p.Scale, LeastScale, MostScale) : 0,
            Opacity = p.Opacity is double o && double.IsFinite(o) ? Math.Clamp(o, OverlaySettings.MinOpacity, 1) : null,
        };

        internal static double Place(double v) => double.IsFinite(v) ? Math.Clamp(v, -Farthest, Farthest) : 0;
        private static double Stretch(double v) => double.IsFinite(v) ? Math.Clamp(v, LeastStretch, MostStretch) : 1;
    }
}
