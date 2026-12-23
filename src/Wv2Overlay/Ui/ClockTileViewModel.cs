using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>A clock box, drawn as shift lights; <see cref="TileViewModel.ValueText"/> is whole MHz without the unit.</summary>
    public sealed class ClockTileViewModel : TileViewModel
    {
        /// <summary>Where the yellow zone starts when nothing else is said: 72 % of the scale.</summary>
        public const double DefaultYellowFraction = 0.72;

        private double _mhz = double.NaN, _redAbove, _yellowAbove;
        private Brush _warningBrush = Brushes.Gold, _criticalBrush = Brushes.Red;

        public ClockTileViewModel(string title, Brush accent, double max, double redAbove) : base(title, accent)
        {
            Max = max;
            DefaultRedAbove = redAbove;
            _redAbove = redAbove;
            _yellowAbove = DefaultYellowFraction * max;
        }

        /// <summary>What the number is in; <see cref="MHz"/> holds it whatever the unit.</summary>
        public string Unit { get; init; } = "MHz";


        public override bool ColourByLevel => false;

        /// <summary>Full scale in MHz.</summary>
        public double Max { get; }

        /// <summary>Where the red segments start when the box has no Critical limit of its own. Looks only, not a safety limit.</summary>
        public double DefaultRedAbove { get; }

        /// <summary>Start of the red segments in MHz: the Critical limit when it is on, otherwise <see cref="DefaultRedAbove"/>.</summary>
        public double RedAbove { get => _redAbove; set => Set(ref _redAbove, value); }

        /// <summary>Start of the yellow segments in MHz: the Warning limit when it is on, otherwise 72 % of <see cref="Max"/>.</summary>
        public double YellowAbove { get => _yellowAbove; set => Set(ref _yellowAbove, value); }

        public Brush WarningBrush { get => _warningBrush; set => Set(ref _warningBrush, value); }
        public Brush CriticalBrush { get => _criticalBrush; set => Set(ref _criticalBrush, value); }

        /// <summary>NaN when the clock is unavailable.</summary>
        public double MHz { get => _mhz; set => Set(ref _mhz, value); }
    }
}
