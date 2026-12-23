using System;
using System.Collections.Generic;

namespace Wv2Overlay.Display
{
    public enum ZoneLevel { Normal, Warning, Critical }

    /// <summary>The arithmetic behind the meters: where their yellow and red parts sit, and what the last minute of a reading adds up to.</summary>
    public static class MeterMath
    {
        /// <summary>
        /// The meter from <paramref name="low"/> to <paramref name="high"/> cut into zones, as fractions of its length. A limit that is off (null) has no zone;
        /// where lower is worse the zones sit at the bottom. The zones always cover the whole meter and none is empty.
        /// </summary>
        public static IReadOnlyList<(double From, double To, ZoneLevel Level)> Zones(double? warning, double? critical, bool higherIsWorse, double low, double high)
        {
            var zones = new List<(double, double, ZoneLevel)>(3);
            double At(double v) => high > low ? Math.Clamp((v - low) / (high - low), 0, 1) : higherIsWorse ? 1 : 0;
            void Add(double from, double to, ZoneLevel level) { if (to > from) zones.Add((from, to, level)); }
            if (higherIsWorse)
            {
                double red = critical is double c ? At(c) : 1, yellow = Math.Min(warning is double w ? At(w) : red, red);
                Add(0, yellow, ZoneLevel.Normal); Add(yellow, red, ZoneLevel.Warning); Add(red, 1, ZoneLevel.Critical);
            }
            else
            {
                double red = critical is double c ? At(c) : 0, yellow = Math.Max(warning is double w ? At(w) : red, red);
                Add(0, red, ZoneLevel.Critical); Add(red, yellow, ZoneLevel.Warning); Add(yellow, 1, ZoneLevel.Normal);
            }
            return zones;
        }

        /// <summary>The average over the last minute, gaps left out; NaN when there is nothing to average.</summary>
        public static double Average(ReadingHistory history)
        {
            double sum = 0;
            int count = 0;
            foreach (var v in LastMinute(history)) { sum += v; count++; }
            return count == 0 ? double.NaN : sum / count;
        }

        /// <summary>How many of the last minute's readings fell in each of <paramref name="bins"/> equal steps from low to high.</summary>
        public static int[] TimeSpent(ReadingHistory history, int bins, double low, double high)
        {
            var counts = new int[bins];
            double step = (high - low) / bins;
            foreach (var v in LastMinute(history))
                counts[step > 0 ? (int)Math.Clamp((v - low) / step, 0, bins - 1) : 0]++;
            return counts;
        }

        /// <summary>The positions of the highest and lowest of these pin currents; -1 for both when none can be read.</summary>
        public static (int High, int Low) PinExtremes(IReadOnlyList<double> amps)
        {
            int high = -1, low = -1;
            for (int i = 0; i < amps.Count; i++)
            {
                if (double.IsNaN(amps[i])) continue;
                if (high < 0 || amps[i] > amps[high]) high = i;
                if (low < 0 || amps[i] < amps[low]) low = i;
            }
            return (high, low);
        }

        private static IEnumerable<double> LastMinute(ReadingHistory history)
        {
            var samples = history.Samples;
            if (samples.Count == 0) yield break;
            var from = samples[^1].At - ReadingHistory.Window;
            foreach (var (at, v) in samples)
                if (at >= from && !double.IsNaN(v)) yield return v;
        }
    }
}
