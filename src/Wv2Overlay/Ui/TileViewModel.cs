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
        private Brush _onAccent = Brushes.White;

        public TileViewModel(string pinLabel, Brush? accent = null)
        {
            _label = pinLabel;
            _accent = accent;
        }

        /// <summary>The fill colour for the box's current level (its Normal colour unless a limit is passed); null until the box has been styled.</summary>
        public Brush? Accent { get => _accent; set => Set(ref _accent, value); }

        /// <summary>Colour of the value text, which sits on the fill: dark on a light fill, white otherwise.</summary>
        public Brush OnAccent { get => _onAccent; set => Set(ref _onAccent, value); }

        /// <summary>False for boxes that keep their Normal colour at every level (the clock dials show their limits as zones instead).</summary>
        public virtual bool ColourByLevel => true;

        /// <summary>History and scales for the graph and meter designs; null for the pin tiles.</summary>
        public ReadingTrend? Trend { get; set; }

        /// <summary>The pin's current in amps (NaN when unknown).</summary>
        public double Value { get; set; } = double.NaN;

        /// <summary>Gauge fill, 0 (empty) to 1 (full), filling from the bottom.</summary>
        public double Fill { get => _fill; set => Set(ref _fill, value); }

        /// <summary>Small caption above the value (e.g. "worst: Pin 3"); empty for none.</summary>
        public string SubText { get => _subText; set => Set(ref _subText, value); }

        /// <summary>True while the tile warns and so is never faded.</summary>
        public bool Solid { get; set; }

        /// <summary>How far it is on its way from see-through (0) to solid (1).</summary>
        public double Solidness { get; set; }

        /// <summary>What this tile's alarm is doing.</summary>
        public Settings.AlarmPart Alarm { get; set; }

        /// <summary>True while its alarm is for the Critical number, which pulses faster and does not rest.</summary>
        public bool AlarmCritical { get; set; }

        /// <summary>The colour of its alarm, kept while it fades away.</summary>
        public Brush? AlarmBrush { get; set; }

        /// <summary>True when its text and bars are faded with its background.</summary>
        public bool FadesContent { get; set; }

        /// <summary>How much of the alarm's colour shows, 0 to 1.</summary>
        public double Glow { get; set; }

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
