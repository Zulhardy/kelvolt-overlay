using System;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    /// <summary>What a graph or meter needs to know about one reading: its history, unit, fixed scales and line colour.</summary>
    public sealed class ReadingTrend
    {
        public ReadingTrend(string unit, double low, double high, string color, double? meterLow = null, double? meterHigh = null)
        {
            Unit = unit;
            Low = low;
            High = high;
            MeterLow = meterLow ?? low;
            MeterHigh = meterHigh ?? high;
            DefaultLineColor = color;
            Line = FaultViewModel.Frozen(color);
        }

        public ReadingHistory History { get; } = new ReadingHistory();

        /// <summary>The time the graph of this reading covers: ten seconds when it plots every frame, else it follows how fast the reading updates.</summary>
        public TimeSpan Span => Frames.Count > 1 ? GraphTime.FrameSpan : GraphTime.SpanOf(History);

        /// <summary>One point per frame, oldest first, drawn in place of the history's line; empty for readings that are not per frame.</summary>
        public System.Collections.Generic.IReadOnlyList<(TimeSpan At, double Value)> Frames { get; set; } = Array.Empty<(TimeSpan, double)>();
        public string Unit { get; }

        /// <summary>Graph scale; widened when the data goes outside it.</summary>
        public double Low { get; }
        public double High { get; }

        /// <summary>VU meter ends (voltage zooms in, or the bars would hardly move).</summary>
        public double MeterLow { get; }
        public double MeterHigh { get; }

        /// <summary>The line's colour (<c>#RRGGBB</c>) before the user changes the box's colour.</summary>
        public string DefaultLineColor { get; }

        public Brush Line { get; private set; }

        /// <summary>Draws the line in another colour; the graphs pick it up when the overlay repaints.</summary>
        public void SetLine(string hex) => Line = FaultViewModel.Frozen(hex);

        /// <summary>A second reading drawn on the same graph as a thinner dashed line (the 1% low under FPS, the average under the slowest frame); null for none.</summary>
        public ReadingTrend? Secondary { get; set; }

        /// <summary>True when the graph's vertical scale fits what is on the graph (the last minute) instead of staying at the fixed <see cref="Low"/> to <see cref="High"/>.</summary>
        public bool AutoScale { get; set; }

        /// <summary>With <see cref="AutoScale"/>: the narrowest range worth drawing, so small wobbles are not blown up (null: 30 % of the highest value, at least 5).</summary>
        public double? MinSpan { get; set; }

        /// <summary>With <see cref="AutoScale"/>: keep zero at the bottom (frame times, power).</summary>
        public bool ZeroFloor { get; set; }

        /// <summary>Seconds between looks at the last minute to refit an <see cref="AutoScale"/> graph; the scale eases to each new fit over a few seconds.</summary>
        public const double FitEvery = 15;
        private const double EaseSeconds = 1.5;

        private double _nextCheck = double.NaN, _lastStep, _shownLow, _shownHigh, _targetLow, _targetHigh;
        private bool _fitted;

        /// <summary>The eased scale of a self-fitting graph; null until the first fit (15 s after the first sample), when the fixed scale is used.</summary>
        public (double Low, double High)? FittedScale => _fitted ? (_shownLow, _shownHigh) : null;

        /// <summary>Call after each new sample: refits every <see cref="FitEvery"/> seconds, eases the shown scale towards the fit, and widens at once if a value falls outside it.</summary>
        public void UpdateScale(double now)
        {
            if (!AutoScale || History.Samples.Count == 0) return;
            if (double.IsNaN(_nextCheck)) { _nextCheck = now + FitEvery; _lastStep = now; return; }
            bool due = now >= _nextCheck;
            if (_fitted && NewestExtremes() is { } n && (n.High > _shownHigh || n.Low < _shownLow))
            {
                _shownHigh = _targetHigh = Math.Max(_shownHigh, n.High);           // never let the line leave the graph;
                _shownLow = _targetLow = Math.Min(_shownLow, n.Low);               // the next check tidies the scale up
            }
            if (due)
            {
                if (FitTarget() is { } t)
                {
                    (_targetLow, _targetHigh) = t;
                    if (!_fitted) { (_shownLow, _shownHigh) = BoxArt.Range(Low, High, History.Min, History.Max); _fitted = true; }
                }
                _nextCheck = now + FitEvery;
            }
            if (_fitted)
            {
                double k = 1 - Math.Exp(-Math.Max(0, now - _lastStep) / EaseSeconds);
                double snap = 0.01 * Math.Max(_targetHigh - _targetLow, 1e-9);
                _shownLow = Math.Abs(_targetLow - _shownLow) < snap ? _targetLow : _shownLow + (_targetLow - _shownLow) * k;
                _shownHigh = Math.Abs(_targetHigh - _shownHigh) < snap ? _targetHigh : _shownHigh + (_targetHigh - _shownHigh) * k;
            }
            _lastStep = now;
        }

        private (double Low, double High)? NewestExtremes()
        {
            double lo = double.NaN, hi = double.NaN;
            foreach (var v in new[] { Value, Secondary?.Value ?? double.NaN })
            {
                if (double.IsNaN(v)) continue;
                if (double.IsNaN(lo) || v < lo) lo = v;
                if (double.IsNaN(hi) || v > hi) hi = v;
            }
            return double.IsNaN(lo) ? null : (lo, hi);
        }

        /// <summary>The scale that suits the last minute (of both lines): padded and rounded outwards to round numbers with an even number of steps; null with no data.</summary>
        private (double Low, double High)? FitTarget()
        {
            double min = double.NaN, max = double.NaN;
            foreach (var t in new[] { this, Secondary })
            {
                if (t == null) continue;
                var samples = t.History.Samples;
                var cutoff = samples.Count == 0 ? TimeSpan.Zero : samples[^1].At - Span;       // only what the graph shows
                foreach (var (at, v) in samples)
                {
                    if (at < cutoff || double.IsNaN(v)) continue;
                    if (double.IsNaN(min) || v < min) min = v;
                    if (double.IsNaN(max) || v > max) max = v;
                }
            }
            if (Frames.Count > 1)
            {
                // the frames are on the graph too; the odd wild one (1 % each end) is left to run off it
                var values = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(Frames, f => f.Value));
                Array.Sort(values);
                double near = values[values.Length / 100], far = values[values.Length - 1 - values.Length / 100];
                if (double.IsNaN(min) || near < min) min = near;
                if (double.IsNaN(max) || far > max) max = far;
            }
            if (double.IsNaN(min)) return null;
            double low = ZeroFloor ? 0 : min, high = max;
            double minSpan = MinSpan ?? Math.Max(high * 0.3, 5);                         // a flat line still gets room above and below it
            if (high - low < minSpan) { double mid = (high + low) / 2; low = ZeroFloor ? 0 : mid - minSpan / 2; high = low + minSpan; }
            double pad = (high - low) * 0.1;
            if (!ZeroFloor) low = Math.Max(0, low - pad);
            high += pad;
            double step = NiceStep((high - low) / 5);
            low = ZeroFloor ? 0 : Math.Floor(low / step) * step;
            high = Math.Ceiling(high / step) * step;
            if (Math.Round((high - low) / step) % 2 != 0) high += step;       // an even number of steps keeps the middle label round
            return (low, high);
        }

        /// <summary>The smallest of 1, 2, 5 times a power of ten that is at least <paramref name="raw"/>.</summary>
        private static double NiceStep(double raw)
        {
            double power = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(raw, 1e-9))));
            foreach (double m in new[] { 1.0, 2.0, 5.0, 10.0 }) if (m * power >= raw - 1e-12) return m * power;
            return 10 * power;
        }

        /// <summary>The newest value; NaN when unavailable.</summary>
        public double Value => History.Samples.Count > 0 ? History.Samples[^1].Value : double.NaN;
    }
}
