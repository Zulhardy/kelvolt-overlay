using System;
using System.Collections.Generic;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Display
{
    /// <summary>Numbers and level bands worked out from a reading's last minute, for a Large graph's stats strip and status timeline.</summary>
    public static class GraphStats
    {
        /// <summary>
        /// Average of the readings (NaN with none), and the seconds spent at Warning level or worse. Each sample counts until the next one, so the
        /// newest sample adds nothing; a gap adds nothing. Without a Warning limit switched on the seconds are zero.
        /// </summary>
        public static (double Average, double SecondsOverWarning) Of(ReadingHistory history, BoxStyle style, TimeSpan? span = null)
        {
            double sum = 0, over = 0;
            int count = 0;
            var samples = history.Samples;
            var cutoff = samples.Count == 0 ? TimeSpan.Zero : samples[^1].At - (span ?? TimeSpan.MaxValue / 2);
            for (int i = 0; i < samples.Count; i++)
            {
                var (at, value) = samples[i];
                if (at < cutoff || double.IsNaN(value)) continue;
                sum += value; count++;
                if (!style.Warning.On || i + 1 >= samples.Count) continue;
                if (BoxStyles.Classify(style, value) != BoxLevel.Normal) over += (samples[i + 1].At - at).TotalSeconds;
            }
            return (count == 0 ? double.NaN : sum / count, over);
        }

        /// <summary>
        /// The level of each stretch of the last minute as fractions of it, oldest (0) to newest (1). A sample lasts until the next one, so the newest sample
        /// has no band; adjacent stretches of one level are joined and gaps are left empty.
        /// </summary>
        public static IReadOnlyList<(double From, double To, BoxLevel Level)> Bands(ReadingHistory history, BoxStyle style)
        {
            var bands = new List<(double From, double To, BoxLevel Level)>();
            var samples = history.Samples;
            if (samples.Count < 2) return bands;
            double start = samples[0].At.TotalSeconds, span = samples[^1].At.TotalSeconds - start;
            if (span <= 0) return bands;
            for (int i = 0; i + 1 < samples.Count; i++)
            {
                if (double.IsNaN(samples[i].Value)) continue;
                double from = (samples[i].At.TotalSeconds - start) / span, to = (samples[i + 1].At.TotalSeconds - start) / span;
                var level = BoxStyles.Classify(style, samples[i].Value);
                if (bands.Count > 0 && bands[^1].Level == level && Math.Abs(bands[^1].To - from) < 1e-9) bands[^1] = (bands[^1].From, to, level);
                else bands.Add((from, to, level));
            }
            return bands;
        }
    }
}
