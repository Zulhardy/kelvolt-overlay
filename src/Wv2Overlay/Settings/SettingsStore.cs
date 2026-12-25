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
        private bool _unread;   // there is a file, but Load could not use it: it is copied before it is replaced

        public SettingsStore(string path, Action<int>? wait = null)
        {
            _path = path;
            _wait = wait ?? Thread.Sleep;
        }

        public static string DefaultPath =>
#if DEBUG
            Environment.GetEnvironmentVariable("KELVOLT_SETTINGS") is { Length: > 0 } own ? own :      // to try something without touching one's own settings
#endif
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "wv2-overlay", "settings.json");

        /// <summary>The last <see cref="Load"/> found no settings it could use, as on the first start.</summary>
        public bool FirstStart { get; private set; }

        public OverlaySettings Load(IReadOnlyList<Rect> screens)
        {
            OverlaySettings? s = null;
            _unread = false;
            try
            {
                if (File.Exists(_path))
                {
                    string text = "";
                    Retry(() => text = File.ReadAllText(_path));
                    s = JsonSerializer.Deserialize<OverlaySettings>(text);
                    _unread = s == null;
                }
            }
            catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
            {
                _unread = true;
            }
            FirstStart = s == null;
            if (s == null) return PresetUpgrade.FirstStart();
            if (s.DesignList < OverlaySettings.CurrentDesignList) KeepCopy($"designs{s.DesignList}");
            if (PresetUpgrade.Needed(s)) KeepCopy("presets");
            return AlertLookUpgrade.Apply(PresetUpgrade.Apply(DesignListUpgrade.Apply(Sanitize(s, screens))));
        }

        /// <summary>Saved layouts are about to change: keep the file as it was, once, so the change can be undone.</summary>
        private void KeepCopy(string before)
        {
            string copy = $"{_path}.{before}.bak";
            try
            {
                if (!File.Exists(copy)) File.Copy(_path, copy);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // not worth stopping the overlay for
            }
        }

        public void Save(OverlaySettings s)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(s with { DesignList = OverlaySettings.CurrentDesignList }, Json));
            if (_unread)
            {
                // the layouts in it may still be good, so the defaults never replace the only copy
                if (File.Exists(_path)) Retry(() => File.Copy(_path, UnreadPath(), overwrite: false));
                _unread = false;
            }
            Retry(() => File.Move(tmp, _path, overwrite: true));
        }

        private string UnreadPath() => Path.Combine(Path.GetDirectoryName(_path)!,
            $"{Path.GetFileNameWithoutExtension(_path)}.unread-{DateTime.Now:yyyyMMdd-HHmmss-fff}{Path.GetExtension(_path)}");

        /// <summary>
        /// Antivirus and search indexers hold a file open for a few milliseconds, and Windows then refuses to
        /// read or replace it (reported as in use or access denied). Retries for about 0.3 s, then lets the error through.
        /// </summary>
        private void Retry(Action action)
        {
            for (int delayMs = 5; ; delayMs *= 2)
            {
                try
                {
                    action();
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

            double cardGB = s.GpuRamGB is > 0 and < 10000 ? s.GpuRamGB : 0;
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
                PinSource = Enum.IsDefined(typeof(PinSource), s.PinSource) ? s.PinSource : PinSource.Automatic,
                Layout = Enum.IsDefined(typeof(OverlayLayout), s.Layout) ? s.Layout : OverlayLayout.Basic,
                Custom = s.Custom == null ? null : ComponentCatalog.Sanitize(s.Custom),
                BoxStyles = CleanStyles(s.BoxStyles, cardGB),
                GpuRamGB = cardGB,
                GroupColours = CleanGroupColours(s.GroupColours),
                OverlayName = OverlaySettings.CleanOverlayName(s.OverlayName),
                Alerts = s.Alerts?.Clean(),
                CloseWaitSeconds = Math.Clamp(s.CloseWaitSeconds, OverlaySettings.MinCloseWait, OverlaySettings.MaxCloseWait),
                LockWhenDone = Enum.IsDefined(typeof(LockWhenDone), s.LockWhenDone) ? s.LockWhenDone : LockWhenDone.Ask,
                GraphMotion = Enum.IsDefined(typeof(GraphMotion), s.GraphMotion) ? s.GraphMotion : GraphMotion.Balanced,
                Look = Enum.IsDefined(typeof(BoxLook), s.Look) ? s.Look : BoxLook.Flat,
                WakeDelay = OverlaySettings.ClampWake(s.WakeDelay),
            };
        }

        /// <summary>Drops groups that do not exist and colours that cannot be read; none left gives null.</summary>
        private static Dictionary<string, string>? CleanGroupColours(Dictionary<string, string>? colours)
        {
            var kept = new Dictionary<string, string>();
            foreach (var (name, _) in BarOrder.Groups)
                if (colours != null && colours.TryGetValue(name, out var text) && Settings.BoxStyles.TryParseColor(text, out var hex)) kept[name] = hex;
            return kept.Count == 0 ? null : kept;
        }

        /// <summary>Drops boxes that do not exist, repairs what can be repaired and keeps only styles that differ from the default; none left gives null.</summary>
        private static Dictionary<string, BoxStyle>? CleanStyles(Dictionary<string, BoxStyle>? styles, double cardGB)
        {
            if (styles == null) return null;
            var kept = new Dictionary<string, BoxStyle>();
            foreach (var (id, style) in styles)
            {
                if (id == null || ComponentCatalog.Find(id) == null) continue;
                var clean = Settings.BoxStyles.Clean(id, style, cardGB);
                if (clean != Settings.BoxStyles.Default(id, cardGB)) kept[id] = clean;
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
