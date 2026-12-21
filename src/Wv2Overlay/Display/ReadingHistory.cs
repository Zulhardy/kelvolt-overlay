using System;
using System.Collections.Generic;

namespace Wv2Overlay.Display
{
    /// <summary>The last minute of one reading, plus its highest and lowest since start-up or the last reset.</summary>
    public sealed class ReadingHistory
    {
        public static readonly TimeSpan Window = TimeSpan.FromSeconds(60);
        private readonly List<(TimeSpan At, double Value)> _samples = new();

        /// <summary>Oldest first; a NaN value is a gap (the reading was unavailable).</summary>
        public IReadOnlyList<(TimeSpan At, double Value)> Samples => _samples;

        public double Min { get; private set; } = double.NaN;
        public double Max { get; private set; } = double.NaN;

        public void Add(TimeSpan at, double value)
        {
            _samples.Add((at, value));
            int old = 0;
            while (at - _samples[old].At > Window) old++;
            _samples.RemoveRange(0, old);
            if (double.IsNaN(value)) return;
            if (!(Min <= value)) Min = value;
            if (!(Max >= value)) Max = value;
        }

        /// <summary>Highest and lowest start again from the newest sample.</summary>
        public void Reset() => Min = Max = _samples.Count > 0 ? _samples[^1].Value : double.NaN;
    }
}
