using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed class CustomItemViewModel : ObservableBase
    {
        private int _span;
        private double? _opacity;

        public CustomItemViewModel(string id, string title, int span, TileViewModel? tile, double? opacity = null, int variant = 0, bool swapped = false) { Id = id; Title = title; _span = span; Tile = tile; _opacity = opacity; _variant = variant; _swapped = swapped; }

        private bool _chosen;
        /// <summary>Outlined, because its options are open beside the overlay.</summary>
        public bool IsChosen { get => _chosen; set => Set(ref _chosen, value); }

        /// <summary>The number of the separate piece it is in; see <see cref="LayoutPieces"/>.</summary>
        public int Piece { get; set; }

        /// <summary>The row its group has on a bar or in text the user arranged; null while that arranges itself. And its line in the group, counted from 1 when the user put the readings of its only line in their places.</summary>
        public int? Row { get; set; }
        public int Line { get; set; }

        /// <summary>The place the user gave it in a Grid (see <see cref="LayoutItem"/>); null when it follows the tile before it.</summary>
        public GridCell? Cell { get; set; }

        private GridCell? _spot;
        /// <summary>The cell it is shown at, where the tiles of its Grid have places of their own; null elsewhere.</summary>
        public GridCell? Spot { get => _spot; set => Set(ref _spot, value); }

        private bool _swapped;
        /// <summary>The picture is on the left of the words.</summary>
        public bool Swapped { get => _swapped; set => Set(ref _swapped, value); }
        public bool CanSwap => BoxDesigns.HasPicture(Design) && IsWide;

        private bool? _wide;
        /// <summary>The tile has its picture beside the words, as its drawing last found; before that, by its size.</summary>
        public bool IsWide { get => _wide ?? Shown >= 6; set { if (_wide == value) return; _wide = value; Raise(nameof(CanSwap)); } }

        private int _variant;

        /// <summary>Which of the reading's designs is chosen, counted from 0 (see <see cref="BoxDesigns"/>).</summary>
        public int Variant { get => _variant; set { if (Set(ref _variant, value)) { Raise(nameof(Design)); Raise(nameof(CanSwap)); Raise(nameof(IsAlt)); } } }

        /// <summary>True when the second design is chosen.</summary>
        public bool IsAlt { get => _variant == 1; set => Variant = value ? 1 : 0; }

        public TileDesign Design => BoxDesigns.For(Id, _variant);
        public bool HasChoice => BoxDesigns.HasChoice(Id);

        private int? _placed;

        /// <summary>The size the layout shape gives the box (a Column makes every box the column's width); null until the layout has placed it.</summary>
        public int? Placed { get => _placed; set { if (Set(ref _placed, value)) { Raise(nameof(Shown)); Raise(nameof(CanSwap)); RaiseSize(); } } }

        private Rect? _free;

        /// <summary>Where the Free layout puts the box, in design units; null until it has been placed there once.</summary>
        public Rect? Free { get => _free; set { if (Set(ref _free, value)) Raise(nameof(Box)); } }

        /// <summary><see cref="Free"/> for binding.</summary>
        public Rect Box => _free ?? new Rect();

        private Rect _alertPlace;
        private double _alertScale = 1;

        /// <summary>Where an alert is in its window at the size it goes off in; <see cref="Box"/> keeps the size it is laid out in.</summary>
        public Rect AlertPlace { get => _alertPlace; set => Set(ref _alertPlace, value); }

        /// <summary>How large an alert is on screen.</summary>
        public double AlertScale { get => _alertScale; set => Set(ref _alertScale, value); }

        /// <summary>True for an alert that is written as plain text, as a layout set to "Text line" is.</summary>
        public bool IsText { get; init; }

        /// <summary>True for an alert drawn as a strip, as a reading on the bar is.</summary>
        public bool IsBar { get; init; }

        /// <summary>Whose colours an alert that is not a tile is written in.</summary>
        public ReadingView Ink { get; init; } = ReadingView.Text;

        private bool _sizedByBox;

        /// <summary>True in the Free layout, where S, M or L reads the box's width rather than its grid size, and a small tile shows only the highest pin.</summary>
        public bool SizedByBox { get => _sizedByBox; set { if (_sizedByBox == value) return; _sizedByBox = value; RaiseSize(); } }

        private void RaiseSize() => Raise(nameof(SizeText));

        /// <summary>The size the box is laid out and drawn at: the one the layout placed it at, else its own.</summary>
        public int Shown => _placed ?? _span;

        /// <summary>Box-background override (0..1); null follows the setting for all tiles.</summary>
        public double? Opacity { get => _opacity; set => Set(ref _opacity, value); }

        private bool? _fade;

        /// <summary>Whether the text and bars fade along with the tile; null follows the setting for all tiles.</summary>
        public bool? Fade { get => _fade; set => Set(ref _fade, value); }

        /// <summary>What its overlay was before it became a column at the side of the screen; null otherwise.</summary>
        public LayoutShape? ColumnFrom { get; set; }

        /// <summary>S, M or L: the box's own size (a Column draws every box at the column's width, but this is still what the menu changes).</summary>
        public string SizeText => SizeClass >= ComponentCatalog.Columns ? "L" : SizeClass >= 6 ? "M" : "S";

        private int SizeClass => _sizedByBox ? Shown : _span;

        public string Id { get; }
        public string Title { get; }
        /// <summary>Null for the pins block, which renders from <see cref="OverlayViewModel.Tiles"/>.</summary>
        public TileViewModel? Tile { get; }
        public int Span { get => _span; set { if (Set(ref _span, value)) { _placed = null; Raise(nameof(SizeText)); Raise(nameof(Shown)); Raise(nameof(CanSwap)); } } }
    }

    /// <summary>The user-arranged layout: the ordered tiles.</summary>
    public sealed partial class CustomLayoutViewModel : ObservableBase
    {
        private readonly Func<string, TileViewModel?> _resolve;
        private string _name1 = ComponentCatalog.DefaultExternal1, _name2 = ComponentCatalog.DefaultExternal2;
        private System.Collections.Generic.IReadOnlyDictionary<string, string>? _names;

        private readonly System.Collections.Generic.List<NamedCustomLayout> _saved;
        private int _active;

        public CustomLayoutViewModel(CustomLayoutSettings initial, Func<string, TileViewModel?> resolveTile)
            : this(new[] { new NamedCustomLayout("Custom 1", initial) }, 0, resolveTile) { }

        public CustomLayoutViewModel(System.Collections.Generic.IReadOnlyList<NamedCustomLayout>? layouts, int active, Func<string, TileViewModel?> resolveTile)
        {
            _resolve = resolveTile;
            var (lib, a) = ComponentCatalog.SanitizeLibrary(layouts?.ToArray(), active);
            _saved = new System.Collections.Generic.List<NamedCustomLayout>(lib ?? new[] { new NamedCustomLayout("Custom 1", ComponentCatalog.Default) });
            _active = lib == null ? 0 : a;
            Load(_saved[_active].Layout);
        }

        // ---- Saved layouts ------------------------------------------------------------------------------

        public System.Collections.Generic.IReadOnlyList<string> LayoutNames => _saved.Select(l => l.Name).ToList();
        public int ActiveIndex => _active;
        public string ActiveName => _saved[_active].Name;

        /// <summary>The mark of a Temperatures overlay from an earlier version; null for every other.</summary>
        public string? Preset => _saved[_active].Preset;

        /// <summary>What should be stored: the library with the active layout folded in, plus which one is active.
        /// While the editor holds unsaved changes this is the library as last saved.</summary>
        public (NamedCustomLayout[] Layouts, int Active) ToLibrary()
        {
            if (HasUnsavedChanges) return (_baseline!, _baselineActive);
            Commit();
            return (_saved.ToArray(), _active);
        }

        // ---- Editing: changes are a preview until Save --------------------------------------------------

        private NamedCustomLayout[]? _baseline;   // non-null while the editor is open
        private int _baselineActive;

        public bool HasUnsavedChanges
        {
            get
            {
                if (_baseline == null) return false;
                Commit();
                return !Same(_saved, _baseline) || _withGames != _baselineWithGames;
            }
        }

        /// <summary>
        /// Whether two libraries hold the same. Boxes are saved as fractions of their area and shown in design units, and going there and back can
        /// change the last digit; that is not something the user did.
        /// </summary>
        private static bool Same(System.Collections.Generic.IReadOnlyList<NamedCustomLayout> a, System.Collections.Generic.IReadOnlyList<NamedCustomLayout> b)
        {
            static string WithoutBoxes(System.Collections.Generic.IEnumerable<NamedCustomLayout> layouts) => JsonSerializer.Serialize(
                layouts.Select(l => l with { Layout = l.Layout with { Items = l.Layout.Items.Select(i => i with { Box = null }).ToArray() } }).ToArray());
            static bool Near(double x, double y) => Math.Abs(x - y) < 1e-9;
            static bool SameBox(FreeBox? x, FreeBox? y) =>
                x == null || y == null ? x == y : Near(x.X, y.X) && Near(x.Y, y.Y) && Near(x.W, y.W) && Near(x.H, y.H);

            return WithoutBoxes(a) == WithoutBoxes(b)
                && a.SelectMany(l => l.Layout.Items).Zip(b.SelectMany(l => l.Layout.Items), (x, y) => SameBox(x.Box, y.Box)).All(same => same);
        }

        public void BeginEdit()
        {
            Rebase();
            _newPiece = NewPiece;
            if (HideOrShowTiles()) Touched();
        }

        public void Save()
        {
            if (_baseline == null) return;
            Rebase();
            Touched();
        }

        public void Discard()
        {
            if (_baseline == null) return;
            _saved.Clear();
            _saved.AddRange(_baseline);
            _active = _baselineActive;
            _withGames = _baselineWithGames;
            PlacedByStart = false;
            Load(_saved[_active].Layout);
            LibraryTouched();
            if (_homeBefore is { } home) StartUndone?.Invoke(home);
            _homeBefore = null;
        }

        public void EndEdit()
        {
            if (HasUnsavedChanges) Discard();
            _baseline = null;
            _newPiece = null;
            if (HideOrShowTiles()) Touched();
        }

        private void Rebase()
        {
            Commit();
            _baseline = _saved.ToArray();
            _baselineActive = _active;
            _baselineWithGames = _withGames;
            _homeBefore = null;
        }

        public void SwitchTo(int index)
        {
            if (index < 0 || index >= _saved.Count || index == _active) return;
            bool clean = _baseline != null && !HasUnsavedChanges;
            Commit();
            Leaving();
            _active = index;
            PlacedByStart = false;
            (_activePiece, _newPiece) = (0, _newPiece == null ? null : 0);
            Load(_saved[_active].Layout);
            if (clean) Rebase();      // picking a layout is not an edit, also when it comes from an older version
            LibraryTouched();
        }

        /// <summary>The layout on screen was made from a ready-made one, which has its own places.</summary>
        public bool PlacedByStart { get; private set; }

        /// <summary>The rows changed places; what is loaded stays loaded.</summary>
        public event Action? Reordered;

        /// <summary>Puts a layout elsewhere in the list. The order is not an edit: it is kept at once, and Undo leaves it.</summary>
        public void MoveLayout(int from, int to)
        {
            if (from < 0 || from >= _saved.Count || to < 0 || to >= _saved.Count || from == to) return;
            Commit();
            var active = _saved[_active];
            var moved = _saved[from];
            _saved.RemoveAt(from);
            _saved.Insert(to, moved);
            _active = _saved.FindIndex(l => ReferenceEquals(l, active));
            if (_baseline != null) ReorderBaseline();
            Reordered?.Invoke();
            LibraryTouched();
        }

        /// <summary>The saved copies in the order of the rows. Only the loaded one can differ from its copy, so it takes the place no other claims.</summary>
        private void ReorderBaseline()
        {
            var was = _baseline![_baselineActive];
            var left = _baseline.ToList();
            var order = _saved.Select(layout =>
            {
                var copy = left.FirstOrDefault(b => b.Name == layout.Name && b.Preset == layout.Preset);
                if (copy != null) left.Remove(copy);
                return copy;
            }).ToList();
            for (int i = 0; i < order.Count && left.Count > 0; i++)
                if (order[i] == null && ReferenceEquals(_saved[i], _saved[_active])) { order[i] = left[0]; left.RemoveAt(0); }
            _baseline = order.Where(c => c != null).Select(c => c!).Concat(left).ToArray();
            _baselineActive = Math.Max(0, Array.FindIndex(_baseline, c => ReferenceEquals(c, was)));
        }

        /// <summary>"My overlay #1", and on from the highest one there is.</summary>
        internal string NextName()
        {
            const string start = "My overlay #";
            int highest = _saved.Select(l => l.Name.StartsWith(start, StringComparison.Ordinal) && int.TryParse(l.Name.AsSpan(start.Length), out int n) ? n : 0).DefaultIfEmpty().Max();
            return start + (highest + 1);
        }

        public void New(string? wanted = null)
        {
            Commit();
            Leaving();
            PlacedByStart = false;
            string name = ComponentCatalog.UniqueLayoutName(ComponentCatalog.CleanLayoutName(wanted, "Custom " + (_saved.Count + 1)), _saved.Select(l => l.Name));
            _saved.Add(new NamedCustomLayout(name, ComponentCatalog.Blank));      // a new one goes to the end
            _active = _saved.Count - 1;
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        /// <summary>
        /// A layout of the user's own that begins as a ready-made one. One made just before and not touched since, or a new one with nothing in it, is
        /// replaced, so the user can look at one after the other.
        /// </summary>
        public void StartWith(StartLayout start, string? name = null)
        {
            var home = OverlayHome?.Invoke();
            Commit();
            bool fill = AllTiles().Count == 0 && !IsFreshStart;      // an emptied layout is filled where it stands
            var kept = fill || IsFreshStart ? _saved[_active] : null;      // its game and mark stay with what takes its place
            if (kept == null) Leaving();
            if (IsFreshStart)
            {
                _saved.RemoveAt(_active);
                if (_active == _saved.Count) _active--;
            }
            var others = _saved.Where((_, i) => !fill || i != _active).Select(l => l.Name);
            var made = new NamedCustomLayout(ComponentCatalog.UniqueLayoutName(ComponentCatalog.CleanLayoutName(name, start.Name), others), ComponentCatalog.Sanitize(start.Layout), null, kept?.Games, kept?.Everyday ?? false);
            if (fill) _saved[_active] = made;
            else { _saved.Add(made); _active = _saved.Count - 1; }
            (_activePiece, _newPiece) = (0, _newPiece == null ? null : 0);
            Load(_saved[_active].Layout);
            LibraryTouched();
            if (home is { } at) { _homeBefore ??= at; StartPlaced?.Invoke(start, at); }
            Commit();
            _fresh = _saved[_active];
            PlacedByStart = true;
        }

        private NamedCustomLayout? _fresh;      // as it was made, once it had its place

        /// <summary>The layout is not saved yet, and has nothing of the user in it.</summary>
        public bool IsFreshStart
        {
            get
            {
                Commit();
                if (_baseline == null || _baseline.Any(l => l.Name == ActiveName)) return false;
                return AllTiles().Count == 0 || _fresh != null && Same(new[] { _fresh }, new[] { _saved[_active] });
            }
        }

        /// <summary>The first start's overlay turns into a ready-made one, where it stands, and goes to its place.</summary>
        public void FirstLayout(StartLayout start)
        {
            var home = OverlayHome?.Invoke();
            _saved[_active] = new NamedCustomLayout(start.Name, ComponentCatalog.Sanitize(start.Layout));
            (_activePiece, _newPiece) = (0, _newPiece == null ? null : 0);
            Load(_saved[_active].Layout);
            LibraryTouched();
            if (home is { } at) StartPlaced?.Invoke(start, at);
            Commit();
        }

        /// <summary>The first start's ready-made overlay goes when the user has made their own in its place.</summary>
        public void DropUnused(string name)
        {
            int i = _saved.FindIndex(l => l.Name == name && l.Tied.Count == 0 && !l.Everyday);
            if (i < 0 || i == _active || _saved.Count < 2) return;
            _saved.RemoveAt(i);
            if (i < _active) _active--;
            if (_baseline != null) Rebase();
            LibraryTouched();
        }

        /// <summary>Where the overlay is and how large, for a starting layout to begin from, and to go back to when it is undone.</summary>
        public Func<LayoutPiece>? OverlayHome { get; set; }
        public event Action<StartLayout, LayoutPiece>? StartPlaced;
        public event Action<LayoutPiece>? StartUndone;
        private LayoutPiece? _homeBefore;

        public void Duplicate()
        {
            Commit();
            Leaving();
            string name = ComponentCatalog.UniqueLayoutName(ActiveName + " copy", _saved.Select(l => l.Name));
            var copy = new NamedCustomLayout(name, _saved[_active].Layout, Games: _saved[_active].Games?.Select(g => g with { Opens = false }).ToArray());      // the original still opens them
            PlacedByStart = false;
            _saved.Add(copy);
            _active = _saved.Count - 1;
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        public void Rename(string name)
        {
            string clean = ComponentCatalog.CleanLayoutName(name, "");
            if (clean.Length == 0 || clean == ActiveName) return;
            clean = ComponentCatalog.UniqueLayoutName(clean, _saved.Where((_, i) => i != _active).Select(l => l.Name));
            if (clean == ActiveName) return;
            _saved[_active] = _saved[_active] with { Name = clean, Preset = null };      // a renamed one is nothing but the user's
            LibraryTouched();
        }

        /// <summary>Deletes the active layout and activates its neighbour. The last remaining layout cannot be deleted.</summary>
        public bool DeleteActive()
        {
            if (_saved.Count <= 1) return false;
            bool everyday = _saved[_active].Everyday;
            _saved.RemoveAt(_active);
            _active = Math.Min(_active, _saved.Count - 1);
            ComponentCatalog.MarkStarters(_saved);
            if (!AnyGame) Mark(-1);
            else if (everyday) Mark(_active);
            if (_saved.All(l => l.Off)) _saved[_active] = _saved[_active] with { Off = false };
            Load(_saved[_active].Layout);
            if (_baseline != null) Rebase();      // deleting is confirmed by the user and takes effect at once
            LibraryTouched();
            return true;
        }

        private void Commit() => _saved[_active] = _saved[_active] with { Layout = ToSettings() };

        private void LibraryTouched()
        {
            Raise(nameof(LayoutNames)); Raise(nameof(ActiveIndex)); Raise(nameof(ActiveName));
            Touched();
        }

        public ObservableCollection<CustomItemViewModel> Tiles { get; } = new ObservableCollection<CustomItemViewModel>();
        public event Action? Changed;


        // ---- WireView tiles without a WireView ----------------------------------------------------------

        private static readonly string[] WireViewTiles = { "onboardIn", "onboardOut", "external1", "external2", "wvFan" };
        private readonly System.Collections.Generic.List<(int At, CustomItemViewModel Tile)> _hidden = new();
        private bool _withoutWireView;

        /// <summary>
        /// True while there is no WireView. The Temperatures preset then leaves its four WireView tiles out instead of showing them empty. They are still
        /// part of the layout: what is saved has them, and editing shows them.
        /// </summary>
        public bool WithoutWireView
        {
            get => _withoutWireView;
            set { if (_withoutWireView == value) return; _withoutWireView = value; if (HideOrShowTiles()) Touched(); }
        }

        /// <summary>Every tile of the layout, the hidden ones in their places.</summary>
        public System.Collections.Generic.List<CustomItemViewModel> AllTiles()
        {
            var all = Tiles.ToList();
            foreach (var (at, tile) in _hidden) all.Insert(Math.Min(at, all.Count), tile);
            return all;
        }

        /// <summary>True when that changed what is showing.</summary>
        private bool HideOrShowTiles()
        {
            var all = AllTiles();
            bool hide = _withoutWireView && _baseline == null && Preset == Presets.Temperatures && all.Any(t => !WireViewTiles.Contains(t.Id));
            if (hide ? !Tiles.Any(t => WireViewTiles.Contains(t.Id)) : _hidden.Count == 0) return false;
            foreach (var (at, tile) in _hidden) Tiles.Insert(Math.Min(at, Tiles.Count), tile);
            _hidden.Clear();
            if (!hide) return true;
            _hidden.AddRange(all.Select((tile, at) => (at, tile)).Where(t => WireViewTiles.Contains(t.tile.Id)));
            foreach (var (_, tile) in _hidden) Tiles.Remove(tile);
            return true;
        }

        /// <summary>The design size of the bar, which the view model knows how to measure.</summary>
        public Func<Size>? BarSize { get; set; }

        /// <summary>The same with nothing left out (see <see cref="FullDesignSize"/>).</summary>
        public Func<Size>? FullBarSize { get; set; }

        /// <summary>The design size of the text line, and the same with nothing left out.</summary>
        public Func<Size>? TextSize { get; set; }
        public Func<Size>? FullTextSize { get; set; }

        // ---- What the overlays look like ------------------------------------------------------------------

        /// <summary>The setting for all overlays, or what one of them comes to. A bar or text keeps Free as its shape, so its tiles go back there.</summary>
        private readonly record struct Look(LayoutShape Shape, ShowAs ShowAs, bool Roomy)
        {
            public PieceFormat Shown => new PieceFormat(Shape, ShowAs, Roomy) is var f && f.IsFree && ShowAs != ShowAs.Tiles ? f with { Shape = LayoutShape.Grid, FreeTiles = true } : f;
            public static Look From(PieceFormat f) => new Look(f.HasFreeTiles ? LayoutShape.Free : f.Shape, f.ShowAs, f.Roomy);
            public Look With(OwnFormat? own) => own == null ? this : new Look(own.Shape ?? Shape, own.ShowAs ?? ShowAs, own.Roomy ?? Roomy);
        }

        private Look _global = Look.From(new PieceFormat());
        private readonly List<OwnFormat> _own = new();      // what each piece has for itself; empty while there is one, which has only the global setting

        private PieceFormat Usual => _global.Shown;

        private OwnFormat OwnOf(int piece) => piece >= 0 && piece < _own.Count ? _own[piece] : new OwnFormat();

        /// <summary>What a piece looks like: the global setting, with what it has for itself.</summary>
        public PieceFormat FormatOf(int piece) => _global.With(OwnOf(piece)).Shown;

        /// <summary>What the piece of a reading looks like; for a reading that is off, the one it would go to.</summary>
        public PieceFormat FormatOf(string id) => AllTiles().FirstOrDefault(t => t.Id == id) is { } tile ? FormatOf(tile.Piece) : FormatOf(NewPiece);

        /// <summary>Whether any piece shows this.</summary>
        public bool AnyShows(ShowAs what) => Enumerable.Range(0, PieceCount).Any(p => FormatOf(p).ShowAs == what);

        /// <summary>Whether the tiles of any piece are placed freely.</summary>
        public bool AnyFree => Enumerable.Range(0, PieceCount).Any(p => FormatOf(p).IsFree);

        /// <summary>What a piece has for itself; null while it follows the global setting, as the only piece always does.</summary>
        public ShowAs? OwnShowAsOf(int piece) => OwnOf(piece).ShowAs;
        public LayoutShape? OwnShapeOf(int piece) => OwnOf(piece).Shape;

        private bool AnyOwnFormat => _own.Any(o => o.ShowAs != null || o.Shape != null);

        /// <summary>Shows one piece as something. What it shows already changes nothing, so it goes on following the global setting.</summary>
        public void SetShowAs(int piece, ShowAs value)
        {
            if (piece < 0 || piece >= PieceCount) return;
            if (PieceCount == 1) { ShowAs = value; return; }
            if (FormatOf(piece).ShowAs == value) return;
            SetOwn(piece, OwnOf(piece) with { ShowAs = value });
        }

        /// <summary>Arranges one piece, in the same way.</summary>
        public void SetShape(int piece, LayoutShape value)
        {
            if (piece < 0 || piece >= PieceCount) return;
            EndSwitch(piece);      // chosen by hand: that stays
            if (PieceCount == 1) { Shape = value; return; }
            if (FormatOf(piece).Shape == value) return;
            var own = OwnOf(piece) with { Shape = value };
            SetOwn(piece, value == LayoutShape.Free && FormatOf(piece).ShowAs != ShowAs.Tiles ? own with { ShowAs = ShowAs.Tiles } : own);
        }

        /// <summary>Whether a piece has its own answer to "Compact tiles"; null while it follows the global setting.</summary>
        public bool? OwnRoomyOf(int piece) => OwnOf(piece).Roomy;

        /// <summary>Gives a piece tiles of its own height; what the global setting has already, or null, follows that again.</summary>
        public void SetRoomy(int piece, bool? value)
        {
            if (piece < 0 || piece >= PieceCount) return;
            if (PieceCount == 1) { if (value is { } all) Roomy = all; return; }
            var own = value == _global.Roomy ? null : value;
            if (OwnOf(piece).Roomy != own) SetOwn(piece, OwnOf(piece) with { Roomy = own });
        }

        /// <summary>Every piece follows the global setting again.</summary>
        public void ClearOwnRoomy() => ChangeAll(_global, o => o with { Roomy = null });

        private void SetOwn(int piece, OwnFormat own)
        {
            Change(_global, Enumerable.Range(0, PieceCount).Select(p => p == piece ? own : OwnOf(p)).ToList());
            Touched();
        }

        // ---- What Settings changes: every overlay at once ------------------------------------------------

        /// <summary>Shows every overlay as this, also those that had their own.</summary>
        public void ShowAllAs(ShowAs value) => ChangeAll(_global with { ShowAs = value }, o => o with { ShowAs = null });

        /// <summary>Arranges every overlay like this. A text the user arranged by hand arranges itself again; a bar has nothing to choose, and keeps its own.</summary>
        public void ArrangeAll(LayoutShape value)
        {
            foreach (var tile in AllTiles()) tile.ColumnFrom = null;
            for (int p = 0; p < PieceCount; p++) if (FormatOf(p).ShowAs == ShowAs.Text) ResetArrangement(p);
            ChangeAll(_global with { Shape = value }, o => o with { Shape = null });
        }

        private void ChangeAll(Look to, Func<OwnFormat, OwnFormat> clear)
        {
            var own = _own.Select(clear).ToList();
            if (to == _global && own.SequenceEqual(_own)) return;
            Change(to, own);
            Touched();
        }

        /// <summary>What every overlay shows; null while they differ.</summary>
        public ShowAs? ShownByAll => Shared(Enumerable.Range(0, PieceCount), p => FormatOf(p).ShowAs);

        /// <summary>How every overlay that can be arranged is; null while they differ, or a text is arranged by hand.</summary>
        public LayoutShape? ShapeOfAll
        {
            get
            {
                var all = Enumerable.Range(0, PieceCount).Where(p => FormatOf(p).ShowAs != ShowAs.Bar).ToList();
                return AnyArrangedText ? null : Shared(all, p => FormatOf(p).Shape);
            }
        }

        /// <summary>The user arranged a text by hand.</summary>
        public bool AnyArrangedText => Enumerable.Range(0, PieceCount).Any(p => FormatOf(p).ShowAs == ShowAs.Text && IsArranged(p));

        private static T? Shared<T>(IEnumerable<int> pieces, Func<int, T> of) where T : struct =>
            pieces.Select(of).Distinct().Take(2).ToList() is [var one] ? one : null;

        /// <summary>Changes the global setting; the pieces with their own keep that.</summary>
        private void Change(Look to)
        {
            Change(to, _own.ToList());
            Touched();
        }

        private void Change(Look to, IReadOnlyList<OwnFormat> own)
        {
            int count = PieceCount;
            var after = Enumerable.Range(0, count).Select(p => to.With(p < own.Count ? own[p] : null).Shown).ToList();
            if (count == 1 && after[0].IsFree && !Usual.IsFree) _spots.Clear();      // it is where the overlay is
            bool places = false;
            var grids = Enumerable.Range(0, count).Where(ShowsGrid).ToList();
            for (int piece = 0; piece < count; piece++)
            {
                var (was, now) = (FormatOf(piece), after[piece]);
                if (was.ShowAs == ShowAs.Tiles && now.ShowAs != ShowAs.Tiles) KeepTileSpot(piece);
                if (was.ShowAs != ShowAs.Tiles && now.ShowAs == ShowAs.Tiles) BackToTileSpot(piece);
                if (!now.IsFree || was.IsFree) continue;
                if (TilesOf(piece).All(t => t.Free == null)) FreeFromCurrent(piece, was.Shape, shown: true);
                ForgetCorner(piece);
                places = true;
            }
            _global = to;
            _own.Clear();
            _own.AddRange(own);
            foreach (int piece in grids) if (!ShowsGrid(piece)) KeepGrid(piece);
            if (!places) return;
            PlaceNewBoxes();
            Arranged();
        }

        private int? _newPiece;      // while the layout is edited

        /// <summary>The piece a reading goes to when it is switched on: the one whose menu or list was clicked, or else the one last pointed at.</summary>
        public int NewPiece
        {
            get => Math.Clamp(_newPiece ?? _activePiece, 0, PieceCount - 1);
            set
            {
                if (_baseline == null) { ActivePiece = value; return; }
                int before = NewPiece;
                _newPiece = Math.Max(0, value);
                if (NewPiece != before) Raise(nameof(NewPiece));
            }
        }

        private int? _markedPiece;

        /// <summary>The piece whose menu is open, outlined on the screen; null for none.</summary>
        public int? MarkedPiece { get => _markedPiece; set => Set(ref _markedPiece, value); }

        // ---- The global setting, which is all there is for the only piece ---------------------------------

        /// <summary>One line that is as wide as its readings, and shrinks to the screen instead of running off it.</summary>
        public bool FitsScreen => Usual.ShowAs == ShowAs.Bar || (Usual.ShowAs == ShowAs.Text && (Usual.Shape == LayoutShape.Row || IsArranged(0)));

        /// <summary>True when the readings are shown as a one-line bar.</summary>
        public bool Bar
        {
            get => ShowAs == ShowAs.Bar;
            set
            {
                if (Bar == value || (value && IsFree)) return;
                ShowAs = value ? ShowAs.Bar : ShowAs.Tiles;
            }
        }

        /// <summary>Something that changes how wide the content is, with nothing for the layout itself to save.</summary>
        public void Remeasure() { Raise(nameof(DesignWidth)); Changed?.Invoke(); }

        /// <summary>How the boxes are arranged: Grid, Row, Column or Free.</summary>
        public LayoutShape Shape
        {
            get => Usual.Shape;
            set
            {
                foreach (var tile in AllTiles()) tile.ColumnFrom = null;
                if (Shape == value) return;
                Change(_global with { Shape = value, ShowAs = value == LayoutShape.Free ? ShowAs.Tiles : ShowAs });
            }
        }

        /// <summary>True for the taller box size (today's look), false for compact.</summary>
        public bool Roomy
        {
            get => _global.Roomy;
            set
            {
                if (Roomy == value) return;
                Change(_global with { Roomy = value });      // an overlay with its own keeps it
                Touched();
            }
        }

        /// <summary>True when every reading is shown as plain text in one compact line (or list) instead of boxes.</summary>
        public bool TextLine
        {
            get => ShowAs == ShowAs.Text;
            set
            {
                if (TextLine == value || (value && IsFree)) return;
                ShowAs = value ? ShowAs.Text : ShowAs.Tiles;
            }
        }

        /// <summary>Tiles, the bar or lines of text. The last two cannot be placed freely; a Free layout is Free again once it shows tiles.</summary>
        public ShowAs ShowAs
        {
            get => _global.ShowAs;
            set
            {
                if (ShowAs != value) Change(_global with { ShowAs = value });
            }
        }

        public bool ShowsTiles => ShowAs == ShowAs.Tiles;

        // ---- Free placement -----------------------------------------------------------------------------

        // Every piece has coordinates of its own, which stay as they are when a reading is added on the left; only the saved file puts the pieces in one area.
        public bool IsFree => Usual.IsFree;

        /// <summary>The area of all pieces below each other, as it is saved, in design units.</summary>
        public Size CanvasSize => Stacked().Size;

        /// <summary>The area a piece's tiles have in its window now, in the units of Free. A window can be stretched, and squeezes a small layout more than a big one.</summary>
        public Func<int, Size?>? ShownArea { get; set; }

        /// <summary>Gives every box of a piece the place it has in a shape, so switching to Free moves nothing.</summary>
        private void FreeFromCurrent(int p, LayoutShape shape, bool shown)
        {
            var tiles = TilesOf(p);
            if (tiles.Count == 0) return;
            bool roomy = FormatOf(p).Roomy;
            var spans = tiles.Select(t => t.Span).ToList();
            var size = PieceCount > 1 ? PieceSize(p, shape) : new Size(ColumnsOf(p, shape) * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.Rows(shape, spans, Cells(tiles)) * (roomy ? ShapeLayout.RoomyRow : ShapeLayout.CompactRow));
            if (shown && FormatOf(p).ShowAs == ShowAs.Tiles && ShownArea?.Invoke(p) is { } area) size = FreeLayout.Fit(size, area);
            var boxes = ShapeOf(p, shape) == LayoutShape.Grid ? FreeLayout.FromCells(SpanLayout.Place(spans, Cells(tiles)), ColumnsOf(p, shape), size)
                : FreeLayout.FromSpans(ShapeLayout.Placed(ShapeOf(p, shape), spans), ColumnsOf(p, shape), size);
            for (int i = 0; i < tiles.Count; i++) tiles[i].Free = boxes[i];
        }

        /// <summary>Finds a place for any box that has none (just ticked, or a file without positions).</summary>
        private void PlaceNewBoxes()
        {
            for (int p = 0; p < PieceCount; p++)
                if (FormatOf(p).IsFree && TilesOf(p).Count > 1 && AllTiles().Where(t => t.Piece == p).All(t => t.Free == null)) FreeFromCurrent(p, LayoutShape.Grid, shown: false);
            foreach (var tile in Tiles.Where(t => t.Free == null && FormatOf(t.Piece).IsFree))
            {
                var own = FreeBoxes(AllTiles().Where(t => t.Piece == tile.Piece));
                var around = Bounds(own);
                var spot = new Rect(new Point(around.X, around.Bottom), StandardSize(tile.Span, own));
                tile.Free = own.Count > 0 ? PieceLayout.Against(spot, own, snap: true) : spot;
            }
        }

        /// <summary>The size a reading would have in a piece that is Free: its own, or the standard one when it comes from another shape.</summary>
        public Size SizeInFree(string id, int piece)
        {
            var tile = Tiles.First(t => t.Id == id);
            return tile.Free is { } own && FormatOf(tile.Piece).IsFree ? own.Size : StandardSize(tile.Span, FreeBoxes(AllTiles().Where(t => t.Piece == piece && t.Id != id)));
        }

        /// <summary>The size of a new box, or of one whose size was picked: as tall as most of the others.</summary>
        private static Size StandardSize(int span, IReadOnlyList<Rect> others) => new Size(span * ShapeLayout.DesignWidthUnits / SpanLayout.Columns,
            others.Count == 0 ? ShapeLayout.RoomyRow : others.GroupBy(b => Math.Round(b.Height)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().First().Height);

        private Dictionary<CustomItemViewModel, Rect>? _beforeResize;

        /// <summary>A side or a corner of a box is dragged; the others make room, counted from how they were when it began.</summary>
        /// <param name="start">The box when it began.</param>
        /// <param name="most">What the piece may cover: the screen. A step that goes past it does nothing.</param>
        public void ResizeBox(string id, Rect start, ResizeEdge edge, Vector delta, Size? most = null)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null || !FormatOf(item.Piece).IsFree) return;
            _beforeResize ??= AllTiles().Where(t => t.Piece == item.Piece && t.Free != null).ToDictionary(t => t, t => t.Box);
            var others = _beforeResize.Where(b => b.Key != item).Select(b => b.Value).ToList();
            var box = FreeLayout.Resize(start, edge, delta, others, snap: true);
            if (box == item.Box) return;
            var was = AllTiles().Where(_beforeResize.ContainsKey).ToDictionary(t => t, t => t.Box);
            foreach (var (tile, at) in _beforeResize) tile.Free = at;
            Grow(item, box, edge);
            var covers = Bounds(was.Keys.Select(t => t.Box).ToList());
            if (most is { } m && (covers.Width > Math.Max(m.Width, Bounds(was.Values.ToList()).Width) || covers.Height > Math.Max(m.Height, Bounds(was.Values.ToList()).Height)))
            {
                foreach (var (tile, at) in was) tile.Free = at;
                return;
            }
            Touched();
        }

        public void EndResize() => _beforeResize = null;

        /// <summary>Gives a box another size where it is; its neighbours make room or come along.</summary>
        private void Grow(CustomItemViewModel item, Rect box, ResizeEdge way = ResizeEdge.Right | ResizeEdge.Bottom)
        {
            var own = AllTiles().Where(t => t.Piece == item.Piece && t.Free != null).ToList();
            item.Free = box;
            var made = PieceLayout.MakeRoom(own.Select(t => t.Box).ToList(), own.IndexOf(item), way);
            for (int i = 0; i < own.Count; i++) own[i].Free = made[i];
            Arranged(item);
        }

        private Size? _oldArea, _oldFit;      // of a layout from version 1.11, as it was opened: with the room around its boxes

        /// <summary>The window of the overlay as version 1.11 saved it: stretches a layout from then as that window did, and returns the scale it had. Null for a newer one.</summary>
        public double? FitOldWindow(Size window)
        {
            if (_oldArea is not { } area || _oldFit is not { } now) return null;
            _oldArea = null;
            double scale = Math.Min(window.Width / area.Width, window.Height / (area.Height + ShapeLayout.HeaderAndPadding));
            Stretch(now, FreeLayout.Fit(now, FreeLayout.FromWhole(window, scale)));
            Touched();
            return scale;
        }

        private void Stretch(Size from, Size to)
        {
            double fx = to.Width / from.Width, fy = to.Height / from.Height;
            foreach (var tile in AllTiles()) if (tile.Free is Rect b) tile.Free = new Rect(b.X * fx, b.Y * fy, b.Width * fx, b.Height * fy);
            ForgetCorners();
        }

        /// <summary>A size picked in Free: the standard size.</summary>
        private void ResizeToStandard(CustomItemViewModel item, int span) =>
            Grow(item, new Rect(item.Box.Location, StandardSize(span, FreeBoxes(AllTiles().Where(t => t.Piece == item.Piece && t != item)))));

        private System.Collections.Generic.List<int> Spans() => Tiles.Select(t => t.Span).ToList();

        /// <summary>Grid columns the panel lays out on: the widest row of a Grid, the sum of a Row, or a Column's width.</summary>
        public int Columns => ShapeLayout.Columns(Usual.Shape, Spans(), Cells(Tiles));
        internal int FullRowCount => AllTiles() is var all ? ShapeLayout.Rows(Usual.Shape, all.Select(t => t.Span).ToList(), Cells(all)) : 0;
        public int RowCount => ShapeLayout.Rows(Usual.Shape, Spans(), Cells(Tiles));

        /// <summary>The places the user gave tiles in a Grid; null when there are none and they follow each other.</summary>
        private static IReadOnlyList<GridCell?>? Cells(IEnumerable<CustomItemViewModel> tiles) => tiles.Select(t => t.Cell).ToList() is var cells && cells.Any(c => c != null) ? cells : null;

        public double DesignWidth => Usual.IsFree ? FreeLayout.Framed(CanvasSize).Width : Usual.ShowAs == ShowAs.Bar && BarSize != null ? BarSize().Width : Usual.ShowAs == ShowAs.Text && TextSize != null ? TextSize().Width : ShapeLayout.DesignWidth(Usual.Shape, Spans(), Cells(Tiles));
        public double DesignHeight => Usual.IsFree ? FreeLayout.Framed(CanvasSize).Height : Usual.ShowAs == ShowAs.Bar ? BarSize?.Invoke().Height ?? BarLayout.DesignHeight : Usual.ShowAs == ShowAs.Text && TextSize != null ? TextSize().Height : Tiles.Count == 0 ? ShapeLayout.HeaderAndPadding + ShapeLayout.RoomyRow      // room for "Add a reading"
            : ShapeLayout.DesignHeight(Usual.Shape, Spans(), Usual.Roomy, Cells(Tiles));

        /// <summary>
        /// The design size with everything the layout has, also what is left out for now: the WireView tiles without a WireView, and a bar's FPS readings
        /// before they are set up. The window is saved at this size, so what happens to be missing never wears it away.
        /// </summary>
        public Size FullDesignSize
        {
            get
            {
                if (Usual.IsFree) return new Size(DesignWidth, DesignHeight);
                if (Usual.ShowAs == ShowAs.Bar && FullBarSize != null) return FullBarSize();
                var tiles = AllTiles();
                var spans = tiles.Select(t => t.Span).ToList();
                if (Usual.ShowAs == ShowAs.Text && FullTextSize != null) return FullTextSize();
                return new Size(ShapeLayout.DesignWidth(Usual.Shape, spans, Cells(tiles)), ShapeLayout.DesignHeight(Usual.Shape, spans, Usual.Roomy, Cells(tiles)));
            }
        }

        /// <summary>Gives every box the size its shape puts it at.</summary>
        private void Place()
        {
            if (AnyFree) { PlaceNewBoxes(); FollowCorners(); }
            for (int p = 0; p < PieceCount; p++)
            {
                if (ShowsGrid(p)) BackToGrid(p);
                var tiles = TilesOf(p);
                if (FormatOf(p).IsFree)
                {
                    foreach (var tile in tiles) { tile.Placed = FreeLayout.SpanFor(tile.Box.Width); tile.SizedByBox = true; }
                    continue;
                }
                var placed = ShapeLayout.Placed(ShapeOf(p, FormatOf(p).Shape), tiles.Select(t => t.Span).ToList());
                for (int i = 0; i < tiles.Count; i++) { tiles[i].Placed = placed[i]; tiles[i].SizedByBox = false; }
                var spots = ShapeOf(p, FormatOf(p).Shape) == LayoutShape.Grid && Cells(tiles) != null ? SpotsOf(p) : null;
                for (int i = 0; i < tiles.Count; i++) tiles[i].Spot = spots == null ? null : new GridCell(spots[i].Row, spots[i].Column);
            }
        }

        public string External1Name { get => _name1; set => SetName("external1", value); }
        public string External2Name { get => _name2; set => SetName("external2", value); }

        /// <summary>The renamed readings other than the probes; null for none.</summary>
        public System.Collections.Generic.IReadOnlyDictionary<string, string>? Names => _names;

        /// <summary>What a reading's name box holds: for the pins the word before their number, for any other reading its name.</summary>
        public string NameOf(string id) => id == "external1" ? _name1 : id == "external2" ? _name2 : _names?.GetValueOrDefault(id) ?? ComponentCatalog.UsualName(id);

        public bool IsRenamed(string id) => NameOf(id) != ComponentCatalog.UsualName(id);

        /// <summary>Renames a reading in this layout; an empty name is the usual one.</summary>
        public void SetName(string id, string name)
        {
            string clean = ComponentCatalog.CleanName(name, ComponentCatalog.UsualName(id));
            if (NameOf(id) == clean) return;
            if (id == "external1") _name1 = clean;
            else if (id == "external2") _name2 = clean;
            else _names = ComponentCatalog.CleanNames(new System.Collections.Generic.Dictionary<string, string>(_names ?? new System.Collections.Generic.Dictionary<string, string>()) { [id] = clean });
            RaiseNames();
            Touched();
        }

        /// <summary>Puts the names on the tiles; the pins, which are no tile of this layout, follow the change of <see cref="Names"/>.</summary>
        private void RaiseNames()
        {
            foreach (var info in ComponentCatalog.All)
                if (info.Id != "pins" && _resolve(info.Id) is { } tile) tile.PinLabel = NameOf(info.Id);
            Raise(nameof(External1Name)); Raise(nameof(External2Name)); Raise(nameof(Names));
        }

        public bool IsEnabled(string id) => AllTiles().Any(t => t.Id == id);

        /// <param name="piece">Where it goes when it is switched on; left out, <see cref="NewPiece"/>.</param>
        public void SetEnabled(string id, bool on, int? piece = null)
        {
            var info = ComponentCatalog.Find(id);
            if (info == null || IsEnabled(id) == on) return;
            string group = BarOrder.GroupOf(id);
            if (on) { Tiles.Add(NewReading(info, Math.Clamp(piece ?? NewPiece, 0, PieceCount - 1))); Forget(group); }
            else
            {
                var gone = AllTiles().First(t => t.Id == id);
                var last = ToItem(gone, Stacked());
                TakeOut(id);
                if (FormatOf(gone.Piece).ShowAs == ShowAs.Bar && !AllTiles().Any(t => BarOrder.GroupOf(t.Id) == group)) _barOff.Add(last);      // the same as switching the group off
                Renumber();
                Arranged();
            }
            HideOrShowTiles();
            Touched();
        }

        private CustomItemViewModel NewReading(ComponentInfo info, int piece)
        {
            var tile = NewItem(info, info.DefaultSpan);
            tile.Piece = piece;
            return tile;
        }

        private void TakeOut(string id)
        {
            if (Tiles.FirstOrDefault(t => t.Id == id) is { } shown) { Tiles.Remove(shown); return; }
            var all = AllTiles().Where(t => t.Id != id).ToList();
            var ids = _hidden.Select(h => h.Tile.Id).Where(i => i != id).ToList();
            _hidden.Clear();
            _hidden.AddRange(all.Select((tile, at) => (at, tile)).Where(t => ids.Contains(t.tile.Id)));
        }

        public void Move(int from, int to)
        {
            if (from < 0 || to < 0 || from >= Tiles.Count || to >= Tiles.Count || from == to) return;
            Tiles.Move(from, to);
            if (ShowsGrid(0)) foreach (var tile in AllTiles()) tile.Cell = null;      // the order is what counts there
            Touched();
        }

        // ---- The bar's groups ---------------------------------------------------------------------------

        private string[] _barOrder = BarOrder.Default;      // every reading, group after group; apart from the tiles, which keep an order of their own
        private readonly System.Collections.Generic.List<LayoutItem> _barOff = new();     // the readings of the groups switched off

        /// <summary>Every reading in the order of the bar, shown or not.</summary>
        public System.Collections.Generic.IReadOnlyList<string> AllOnBar => _barOrder;

        /// <summary>The groups from left to right, also the ones with nothing shown.</summary>
        public System.Collections.Generic.IReadOnlyList<string> BarGroups => _barOrder.Select(BarOrder.GroupOf).Distinct().ToList();

        /// <summary>A group's readings in their order, shown or not.</summary>
        public System.Collections.Generic.IReadOnlyList<string> BarReadings(string group) => _barOrder.Where(id => BarOrder.GroupOf(id) == group).ToList();

        public bool HasStartingOrder(string group) => BarReadings(group).SequenceEqual(BarOrder.Groups.First(g => g.Name == group).Ids);

        public void SetBarOrder(System.Collections.Generic.IEnumerable<string> order)
        {
            var clean = BarOrder.Clean(order);
            if (clean.SequenceEqual(_barOrder)) return;
            var arranged = Enumerable.Range(0, PieceCount).Select(p => StripRows(p, all: true)).ToList();
            _barOrder = clean;
            for (int p = 0; p < arranged.Count; p++) if (arranged[p] is { } rows) Refill(p, rows);
            Touched();
        }

        /// <summary>Puts these readings first in their group; its others stay behind them, in the order they have.</summary>
        public void OrderReadings(string group, System.Collections.Generic.IReadOnlyList<string> first)
        {
            var own = first.Concat(BarReadings(group).Except(first)).ToList();
            SetBarOrder(BarGroups.SelectMany(g => g == group ? own : BarReadings(g)));
        }

        /// <summary>A drag: puts a group at a position among the others in sight. The ones out of sight keep their places.</summary>
        public void PlaceGroup(string group, System.Collections.Generic.IReadOnlyList<string> others, int at)
        {
            if (others.Count == 0) return;
            var groups = BarGroups.Where(g => g != group).ToList();
            groups.Insert(at < others.Count ? groups.IndexOf(others[at]) : groups.IndexOf(others[^1]) + 1, group);
            SetBarOrder(groups.SelectMany(BarReadings));
        }

        // ---- A bar or text arranged by hand -------------------------------------------------------------

        /// <summary>The user arranged this piece; otherwise a bar or text runs across or stands by itself.</summary>
        public bool IsArranged(int piece) => AllTiles().Any(t => t.Piece == piece && t.Row != null);

        /// <summary>The groups of a piece in the rows the user put them; null when it arranges itself. A group that came later is in the last row, and a reading on the last line of its group.</summary>
        /// <param name="all">Also what is left out for now.</param>
        public IReadOnlyList<IReadOnlyList<StripBlock>>? StripRows(int piece, bool all = false)
        {
            if (!IsArranged(piece)) return null;
            var every = AllTiles().Where(t => t.Piece == piece).ToList();
            int last = every.Max(t => t.Row ?? 0);
            return _barOrder.Join(all ? every : TilesOf(piece), id => id, t => t.Id, (_, t) => t).GroupBy(t => BarOrder.GroupOf(t.Id)).Select(group =>
            {
                int end = group.Where(t => t.Row != null).Select(t => t.Line).DefaultIfEmpty().Max();
                var lines = group.GroupBy(t => t.Row == null ? end : t.Line).OrderBy(l => l.Key).Select(l => (IReadOnlyList<string>)l.Select(t => t.Id).ToList()).ToList();
                return (Row: group.Min(t => t.Row) ?? last, Block: new StripBlock(group.Key, lines, lines.Count == 1 && group.Min(t => t.Line) > 0));
            }).GroupBy(g => g.Row).OrderBy(r => r.Key).Select(r => (IReadOnlyList<StripBlock>)r.Select(g => g.Block).ToList()).ToList();
        }

        /// <summary>The user let go of a group or reading. While only the order changed, a bar that arranges itself still does.</summary>
        /// <param name="was">The rows as they were drawn.</param>
        public void Arrange(int piece, IReadOnlyList<IReadOnlyList<StripBlock>> rows, IReadOnlyList<IReadOnlyList<StripBlock>> was)
        {
            bool flat = FormatOf(piece) is { ShowAs: ShowAs.Text, Shape: LayoutShape.Row };      // that has the order of the tiles, and no groups
            bool plain = was.Count == 1 || was.All(r => r.Count == 1);      // text in columns runs down each of them, so its rows are not its order
            if (IsArranged(piece) || flat || !plain || !StripArrange.SameShape(rows, was)) Put(piece, rows);
            var blocks = rows.SelectMany(r => r).ToList();
            var groups = Slots(BarGroups, blocks.Select(b => b.Group).ToList());
            _barOrder = BarOrder.Clean(groups.SelectMany(g => blocks.FirstOrDefault(b => b.Group == g) is { } block ? Slots(BarReadings(g), block.Lines.SelectMany(l => l).ToList()) : BarReadings(g)));
            Touched();
        }

        /// <summary>Puts some of a list in another order; the rest keep their places.</summary>
        private static IReadOnlyList<string> Slots(IReadOnlyList<string> list, IReadOnlyList<string> order)
        {
            int next = 0;
            return list.Select(x => order.Contains(x) ? order[next++] : x).ToList();
        }

        private void Put(int piece, IReadOnlyList<IReadOnlyList<StripBlock>> rows)
        {
            var own = AllTiles().Where(t => t.Piece == piece).ToList();
            for (int r = 0; r < rows.Count; r++)
                foreach (var block in rows[r])
                    foreach (var tile in own.Where(t => BarOrder.GroupOf(t.Id) == block.Group))
                    {
                        tile.Row = r;
                        int line = block.Lines.ToList().FindIndex(l => l.Contains(tile.Id));
                        if (line >= 0) tile.Line = line + (block.Loose ? 1 : 0);
                    }
        }

        /// <summary>The order changed in the list of groups: the rows and lines stay as long as they were, and are filled in the new order.</summary>
        private void Refill(int piece, IReadOnlyList<IReadOnlyList<StripBlock>> was)
        {
            var groups = new Queue<StripBlock>(was.SelectMany(r => r).OrderBy(b => Array.FindIndex(_barOrder, id => BarOrder.GroupOf(id) == b.Group)).Select(b =>
            {
                var ids = new Queue<string>(b.Lines.SelectMany(l => l).OrderBy(id => Array.IndexOf(_barOrder, id)));
                return b with { Lines = b.Lines.Select(l => (IReadOnlyList<string>)l.Select(_ => ids.Dequeue()).ToList()).ToList() };
            }));
            Put(piece, was.Select(r => (IReadOnlyList<StripBlock>)r.Select(_ => groups.Dequeue()).ToList()).ToList());
        }

        /// <summary>A bar or text arranges itself again.</summary>
        public void ResetArrangement(int piece)
        {
            if (!IsArranged(piece)) return;
            foreach (var tile in AllTiles().Where(t => t.Piece == piece)) (tile.Row, tile.Line) = (null, 0);
            for (int i = 0; i < _barOff.Count; i++) if (_barOff[i].Piece == piece) _barOff[i] = _barOff[i] with { Row = null, Line = 0 };
            Touched();
        }

        private string? _markedGroup;

        /// <summary>The group outlined on the bar because the menu of its overlay is moving or changing it; null for none.</summary>
        public string? MarkedGroup { get => _markedGroup; set => Set(ref _markedGroup, value); }

        private string? _chosenReading;

        /// <summary>The reading whose options are open beside the overlay; null for none.</summary>
        public string? ChosenReading
        {
            get => _chosenReading;
            set
            {
                if (!Set(ref _chosenReading, value)) return;
                foreach (var tile in AllTiles()) tile.IsChosen = tile.Id == value;
            }
        }

        /// <summary>What a reading is called. The pins together stay "Pins": renaming them changes the word before each number.</summary>
        public string TitleOf(string id) => id == "pins" ? ComponentCatalog.Find(id)!.Title : NameOf(id);

        // The menu of an overlay that is a bar lists its groups; what is in the others is left alone.

        /// <summary>The bar whose menu is open; null for none.</summary>
        public int? BarPiece => MarkedPiece is { } p && p < PieceCount && FormatOf(p).ShowAs == ShowAs.Bar ? p : null;

        private bool IsHere(CustomItemViewModel tile) => BarPiece is not { } bar || tile.Piece == bar;

        /// <summary>The reading is in another overlay than the bar whose menu is open.</summary>
        public bool IsElsewhere(string id) => AllTiles().FirstOrDefault(t => t.Id == id) is { } tile && !IsHere(tile);

        /// <summary>All of a group is in other overlays, so there is nothing of it to show in this one.</summary>
        public bool IsGroupElsewhere(string group) => BarReadings(group).All(IsElsewhere);

        public bool IsGroupOn(string group) => AllTiles().Any(t => IsHere(t) && BarOrder.GroupOf(t.Id) == group);

        /// <summary>What a group shows; when it is off, what switching it on brings: the readings it had, or the first one of a group never used.</summary>
        public System.Collections.Generic.IReadOnlyList<string> GroupList(string group)
        {
            var ids = BarReadings(group).Where(id => !IsElsewhere(id)).ToList();
            if (IsGroupOn(group)) return ids.Where(IsEnabled).ToList();
            var had = ids.Where(id => _barOff.Any(i => i.Id == id)).ToList();
            return had.Count > 0 ? had : ids.Take(1).ToList();
        }

        /// <summary>Switches a whole group on the bar off or on. It comes back with the readings it had, as they were.</summary>
        public void SetGroupOn(string group, bool on)
        {
            if (IsGroupOn(group) == on) return;
            if (on)
            {
                foreach (var id in GroupList(group))
                    Tiles.Add(_barOff.FirstOrDefault(i => i.Id == id) is { } had ? BackFromBarOff(had) : NewReading(ComponentCatalog.Find(id)!, BarPiece ?? NewPiece));
                Forget(group);
            }
            else
            {
                var own = AllTiles().Where(t => IsHere(t) && BarOrder.GroupOf(t.Id) == group).ToList();
                var area = Stacked();
                _barOff.AddRange(own.Select(t => ToItem(t, area)));
                foreach (var tile in own) TakeOut(tile.Id);
                Renumber();
            }
            HideOrShowTiles();
            Touched();
        }

        /// <summary>A reading as it was. Its place in Free is kept only if that still fits: the other boxes may have moved; without one, it gets a new place.</summary>
        private CustomItemViewModel BackFromBarOff(LayoutItem had)
        {
            var area = Stacked();
            var tile = FromItem(had, area.Size);
            tile.Piece = Math.Min(tile.Piece, PieceCount - 1);
            if (BarPiece is { } bar && !IsHere(tile)) (tile.Piece, tile.Free, tile.Row, tile.Cell) = (bar, null, null, null);
            if (!IsArranged(tile.Piece)) (tile.Row, tile.Line) = (null, 0);
            if (tile.Free is Rect at) tile.Free = Rect.Offset(at, -area.Offsets[tile.Piece]);
            if (tile.Free is Rect box && (box.Width < FreeLayout.MinWidth || box.Height < FreeLayout.MinHeight || AllTiles().Any(t => t.Piece == tile.Piece && t.Free is Rect b && FreeLayout.Overlaps(b, box))))
                tile.Free = null;
            return tile;
        }

        private void Forget(string group) => _barOff.RemoveAll(i => BarOrder.GroupOf(i.Id) == group);

        public void SetSpan(string id, int span)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            span = Math.Min(ComponentCatalog.Columns, Math.Max(1, span));
            if (span == item.Span && !FormatOf(item.Piece).IsFree) return;
            var tiles = TilesOf(item.Piece);
            if (ShapeOf(item.Piece, FormatOf(item.Piece).Shape) == LayoutShape.Grid && FormatOf(item.Piece).ShowAs == ShowAs.Tiles && Cells(tiles) != null)
            {
                var places = SpanLayout.Resize(tiles.ToList().IndexOf(item), span, SpotsOf(item.Piece), p => GridFits?.Invoke(item.Piece, p) != false);
                KeepPlaces(item.Piece, OpenPlaces(item.Piece), places);
            }
            item.Span = span;
            if (FormatOf(item.Piece).IsFree) ResizeToStandard(item, item.Span);
            Touched();
        }

        public void SetOpacity(string id, double? opacity)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            item.Opacity = opacity is double o ? Math.Min(1.0, Math.Max(OverlaySettings.MinBoxOpacity, o)) : null;
            Touched();
        }

        /// <summary>Every tile of one overlay gets this; null puts them back on the setting for all tiles.</summary>
        public void SetPieceTileOpacity(int piece, double? opacity)
        {
            double? own = opacity is double o ? Math.Min(1.0, Math.Max(OverlaySettings.MinBoxOpacity, o)) : null;
            foreach (var tile in Tiles.Where(t => t.Piece == piece)) tile.Opacity = own;
            Touched();
        }

        /// <summary>Every tile with an opacity of its own moves by this much.</summary>
        public void ShiftTileOpacities(double by)
        {
            foreach (var tile in AllTiles()) if (tile.Opacity is double o) tile.Opacity = Math.Clamp(Math.Round(o + by, 2), OverlaySettings.MinBoxOpacity, 1);
            Touched();
        }

        /// <summary>The tiles of one overlay move by this much, each from what it shows now.</summary>
        /// <returns>The first one's new value.</returns>
        public double? ShiftPieceTileOpacities(int piece, double by, double usual)
        {
            var tiles = Tiles.Where(t => t.Piece == piece).ToList();
            foreach (var tile in tiles) tile.Opacity = Math.Clamp(Math.Round((tile.Opacity ?? usual) + by, 2), OverlaySettings.MinBoxOpacity, 1);
            Touched();
            return tiles.FirstOrDefault()?.Opacity;
        }

        /// <summary>Every tile follows the setting for all tiles again.</summary>
        public void ClearTileOpacities()
        {
            foreach (var tile in AllTiles()) tile.Opacity = null;
            Touched();
        }

        /// <summary>Gives the other tiles in a tile's overlay the same opacity: its own, or the setting for all tiles when it follows that.</summary>
        public void ShareOpacity(string id)
        {
            var tile = Tiles.FirstOrDefault(t => t.Id == id);
            if (tile == null) return;
            foreach (var other in OthersWith(tile)) other.Opacity = tile.Opacity;
            Touched();
        }

        /// <summary>True when a tile in the same overlay has another opacity.</summary>
        public bool CanShareOpacity(string id) => Tiles.FirstOrDefault(t => t.Id == id) is { } tile && OthersWith(tile).Any(t => t.Opacity != tile.Opacity);

        private IEnumerable<CustomItemViewModel> OthersWith(CustomItemViewModel tile) => Tiles.Where(t => t != tile && t.Piece == tile.Piece);

        /// <param name="fade">Null puts it back on the setting for all tiles.</param>
        public void SetFade(string id, bool? fade)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            item.Fade = fade;
            Touched();
        }

        /// <summary>Moves the box to its next design (<paramref name="step"/> 1) or its previous one (-1), wrapping round at either end.</summary>
        public void ToggleStyle(string id, int step = 1)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null || !item.HasChoice) return;
            int count = BoxDesigns.Count(item.Id);
            item.Variant = ((Math.Min(item.Variant, count - 1) + step) % count + count) % count;
            Touched();
        }

        /// <summary>Puts the picture on the other side of the words.</summary>
        public void SwapSides(string id)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null || !item.CanSwap) return;
            item.Swapped = !item.Swapped;
            Touched();
        }

        /// <summary>Puts back what was last saved, undoing the changes made since; with nothing unsaved it does nothing.</summary>
        public void Reset()
        {
            if (HasUnsavedChanges) Discard();
        }

        /// <summary>Makes the layout what it was at an earlier moment.</summary>
        public void Restore(CustomLayoutSettings layout) { Load(layout); Touched(); }

        /// <summary>Whether the layout is still what it was at that moment.</summary>
        public bool IsNow(CustomLayoutSettings layout) => Same(new[] { new NamedCustomLayout("", ToSettings()) }, new[] { new NamedCustomLayout("", layout) });

        public CustomLayoutSettings ToSettings()
        {
            var area = Stacked();
            var items = AllTiles().Select(t => ToItem(t, area)).ToArray();
            bool bar = Usual.ShowAs == ShowAs.Bar;
            return new CustomLayoutSettings(items, _name1, _name2, Usual.Shape, Usual.Roomy, Usual.ShowAs == ShowAs.Text, area.Size.Width, area.Size.Height, bar,
                BarOrder.ToSave(_barOrder, bar, items), _barOff.Count > 0 ? _barOff.ToArray() : null, _names,
                PieceCount > 1 ? SavedPlaces() : Usual.IsFree ? new[] { new LayoutPiece(0, 0) } : null, Usual.FreeTiles, PieceCount > 1 ? null : Home);
        }

        private LayoutItem ToItem(CustomItemViewModel t, (Size Size, Vector[] Offsets) area) => new LayoutItem(t.Id, t.Span, t.Opacity, t.IsAlt, t.Variant, Fractions(t, area), t.Swapped, t.Fade, t.Piece, t.Row, t.Line, null, t.Cell?.Row, t.Cell?.Column, t.ColumnFrom);

        private CustomItemViewModel FromItem(LayoutItem item, Size area)
        {
            var tile = NewItem(ComponentCatalog.Find(item.Id)!, item.Span, item.Opacity, item.Chosen, item.Swapped);
            tile.Fade = item.Fade;
            tile.ColumnFrom = item.ColumnFrom;
            tile.Piece = item.Piece;
            (tile.Row, tile.Line, tile.Cell) = (item.Row, item.Line, item.GridRow is { } row && item.GridColumn is { } column ? new GridCell(row, column) : null);
            if (item.Box is FreeBox b && area.Width > 0 && area.Height > 0) tile.Free = new Rect(b.X * area.Width, b.Y * area.Height, b.W * area.Width, b.H * area.Height);
            return tile;
        }

        private static FreeBox? Fractions(CustomItemViewModel tile, (Size Size, Vector[] Offsets) area)
        {
            if (tile.Free is not Rect b || area.Size.Width <= 0 || area.Size.Height <= 0) return null;
            b.Offset(area.Offsets[tile.Piece]);
            return new FreeBox(b.X / area.Size.Width, b.Y / area.Size.Height, b.Width / area.Size.Width, b.Height / area.Size.Height);
        }

        private void Load(CustomLayoutSettings s)
        {
            Tiles.Clear();
            _hidden.Clear();
            _beforeResize = null;
            _oldArea = _oldFit = null;
            var area = new Size(s.FreeWidth, s.FreeHeight);
            _barOrder = s.BarOrder ?? BarOrder.Unsaved(s.Bar && s.Shape != LayoutShape.Free, s.Items);
            _barOff.Clear();
            if (s.BarOff != null) _barOff.AddRange(s.BarOff);
            Home = s.Place;
            _spots.Clear();
            _tileSpots.Clear();
            _opacities.Clear();
            _put.Clear();
            if (s.Pieces is { Length: > 1 })
            {
                _spots.AddRange(s.Pieces.Select(p => new Spot(p with { Format = null, Opacity = null, Hidden = false }, null)));
                _opacities.AddRange(s.Pieces.Select(p => p.Opacity));
                _put.AddRange(s.Pieces.Select(p => p.Hidden));
            }
            _activePiece = 0;
            _global = Look.From(s.Format);
            _own.Clear();
            if (s.Pieces is { Length: > 1 } && s.Pieces.Any(p => p.Format != null)) _own.AddRange(s.Pieces.Select(p => p.Format ?? new OwnFormat()));
            foreach (var item in s.Items) Tiles.Add(FromItem(item, area));
            if (s.Shape == LayoutShape.Free && s.Pieces is not { Length: > 0 } && Tiles.Any(t => t.Free != null))
            {
                _oldArea = area;
                _oldFit = FreeLayout.Fit(area, FreeLayout.FromWhole(new Size(area.Width, area.Height + ShapeLayout.HeaderAndPadding), 1));
                Stretch(area, _oldFit.Value);
            }
            LeaveHidden();
            Place();
            if (HideOrShowTiles()) Place();
            if (Home is { } at && Usual.IsFree && PieceCount == 1) _spots.Add(new Spot(at, Tiles.Count > 0 ? AreaOfPiece(0).TopLeft : null));
            Raise(nameof(NewPiece));
            RaiseLook();
            _name1 = s.External1Name; _name2 = s.External2Name; _names = s.Names;
            RaiseNames();
        }

        private CustomItemViewModel NewItem(ComponentInfo info, int span, double? opacity = null, int variant = 0, bool swapped = false) => new CustomItemViewModel(info.Id, info.Title, span, _resolve(info.Id), opacity, variant, swapped) { IsChosen = info.Id == _chosenReading };

        private void Touched() { if (PieceCount > 1) Home = null; Place(); RaiseLook(); Changed?.Invoke(); }

        private void RaiseLook()
        {
            foreach (var name in new[] { nameof(Shape), nameof(IsFree), nameof(Roomy), nameof(TextLine), nameof(Bar), nameof(CanvasSize), nameof(Columns), nameof(RowCount), nameof(DesignWidth), nameof(DesignHeight) }) Raise(name);
        }
    }
}
