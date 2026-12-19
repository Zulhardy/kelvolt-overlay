using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public sealed class TileViewModel : ObservableBase
    {
        private string _valueText = "—";
        private TileLevel _level = TileLevel.Blue;

        public TileViewModel(string pinLabel) => PinLabel = pinLabel;

        public string PinLabel { get; }
        public string ValueText { get => _valueText; set => Set(ref _valueText, value); }
        public TileLevel Level { get => _level; set => Set(ref _level, value); }
    }
}
