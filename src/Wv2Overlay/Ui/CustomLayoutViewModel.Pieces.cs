using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The separate pieces of a layout. They are numbered without gaps and every one has a reading, also if that is left out for now. In the file the free places
    /// of all pieces share one area, each piece below the one before, so an older version of the app shows them as one layout.
    /// </summary>
    public sealed partial class CustomLayoutViewModel
    {
        /// <summary>Where a piece is, and which place in the piece that is the corner of: null until that is known.</summary>
        private readonly record struct Spot(LayoutPiece Place, Point? Corner);

        private readonly List<Spot> _spots = new();      // may be shorter than the number of pieces while there is one
        private int _activePiece;

        /// <summary>Where the overlay is on the screen: the place of the first piece when a second one is made.</summary>
        public Func<LayoutPiece>? OverlayPlace { get; set; }

        public int PieceCount => PiecesOf(AllTiles());

        private static int PiecesOf(IEnumerable<CustomItemViewModel> tiles) => tiles.Select(t => t.Piece).DefaultIfEmpty().Max() + 1;

        /// <summary>Every piece has its own window, also the only one in Free: its panel follows the readings and has no place for a top row. As a bar or as text every piece is one of its own.</summary>
        public bool ShowsPieces => PieceCount > 1 || Usual.IsFree;

        public bool CanSplit => PieceCount < LayoutPieces.Max;

        /// <summary>The readings showing in a piece, in their order; none when all of them are left out for now.</summary>
        public IReadOnlyList<CustomItemViewModel> TilesOf(int piece) => Tiles.Where(t => t.Piece == piece).ToList();

        /// <summary>Where a piece is. With one piece that is its place at the time there were more; the overlay's own place counts then.</summary>
        public LayoutPiece PlaceOf(int piece) => piece >= 0 && piece < _spots.Count ? _spots[piece].Place : OverlayPlace?.Invoke() ?? new LayoutPiece(0, 0);

        internal bool HasPlace(int piece) => piece < _spots.Count;

        /// <summary>A layout in one piece has no place of its own, so this does nothing for it; in Free the place is kept for as long as it shows.</summary>
        /// <param name="byUser">False when a bar or text only had to fit there: its tiles go back to where they were.</param>
        public void SetPlace(int piece, LayoutPiece place, bool byUser = true)
        {
            int count = PieceCount;
            if ((count < 2 && !Usual.IsFree) || piece < 0 || piece >= count || (HasPlace(piece) && PlaceOf(piece) == place)) return;
            if (byUser && piece < _tileSpots.Count) _tileSpots[piece] = null;
            bool clean = _baseline != null && !HasUnsavedChanges;
            var spot = new Spot(place, FormatOf(piece).IsFree && TilesOf(piece).Count > 0 ? AreaOfPiece(piece).TopLeft : null);
            bool grid = ShowsGrid(piece);
            if (HasPlace(piece)) _spots[piece] = spot; else _spots.Add(spot);
            if (grid && !ShowsGrid(piece)) KeepGrid(piece);
            if (count == 1 && Home != null) Home = place;
            Place();      // a Grid that comes back is part of the move
            if (clean) Rebase();      // moving the overlay is not an edit
            Touched();
        }

        /// <summary>Where a layout in one piece belongs, so it goes there when it is picked; null for one that opens where the overlay is.</summary>
        public LayoutPiece? Home { get; private set; }

        public void SetHome(LayoutPiece place)
        {
            if (PieceCount > 1 || Home == place) return;
            bool clean = _baseline != null && !HasUnsavedChanges;
            Home = place;
            if (clean) Rebase();      // as for a piece
            Touched();
        }

        // ---- How see-through each overlay is ---------------------------------------------------------------

        private readonly List<double?> _opacities = new();      // one for each piece; empty while there is one, which has only the setting for all

        /// <summary>The background opacity a piece has for itself; null while it follows the setting for all overlays, as the only piece always does.</summary>
        public double? OwnOpacityOf(int piece) => piece >= 0 && piece < _opacities.Count ? _opacities[piece] : null;

        public bool AnyOwnOpacity => _opacities.Any(o => o != null);

        /// <param name="opacity">Null follows the setting for all overlays again.</param>
        public void SetOwnOpacity(int piece, double? opacity)
        {
            int count = PieceCount;
            if (count < 2 || piece < 0 || piece >= count) return;
            while (_opacities.Count < count) _opacities.Add(null);
            _opacities[piece] = opacity is double o ? Math.Clamp(o, OverlaySettings.MinOpacity, 1) : null;
            Touched();
        }

        /// <summary>Every overlay with an opacity of its own moves by this much.</summary>
        public void ShiftOwnOpacities(double by)
        {
            for (int p = 0; p < _opacities.Count; p++) if (_opacities[p] is double o) SetOwnOpacity(p, Math.Round(o + by, 2));
        }

        /// <summary>Every overlay follows the setting for all of them again.</summary>
        public void ClearOwnOpacities()
        {
            if (!AnyOwnOpacity) return;
            for (int i = 0; i < _opacities.Count; i++) _opacities[i] = null;
            Touched();
        }

        // ---- Hidden overlays -------------------------------------------------------------------------------

        private readonly List<bool> _put = new();      // whether each piece is put away; may be shorter than the number of pieces

        /// <summary>The user hid this piece. It keeps its number, place and size; the only piece is never hidden.</summary>
        public bool IsHidden(int piece) => piece >= 0 && piece < _put.Count && _put[piece] && PieceCount > 1;

        public int HiddenCount => Enumerable.Range(0, PieceCount).Count(IsHidden);

        /// <summary>One of several, with another one left on the screen.</summary>
        public bool CanHide(int piece)
        {
            int count = PieceCount;
            return count > 1 && piece >= 0 && piece < count && !IsHidden(piece) && Enumerable.Range(0, count).Any(p => p != piece && !IsHidden(p) && TilesOf(p).Count > 0);
        }

        /// <summary>A hidden one can always go: another is on the screen.</summary>
        public bool CanRemove(int piece) => IsHidden(piece) || CanHide(piece);

        public void SetHidden(int piece, bool hidden)
        {
            if (hidden ? !CanHide(piece) : !IsHidden(piece)) return;
            while (_put.Count < PieceCount) _put.Add(false);
            _put[piece] = hidden;
            if (hidden) LeaveHidden();
            Touched();
        }

        /// <summary>New readings and the menu's choices go to a piece that can be seen.</summary>
        private void LeaveHidden()
        {
            int seen = Enumerable.Range(0, PieceCount).FirstOrDefault(p => !IsHidden(p));
            if (IsHidden(_activePiece)) _activePiece = seen;
            if (_newPiece is { } picked && IsHidden(picked)) NewPiece = seen;
        }

        /// <summary>Takes a piece out of the layout, with all its readings. The others stay where they are, and their numbers close up.</summary>
        public void RemovePiece(int piece)
        {
            if (!CanRemove(piece)) return;
            foreach (var id in AllTiles().Where(t => t.Piece == piece).Select(t => t.Id).ToList()) TakeOut(id);
            _barOff.RemoveAll(i => i.Piece == piece);
            Renumber();
            LeaveHidden();
            Arranged();
            HideOrShowTiles();
            Touched();
        }

        /// <summary>The readings of a piece, also those left out for now.</summary>
        public IReadOnlyList<string> ReadingsOf(int piece) => AllTiles().Where(t => t.Piece == piece).Select(t => t.Id).ToList();

        /// <summary>The piece a reading is in, also while it is left out for now; -1 for one that is off.</summary>
        public int PieceOf(string id) => AllTiles().FirstOrDefault(t => t.Id == id)?.Piece ?? -1;

        /// <summary>The piece last pointed at, where a new reading goes.</summary>
        public int ActivePiece { get => _activePiece; set => _activePiece = Math.Clamp(value, 0, PieceCount - 1); }

        /// <summary>Takes a reading out into a piece of its own and returns that piece's number; -1 when there are four already. One that is alone only moves.</summary>
        public int Split(string id, LayoutPiece place)
        {
            var tile = Tiles.FirstOrDefault(t => t.Id == id);
            if (tile == null) return -1;
            return Split(new[] { tile }, place);
        }

        /// <summary>Another piece can be started: there is room for one, and a piece it can look like.</summary>
        public bool CanAddPiece => CanSplit && AllTiles().Any();

        /// <summary>
        /// Starts a piece with one reading, which is switched on for it or comes from the piece it is in. Returns its number; -1 when it cannot be. The only reading
        /// of a piece brings that piece along, as it would be left empty.
        /// </summary>
        /// <param name="like">The piece it looks like.</param>
        public int StartPiece(string id, LayoutPiece place, int like)
        {
            if (!CanAddPiece || ComponentCatalog.Find(id) is not { } info) return -1;
            like = Math.Clamp(like, 0, PieceCount - 1);
            var tile = AllTiles().FirstOrDefault(t => t.Id == id);
            if (tile != null && IsAll(new[] { tile }))
            {
                if (PieceCount < 2) return -1;
                SetHidden(tile.Piece, false);
                SetOwnOpacity(tile.Piece, OwnOpacityOf(like));
                SetOwn(tile.Piece, OwnOf(like));
                SetPlace(tile.Piece, place);
                return tile.Piece;
            }
            bool on = tile == null, free = tile != null && FormatOf(tile.Piece).HasFreeTiles;
            if (tile == null) { Tiles.Add(tile = NewReading(info, like)); Forget(BarOrder.GroupOf(id)); }
            int made = TakeApart(new[] { tile }, place, like);
            if (!free || !FormatOf(made).HasFreeTiles) tile.Free = null;      // its place was among other tiles
            Arranged();
            if (on) HideOrShowTiles();
            Touched();
            return made;
        }

        /// <summary>The same for a whole group of a bar or text, also what is left out of it for now.</summary>
        public int SplitGroup(int piece, string group, LayoutPiece place) => Split(GroupOf(piece, group), place);

        /// <summary>Puts a whole group into another piece, after what is there. A piece that loses its last reading goes away.</summary>
        /// <param name="corner">In Free: where its corner is among the boxes of the other.</param>
        public void JoinGroup(int piece, string group, int into, Point? corner = null)
        {
            var tiles = GroupOf(piece, group);
            if (tiles.Count == 0 || piece == into || into < 0 || into >= PieceCount) return;
            Combine(IsAll(tiles) ? piece : TakeApart(tiles, PlaceOf(piece)), into, corner);
        }

        /// <summary>Nothing else is in the piece.</summary>
        public bool IsAlone(int piece, string group) => IsAll(GroupOf(piece, group));

        private IReadOnlyList<CustomItemViewModel> GroupOf(int piece, string group) => AllTiles().Where(t => t.Piece == piece && BarOrder.GroupOf(t.Id) == group).ToList();
        private bool IsAll(IReadOnlyList<CustomItemViewModel> tiles) => tiles.Count > 0 && AllTiles().Count(t => t.Piece == tiles[0].Piece) == tiles.Count;

        private int Split(IReadOnlyList<CustomItemViewModel> tiles, LayoutPiece place)
        {
            if (tiles.Count == 0) return -1;
            if (IsAll(tiles)) { SetPlace(tiles[0].Piece, place); return tiles[0].Piece; }
            if (!CanSplit) return -1;
            int made = TakeApart(tiles, place);
            Arranged();
            Touched();
            return made;
        }

        /// <summary>Gives some readings of a piece the next number.</summary>
        /// <param name="like">The piece the new one looks like; left out, the one they come from.</param>
        private int TakeApart(IReadOnlyList<CustomItemViewModel> tiles, LayoutPiece place, int? like = null)
        {
            int count = PieceCount, from = like ?? tiles[0].Piece;
            if (count == 1 && !(Usual.IsFree && HasPlace(0)))
            {
                _spots.Clear();
                _spots.Add(new Spot(OverlayPlace?.Invoke() ?? new LayoutPiece(0, 0), Usual.IsFree ? AreaOfPiece(0).TopLeft : null));
            }
            if (_own.Count > 0) { while (_own.Count < count) _own.Add(new OwnFormat()); _own.Add(OwnOf(from)); }      // it starts like the one it comes from
            var opacity = OwnOpacityOf(from);
            while (_opacities.Count < count) _opacities.Add(null);
            _opacities.Add(opacity);
            while (_put.Count < count) _put.Add(false);
            _put.Add(false);      // taken out of a hidden one, it is there to be seen
            bool lines = tiles.Any(t => t.Line != tiles[0].Line);      // a group keeps the lines the user gave it
            foreach (var tile in tiles) (tile.Piece, tile.Row, tile.Line, tile.Cell) = (count, lines ? 0 : null, lines ? tile.Line : 0, null);
            _spots.Add(new Spot(place, null));
            if (_tileSpots.Count > 0) _tileSpots.Add(null);
            return count;
        }

        /// <param name="at">Its position among the readings showing in the piece.</param>
        /// <param name="box">Where it is let go in Free, among the boxes of the piece, which make way for it; null for any place against the others.</param>
        public void Join(string id, int piece, int at, Rect? box = null)
        {
            var tile = Tiles.FirstOrDefault(t => t.Id == id);
            if (tile == null || piece < 0 || piece >= PieceCount) return;
            var others = TilesOf(piece).Where(t => t != tile).ToList();
            bool free = FormatOf(piece).IsFree;
            bool stays = free && box != null && tile.Piece == piece;      // the order does not show there
            if (free && !FormatOf(tile.Piece).IsFree) tile.Free = new Rect(SizeInFree(id, piece));
            else if (AnyOwnFormat && !free && tile.Piece != piece) tile.Free = null;      // its place was among other tiles
            if (tile.Piece != piece) (tile.Row, tile.Line) = (null, 0);      // it goes to the end there
            bool grid = ShowsGrid(piece);
            if (grid && at < others.Count) foreach (var t in AllTiles().Where(t => t.Piece == piece)) t.Cell = null;      // the order is what counts there
            if (grid || tile.Piece != piece) tile.Cell = null;      // else only the order changes, and the Grid is remembered
            tile.Piece = piece;
            if (others.Count > 0)
            {
                if (!stays)
                {
                    Tiles.Remove(tile);
                    Tiles.Insert(at < others.Count ? Tiles.IndexOf(others[Math.Max(0, at)]) : Tiles.IndexOf(others[^1]) + 1, tile);
                }
                if (free && tile.Free is Rect own)
                {
                    var around = Bounds(others);
                    var places = MakeWay(id, piece, box ?? new Rect(new Point(around.X, around.Bottom), own.Size));
                    foreach (var t in AllTiles()) if (places.TryGetValue(t.Id, out var place)) t.Free = place;
                }
            }
            Renumber();
            Arranged(tile);
            Touched();
        }

        /// <summary>It is a Grid on the screen now: not a bar or text, and not a column at the side.</summary>
        private bool ShowsGrid(int piece) => FormatOf(piece).ShowAs == ShowAs.Tiles && IsGrid(piece);

        /// <summary>A Grid stops being shown as one: its tiles are put in the order it is read in, and each remembers its place for when it is a Grid again.</summary>
        private void KeepGrid(int piece)
        {
            var all = AllTiles().Where(t => t.Piece == piece).ToList();      // also those left out for now
            if (all.Count == 0) return;
            var spans = all.Select(t => t.Span).ToList();
            var places = Cells(all) is { } cells ? SpanLayout.PlaceOpen(spans, cells) : SpanLayout.Place(spans);
            for (int i = 0; i < all.Count; i++) all[i].Cell = new GridCell(places[i].Row, places[i].Column);
            SortByCells(TilesOf(piece));
        }

        /// <summary>The Grid is back, or a tile in it changed: the list follows its places. One that stands as usual counts as never rearranged, so what comes next follows its last tile.</summary>
        private void BackToGrid(int piece)
        {
            var own = TilesOf(piece);
            var placed = own.Where(t => t.Cell != null).ToList();
            if (placed.Count == 0) return;
            bool usual = AllTiles().Count(t => t.Piece == piece) == own.Count && SpanLayout.IsUsual(placed.Select(t => t.Span).ToList(), placed.Select(t => t.Cell).ToList());
            if (!usual && placed.Count < own.Count)
            {
                var open = SpanLayout.PlaceOpen(own.Select(t => t.Span).ToList(), Cells(own)!);
                for (int i = 0; i < own.Count; i++) own[i].Cell ??= new GridCell(open[i].Row, open[i].Column);      // a new one stays in the room it was given
            }
            SortByCells(own);
            if (usual) foreach (var tile in own) tile.Cell = null;
        }

        /// <summary>Puts the list in the order a Grid is read in, which is what a Row, a Column and older versions go by. Those without a place come last.</summary>
        private void SortByCells(IReadOnlyList<CustomItemViewModel> own)
        {
            if (own.Count == 0 || Cells(own) == null) return;
            var spots = SpanLayout.PlaceOpen(own.Select(t => t.Span).ToList(), Cells(own)!);
            var order = own.Zip(spots).OrderBy(t => t.First.Cell == null).ThenBy(t => t.Second.Row).ThenBy(t => t.Second.Column).Select(t => t.First).ToList();
            var slots = own.Select(t => Tiles.IndexOf(t)).OrderBy(i => i).ToList();
            for (int i = 0; i < order.Count; i++) if (Tiles.IndexOf(order[i]) is var at && at != slots[i]) Tiles.Move(at, slots[i]);
        }

        /// <summary>A Grid that would change if it became a column: several overlays, and tiles beside each other.</summary>
        public bool AsksForColumn(int piece)
        {
            var format = FormatOf(piece);
            var tiles = TilesOf(piece);
            if (format.ShowAs != ShowAs.Tiles || tiles.Count < 2) return false;      // a bar and text stand up by themselves
            if (format.IsFree) return tiles.Select(t => t.Box.X).Distinct().Count() > 1;
            if (format.Shape == LayoutShape.Row) return true;
            return ShowsGrid(piece) && SpotsOf(piece) is var spots && spots.Select(s => s.Row).Distinct().Count() < spots.Count;
        }

        /// <summary>A Grid among several overlays is a column at the side by where it is; anything else has its arrangement changed, and changed back.</summary>
        public bool StacksByPlace(int piece) => PieceCount > 1 && FormatOf(piece) is { ShowAs: ShowAs.Tiles, Shape: LayoutShape.Grid };

        /// <summary>A piece at the side of the screen has its tiles one above the other.</summary>
        public void SwitchToColumn(int piece)
        {
            if (StacksByPlace(piece)) { SetPlace(piece, PlaceOf(piece) with { StaysGrid = false }); return; }
            var from = FormatOf(piece).Shape;
            WithoutAnEdit(() =>
            {
                SetShape(piece, LayoutShape.Column);
                foreach (var tile in AllTiles().Where(t => t.Piece == piece)) tile.ColumnFrom = from;
            });
        }

        /// <summary>Away from the side again: as it was before it became a column.</summary>
        public void SwitchBack(int piece)
        {
            if (TilesOf(piece).Select(t => t.ColumnFrom).FirstOrDefault(f => f != null) is { } from) WithoutAnEdit(() => SetShape(piece, from));
        }

        private void EndSwitch(int piece)
        {
            foreach (var tile in AllTiles().Where(t => t.Piece == piece)) tile.ColumnFrom = null;
        }

        /// <summary>Moving an overlay is not an edit, also when its arrangement follows.</summary>
        private void WithoutAnEdit(Action change)
        {
            bool clean = _baseline != null && !HasUnsavedChanges;
            change();
            if (clean) Rebase();
            Touched();
        }

        private bool _askCombine = true;

        /// <summary>Ask before an overlay dropped on another is combined with it.</summary>
        public bool AskCombine
        {
            get => _askCombine;
            set => Set(ref _askCombine, value);
        }

        private bool _askRemoveReading = true;

        /// <summary>Say that a reading was removed, with Undo.</summary>
        public bool AskRemoveReading
        {
            get => _askRemoveReading;
            set => Set(ref _askRemoveReading, value);
        }

        private SideColumn _atSide;

        /// <summary>The same for every overlay and layout.</summary>
        public SideColumn AtSide
        {
            get => _atSide;
            set => Set(ref _atSide, value);
        }

        /// <summary>A Grid piece that is a column at the side of the screen, where a tile beside another makes it a Grid again.</summary>
        public bool IsStack(int piece) => FormatOf(piece) is { ShowAs: ShowAs.Tiles, Shape: LayoutShape.Grid } && IsColumn(piece);

        /// <summary>Whether the tiles of a piece have places side by side and below each other, where one can be put without moving the rest.</summary>
        public bool IsGrid(int piece) => ShapeOf(piece, FormatOf(piece).Shape) == LayoutShape.Grid;

        /// <summary>Where the tiles of a Grid piece are.</summary>
        private IReadOnlyList<(int Row, int Column, int Span)> SpotsOf(int piece)
        {
            var tiles = TilesOf(piece);
            return IsStack(piece) ? tiles.Select((t, i) => (i, 0, t.Span)).ToList() : SpanLayout.Place(tiles.Select(t => t.Span).ToList(), Cells(tiles));
        }

        /// <summary>The rows of its cells that a Grid piece shows, and the first column.</summary>
        private (IReadOnlyList<int> Rows, int Column) OpenPlaces(int piece)
        {
            var tiles = TilesOf(piece);
            var cells = IsStack(piece) ? null : Cells(tiles);
            var places = cells == null ? SpotsOf(piece) : SpanLayout.PlaceOpen(tiles.Select(t => t.Span).ToList(), cells);
            return places.Count == 0 ? (new[] { 0 }, 0) : (places.Select(p => p.Row).Distinct().OrderBy(r => r).ToList(), places.Min(p => p.Column));
        }

        /// <summary>Gives the tiles of a Grid piece these places, and closes up. Those left out for now keep theirs beside them, so the rows and columns that are closed without them are there again.</summary>
        /// <param name="open">From <see cref="OpenPlaces"/>, before anything changed.</param>
        /// <returns>The row and column of the places that come first now.</returns>
        private GridCell KeepPlaces(int piece, (IReadOnlyList<int> Rows, int Column) open, IReadOnlyList<(int Row, int Column, int Span)> places)
        {
            var own = TilesOf(piece);
            var all = own.Concat(AllTiles().Where(t => t.Piece == piece && t.Cell != null && !own.Contains(t))).ToList();
            var rows = open.Rows;
            int RowOf(int row) => row < 0 ? rows[0] + row : row < rows.Count ? rows[row] : rows[^1] + row - rows.Count + 1;
            var closed = SpanLayout.CloseUp(all.Select((t, i) => i < own.Count ? (RowOf(places[i].Row), open.Column + places[i].Column, places[i].Span) : (t.Cell!.Value.Row, t.Cell!.Value.Column, t.Span)).ToList()).Tiles;
            for (int i = 0; i < all.Count; i++) all[i].Cell = new GridCell(closed[i].Row, closed[i].Column);
            return SpanLayout.CloseUp(places).From;
        }

        /// <summary>Whether a Grid piece has room on its screen with its tiles at those places; null while there is no screen to ask.</summary>
        public Func<int, IReadOnlyList<(int Row, int Column, int Span)>, bool>? GridFits { get; set; }

        /// <summary>The cells the tiles of a Grid piece would have with one let go there, by id, also before its first row and column. Changes nothing. Null when there is no room.</summary>
        /// <param name="column">Its left side in columns, and its top in rows.</param>
        public IReadOnlyDictionary<string, GridCell>? CellsWith(string id, int piece, double column, double row)
        {
            var spots = TilesOf(piece).Zip(SpotsOf(piece)).ToList();
            var others = spots.Where(s => s.First.Id != id).ToList();
            var home = spots.Where(s => s.First.Id == id).Select(s => ((int, int, int)?)s.Second).FirstOrDefault();
            var places = SpanLayout.Drop(column, row, Tiles.First(t => t.Id == id).Span, others.Select(s => s.Second).ToList(), home, p => GridFits?.Invoke(piece, p) != false);
            return places == null ? null : others.Select(s => s.First.Id).Prepend(id).Zip(places).ToDictionary(p => p.First, p => new GridCell(p.Second.Row, p.Second.Column));
        }

        /// <summary>Lets a tile go in a Grid piece, with the cells <see cref="CellsWith"/> gave. Returns the row and column of those that come first now.</summary>
        public GridCell PutInGrid(string id, int piece, IReadOnlyDictionary<string, GridCell> cells)
        {
            var tile = Tiles.FirstOrDefault(t => t.Id == id);
            if (tile == null || piece < 0 || piece >= PieceCount) return default;
            var open = OpenPlaces(piece);
            if (IsStack(piece))      // from now on this is the Grid it has
            {
                foreach (var t in AllTiles().Where(t => t.Piece == piece)) t.Cell = null;
                _spots[piece] = _spots[piece] with { Place = PlaceOf(piece) with { StaysGrid = true } };
            }
            if (tile.Piece != piece) (tile.Piece, tile.Free, tile.Row, tile.Line) = (piece, AnyOwnFormat ? null : tile.Free, null, 0);
            var from = KeepPlaces(piece, open, TilesOf(piece).Select(t => (cells[t.Id].Row, cells[t.Id].Column, t.Span)).ToList());
            Renumber();
            Arranged();
            Touched();
            return from;
        }

        /// <summary>Moves a reading to the end of another piece, as it is. A piece that loses its last reading goes away.</summary>
        public void MoveTo(string id, int piece)
        {
            int from = PieceOf(id);
            if (from < 0 || piece == from || piece < 0 || piece >= PieceCount) return;
            if (Tiles.Any(t => t.Id == id)) { Join(id, piece, TilesOf(piece).Count); return; }
            var tile = AllTiles().First(t => t.Id == id);      // left out for now
            (tile.Piece, tile.Free, tile.Row, tile.Line, tile.Cell) = (piece, null, null, 0, null);
            Renumber();
            Arranged();
            Touched();
        }

        /// <summary>Puts all readings in one piece, where the first one is and looking like that one. In Free each piece keeps its arrangement and goes below or beside the others.</summary>
        public void Combine()
        {
            if (PieceCount < 2) return;
            var all = AllTiles();
            for (int p = 1; p < PieceCount; p++) ReadyForFree(p, 0);
            var whole = Rect.Empty;
            foreach (var piece in all.Where(t => t.Free != null).GroupBy(t => t.Piece).OrderBy(g => g.Key))
            {
                var own = Bounds(piece);
                if (!whole.IsEmpty)
                {
                    var below = new Vector(whole.X - own.X, whole.Bottom - own.Y);
                    var beside = new Vector(whole.Right - own.X, whole.Y - own.Y);
                    double Size(Vector by) { var r = Rect.Union(whole, Rect.Offset(own, by)); return Math.Max(r.Width / 16, r.Height / 9); }      // as a screen is wide and high
                    var by = Size(below) <= Size(beside) ? below : beside;
                    foreach (var tile in piece) tile.Free = Rect.Offset(tile.Box, by);
                    own.Offset(by);
                }
                whole.Union(own);
            }
            var order = Tiles.OrderBy(t => t.Piece).ToList();
            for (int i = 0; i < order.Count; i++) Tiles.Move(Tiles.IndexOf(order[i]), i);
            foreach (var tile in all.Where(t => t.Piece > 0)) (tile.Piece, tile.Row, tile.Line, tile.Cell) = (0, null, 0, null);
            for (int i = 0; i < _barOff.Count; i++) _barOff[i] = _barOff[i] with { Piece = 0 };
            Renumber();
            Arranged();
            Touched();
        }

        /// <summary>A piece that goes into one with places in Free brings the places its tiles have now, if it has none.</summary>
        private void ReadyForFree(int piece, int into)
        {
            if (FormatOf(into).HasFreeTiles && !FormatOf(piece).HasFreeTiles) FreeFromCurrent(piece, FormatOf(piece).Shape, shown: true);
        }

        /// <summary>Puts the readings of one piece into another, which keeps its place, size and format.</summary>
        /// <param name="corner">In Free: where its corner is among the boxes of the other. Its readings keep their arrangement and go to the nearest place that covers nothing.</param>
        /// <param name="before">In the other shapes: its readings come first.</param>
        public void Combine(int piece, int into, Point? corner = null, bool before = false)
        {
            int count = PieceCount;
            if (piece == into || piece < 0 || into < 0 || piece >= count || into >= count) return;
            ReadyForFree(piece, into);
            var all = AllTiles();
            var moved = all.Where(t => t.Piece == piece).ToList();
            var free = moved.Where(t => t.Free != null).ToList();
            var there = FreeBoxes(all.Where(t => t.Piece == into));
            if (free.Count > 0 && there.Count > 0)      // also while they show as a bar, which goes back to Free
            {
                var shown = Bounds(TilesOf(piece));
                var by = corner is { } c && !shown.IsEmpty ? c - shown.TopLeft : new Vector(Bounds(there).X - Bounds(free).X, Bounds(there).Bottom - Bounds(free).Y);
                by += PieceLayout.GroupAgainst(free.Select(t => Rect.Offset(t.Box, by)).ToList(), there, snap: true);
                foreach (var tile in free) tile.Free = Rect.Offset(tile.Box, by);
            }
            var own = Tiles.Where(t => t.Piece == piece).ToList();
            var others = Tiles.Where(t => t.Piece == into).ToList();
            if (others.Count > 0)
            {
                foreach (var tile in own) Tiles.Remove(tile);
                int at = before ? Tiles.IndexOf(others[0]) : Tiles.IndexOf(others[^1]) + 1;
                foreach (var tile in own) Tiles.Insert(at++, tile);
            }
            foreach (var tile in moved) (tile.Piece, tile.Row, tile.Line, tile.Cell) = (into, null, 0, null);
            for (int i = 0; i < _barOff.Count; i++) if (_barOff[i].Piece == piece) _barOff[i] = _barOff[i] with { Piece = into };
            if (!IsHidden(piece) && IsHidden(into)) _put[into] = false;
            _activePiece = into;
            if (_newPiece != null) _newPiece = into;
            Renumber();
            Arranged();
            Touched();
        }

        /// <summary>Where a reading let go at a place in Free would end up: against another reading of that piece, covering none.</summary>
        public Rect Landing(string id, int piece, Rect wanted) => MakeWay(id, piece, wanted)[id];

        /// <summary>The places a piece in Free would have with a reading let go at that place: its own, and those of the others, which make way for it. Changes nothing.</summary>
        public IReadOnlyDictionary<string, Rect> MakeWay(string id, int piece, Rect wanted)
        {
            var all = AllTiles();
            var others = all.Where(t => t.Piece == piece && t.Id != id && t.Free != null).ToList();
            var home = all.FirstOrDefault(t => t.Id == id && t.Piece == piece)?.Free;
            var places = PieceLayout.MakeWay(wanted, FreeBoxes(others), home);
            return others.Select(t => t.Id).Prepend(id).Zip(places).ToDictionary(p => p.First, p => p.Second);
        }

        /// <summary>The part of the free area a piece covers.</summary>
        public Rect AreaOfPiece(int piece) => Bounds(TilesOf(piece));

        /// <summary>The design size of a piece's tiles, without a title bar or the space around them.</summary>
        public Size PieceSize(int piece) => PieceSize(piece, FormatOf(piece).Shape);

        private Size PieceSize(int piece, LayoutShape shape)
        {
            var tiles = TilesOf(piece);
            if (tiles.Count == 0) return new Size();
            if (shape == LayoutShape.Free) return Bounds(tiles).Size;
            var spans = tiles.Select(t => t.Span).ToList();
            return new Size(ColumnsOf(piece, shape) * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.Rows(ShapeOf(piece, shape), spans, Cells(tiles)) * (FormatOf(piece).Roomy ? ShapeLayout.RoomyRow : ShapeLayout.CompactRow));
        }

        /// <summary>The design size of the window of a piece shown as a bar or as text, which the view model knows how to measure.</summary>
        public Func<int, Size>? StripSize { get; set; }

        /// <summary>
        /// Whether a piece shown as a bar or as text stands up. The side of the screen it was put at decides; in a corner or away from the sides, the shape its
        /// tiles have. Text in a Row is always one line and in a Column always a stack, and a bar in one piece runs across.
        /// </summary>
        public bool StripStands(int piece)
        {
            var format = FormatOf(piece);
            if (format.ShowAs == ShowAs.Text && format.Shape != LayoutShape.Grid) return format.Shape == LayoutShape.Column;
            if (PieceCount < 2) return false;
            var place = PlaceOf(piece);
            if (place.Stands || place.Lies) return place.Stands;
            var tiles = format.FreeTiles ? AreaOfPiece(piece).Size : PieceSize(piece);
            return tiles.Height > tiles.Width;
        }

        private readonly List<Spot?> _tileSpots = new();      // where the pieces were as tiles, while they show as something else; null for one moved since

        private void KeepTileSpot(int piece)
        {
            while (_tileSpots.Count < _spots.Count) _tileSpots.Add(null);
            if (piece < _spots.Count) _tileSpots[piece] = _spots[piece];
        }

        private void BackToTileSpot(int piece)
        {
            if (piece >= _tileSpots.Count || piece >= _spots.Count) return;
            _spots[piece] = _tileSpots[piece] ?? _spots[piece];
            _tileSpots[piece] = null;
        }

        /// <summary>The lines of tiles in a piece.</summary>
        public int RowsOf(int piece)
        {
            var tiles = TilesOf(piece);
            return ShapeLayout.Rows(ShapeOf(piece, FormatOf(piece).Shape), tiles.Select(t => t.Span).ToList(), Cells(tiles));
        }

        /// <summary>The row and column that come first in a Grid piece once a reading is taken out of it.</summary>
        public GridCell FirstWithout(string id, int piece) => !IsGrid(piece) || Cells(TilesOf(piece)) == null ? default
            : SpanLayout.CloseUp(TilesOf(piece).Zip(SpotsOf(piece)).Where(t => t.First.Id != id).Select(t => t.Second).ToList()).From;

        /// <summary>Grid columns a piece is laid out on. A Grid is as wide as its widest row.</summary>
        public int ColumnsOf(int piece) => ColumnsOf(piece, FormatOf(piece).Shape);

        private int ColumnsOf(int piece, LayoutShape own)
        {
            var tiles = TilesOf(piece);
            return ShapeLayout.Columns(ShapeOf(piece, own), tiles.Select(t => t.Span).ToList(), Cells(tiles));
        }

        /// <summary>A Grid piece at the left or right side of the screen has its tiles one above the other.</summary>
        private LayoutShape ShapeOf(int piece, LayoutShape own) => own == LayoutShape.Grid && PieceCount > 1 && PlaceOf(piece).Stacks ? LayoutShape.Column : own;

        /// <summary>Whether the tiles of a piece stand one above the other: a Column, or a Grid at the side of the screen.</summary>
        public bool IsColumn(int piece) => ShapeOf(piece, FormatOf(piece).Shape) == LayoutShape.Column;

        private static List<Rect> FreeBoxes(IEnumerable<CustomItemViewModel> tiles) => tiles.Where(t => t.Free != null).Select(t => t.Box).ToList();

        private static Rect Bounds(IEnumerable<CustomItemViewModel> tiles) => Bounds(FreeBoxes(tiles));
        private static Rect Bounds(IReadOnlyList<Rect> boxes) => boxes.Count == 0 ? new Rect() : boxes.Aggregate(Rect.Union);

        /// <summary>After readings came or went: closes gaps in the numbers, and takes away the places of pieces that are gone.</summary>
        private void Renumber()
        {
            var all = AllTiles();
            var used = all.Select(t => t.Piece).Distinct().OrderBy(p => p).ToList();
            var (items, off, _) = LayoutPieces.Repair(all.Select(t => new LayoutItem(t.Id, 1, Piece: t.Piece)).ToList(), _barOff, null);
            for (int i = 0; i < all.Count; i++) all[i].Piece = items[i].Piece;
            _barOff.Clear();
            _barOff.AddRange(off!);
            var remembered = used.Where(p => p < _tileSpots.Count).Select(p => _tileSpots[p]).ToList();
            _tileSpots.Clear();
            _tileSpots.AddRange(remembered);
            var opacities = used.Count < 2 ? new List<double?>() : used.Select(p => p < _opacities.Count ? _opacities[p] : null).ToList();
            _opacities.Clear();
            _opacities.AddRange(opacities);
            var put = used.Count < 2 ? new List<bool>() : used.Select(p => p < _put.Count && _put[p]).ToList();
            if (put.Count > 0 && put.All(p => p)) put[0] = false;      // the one that was on the screen is gone
            _put.Clear();
            _put.AddRange(put);
            if (_own.Count > 0)
            {
                if (used.Count < 2) _global = _global.With(OwnOf(used.DefaultIfEmpty().First()));      // the one that is left keeps its look
                var own = used.Count < 2 ? new List<OwnFormat>() : used.Select(OwnOf).ToList();
                _own.Clear();
                _own.AddRange(own);
            }
            if (_newPiece is { } picked) _newPiece = Math.Max(0, used.IndexOf(picked));
            var kept = used.Where(p => p < _spots.Count).Select(p => _spots[p]).ToList();
            _spots.Clear();
            _spots.AddRange(kept);
            _activePiece = Math.Max(0, used.IndexOf(_activePiece));
        }

        /// <summary>In Free: makes every piece one shape. What comes loose goes to the biggest part, or to the reading that was just put somewhere.</summary>
        private void Arranged(CustomItemViewModel? stays = null)
        {
            foreach (var piece in AllTiles().Where(t => t.Free != null && FormatOf(t.Piece).IsFree).GroupBy(t => t.Piece))
            {
                var tiles = piece.ToList();
                int first = stays != null && tiles.Contains(stays) ? tiles.IndexOf(stays) : PieceLayout.InBiggest(tiles.Select(t => t.Box).ToList());
                (tiles[0], tiles[first]) = (tiles[first], tiles[0]);
                var boxes = PieceLayout.CloseUp(tiles.Select(t => t.Box).ToList());
                for (int i = 0; i < tiles.Count; i++) tiles[i].Free = boxes[i];
            }
        }

        /// <summary>The pieces below each other in one area, as the file has them: the size of that, and how far each piece is moved for it.</summary>
        private (Size Size, Vector[] Offsets) Stacked()
        {
            var all = AllTiles();
            var offsets = new Vector[PiecesOf(all)];
            double top = 0, widest = 0;
            for (int p = 0; p < offsets.Length; p++)
            {
                var bounds = Bounds(all.Where(t => t.Piece == p));
                offsets[p] = new Vector(-bounds.X, top - bounds.Y);
                top += bounds.Height;
                widest = Math.Max(widest, bounds.Width);
            }
            // rounded, as going to the file and back can change the last digit
            return (top > 0 ? new Size(Math.Round(widest, 3), Math.Round(top, 3)) : AnyFree ? FreeLayout.Empty : new Size(), offsets);
        }

        /// <summary>From the corner of all readings of a piece, in design units, to the corner of those showing.</summary>
        internal Vector LeftOut(int piece)
        {
            if (!FormatOf(piece).IsFree || TilesOf(piece).Count == 0) return new Vector();
            return AreaOfPiece(piece).TopLeft - Bounds(AllTiles().Where(t => t.Piece == piece)).TopLeft;
        }

        /// <summary>The file has the places the pieces have with nothing left out.</summary>
        private LayoutPiece[] SavedPlaces() => _spots.Select((s, p) => Moved(s.Place, -LeftOut(p)) with { Format = OwnOf(p).OrNull, Opacity = OwnOpacityOf(p), Hidden = IsHidden(p) }).ToArray();

        private LayoutPiece Moved(LayoutPiece place, Vector by)
        {
            if (by.Length < 0.001) return place;
            double scale = place.Scale > 0 ? place.Scale : OverlayPlace?.Invoke().Scale is > 0 and var own ? own : 1;
            return place with { Left = place.Left + by.X * FreeLayout.DrawnX * scale, Top = place.Top + by.Y * scale };
        }

        /// <summary>A piece that got or lost a reading at its left or top moves its corner, so the other readings stay where they are on the screen.</summary>
        private void FollowCorners()
        {
            for (int p = 0; p < _spots.Count; p++)
            {
                if (TilesOf(p).Count == 0 || !FormatOf(p).IsFree) { _spots[p] = _spots[p] with { Corner = null }; continue; }
                var corner = AreaOfPiece(p).TopLeft;
                _spots[p] = new Spot(_spots[p].Corner is { } was ? Moved(_spots[p].Place, corner - was) : _spots[p].Place, corner);
            }
        }

        private void ForgetCorners() { for (int p = 0; p < _spots.Count; p++) ForgetCorner(p); }
        private void ForgetCorner(int p) { if (p < _spots.Count) _spots[p] = _spots[p] with { Corner = null }; }
    }
}
