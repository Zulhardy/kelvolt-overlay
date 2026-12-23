using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Wv2Overlay.Hardware
{
    /// <summary>Parses AIDA64's shared memory: a NUL-terminated run of XML-like tags (needs AIDA64 with external applications on).</summary>
    public static class Aida64Parser
    {
        public const string MapName = "AIDA64_SensorValues";

        /// <summary>The value of one sensor id, from 0 to <paramref name="max"/>; a trial copy's "TRIAL" is no value.</summary>
        public static bool TryGetValue(string content, string id, double max, out double value)
        {
            // Value must belong to the same element: no other <id> may sit between.
            var m = Regex.Match(content, "<id>" + id + "</id>(?:(?!<id>).)*?<value>([^<]*)</value>", RegexOptions.Singleline, TimeSpan.FromMilliseconds(100));
            if (m.Success && double.TryParse(m.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= 0 && value <= max)
                return true;
            value = double.NaN;
            return false;
        }

        public static bool TryGetHotSpot(string content, out double value)
        {
            foreach (var id in new[] { "TGPU1HOT", "TGPU2HOT" })      // GPU1 may be an iGPU without a hot spot
            {
                // Value must belong to the same element: no other <id> may sit between.
                var m = Regex.Match(content, "<id>" + id + "</id>(?:(?!<id>).)*?<value>([^<]*)</value>", RegexOptions.Singleline, TimeSpan.FromMilliseconds(100));
                if (m.Success && double.TryParse(m.Groups[1].Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && HotSpotValue.IsPlausible(value))
                    return true;
            }
            value = double.NaN;
            return false;
        }
    }

    public sealed class Aida64HotSpotSource : IGpuSensorSource
    {
        private static double Of(string text, string kind, double max)   // GPU1 may be an iGPU with no connector
            => Aida64Parser.TryGetValue(text, kind + "GPU112VHPWR", max, out double v) || Aida64Parser.TryGetValue(text, kind + "GPU212VHPWR", max, out v) ? v : double.NaN;

        public GpuSensorReading Read()
        {
            if (!SharedMemory.TryRead(Aida64Parser.MapName, out var bytes)) return GpuSensorReading.Unavailable;
            int end = Array.IndexOf(bytes, (byte)0);
            string text = Encoding.Latin1.GetString(bytes, 0, end < 0 ? bytes.Length : end);
            Aida64Parser.TryGetHotSpot(text, out double hot);
            double watts = Of(text, "P", ConnectorMath.MaxWatts), volts = Of(text, "V", ConnectorMath.MaxVolts), amps = Of(text, "C", ConnectorMath.MaxAmps);
            return new GpuSensorReading(double.NaN, hot, double.NaN, ConnectorW: watts, ConnectorV: volts,
                ConnectorA: double.IsNaN(amps) ? ConnectorMath.Amps(watts, volts) : amps);
        }
    }
}
