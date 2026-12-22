using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>A clock box, drawn as shift lights; <see cref="TileViewModel.ValueText"/> is whole MHz without the unit.</summary>
    public sealed class ClockTileViewModel : TileViewModel
    {
        private double _mhz = double.NaN;

        public ClockTileViewModel(string title, Brush accent, double max, double redAbove) : base(title, accent)
        {
            Max = max;
            RedAbove = redAbove;
        }

        public override bool IsDial => true;

        public override bool ColourByLevel => false;

        /// <summary>Full scale and start of the red segments, in MHz. Looks only, not safety limits.</summary>
        public double Max { get; }
        public double RedAbove { get; }

        /// <summary>NaN when the clock is unavailable.</summary>
        public double MHz { get => _mhz; set => Set(ref _mhz, value); }
    }
}
