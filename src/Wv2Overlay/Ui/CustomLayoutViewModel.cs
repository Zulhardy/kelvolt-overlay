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

        private bool _swapped;
        /// <summary>The two halves of a Medium design are the other way round.</summary>
        public bool Swapped { get => _swapped; set => Set(ref _swapped, value); }
        public bool CanSwap => BoxDesigns.CanSwap(Design);

        private int _variant;

        /// <summary>Which of the designs the box's size offers is chosen: 0 the first, 1 the second, 2 the third where there is one (see <see cref="BoxDesigns"/>).</summary>
        public int Variant { get => _variant; set { if (Set(ref _variant, value)) { Raise(nameof(Design)); Raise(nameof(CanSwap)); Raise(nameof(IsAlt)); } } }

        /// <summary>True when the second design is chosen.</summary>
        public bool IsAlt { get => _variant == 1; set => Variant = value ? 1 : 0; }

        public BoxDesign Design => BoxDesigns.For(Id, Shown, _variant);
        public bool HasChoice => BoxDesigns.HasChoice(Id, Shown);

        private int? _placed;

        /// <summary>The size the layout shape gives the box (a Column makes every box the column's width); null until the layout has placed it.</summary>
        public int? Placed { get => _placed; set { if (Set(ref _placed, value)) { Raise(nameof(Shown)); Raise(nameof(Design)); Raise(nameof(CanSwap)); Raise(nameof(HasChoice)); RaiseSize(); } } }

        private Rect? _free;

        /// <summary>Where the Free layout puts the box, in design units; null until it has been placed there once.</summary>
        public Rect? Free { get => _free; set { if (Set(ref _free, value)) Raise(nameof(Box)); } }

        /// <summary><see cref="Free"/> for binding.</summary>
        public Rect Box => _free ?? new Rect();

        /// <summary>True for an alert that is written as plain text, as a layout set to "Text line" is.</summary>
        public bool IsText { get; init; }

        /// <summary>True for an alert drawn as a strip, as a reading on the bar is.</summary>
        public bool IsBar { get; init; }

        /// <summary>Whose colours an alert that is not a tile is written in.</summary>
        public ReadingView Ink { get; init; } = ReadingView.Text;

        private bool _sizedByBox;

        /// <summary>True in the Free layout, where the S/M/L button reads the box's width rather than its grid size.</summary>
        public bool SizedByBox { set { if (_sizedByBox == value) return; _sizedByBox = value; RaiseSize(); } }

        private void RaiseSize() { Raise(nameof(SizeText)); Raise(nameof(SizeTip)); }

        /// <summary>The size the box is laid out and drawn at: the one the layout placed it at, else its own.</summary>
        public int Shown => _placed ?? _span;

        /// <summary>Box-background override (0..1); null means Auto, i.e. follow the Box opacity menu setting.</summary>
        public double? Opacity { get => _opacity; set { if (Set(ref _opacity, value)) { Raise(nameof(OpacityTip)); Raise(nameof(OpacityText)); } } }

        private bool? _fade;

        /// <summary>Whether the text and bars fade along with the tile; null means Auto, i.e. follow the setting of the whole overlay.</summary>
        public bool? Fade { get => _fade; set => Set(ref _fade, value); }

        /// <summary>Shown on the box's opacity button while editing: "Auto" or the percentage.</summary>
        public string OpacityText => _opacity is double o ? $"{o:P0}" : "Auto";

        /// <summary>S, M or L: the box's own size (a Column draws every box at the column's width, but this is still what the button changes).</summary>
        public string SizeText => SizeClass >= ComponentCatalog.Columns ? "L" : SizeClass >= 6 ? "M" : "S";

        private int SizeClass => _sizedByBox ? Shown : _span;

        public string SizeTip => "Tile size: " + (SizeText == "L" ? "Large" : SizeText == "M" ? "Medium" : "Small") + " \u2013 click to change";

        public string OpacityTip => "Tile opacity: " + (_opacity is double o ? $"{o:P0}" : "Auto (follows the Appearance page)") + " \u2013 click to change";
        public string Id { get; }
        public string Title { get; }
        /// <summary>Null for the pins block, which renders from <see cref="OverlayViewModel.Tiles"/>.</summary>
        public TileViewModel? Tile { get; }
        public int Span { get => _span; set { if (Set(ref _span, value)) { _placed = null; Raise(nameof(SizeText)); Raise(nameof(SizeTip)); Raise(nameof(Shown)); Raise(nameof(Design)); Raise(nameof(CanSwap)); Raise(nameof(HasChoice)); } } }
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

        /// <summary>Which preset the active layout is; null for one of the user's own.</summary>
        public string? Preset => _saved[_active].Preset;

        /// <summary>How many of the layouts are presets; they come first.</summary>
        public int PresetCount => _saved.Count(l => l.Preset != null);

        /// <summary>The active layout as the app makes it, with this layout's names; null when it is not a preset.</summary>
        private NamedCustomLayout? Original => Presets.Find(Preset) is { } p
            ? p with { Layout = ComponentCatalog.Sanitize(p.Layout) with { External1Name = _name1, External2Name = _name2, Names = _names } } : null;

        public bool PresetChanged => Original is { } original && !Same(new[] { _saved[_active] with { Layout = ToSettings() } }, new[] { original });

        /// <summary>Puts the active preset back as the app makes it. Until it is saved this can be undone like any other change.</summary>
        public void RestorePreset()
        {
            if (Original is not { } original) return;
            _saved[_active] = original;
            Load(original.Layout);
            LibraryTouched();
        }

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
                return !Same(_saved, _baseline);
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
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        public void EndEdit()
        {
            if (HasUnsavedChanges) Discard();
            _baseline = null;
            if (HideOrShowTiles()) Touched();
        }

        private void Rebase()
        {
            Commit();
            _baseline = _saved.ToArray();
            _baselineActive = _active;
        }

        public void SwitchTo(int index)
        {
            if (index < 0 || index >= _saved.Count || index == _active) return;
            bool clean = _baseline != null && !HasUnsavedChanges;
            Commit();
            _active = index;
            if (clean) _baselineActive = index;   // picking a layout is not an edit
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        public void New()
        {
            Commit();
            string name = ComponentCatalog.UniqueLayoutName("Custom " + (_saved.Count - PresetCount + 1), _saved.Select(l => l.Name));
            _saved.Add(new NamedCustomLayout(name, ComponentCatalog.Blank));
            _active = _saved.Count - 1;
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        public void Duplicate()
        {
            Commit();
            string name = ComponentCatalog.UniqueLayoutName(ActiveName + " copy", _saved.Select(l => l.Name));
            var copy = new NamedCustomLayout(name, _saved[_active].Layout);
            _active = Math.Max(_active + 1, PresetCount);   // below the presets, which stay together
            _saved.Insert(_active, copy);
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        public void Rename(string name)
        {
            string clean = ComponentCatalog.CleanLayoutName(name, "");
            if (clean.Length == 0 || clean == ActiveName || Preset != null) return;
            clean = ComponentCatalog.UniqueLayoutName(clean, _saved.Where((_, i) => i != _active).Select(l => l.Name));
            if (clean == ActiveName) return;
            _saved[_active] = _saved[_active] with { Name = clean };
            LibraryTouched();
        }

        /// <summary>Deletes the active layout and activates its neighbour. A preset and the last remaining layout cannot be deleted.</summary>
        public bool DeleteActive()
        {
            if (_saved.Count <= 1 || Preset != null) return false;
            _saved.RemoveAt(_active);
            _active = Math.Min(_active, _saved.Count - 1);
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

        private LayoutShape _shape = LayoutShape.Grid;
        private bool _roomy = true, _textLine, _bar;

        // ---- WireView tiles without a WireView ----------------------------------------------------------

        private static readonly string[] WireViewTiles = { "onboardIn", "onboardOut", "external1", "external2" };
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

        /// <summary>The design width of the bar, which the view model knows how to measure.</summary>
        public Func<double>? BarWidth { get; set; }

        /// <summary>The same with nothing left out (see <see cref="FullDesignSize"/>).</summary>
        public Func<double>? FullBarWidth { get; set; }

        /// <summary>The design size of the text line, and the same with nothing left out.</summary>
        public Func<Size>? TextSize { get; set; }
        public Func<Size>? FullTextSize { get; set; }

        /// <summary>One line that is as wide as its readings, and shrinks to the screen instead of running off it.</summary>
        public bool FitsScreen => _bar || (_textLine && _shape == LayoutShape.Row);

        /// <summary>True when the readings are shown as a one-line bar.</summary>
        public bool Bar
        {
            get => _bar;
            set
            {
                if (_bar == value || (value && IsFree)) return;
                _bar = value;
                if (value && _textLine) { _textLine = false; Raise(nameof(TextLine)); }
                Raise(nameof(Bar)); Touched();
            }
        }

        /// <summary>Something that changes how wide the content is, with nothing for the layout itself to save.</summary>
        public void Remeasure() { Raise(nameof(DesignWidth)); Changed?.Invoke(); }

        /// <summary>How this layout arranges its boxes: Grid, Row or Column.</summary>
        public LayoutShape Shape
        {
            get => _shape;
            set
            {
                if (_shape == value) return;
                if (value == LayoutShape.Free)
                {
                    if (Tiles.All(t => t.Free == null)) FreeFromCurrent();
                    if (_textLine) { _textLine = false; Raise(nameof(TextLine)); }
                    if (_bar) { _bar = false; Raise(nameof(Bar)); }
                }
                _shape = value;
                if (PieceCount > 1) { PlaceNewBoxes(); Arranged(); }
                Raise(nameof(Shape)); Raise(nameof(IsFree)); Touched();
            }
        }

        /// <summary>True for the taller box size (today's look), false for compact.</summary>
        public bool Roomy
        {
            get => _roomy;
            set { if (_roomy == value) return; _roomy = value; Raise(nameof(Roomy)); Touched(); }
        }

        /// <summary>True when every reading is shown as plain text in one compact line (or list) instead of boxes.</summary>
        public bool TextLine
        {
            get => _textLine;
            set
            {
                if (_textLine == value || (value && IsFree)) return;
                _textLine = value;
                if (value && _bar) { _bar = false; Raise(nameof(Bar)); }
                Raise(nameof(TextLine)); Touched();
            }
        }

        // ---- Free placement -----------------------------------------------------------------------------

        private Size _canvas;                 // design units; zero until there is a free arrangement
        private bool _snap = true;

        public bool IsFree => _shape == LayoutShape.Free;

        /// <summary>The area the free boxes are placed in, in design units.</summary>
        public Size CanvasSize => _canvas;

        public bool SnapToGrid
        {
            get => _snap;
            set { if (_snap == value) return; _snap = value; Raise(nameof(SnapToGrid)); Touched(); }
        }

        private bool HasCanvas => _canvas.Width > 0 && _canvas.Height > 0;

        /// <summary>Gives every box the place it has in the current shape, so switching to Free moves nothing.</summary>
        private void FreeFromCurrent()
        {
            if (PieceCount > 1)
            {
                double top = 0, widest = 0;
                for (int p = 0; p < PieceCount; p++)
                {
                    var tiles = TilesOf(p);
                    if (tiles.Count == 0) continue;
                    var own = tiles.Select(t => t.Span).ToList();
                    var size = PieceSize(p);
                    var places = FreeLayout.FromSpans(ShapeLayout.Placed(ShapeOf(p), own), ColumnsOf(p), size);
                    for (int i = 0; i < tiles.Count; i++) tiles[i].Free = Rect.Offset(places[i], 0, top);
                    top += size.Height; widest = Math.Max(widest, size.Width);
                }
                _canvas = new Size(widest, top);
                return;
            }
            var spans = Spans();
            _canvas = new Size(ShapeLayout.DesignWidth(_shape, spans), ShapeLayout.DesignHeight(_shape, spans, _roomy) - ShapeLayout.HeaderAndPadding);
            var boxes = FreeLayout.FromSpans(ShapeLayout.Placed(_shape, spans), ShapeLayout.Columns(_shape, spans), _canvas);
            for (int i = 0; i < Tiles.Count; i++) Tiles[i].Free = boxes[i];
        }

        /// <summary>Finds a place for any box that has none (just ticked, or a file without positions).</summary>
        private void PlaceNewBoxes()
        {
            if (!IsFree) return;
            if (!HasCanvas)   // an empty layout keeps its area: the user may be making room before adding tiles
            {
                var shape = _shape; _shape = LayoutShape.Grid;
                FreeFromCurrent();
                _shape = shape;
                return;
            }
            foreach (var tile in Tiles.Where(t => t.Free == null))
            {
                if (PieceCount > 1)
                {
                    var own = AllTiles().Where(t => t.Piece == tile.Piece && t.Free != null).ToList();
                    var spot = new Rect(Bounds(own).X, own.Count > 0 ? Bounds(own).Bottom : _canvas.Height, tile.Span * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.RoomyRow);
                    tile.Free = own.Count > 0 ? PieceLayout.Against(spot, FreeBoxes(own), _snap) : spot;
                    Arranged();
                    continue;
                }
                var taken = Tiles.Where(t => t.Free != null).Select(t => t.Box).ToList();
                (var box, _canvas) = FreeLayout.Add(taken, new Size(tile.Span * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.RoomyRow), _canvas);
                tile.Free = box;
            }
        }

        public void MoveBox(string id, Rect start, Vector delta) => SetBox(id, FreeLayout.Move(start, delta, _canvas, _snap));

        public void ResizeBox(string id, Rect start, ResizeEdge edge, Vector delta) => SetBox(id, FreeLayout.Resize(start, edge, delta, _canvas, _snap));

        /// <summary>A box was let go (after a move or a resize): it must not be left covering another.</summary>
        public void Settle(string id, ResizeEdge edge)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null || !IsFree) return;
            var before = item.Box;
            var canvas = _canvas;
            PartFromOthers(item, edge);
            if (PieceCount > 1) Arranged();
            if (item.Box != before || _canvas != canvas) Touched();
        }

        private void PartFromOthers(CustomItemViewModel item, ResizeEdge edge)
        {
            var others = Tiles.Where(t => t != item && t.Free != null).Select(t => t.Box).ToList();
            var box = edge == ResizeEdge.Move ? item.Box : FreeLayout.StopAt(item.Box, others, edge);
            (var spot, _canvas) = FreeLayout.Settle(box, others, _canvas);
            item.Free = spot;
        }

        private void SetBox(string id, Rect box)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null || !IsFree || item.Free == box) return;
            item.Free = box;
            Touched();
        }

        /// <summary>More or less room around the boxes (dragging the window's edge while editing); never smaller than they cover.</summary>
        public void SetCanvas(Size size)
        {
            var boxes = Tiles.Where(t => t.Free != null).Select(t => t.Box).ToList();
            var canvas = new Size(Math.Max(size.Width, boxes.Count == 0 ? FreeLayout.MinWidth : boxes.Max(b => b.Right)),
                                  Math.Max(size.Height, boxes.Count == 0 ? FreeLayout.MinHeight : boxes.Max(b => b.Bottom)));
            if (!IsFree || canvas == _canvas) return;
            _canvas = canvas;
            Touched();
        }

        /// <summary>Stretches the canvas and every box with it, so the arrangement matches a window that was resized out of proportion.</summary>
        public void FitCanvas(Size size)
        {
            if (!IsFree || !HasCanvas || size.Width <= 0 || size.Height <= 0 || size == _canvas) return;
            double fx = size.Width / _canvas.Width, fy = size.Height / _canvas.Height;
            foreach (var tile in AllTiles())
                if (tile.Free is Rect b) tile.Free = new Rect(b.X * fx, b.Y * fy, b.Width * fx, b.Height * fy);
            _canvas = size;
            Touched();
        }

        public void StartFrom(FreeStart start)
        {
            if (!IsFree) return;
            foreach (var tile in AllTiles()) tile.Piece = 0;      // the shape is one piece
            Renumber();
            // one size for all, so the shape comes out even: the size most boxes have now (a tie goes to the bigger)
            int span = Tiles.GroupBy(t => t.Shown).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key).Select(g => g.Key).FirstOrDefault();
            var size = new Size(span * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.RoomyRow);
            (var boxes, _canvas) = FreeLayout.Arrange(start, Tiles.Select(_ => size).ToList());
            for (int i = 0; i < Tiles.Count; i++) Tiles[i].Free = boxes[i];
            Touched();
            Started?.Invoke(start);
        }

        /// <summary>A starting shape was chosen: the window moves to the corner or edge of the screen it is meant for.</summary>
        public event Action<FreeStart>? Started;

        /// <summary>A size button press in Free: the standard size, growing the canvas if it has to.</summary>
        private void ResizeToStandard(CustomItemViewModel item, int span)
        {
            var box = item.Box;
            double w = span * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, h = ShapeLayout.RoomyRow;
            _canvas = new Size(Math.Max(_canvas.Width, w), Math.Max(_canvas.Height, box.Y + h));
            item.Free = new Rect(Math.Min(box.X, _canvas.Width - w), box.Y, w, h);
            if (PieceCount > 1)
            {
                var own = AllTiles().Where(t => t.Piece == item.Piece && t.Free != null).ToList();
                item.Free = new Rect(box.X, box.Y, w, h);
                var made = PieceLayout.MakeRoom(FreeBoxes(own), own.IndexOf(item));
                for (int i = 0; i < own.Count; i++) own[i].Free = made[i];
                Arranged();
                return;
            }
            PartFromOthers(item, ResizeEdge.Move);
        }

        private System.Collections.Generic.List<int> Spans() => Tiles.Select(t => t.Span).ToList();

        /// <summary>Grid columns the panel lays out on: 12, the sum of a Row, or a Column's width.</summary>
        public int Columns => ShapeLayout.Columns(_shape, Spans());
        public int RowCount => ShapeLayout.Rows(_shape, Spans());
        public double DesignWidth => IsFree ? _canvas.Width : _bar && BarWidth != null ? BarWidth() : _textLine && TextSize != null ? TextSize().Width : ShapeLayout.DesignWidth(_shape, Spans());
        public double DesignHeight => IsFree ? ShapeLayout.HeaderAndPadding + _canvas.Height : _bar ? BarLayout.DesignHeight : _textLine && TextSize != null ? TextSize().Height : ShapeLayout.DesignHeight(_shape, Spans(), _roomy);

        /// <summary>
        /// The design size with everything the layout has, also what is left out for now: the WireView tiles without a WireView, and a bar's FPS readings
        /// before they are set up. The window is saved at this size, so what happens to be missing never wears it away.
        /// </summary>
        public Size FullDesignSize
        {
            get
            {
                if (IsFree) return new Size(DesignWidth, DesignHeight);
                if (_bar && FullBarWidth != null) return new Size(FullBarWidth(), DesignHeight);
                var tiles = AllTiles();
                var spans = tiles.Select(t => t.Span).ToList();
                if (_textLine && FullTextSize != null) return FullTextSize();
                return new Size(ShapeLayout.DesignWidth(_shape, spans), ShapeLayout.DesignHeight(_shape, spans, _roomy));
            }
        }

        /// <summary>Gives every box the size its shape puts it at.</summary>
        private void Place()
        {
            if (IsFree)
            {
                PlaceNewBoxes();
                foreach (var tile in Tiles) { tile.Placed = FreeLayout.SpanFor(tile.Box.Width); tile.SizedByBox = true; }
                return;
            }
            for (int p = 0; p < PieceCount; p++)
            {
                var tiles = TilesOf(p);
                var placed = ShapeLayout.Placed(ShapeOf(p), tiles.Select(t => t.Span).ToList());
                for (int i = 0; i < tiles.Count; i++) { tiles[i].Placed = placed[i]; tiles[i].SizedByBox = false; }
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

        public void SetEnabled(string id, bool on)
        {
            var info = ComponentCatalog.Find(id);
            if (info == null || IsEnabled(id) == on) return;
            string group = BarOrder.GroupOf(id);
            if (on) { Tiles.Add(NewReading(info)); Forget(group); }
            else
            {
                var last = ToItem(AllTiles().First(t => t.Id == id));
                TakeOut(id);
                if (_bar && !IsGroupOn(group)) _barOff.Add(last);      // the same as switching the group off
                Renumber();
                Arranged();
            }
            HideOrShowTiles();
            Touched();
        }

        /// <summary>A reading that is switched on goes to the piece last pointed at.</summary>
        private CustomItemViewModel NewReading(ComponentInfo info)
        {
            var tile = NewItem(info, info.DefaultSpan);
            tile.Piece = _activePiece;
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
            _barOrder = clean;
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

        private string? _markedGroup;

        /// <summary>The group outlined on the bar because Settings is moving or changing it; null for none.</summary>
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

        public bool IsGroupOn(string group) => AllTiles().Any(t => BarOrder.GroupOf(t.Id) == group);

        /// <summary>What a group shows; when it is off, what switching it on brings: the readings it had, or the first one of a group never used.</summary>
        public System.Collections.Generic.IReadOnlyList<string> GroupList(string group)
        {
            var ids = BarReadings(group);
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
                    Tiles.Add(_barOff.FirstOrDefault(i => i.Id == id) is { } had ? BackFromBarOff(had) : NewReading(ComponentCatalog.Find(id)!));
                Forget(group);
            }
            else
            {
                var own = AllTiles().Where(t => BarOrder.GroupOf(t.Id) == group).ToList();
                _barOff.AddRange(own.Select(ToItem));
                foreach (var tile in own) TakeOut(tile.Id);
                Renumber();
            }
            HideOrShowTiles();
            Touched();
        }

        /// <summary>A reading as it was. Its place in Free is kept only if that still fits: the other boxes may have moved; without one, it gets a new place.</summary>
        private CustomItemViewModel BackFromBarOff(LayoutItem had)
        {
            var tile = FromItem(had);
            tile.Piece = Math.Min(tile.Piece, PieceCount - 1);
            if (tile.Free is Rect box && (box.Width < FreeLayout.MinWidth || box.Height < FreeLayout.MinHeight || AllTiles().Any(t => t.Free is Rect b && FreeLayout.Overlaps(b, box))))
                tile.Free = null;
            return tile;
        }

        private void Forget(string group) => _barOff.RemoveAll(i => BarOrder.GroupOf(i.Id) == group);

        public void SetSpan(string id, int span)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            item.Span = Math.Min(ComponentCatalog.Columns, Math.Max(1, span));
            if (IsFree) ResizeToStandard(item, item.Span);
            Touched();
        }

        /// <summary>Small → Medium → Large → Small.</summary>
        public void CycleSize(string id)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            SetSpan(id, item.SizeText == "S" ? 6 : item.SizeText == "M" ? ComponentCatalog.Columns : ComponentCatalog.Small);
        }

        private static readonly double?[] OpacityCycle = { null, 0.25, 0.5, 0.75, 1.0 };

        /// <summary>Auto → 25% → 50% → 75% → 100% → Auto.</summary>
        public void CycleOpacity(string id)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            int at = Array.FindIndex(OpacityCycle, v => v == item.Opacity);
            SetOpacity(id, OpacityCycle[(at + 1) % OpacityCycle.Length]);
        }

        public void SetOpacity(string id, double? opacity)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            item.Opacity = opacity is double o ? Math.Min(1.0, Math.Max(OverlaySettings.MinBoxOpacity, o)) : null;
            Touched();
        }

        /// <param name="fade">Null puts it back on Auto.</param>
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
            int count = BoxDesigns.Count(item.Id, item.Shown);
            item.Variant = ((Math.Min(item.Variant, count - 1) + step) % count + count) % count;
            Touched();
        }

        /// <summary>Changes the two halves of a Medium design over.</summary>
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

        public CustomLayoutSettings ToSettings()
        {
            var items = AllTiles().Select(ToItem).ToArray();
            return new CustomLayoutSettings(items, _name1, _name2, _shape, _roomy, _textLine, _canvas.Width, _canvas.Height, _snap, _bar,
                BarOrder.ToSave(_barOrder, _bar, items), _barOff.Count > 0 ? _barOff.ToArray() : null, _names,
                PieceCount > 1 ? _places.ToArray() : null);
        }

        private LayoutItem ToItem(CustomItemViewModel t) => new LayoutItem(t.Id, t.Span, t.Opacity, t.IsAlt, t.Variant, Fractions(t.Free), t.Swapped, t.Fade, t.Piece);

        private CustomItemViewModel FromItem(LayoutItem item)
        {
            var tile = NewItem(ComponentCatalog.Find(item.Id)!, item.Span, item.Opacity, item.Chosen, item.Swapped);
            tile.Fade = item.Fade;
            tile.Piece = item.Piece;
            if (item.Box is FreeBox b && HasCanvas) tile.Free = new Rect(b.X * _canvas.Width, b.Y * _canvas.Height, b.W * _canvas.Width, b.H * _canvas.Height);
            return tile;
        }

        private FreeBox? Fractions(Rect? box) => box is Rect b && HasCanvas
            ? new FreeBox(b.X / _canvas.Width, b.Y / _canvas.Height, b.Width / _canvas.Width, b.Height / _canvas.Height) : null;

        private void Load(CustomLayoutSettings s)
        {
            Tiles.Clear();
            _hidden.Clear();
            _canvas = s.FreeWidth > 0 && s.FreeHeight > 0 ? new Size(s.FreeWidth, s.FreeHeight) : new Size();
            _barOrder = s.BarOrder ?? BarOrder.Unsaved(s.Bar && s.Shape != LayoutShape.Free, s.Items);
            _barOff.Clear();
            if (s.BarOff != null) _barOff.AddRange(s.BarOff);
            _places.Clear();
            if (s.Pieces != null) _places.AddRange(s.Pieces);
            _activePiece = 0;
            foreach (var item in s.Items) Tiles.Add(FromItem(item));
            // a Free layout from a file without places is laid out afresh, as a grid
            if (s.Shape == LayoutShape.Free && Tiles.Count > 0 && Tiles.All(t => t.Free == null)) _canvas = new Size();
            _shape = s.Shape; _roomy = s.Roomy; _textLine = s.TextLine && s.Shape != LayoutShape.Free; _bar = s.Bar && s.Shape != LayoutShape.Free; _snap = s.SnapToGrid;
            Place();
            if (HideOrShowTiles()) Place();
            Raise(nameof(IsFree)); Raise(nameof(SnapToGrid)); Raise(nameof(CanvasSize));
            Raise(nameof(Shape)); Raise(nameof(Roomy)); Raise(nameof(TextLine)); Raise(nameof(Bar)); Raise(nameof(Columns)); Raise(nameof(RowCount)); Raise(nameof(DesignWidth)); Raise(nameof(DesignHeight));
            _name1 = s.External1Name; _name2 = s.External2Name; _names = s.Names;
            RaiseNames();
        }

        private CustomItemViewModel NewItem(ComponentInfo info, int span, double? opacity = null, int variant = 0, bool swapped = false) => new CustomItemViewModel(info.Id, info.Title, span, _resolve(info.Id), opacity, variant, swapped) { IsChosen = info.Id == _chosenReading };

        private void Touched() { Place(); Raise(nameof(CanvasSize)); Raise(nameof(Columns)); Raise(nameof(RowCount)); Raise(nameof(DesignWidth)); Raise(nameof(DesignHeight)); Changed?.Invoke(); }
    }
}
