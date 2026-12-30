using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Wv2Overlay.Updates
{
    public enum UpdateState { Available, UpToDate, Failed }

    public sealed record UpdateStatus(UpdateState State, string Message, string? Url = null, string? Version = null, IReadOnlyList<NoteLine>? Notes = null, string Details = "");

    /// <summary>Details is the size of the exe and the date of the release, as far as they are known.</summary>
    public sealed record ReleaseInfo(string Tag, string Url, string Body = "", string Details = "");

    /// <summary>Asks GitHub for the latest release. Runs when the user clicks "Check for updates" and, unless they turned that off, once after the start; sends nothing about the user.</summary>
    public static class UpdateChecker
    {
        public const string ReleasesPage = "https://github.com/Zulhardy/kelvolt-overlay/releases";
        private const string Api = "https://api.github.com/repos/Zulhardy/kelvolt-overlay/releases/latest";

        public static bool IsNewer(string current, string latestTag)
        {
            return TryVersion(current, out var c) && TryVersion(latestTag, out var l) && l > c;
        }

        private static bool TryVersion(string s, out Version v)
        {
            s = (s ?? "").Trim().TrimStart('v', 'V');
            int cut = s.IndexOfAny(new[] { '-', '+' });
            if (cut >= 0) s = s.Substring(0, cut);
            return Version.TryParse(s, out v!);
        }

        public static ReleaseInfo? Parse(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
                if (!doc.RootElement.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String) return null;
                string url = doc.RootElement.TryGetProperty("html_url", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() ?? "" : "";
                if (!url.StartsWith("https://github.com/", StringComparison.Ordinal)) url = ReleasesPage;   // only ever open a GitHub page
                string body = doc.RootElement.TryGetProperty("body", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() ?? "" : "";
                return new ReleaseInfo(tag.GetString() ?? "", url, body, Details(doc.RootElement));
            }
            catch (JsonException) { return null; }
        }

        private static string Details(JsonElement release)
        {
            var parts = new List<string>();
            if (release.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                foreach (var file in assets.EnumerateArray())
                    if (file.ValueKind == JsonValueKind.Object && file.TryGetProperty("name", out var name) && name.ValueKind == JsonValueKind.String
                        && name.GetString()!.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                        && file.TryGetProperty("size", out var size) && size.ValueKind == JsonValueKind.Number && size.TryGetInt64(out long bytes))
                    {
                        parts.Add(SizeText(bytes));
                        break;
                    }
            if (release.TryGetProperty("published_at", out var at) && at.ValueKind == JsonValueKind.String && at.TryGetDateTime(out var date))
                parts.Add(date.ToString("d MMM yyyy", CultureInfo.InvariantCulture));
            return string.Join(" · ", parts);
        }

        /// <summary>A file's size as Windows shows it.</summary>
        public static string SizeText(long bytes) => bytes >= 1 << 20
            ? (bytes / (double)(1 << 20)).ToString("0.0", CultureInfo.InvariantCulture) + " MB"
            : Math.Ceiling(bytes / 1024.0).ToString(CultureInfo.InvariantCulture) + " KB";

        public static async Task<UpdateStatus> CheckAsync(string currentVersion, Func<Task<string>> fetch)
        {
            try
            {
                var release = Parse(await fetch().ConfigureAwait(false));
                if (release == null || !TryVersion(release.Tag, out _))
                    return new UpdateStatus(UpdateState.Failed, "Unable to retrieve the latest release information from GitHub.");
                string version = release.Tag.TrimStart('v', 'V');
                return IsNewer(currentVersion, release.Tag)
                    ? new UpdateStatus(UpdateState.Available, "KelVolt " + version + " is available.", release.Url, version, ReleaseNotes.WhatsNew(release.Body, version), release.Details)
                    : new UpdateStatus(UpdateState.UpToDate, "You're running the latest version.");
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                return new UpdateStatus(UpdateState.Failed, "Unable to connect to GitHub. Check your internet connection and try again.");
            }
        }

        private static readonly HttpClient Http = CreateClient();

        private static HttpClient CreateClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("kelvolt-overlay-update-check");
            c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return c;
        }

        public static Task<UpdateStatus> CheckAsync(string currentVersion) => CheckAsync(currentVersion, () => Http.GetStringAsync(Api));
    }
}
