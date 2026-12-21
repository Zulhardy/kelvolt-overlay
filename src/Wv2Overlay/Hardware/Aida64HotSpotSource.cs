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
        public GpuSensorReading Read()
        {
            if (!SharedMemory.TryRead(Aida64Parser.MapName, out var bytes)) return GpuSensorReading.Unavailable;
            int end = Array.IndexOf(bytes, (byte)0);
            string text = Encoding.Latin1.GetString(bytes, 0, end < 0 ? bytes.Length : end);
            return Aida64Parser.TryGetHotSpot(text, out double v) ? new GpuSensorReading(double.NaN, v, double.NaN) : GpuSensorReading.Unavailable;
        }
    }
}
