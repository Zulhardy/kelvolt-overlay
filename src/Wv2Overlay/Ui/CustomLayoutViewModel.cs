using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed class CustomItemViewModel : ObservableBase
    {
        private int _span;
        private double? _opacity;

        public CustomItemViewModel(string id, string title, int span, TileViewModel? tile, double? opacity = null, int variant = 0) { Id = id; Title = title; _span = span; Tile = tile; _opacity = opacity; _variant = variant; }

        private int _variant;

        /// <summary>Which of the designs the box's size offers is chosen: 0 the first, 1 the second, 2 the third where there is one (see <see cref="BoxDesigns"/>).</summary>
        public int Variant { get => _variant; set { if (Set(ref _variant, value)) { Raise(nameof(Design)); Raise(nameof(IsAlt)); } } }

        /// <summary>True when the second design is chosen.</summary>
        public bool IsAlt { get => _variant == 1; set => Variant = value ? 1 : 0; }

        public BoxDesign Design => BoxDesigns.For(Id, Shown, _variant);
        public bool HasChoice => BoxDesigns.HasChoice(Id, Shown);

        private int? _placed;

        /// <summary>The size the layout shape gives the box (a Column makes every box the column's width); null until the layout has placed it.</summary>
        public int? Placed { get => _placed; set { if (Set(ref _placed, value)) { Raise(nameof(Shown)); Raise(nameof(Design)); Raise(nameof(HasChoice)); } } }

        /// <summary>The size the box is laid out and drawn at: the one the layout placed it at, else its own.</summary>
        public int Shown => _placed ?? _span;

        /// <summary>Box-background override (0..1); null means Auto, i.e. follow the Box opacity menu setting.</summary>
        public double? Opacity { get => _opacity; set { if (Set(ref _opacity, value)) { Raise(nameof(OpacityTip)); Raise(nameof(OpacityText)); } } }

        /// <summary>Shown on the box's opacity button while editing: "Auto" or the percentage.</summary>
        public string OpacityText => _opacity is double o ? $"{o:P0}" : "Auto";

        /// <summary>S, M or L: the box's own size (a Column draws every box at the column's width, but this is still what the button changes).</summary>
        public string SizeText => _span >= ComponentCatalog.Columns ? "L" : _span >= 6 ? "M" : "S";

        public string SizeTip => "Box size: " + (SizeText == "L" ? "Large" : SizeText == "M" ? "Medium" : "Small") + " \u2013 click to change";

        public string OpacityTip => "Box opacity: " + (_opacity is double o ? $"{o:P0}" : "Auto (follows the Box opacity menu)") + " \u2013 click to change";
        public string Id { get; }
        public string Title { get; }
        /// <summary>Null for the pins block, which renders from <see cref="OverlayViewModel.Tiles"/>.</summary>
        public TileViewModel? Tile { get; }
        public int Span { get => _span; set { if (Set(ref _span, value)) { _placed = null; Raise(nameof(SizeText)); Raise(nameof(SizeTip)); Raise(nameof(Shown)); Raise(nameof(Design)); Raise(nameof(HasChoice)); } } }
    }

    /// <summary>The user-arranged layout: the ordered tiles.</summary>
    public sealed class CustomLayoutViewModel : ObservableBase
    {
        private readonly Func<string, TileViewModel?> _resolve;
        private string _name1 = ComponentCatalog.DefaultExternal1, _name2 = ComponentCatalog.DefaultExternal2;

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
                return JsonSerializer.Serialize(_saved.ToArray()) != JsonSerializer.Serialize(_baseline);
            }
        }

        public void BeginEdit() => Rebase();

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
            string name = ComponentCatalog.UniqueLayoutName("Custom " + (_saved.Count + 1), _saved.Select(l => l.Name));
            _saved.Add(new NamedCustomLayout(name, ComponentCatalog.Blank));
            _active = _saved.Count - 1;
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        public void Duplicate()
        {
            Commit();
            string name = ComponentCatalog.UniqueLayoutName(ActiveName + " copy", _saved.Select(l => l.Name));
            _saved.Insert(_active + 1, new NamedCustomLayout(name, _saved[_active].Layout));
            _active++;
            Load(_saved[_active].Layout);
            LibraryTouched();
        }

        public void Rename(string name)
        {
            string clean = ComponentCatalog.CleanLayoutName(name, "");
            if (clean.Length == 0) return;
            clean = ComponentCatalog.UniqueLayoutName(clean, _saved.Where((_, i) => i != _active).Select(l => l.Name));
            if (clean == ActiveName) return;
            _saved[_active] = _saved[_active] with { Name = clean };
            LibraryTouched();
        }

        /// <summary>Deletes the active layout and activates its neighbour. The last remaining layout cannot be deleted.</summary>
        public bool DeleteActive()
        {
            if (_saved.Count <= 1) return false;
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
        private bool _roomy = true, _textLine;

        /// <summary>How this layout arranges its boxes: Grid, Row or Column.</summary>
        public LayoutShape Shape
        {
            get => _shape;
            set { if (_shape == value) return; _shape = value; Raise(nameof(Shape)); Touched(); }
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
            set { if (_textLine == value) return; _textLine = value; Raise(nameof(TextLine)); Touched(); }
        }

        /// <summary>How many readings the ticked boxes make as text: the pin box is one for each pin.</summary>
        public int ReadingCount => TextReadings.Count(Tiles.Select(t => t.Id));

        private System.Collections.Generic.List<int> Spans() => Tiles.Select(t => t.Span).ToList();

        /// <summary>Grid columns the panel lays out on: 12, the sum of a Row, or a Column's width.</summary>
        public int Columns => ShapeLayout.Columns(_shape, Spans());
        public int RowCount => ShapeLayout.Rows(_shape, Spans());
        public double DesignWidth => _textLine ? TextLineLayout.DesignWidth(_shape, ReadingCount) : ShapeLayout.DesignWidth(_shape, Spans());
        public double DesignHeight => _textLine ? TextLineLayout.DesignHeight(_shape, ReadingCount, _roomy) : ShapeLayout.DesignHeight(_shape, Spans(), _roomy);

        /// <summary>Gives every box the size its shape puts it at.</summary>
        private void Place()
        {
            var placed = ShapeLayout.Placed(_shape, Spans());
            for (int i = 0; i < Tiles.Count; i++) Tiles[i].Placed = placed[i];
        }

        public string External1Name { get => _name1; set => SetName(ref _name1, "external1", value, ComponentCatalog.DefaultExternal1); }
        public string External2Name { get => _name2; set => SetName(ref _name2, "external2", value, ComponentCatalog.DefaultExternal2); }

        public bool IsEnabled(string id) => Tiles.Any(t => t.Id == id);

        public void SetEnabled(string id, bool on)
        {
            var info = ComponentCatalog.Find(id);
            if (info == null || IsEnabled(id) == on) return;
            if (on) Tiles.Add(NewItem(info, info.DefaultSpan));
            else Tiles.Remove(Tiles.First(t => t.Id == id));
            Touched();
        }

        public void Move(int from, int to)
        {
            if (from < 0 || to < 0 || from >= Tiles.Count || to >= Tiles.Count || from == to) return;
            Tiles.Move(from, to);
            Touched();
        }

        public void SetSpan(string id, int span)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            item.Span = Math.Min(ComponentCatalog.Columns, Math.Max(1, span));
            Touched();
        }

        /// <summary>Small → Medium → Large → Small.</summary>
        public void CycleSize(string id)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null) return;
            SetSpan(id, item.SizeText == "S" ? 6 : item.SizeText == "M" ? ComponentCatalog.Columns : 3);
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

        /// <summary>Moves the box to its next design (<paramref name="step"/> 1) or its previous one (-1), wrapping round at either end.</summary>
        public void ToggleStyle(string id, int step = 1)
        {
            var item = Tiles.FirstOrDefault(t => t.Id == id);
            if (item == null || !item.HasChoice) return;
            int count = BoxDesigns.Count(item.Id, item.Shown);
            item.Variant = ((Math.Min(item.Variant, count - 1) + step) % count + count) % count;
            Touched();
        }

        public void Reset()
        {
            Load(ComponentCatalog.Default);
            Touched();
        }

        public CustomLayoutSettings ToSettings()
        {
            var items = Tiles.Select(t => new LayoutItem(t.Id, t.Span, t.Opacity, t.IsAlt, t.Variant)).ToArray();
            return new CustomLayoutSettings(items, _name1, _name2, _shape, _roomy, _textLine);
        }

        private void Load(CustomLayoutSettings s)
        {
            Tiles.Clear();
            foreach (var item in s.Items)
                Tiles.Add(NewItem(ComponentCatalog.Find(item.Id)!, item.Span, item.Opacity, item.Chosen));
            _shape = s.Shape; _roomy = s.Roomy; _textLine = s.TextLine;
            Place();
            Raise(nameof(Shape)); Raise(nameof(Roomy)); Raise(nameof(TextLine)); Raise(nameof(ReadingCount)); Raise(nameof(Columns)); Raise(nameof(RowCount)); Raise(nameof(DesignWidth)); Raise(nameof(DesignHeight));
            _name1 = s.External1Name; _name2 = s.External2Name;
            ApplyName("external1", _name1); ApplyName("external2", _name2);
            Raise(nameof(External1Name)); Raise(nameof(External2Name));
        }

        private CustomItemViewModel NewItem(ComponentInfo info, int span, double? opacity = null, int variant = 0) => new CustomItemViewModel(info.Id, info.Title, span, _resolve(info.Id), opacity, variant);

        private void SetName(ref string field, string tileId, string value, string fallback)
        {
            string clean = ComponentCatalog.CleanName(value, fallback);
            if (field == clean) return;
            field = clean;
            ApplyName(tileId, clean);
            Raise(tileId == "external1" ? nameof(External1Name) : nameof(External2Name));
            Touched();
        }

        private void ApplyName(string tileId, string name) { var t = _resolve(tileId); if (t != null) t.PinLabel = name; }

        private void Touched() { Place(); Raise(nameof(ReadingCount)); Raise(nameof(Columns)); Raise(nameof(RowCount)); Raise(nameof(DesignWidth)); Raise(nameof(DesignHeight)); Changed?.Invoke(); }
    }
}
