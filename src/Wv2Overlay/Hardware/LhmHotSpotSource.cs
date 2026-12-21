using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Wv2Overlay.Hardware
{
    /// <summary>Parses the /data.json tree of LibreHardwareMonitor's "Remote Web Server".</summary>
    public static class LhmParser
    {
        public static bool TryGetHotSpot(string json, out double value)
        {
            double nvidia = double.NaN, other = double.NaN;
            try
            {
                using var doc = JsonDocument.Parse(json);
                Walk(doc.RootElement, ref nvidia, ref other);
            }
            catch (JsonException) { }
            value = double.IsNaN(nvidia) ? other : nvidia;
            return !double.IsNaN(value);
        }

        private static void Walk(JsonElement node, ref double nvidia, ref double other)
        {
            if (node.ValueKind != JsonValueKind.Object) return;
            string id = Str(node, "SensorId");
            if (Str(node, "Type") == "Temperature" && Str(node, "Text") == "GPU Hot Spot" && id.StartsWith("/gpu", StringComparison.Ordinal) && TryValue(node, out double v))
            {
                if (id.StartsWith("/gpu-nvidia", StringComparison.Ordinal)) { if (double.IsNaN(nvidia)) nvidia = v; }
                else if (double.IsNaN(other)) other = v;
            }
            if (node.TryGetProperty("Children", out var kids) && kids.ValueKind == JsonValueKind.Array)
                foreach (var kid in kids.EnumerateArray()) Walk(kid, ref nvidia, ref other);
        }

        private static string Str(JsonElement node, string name)
            => node.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() ?? "" : "";

        /// <summary>RawValue if present (number or text), else the display Value such as "59,5 °C".</summary>
        private static bool TryValue(JsonElement node, out double v)
        {
            v = double.NaN;
            foreach (var name in new[] { "RawValue", "Value" })
            {
                if (!node.TryGetProperty(name, out var p)) continue;
                if (p.ValueKind == JsonValueKind.Number) v = p.GetDouble();
                else if (p.ValueKind == JsonValueKind.String)
                {
                    var text = (p.GetString() ?? "").Trim();
                    int space = text.IndexOf(' ');
                    if (space > 0) text = text.Substring(0, space);
                    if (!double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) v = double.NaN;
                }
                if (HotSpotValue.IsPlausible(v)) return true;
            }
            v = double.NaN;
            return false;
        }
    }

    /// <summary>Asks the web server on this PC only (127.0.0.1:8085, LibreHardwareMonitor's default port, no proxy).</summary>
    public sealed class LhmHotSpotSource : IGpuSensorSource
    {
        private const string Url = "http://127.0.0.1:8085/data.json";
        private static readonly HttpClient Http = new HttpClient(new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMilliseconds(800),
            MaxResponseContentBufferSize = 4 * 1024 * 1024,
        };

        public GpuSensorReading Read()
        {
            try
            {
                var json = Http.GetStringAsync(Url).GetAwaiter().GetResult();
                return LhmParser.TryGetHotSpot(json, out double v) ? new GpuSensorReading(double.NaN, v, double.NaN) : GpuSensorReading.Unavailable;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                return GpuSensorReading.Unavailable;
            }
        }
    }
}
