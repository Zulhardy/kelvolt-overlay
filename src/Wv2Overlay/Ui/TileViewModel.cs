using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public sealed class TileViewModel : ObservableBase
    {
        private string _valueText = "—";
        private TileLevel _level = TileLevel.Blue;

        private double _fill;

        public TileViewModel(string pinLabel) => PinLabel = pinLabel;

        /// <summary>Gauge fill, 0 (empty) to 1 (full), filling from the bottom.</summary>
        public double Fill { get => _fill; set => Set(ref _fill, value); }

        public string PinLabel { get; }
        public string ValueText { get => _valueText; set => Set(ref _valueText, value); }
        public TileLevel Level { get => _level; set => Set(ref _level, value); }
    }
}
