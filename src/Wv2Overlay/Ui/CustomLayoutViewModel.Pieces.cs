using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The separate pieces of a layout. They are numbered without gaps and every one has a reading, also if that is left out for now. The free places of all
    /// pieces share one area, each piece below the one before, so an older version of the app shows them as one layout.
    /// </summary>
    public sealed partial class CustomLayoutViewModel
    {
        private readonly List<LayoutPiece> _places = new();      // may be shorter than the number of pieces while there is one
        private int _activePiece;

        /// <summary>Where the overlay is on the screen: the place of the first piece when a second one is made.</summary>
        public Func<LayoutPiece>? OverlayPlace { get; set; }

        public int PieceCount => PiecesOf(AllTiles());

        private static int PiecesOf(IEnumerable<CustomItemViewModel> tiles) => tiles.Select(t => t.Piece).DefaultIfEmpty().Max() + 1;

        /// <summary>Every piece has its own window. The bar and the text still show the whole layout in one.</summary>
        public bool ShowsPieces => PieceCount > 1 && !_bar && !_textLine;

        public bool CanSplit => PieceCount < LayoutPieces.Max;

        /// <summary>The readings showing in a piece, in their order; none when all of them are left out for now.</summary>
        public IReadOnlyList<CustomItemViewModel> TilesOf(int piece) => Tiles.Where(t => t.Piece == piece).ToList();

        /// <summary>Where a piece is. With one piece that is its place at the time there were more; the overlay's own place counts then.</summary>
        public LayoutPiece PlaceOf(int piece) => piece >= 0 && piece < _places.Count ? _places[piece] : OverlayPlace?.Invoke() ?? new LayoutPiece(0, 0);

        /// <summary>A layout in one piece has no place of its own, so this does nothing for it.</summary>
        public void SetPlace(int piece, LayoutPiece place)
        {
            int count = PieceCount;
            if (count < 2 || piece < 0 || piece >= count || PlaceOf(piece) == place) return;
            bool clean = _baseline != null && !HasUnsavedChanges;
            _places[piece] = place;
            if (clean) Rebase();      // moving the overlay is not an edit
            Touched();
        }

        /// <summary>The piece last pointed at, where a new reading goes.</summary>
        public int ActivePiece { get => _activePiece; set => _activePiece = Math.Clamp(value, 0, PieceCount - 1); }

        /// <summary>Takes a reading out into a piece of its own and returns that piece's number; -1 when there are four already. One that is alone only moves.</summary>
        public int Split(string id, LayoutPiece place)
        {
            var all = AllTiles();
            var tile = Tiles.FirstOrDefault(t => t.Id == id);
            if (tile == null) return -1;
            int count = PiecesOf(all);
            if (all.Count(t => t.Piece == tile.Piece) == 1) { SetPlace(tile.Piece, place); return tile.Piece; }
            if (count >= LayoutPieces.Max) return -1;
            if (count == 1) { _places.Clear(); _places.Add(OverlayPlace?.Invoke() ?? new LayoutPiece(0, 0)); }
            tile.Piece = count;
            _places.Add(place);
            Arranged();
            Touched();
            return count;
        }

        /// <param name="at">Its position among the readings showing in the piece.</param>
        /// <param name="box">Where it was let go in Free, counted from the piece's top left corner; null for any place against the others.</param>
        public void Join(string id, int piece, int at, Rect? box = null)
        {
            var tile = Tiles.FirstOrDefault(t => t.Id == id);
            if (tile == null || piece < 0 || piece >= PieceCount) return;
            var others = TilesOf(piece).Where(t => t != tile).ToList();
            var corner = Bounds(others).TopLeft;
            tile.Piece = piece;
            if (others.Count > 0)
            {
                Tiles.Remove(tile);
                Tiles.Insert(at < others.Count ? Tiles.IndexOf(others[Math.Max(0, at)]) : Tiles.IndexOf(others[^1]) + 1, tile);
                if (IsFree && tile.Free is Rect own)
                {
                    var wanted = box is Rect b ? Rect.Offset(b, (Vector)corner) : new Rect(new Point(corner.X, Bounds(others).Bottom), own.Size);
                    tile.Free = PieceLayout.Against(wanted, FreeBoxes(AllTiles().Where(t => t.Piece == piece && t != tile)), _snap);
                }
            }
            Renumber();
            Arranged();
            Touched();
        }

        /// <summary>The part of the free area a piece covers.</summary>
        public Rect AreaOfPiece(int piece) => Bounds(TilesOf(piece));

        /// <summary>The design size of a piece's tiles, without a title bar or the space around them.</summary>
        public Size PieceSize(int piece)
        {
            var tiles = TilesOf(piece);
            if (tiles.Count == 0) return new Size();
            if (IsFree) return Bounds(tiles).Size;
            var spans = tiles.Select(t => t.Span).ToList();
            return new Size(ColumnsOf(piece) * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.Rows(ShapeOf(piece), spans) * (_roomy ? ShapeLayout.RoomyRow : ShapeLayout.CompactRow));
        }

        /// <summary>Grid columns a piece is laid out on. One of several Grid pieces is only as wide as its widest row; its rows break where they would in a full grid.</summary>
        public int ColumnsOf(int piece)
        {
            var spans = TilesOf(piece).Select(t => t.Span).ToList();
            var shape = ShapeOf(piece);
            int full = ShapeLayout.Columns(shape, spans);
            if (shape != LayoutShape.Grid || PieceCount < 2 || spans.Count == 0) return full;
            int widest = 0, row = 0;
            foreach (int span in spans)
            {
                row = row + span > full ? span : row + span;
                widest = Math.Max(widest, row);
            }
            return Math.Min(full, widest);
        }

        /// <summary>A Grid piece at the left or right side of the screen has its tiles one above the other.</summary>
        private LayoutShape ShapeOf(int piece) => _shape == LayoutShape.Grid && PieceCount > 1 && PlaceOf(piece).Stands ? LayoutShape.Column : _shape;

        private static List<Rect> FreeBoxes(IEnumerable<CustomItemViewModel> tiles) => tiles.Where(t => t.Free != null).Select(t => t.Box).ToList();

        private static Rect Bounds(IEnumerable<CustomItemViewModel> tiles)
        {
            var boxes = FreeBoxes(tiles);
            return boxes.Count == 0 ? new Rect() : boxes.Aggregate(Rect.Union);
        }

        /// <summary>After readings came or went: closes gaps in the numbers, and takes away the places of pieces that are gone.</summary>
        private void Renumber()
        {
            var all = AllTiles();
            var used = all.Select(t => t.Piece).Distinct().OrderBy(p => p).ToList();
            var (items, off, _) = LayoutPieces.Repair(all.Select(ToItem).ToList(), _barOff, _places);
            for (int i = 0; i < all.Count; i++) all[i].Piece = items[i].Piece;
            _barOff.Clear();
            _barOff.AddRange(off!);
            var kept = used.Where(p => p < _places.Count).Select(p => _places[p]).ToList();
            _places.Clear();
            _places.AddRange(kept);
            _activePiece = Math.Max(0, used.IndexOf(_activePiece));
        }

        /// <summary>In Free with more than one piece: makes every piece one shape and puts them below each other.</summary>
        private void Arranged()
        {
            if (!IsFree || !HasCanvas) return;
            var all = AllTiles();
            int count = PiecesOf(all);
            if (count < 2) { HugOne(all); return; }
            double top = 0, widest = 0;
            for (int p = 0; p < count; p++)
            {
                var tiles = all.Where(t => t.Piece == p && t.Free != null).ToList();
                if (tiles.Count == 0) continue;
                var boxes = PieceLayout.CloseUp(tiles.Select(t => t.Box).ToList());
                var bounds = boxes.Aggregate(Rect.Union);
                for (int i = 0; i < tiles.Count; i++) tiles[i].Free = Rect.Offset(boxes[i], -bounds.X, top - bounds.Y);
                top += bounds.Height;
                widest = Math.Max(widest, bounds.Width);
            }
            if (top > 0) _canvas = new Size(widest, top);
        }

        /// <summary>One piece keeps its area as it is, which only has to hold every tile.</summary>
        private void HugOne(List<CustomItemViewModel> all)
        {
            var bounds = Bounds(all);
            var shift = new Vector(Math.Max(0, -bounds.X), Math.Max(0, -bounds.Y));
            if (shift.Length > 0) foreach (var tile in all) if (tile.Free is Rect b) tile.Free = Rect.Offset(b, shift);
            _canvas = new Size(Math.Max(_canvas.Width, bounds.Right + shift.X), Math.Max(_canvas.Height, bounds.Bottom + shift.Y));
        }
    }
}
