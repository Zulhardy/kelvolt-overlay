using System;
using System.Collections.ObjectModel;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public sealed class CustomItemViewModel : ObservableBase
    {
        private int _span;
        public CustomItemViewModel(string id, string title, int span, TileViewModel? tile) { Id = id; Title = title; _span = span; Tile = tile; }
        public string Id { get; }
        public string Title { get; }
        /// <summary>Null for the pins block, which renders from <see cref="OverlayViewModel.Tiles"/>.</summary>
        public TileViewModel? Tile { get; }
        public int Span { get => _span; set => Set(ref _span, value); }
    }

    /// <summary>The user-arranged layout: ordered tiles plus the two info lines (which keep their original places).</summary>
    public sealed class CustomLayoutViewModel : ObservableBase
    {
        private const string TotalsId = "totalsLine", FaultId = "faultLine";
        private readonly Func<string, TileViewModel?> _resolve;
        private bool _showTotals, _showFault;
        private string _name1 = ComponentCatalog.DefaultExternal1, _name2 = ComponentCatalog.DefaultExternal2;

        public CustomLayoutViewModel(CustomLayoutSettings initial, Func<string, TileViewModel?> resolveTile)
        {
            _resolve = resolveTile;
            Load(ComponentCatalog.Sanitize(initial));
        }

        public ObservableCollection<CustomItemViewModel> Tiles { get; } = new ObservableCollection<CustomItemViewModel>();
        public event Action? Changed;

        public bool ShowTotalsLine { get => _showTotals; private set => Set(ref _showTotals, value); }
        public bool ShowFaultLine { get => _showFault; private set => Set(ref _showFault, value); }
        public int RowCount => SpanLayout.RowCount(Tiles.Select(t => t.Span).ToList());

        public string External1Name { get => _name1; set => SetName(ref _name1, "external1", value, ComponentCatalog.DefaultExternal1); }
        public string External2Name { get => _name2; set => SetName(ref _name2, "external2", value, ComponentCatalog.DefaultExternal2); }

        public bool IsEnabled(string id) => id == TotalsId ? _showTotals : id == FaultId ? _showFault : Tiles.Any(t => t.Id == id);

        public void SetEnabled(string id, bool on)
        {
            var info = ComponentCatalog.Find(id);
            if (info == null || IsEnabled(id) == on) return;
            if (id == TotalsId) ShowTotalsLine = on;
            else if (id == FaultId) ShowFaultLine = on;
            else if (on) Tiles.Add(NewItem(info, info.DefaultSpan));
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

        public void Reset()
        {
            Load(ComponentCatalog.Default);
            Touched();
        }

        public CustomLayoutSettings ToSettings()
        {
            var items = Tiles.Select(t => new LayoutItem(t.Id, t.Span)).ToList();
            if (_showTotals) items.Add(new LayoutItem(TotalsId, ComponentCatalog.Find(TotalsId)!.DefaultSpan));
            if (_showFault) items.Add(new LayoutItem(FaultId, ComponentCatalog.Find(FaultId)!.DefaultSpan));
            return new CustomLayoutSettings(items.ToArray(), _name1, _name2);
        }

        private void Load(CustomLayoutSettings s)
        {
            Tiles.Clear();
            ShowTotalsLine = false; ShowFaultLine = false;
            foreach (var item in s.Items)
            {
                if (item.Id == TotalsId) ShowTotalsLine = true;
                else if (item.Id == FaultId) ShowFaultLine = true;
                else Tiles.Add(NewItem(ComponentCatalog.Find(item.Id)!, item.Span));
            }
            _name1 = s.External1Name; _name2 = s.External2Name;
            ApplyName("external1", _name1); ApplyName("external2", _name2);
            Raise(nameof(External1Name)); Raise(nameof(External2Name));
        }

        private CustomItemViewModel NewItem(ComponentInfo info, int span) => new CustomItemViewModel(info.Id, info.Title, span, _resolve(info.Id));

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

        private void Touched() { Raise(nameof(RowCount)); Changed?.Invoke(); }
    }
}
