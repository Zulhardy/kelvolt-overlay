using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    public class TileViewModel : ObservableBase
    {
        private string _valueText = "—";
        private BoxLevel _level = BoxLevel.Normal;

        private double _fill;
        private string _subText = "";
        private string _label;
        private double _boxOpacity = 1.0, _contentOpacity = 1.0;

        private Brush? _accent;
        private Brush _onAccent = Brushes.White, _labelBrush = Brushes.White, _valueBrush = Brushes.White;

        public TileViewModel(string pinLabel, Brush? accent = null)
        {
            _label = pinLabel;
            _accent = accent;
        }

        /// <summary>The fill colour for the box's current level (its Normal colour unless a limit is passed); null until the box has been styled.</summary>
        public Brush? Accent { get => _accent; set => Set(ref _accent, value); }

        /// <summary>Colour of the value text, which sits on the fill: dark on a light fill, white otherwise.</summary>
        public Brush OnAccent { get => _onAccent; set => Set(ref _onAccent, value); }

        /// <summary>
        /// Colour of the value text near the bottom of the box: like <see cref="OnAccent"/> once the fill has risen to it, white while the fill is still
        /// below it (dark text there would sit on the dark box).
        /// </summary>
        public Brush ValueBrush { get => _valueBrush; set => Set(ref _valueBrush, value); }

        /// <summary>Colour of the title: like <see cref="OnAccent"/> when the fill reaches up to it, white otherwise.</summary>
        public Brush LabelBrush { get => _labelBrush; set => Set(ref _labelBrush, value); }

        /// <summary>False for boxes that keep their Normal colour at every level (the clock dials show their limits as zones instead).</summary>
        public virtual bool ColourByLevel => true;

        /// <summary>True for boxes drawn as a dial instead of a fill bar.</summary>
        public virtual bool IsDial => false;

        /// <summary>History and scales for the graph and meter designs; null for the pin tiles.</summary>
        public ReadingTrend? Trend { get; set; }

        /// <summary>The pin's current in amps (NaN when unknown).</summary>
        public double Value { get; set; } = double.NaN;

        /// <summary>Gauge fill, 0 (empty) to 1 (full), filling from the bottom.</summary>
        public double Fill { get => _fill; set => Set(ref _fill, value); }

        /// <summary>Small caption above the value (e.g. "worst: Pin 3"); empty for none.</summary>
        public string SubText { get => _subText; set => Set(ref _subText, value); }

        /// <summary>Opacity of this box's background (the fill bar and text stay solid).</summary>
        public double BoxOpacity { get => _boxOpacity; set => Set(ref _boxOpacity, value); }

        /// <summary>Opacity of the text and fill bar; follows <see cref="BoxOpacity"/> only when "Also fade text and bars" is on.</summary>
        public double ContentOpacity { get => _contentOpacity; set => Set(ref _contentOpacity, value); }

        public string PinLabel { get => _label; set => Set(ref _label, value); }
        public string ValueText { get => _valueText; set => Set(ref _valueText, value); }
        public BoxLevel Level { get => _level; set => Set(ref _level, value); }
    }

    /// <summary>One fault line: the label plus OK / LOGGED (cleared but latched in the log) / FAULT.</summary>
    public sealed class FaultViewModel : ObservableBase
    {
        private static readonly Brush Green = Frozen("#2ECC71"), Amber = Frozen("#F2C200"), Red = Frozen("#E5483B"), Grey = Frozen("#7F8C99");
        private string _stateText = "—";
        private Brush _stateBrush = Grey;

        public FaultViewModel(string label) => Label = label;

        public string Label { get; }
        public string StateText { get => _stateText; private set => Set(ref _stateText, value); }
        public Brush StateBrush { get => _stateBrush; private set => Set(ref _stateBrush, value); }

        public void Show(bool? active, bool logged)
        {
            if (active == null) { StateText = "—"; StateBrush = Grey; }
            else if (active.Value) { StateText = "FAULT"; StateBrush = Red; }
            else if (logged) { StateText = "LOGGED"; StateBrush = Amber; }
            else { StateText = "OK"; StateBrush = Green; }
        }

        internal static Brush Frozen(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }
    }
}
