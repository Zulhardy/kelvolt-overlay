using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows;

namespace Wv2Overlay.Settings
{
    /// <summary>Loads/saves <see cref="OverlaySettings"/> as JSON; never throws on bad input.</summary>
    public sealed class SettingsStore
    {
        private const double MinVisibleWidth = 40;
        private const double MinVisibleHeight = 20;
        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { WriteIndented = true };
        private readonly string _path;
        private readonly Action<int> _wait;

        public SettingsStore(string path, Action<int>? wait = null)
        {
            _path = path;
            _wait = wait ?? Thread.Sleep;
        }

        public static string DefaultPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "wv2-overlay", "settings.json");

        public OverlaySettings Load(IReadOnlyList<Rect> screens)
        {
            OverlaySettings? s;
            try
            {
                s = File.Exists(_path) ? JsonSerializer.Deserialize<OverlaySettings>(File.ReadAllText(_path)) : null;
            }
            catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
            {
                s = null;
            }
            return s == null ? OverlaySettings.Default : Sanitize(s, screens);
        }

        public void Save(OverlaySettings s)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s, Json));
            Replace(tmp);
        }

        /// <summary>
        /// Antivirus and search indexers hold a just-written file open for a few milliseconds, and Windows refuses to
        /// replace an open file (reported as access denied). Retries for about 0.3 s, then lets the error through.
        /// </summary>
        private void Replace(string tmp)
        {
            for (int delayMs = 5; ; delayMs *= 2)
            {
                try
                {
                    File.Move(tmp, _path, overwrite: true);
                    return;
                }
                catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && delayMs <= 160)
                {
                    _wait(delayMs);
                }
            }
        }

        private static OverlaySettings Sanitize(OverlaySettings s, IReadOnlyList<Rect> screens)
        {
            var d = OverlaySettings.Default;
            double Finite(double v, double fallback) => double.IsNaN(v) || double.IsInfinity(v) ? fallback : v;

            double width = Math.Max(OverlaySettings.MinWidth, Finite(s.Width, d.Width));
            double height = Math.Max(OverlaySettings.MinHeight, Finite(s.Height, d.Height));
            double left = Finite(s.Left, double.NaN);
            double top = Finite(s.Top, double.NaN);

            if (double.IsNaN(left) || double.IsNaN(top) || !IsVisible(new Rect(left, top, width, height), screens))
            {
                left = d.Left;
                top = d.Top;
            }

            var (library, active) = ComponentCatalog.SanitizeLibrary(s.CustomLayouts, s.ActiveCustom);
            return s with
            {
                TileOpacity = Math.Min(1.0, Math.Max(OverlaySettings.MinBoxOpacity, Finite(s.TileOpacity, 1.0))),
                VisibleHotkey = CleanHotkey(s.VisibleHotkey),
                LockHotkey = CleanHotkey(s.LockHotkey),
                CustomLayouts = library,
                ActiveCustom = active,
                Left = left,
                Top = top,
                Width = width,
                Height = height,
                Opacity = Math.Min(1.0, Math.Max(OverlaySettings.MinOpacity, Finite(s.Opacity, d.Opacity))),
                Decimals = Math.Min(3, Math.Max(1, s.Decimals)),
                HotSpot = Enum.IsDefined(typeof(HotSpotProvider), s.HotSpot) ? s.HotSpot : HotSpotProvider.GpuZ,
                Layout = Enum.IsDefined(typeof(OverlayLayout), s.Layout) ? s.Layout : OverlayLayout.Basic,
                Custom = s.Custom == null ? null : ComponentCatalog.Sanitize(s.Custom),
                BoxStyles = CleanStyles(s.BoxStyles),
                OverlayName = OverlaySettings.CleanOverlayName(s.OverlayName),
                Alerts = s.Alerts?.Clean(),
                MultiReadings = CleanReadings(s.MultiReadings),
            };
        }

        /// <summary>Drops boxes that do not exist, repairs what can be repaired and keeps only styles that differ from the default; none left gives null.</summary>
        private static Dictionary<string, BoxStyle>? CleanStyles(Dictionary<string, BoxStyle>? styles)
        {
            if (styles == null) return null;
            var kept = new Dictionary<string, BoxStyle>();
            foreach (var (id, style) in styles)
            {
                if (id == null || ComponentCatalog.Find(id) == null) continue;
                var clean = Settings.BoxStyles.Clean(id, style);
                if (clean != Settings.BoxStyles.Default(id)) kept[id] = clean;
            }
            return kept.Count == 0 ? null : kept;
        }

        /// <summary>Keeps only boxes that have a graph, with readings cleaned by the Several readings rules; none left gives null.</summary>
        private static Dictionary<string, string[]>? CleanReadings(Dictionary<string, string[]>? readings)
        {
            if (readings == null) return null;
            var kept = new Dictionary<string, string[]>();
            foreach (var (id, ids) in readings)
            {
                if (id == null || ComponentCatalog.Find(id) == null || !Settings.BoxStyles.HasGraph(id)) continue;
                var clean = MultiReadings.Clean(ids);
                if (clean.Length > 0) kept[id] = clean;
            }
            return kept.Count == 0 ? null : kept;
        }

        /// <summary>Null stays null (default), empty stays empty (disabled); anything that is not a valid gesture becomes null.</summary>
        private static string? CleanHotkey(string? text) =>
            string.IsNullOrEmpty(text) ? text : Input.HotkeyGesture.TryParse(text, out var g) && g.IsValid ? g.ToString() : null;

        private static bool IsVisible(Rect window, IReadOnlyList<Rect> screens)
        {
            foreach (var screen in screens)
            {
                var overlap = Rect.Intersect(window, screen);
                if (!overlap.IsEmpty && overlap.Width >= MinVisibleWidth && overlap.Height >= MinVisibleHeight) return true;
            }
            return false;
        }
    }
}
