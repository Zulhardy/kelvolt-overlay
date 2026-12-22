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
        /// <summary>How many readings a graph's width holds: a reading that arrives every second shows 15 seconds, one every half second shows 10.</summary>
        public const double ReadingsAcross = 15;
        private static readonly double[] Spans = { 5, 10, 15, 30, 60 };
        private static readonly TimeSpan UnknownRateSpan = TimeSpan.FromSeconds(15);

        /// <summary>
        /// The time a graph of this reading covers: about <see cref="ReadingsAcross"/> readings, so a fast reading flies across the graph and a slow one still
        /// has enough points to draw. Taken from the usual gap between the latest readings (the median, so a pause does not matter) and snapped to a round
        /// span (5, 10, 15, 30 or 60 seconds) so the graph does not rescale with every wobble in timing.
        /// </summary>
        public static TimeSpan SpanOf(ReadingHistory history)
        {
            var samples = history.Samples;
            int gaps = Math.Min(9, samples.Count - 1);
            if (gaps < 3) return UnknownRateSpan;
            var intervals = new double[gaps];
            for (int i = 0; i < gaps; i++) intervals[i] = (samples[samples.Count - 1 - i].At - samples[samples.Count - 2 - i].At).TotalSeconds;
            Array.Sort(intervals);
            double wanted = intervals[gaps / 2] * ReadingsAcross * 0.85;           // a little under, so 1.0 s readings do not flip to the next span at 1.01 s
            foreach (double span in Spans) if (span >= wanted) return TimeSpan.FromSeconds(span);
            return ReadingHistory.Window;
        }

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

        /// <summary>The time a graph that plots every frame covers; a minute of frames would be a solid block.</summary>
        public static readonly TimeSpan FrameSpan = TimeSpan.FromSeconds(10);

        /// <summary>Such a graph ends this far behind the clock: Windows hands the frames over about once a second, and they can be two seconds old by then.</summary>
        public static readonly TimeSpan FrameLag = TimeSpan.FromSeconds(2.5);

        /// <summary>
        /// At most two points per <paramref name="slice"/> of time, its lowest and highest, so no spike is lost and thousands of frames stay cheap to draw.
        /// The slices are fixed in time, so the line does not shimmer as it scrolls.
        /// </summary>
        public static IReadOnlyList<(TimeSpan At, double Value)> Thin(IReadOnlyList<(TimeSpan At, double Value)> points, TimeSpan slice)
        {
            var thin = new List<(TimeSpan At, double Value)>();
            for (int i = 0; i < points.Count;)
            {
                long bucket = points[i].At.Ticks / slice.Ticks;
                int low = i, high = i, j = i;
                for (; j < points.Count && points[j].At.Ticks / slice.Ticks == bucket; j++)
                {
                    if (points[j].Value < points[low].Value) low = j;
                    if (points[j].Value > points[high].Value) high = j;
                }
                thin.Add(points[Math.Min(low, high)]);
                if (low != high) thin.Add(points[Math.Max(low, high)]);
                i = j;
            }
            return thin;
        }

        /// <summary>
        /// The samples up to <paramref name="at"/> (gaps included, so the line breaks), then one more point exactly at <paramref name="at"/>, worked out between
        /// the samples either side of it; no point is invented across a gap.
        /// </summary>
        public static IReadOnlyList<(TimeSpan At, double Value)> Visible(ReadingHistory history, TimeSpan at, TimeSpan? span = null)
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
            return TrimToWindow(shown, at, span ?? ReadingHistory.Window);
        }

        /// <summary>
        /// Cuts the line at the window's left edge (<paramref name="at"/> less a minute) with a point worked out between the samples either side of it, so the
        /// start of the line slides smoothly instead of jumping forward each time the oldest sample drops out. No point is invented across a gap.
        /// </summary>
        private static IReadOnlyList<(TimeSpan At, double Value)> TrimToWindow(List<(TimeSpan At, double Value)> shown, TimeSpan at, TimeSpan span)
        {
            var left = at - span;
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
        public static IReadOnlyList<(double From, double To, BoxLevel Level)> Bands(ReadingHistory history, BoxStyle style, TimeSpan now, TimeSpan? span = null)
        {
            var bands = new List<(double From, double To, BoxLevel Level)>();
            var samples = history.Samples;
            double window = (span ?? ReadingHistory.Window).TotalSeconds;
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
