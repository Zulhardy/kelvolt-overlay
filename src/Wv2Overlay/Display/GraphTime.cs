using System;
using System.Collections.Generic;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Display
{
    /// <summary>
    /// What a graph's right-hand edge shows. Readings arrive about once a second, so a graph that ends at its newest sample steps left once a second. A graph
    /// that instead ends a little behind the clock always has a sample on each side of its edge, so it can slide continuously and still draw only real readings.
    /// </summary>
    public static class GraphTime
    {
        /// <summary>The graph trails the clock by this many sample intervals, so the next sample has arrived before its time comes.</summary>
        public const double LagFactor = 1.4;
        public const double MinLag = 0.3, MaxLag = 1.6;

        /// <summary>
        /// The time at the graph's right edge: the clock less a lag that follows the sample rate. It never passes the newest sample, so a reading that stops
        /// arriving holds still; a clock behind the samples (history that was not stamped by it) shows the newest sample, as the graph always did.
        /// </summary>
        public static TimeSpan DisplayTime(ReadingHistory history, TimeSpan clock)
        {
            var samples = history.Samples;
            if (samples.Count == 0) return clock;
            var last = samples[^1].At;
            if (clock < last) return last;
            double interval = samples.Count > 1 ? (last - samples[^2].At).TotalSeconds : 1;
            double lag = Math.Min(MaxLag, Math.Max(MinLag, interval * LagFactor));
            var shown = clock - TimeSpan.FromTicks((long)Math.Round(lag * TimeSpan.TicksPerSecond));
            return shown > last ? last : shown;
        }

        /// <summary>
        /// The samples up to <paramref name="at"/> (gaps included, so the line breaks), then one more point exactly at <paramref name="at"/>, worked out between
        /// the samples either side of it; no point is invented across a gap.
        /// </summary>
        public static IReadOnlyList<(TimeSpan At, double Value)> Visible(ReadingHistory history, TimeSpan at)
        {
            var shown = new List<(TimeSpan At, double Value)>();
            var samples = history.Samples;
            for (int i = 0; i < samples.Count; i++)
            {
                if (samples[i].At <= at) { shown.Add(samples[i]); continue; }
                if (shown.Count > 0 && shown[^1].At < at && !double.IsNaN(shown[^1].Value) && !double.IsNaN(samples[i].Value))
                {
                    var (a, va) = shown[^1];
                    double fraction = (at - a).TotalSeconds / (samples[i].At - a).TotalSeconds;
                    shown.Add((at, va + (samples[i].Value - va) * fraction));
                }
                break;
            }
            return TrimToWindow(shown, at);
        }

        /// <summary>
        /// Cuts the line at the window's left edge (<paramref name="at"/> less a minute) with a point worked out between the samples either side of it, so the
        /// start of the line slides smoothly instead of jumping forward each time the oldest sample drops out. No point is invented across a gap.
        /// </summary>
        private static IReadOnlyList<(TimeSpan At, double Value)> TrimToWindow(List<(TimeSpan At, double Value)> shown, TimeSpan at)
        {
            var left = at - ReadingHistory.Window;
            int k = 0;
            while (k < shown.Count && shown[k].At < left) k++;
            if (k == 0) return shown;
            var trimmed = new List<(TimeSpan At, double Value)>(shown.Count - k + 1);
            if (k < shown.Count && shown[k].At > left && !double.IsNaN(shown[k - 1].Value) && !double.IsNaN(shown[k].Value))
            {
                var (a, va) = shown[k - 1];
                double fraction = (left - a).TotalSeconds / (shown[k].At - a).TotalSeconds;
                trimmed.Add((left, va + (shown[k].Value - va) * fraction));
            }
            for (int i = k; i < shown.Count; i++) trimmed.Add(shown[i]);
            return trimmed;
        }

        /// <summary>
        /// The level of each stretch of the minute ending at <paramref name="now"/>, as fractions of the window (0 the left edge, 1 the right): the same axis as
        /// the graph above it. A sample lasts until the next one, or until <paramref name="now"/>; adjacent stretches of one level join and gaps stay empty.
        /// </summary>
        public static IReadOnlyList<(double From, double To, BoxLevel Level)> Bands(ReadingHistory history, BoxStyle style, TimeSpan now)
        {
            var bands = new List<(double From, double To, BoxLevel Level)>();
            var samples = history.Samples;
            double window = ReadingHistory.Window.TotalSeconds;
            double Fraction(TimeSpan t) => Math.Min(1, Math.Max(0, 1 - (now - t).TotalSeconds / window));
            for (int i = 0; i < samples.Count && samples[i].At < now; i++)
            {
                if (double.IsNaN(samples[i].Value)) continue;
                var end = i + 1 < samples.Count && samples[i + 1].At < now ? samples[i + 1].At : now;
                double from = Fraction(samples[i].At), to = Fraction(end);
                if (to <= from) continue;
                var level = BoxStyles.Classify(style, samples[i].Value);
                if (bands.Count > 0 && bands[^1].Level == level && Math.Abs(bands[^1].To - from) < 1e-9) bands[^1] = (bands[^1].From, to, level);
                else bands.Add((from, to, level));
            }
            return bands;
        }
    }
}
