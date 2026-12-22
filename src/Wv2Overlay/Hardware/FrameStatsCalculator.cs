using System;
using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Hardware
{
    /// <summary>FPS, slowest and average frame time (last 1 s) and 1% / 0.1% lows (last 60 s); NaN where unknown.</summary>
    public readonly record struct FrameStats(double Fps, double WorstFrameMs, double AvgFrameMs, double Low1Fps, double Low01Fps)
    {
        public static FrameStats None { get; } = new(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
    }

    /// <summary>Turns the present times of one program into frame statistics.</summary>
    public sealed class FrameStatsCalculator
    {
        private const double LowsWindow = 60, FrameWindow = 1, StaleAfter = 2, Rounding = 1e-6;
        // Both lows need 100 frames. With fewer than 1000 frames in the minute (a game crawling at a few frames a second) the 0.1 % low is the single slowest frame,
        // which keeps its line unbroken instead of vanishing whenever the frame rate falls.
        private const int MinFramesFor1Percent = 100, MinFramesFor01Percent = 100;
        private readonly List<(double At, double Ms)> _frames = new();
        private double _last = double.NaN;

        /// <summary>One present, in seconds; times that do not move forward are ignored.</summary>
        public void Add(double seconds)
        {
            if (!double.IsNaN(_last))
            {
                if (seconds <= _last) return;
                _frames.Add((seconds, (seconds - _last) * 1000));
                int old = 0;
                while (old < _frames.Count && seconds - _frames[old].At > LowsWindow) old++;
                if (old > 0) _frames.RemoveRange(0, old);
            }
            _last = seconds;
        }

        /// <param name="staleAfter">Seconds since the newest frame after which nothing is reported; callers that see frames late pass a larger value.</param>
        public FrameStats Compute(double nowSeconds, double staleAfter = StaleAfter)
        {
            if (double.IsNaN(_last) || nowSeconds - _last > staleAfter) return FrameStats.None;
            // The last second is measured up to the newest frame we have (not up to the clock), so frames still on their way
            // from Windows do not make the frame rate look lower than it is.
            double asOf = Math.Min(nowSeconds, _last);
            double worst = double.NaN, sum = 0;
            int count = 0;
            foreach (var f in _frames)
            {
                if (f.At <= asOf - FrameWindow + Rounding || f.At > asOf + Rounding) continue;   // a frame exactly 1 s old belongs to the previous second
                count++;
                sum += f.Ms;
                if (double.IsNaN(worst) || f.Ms > worst) worst = f.Ms;
            }
            var times = _frames.Where(f => f.At > nowSeconds - LowsWindow).Select(f => f.Ms).ToList();
            double avg = count > 0 ? sum / count : double.NaN;
            return new FrameStats(count > 0 ? 1000 / avg : 0, worst, avg,
                Low(times, 0.01, MinFramesFor1Percent), Low(times, 0.001, MinFramesFor01Percent));
        }

        /// <summary>Every frame drawn in the last <paramref name="seconds"/>, oldest first: how long ago it was presented and how long it took.</summary>
        public IReadOnlyList<(double SecondsAgo, double Ms)> Recent(double nowSeconds, double seconds) =>
            _frames.Where(f => f.At > nowSeconds - seconds).Select(f => (nowSeconds - f.At, f.Ms)).ToList();

        /// <summary>True when the last ten seconds before the newest frame held at least 100 frames, so a silence after it is a freeze, not an idle window.</summary>
        public bool WasDrawing => !double.IsNaN(_last) && _frames.Count(f => f.At > _last - 10) >= 100;

        /// <summary>The statistics while the program has stopped presenting for <paramref name="silenceSeconds"/>: zero frames a second, the silence as the frame time, lows as they stood.</summary>
        public FrameStats ComputeStalled(double nowSeconds, double silenceSeconds)
        {
            var times = _frames.Where(f => f.At > nowSeconds - LowsWindow).Select(f => f.Ms).ToList();
            double ms = silenceSeconds * 1000;
            return new FrameStats(0, ms, ms, Low(times, 0.01, MinFramesFor1Percent), Low(times, 0.001, MinFramesFor01Percent));
        }

        private static double Low(List<double> times, double share, int minFrames)
        {
            if (times.Count < minFrames) return double.NaN;
            times.Sort();
            int k = Math.Max(1, (int)Math.Ceiling(times.Count * share));
            double mean = 0;
            for (int i = times.Count - k; i < times.Count; i++) mean += times[i];
            mean /= k;
            return mean > 0 ? 1000 / mean : double.NaN;
        }
    }
}
