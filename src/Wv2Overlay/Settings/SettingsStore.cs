using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace Wv2Overlay.Settings
{
    /// <summary>Loads/saves <see cref="OverlaySettings"/> as JSON; never throws on bad input.</summary>
    public sealed class SettingsStore
    {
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

        public OverlaySettings Load()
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
            return Upgrade(s);
        }

        /// <summary>Repairs what was read and brings it up to this version.</summary>
        internal static OverlaySettings Upgrade(OverlaySettings s) => AlertLookUpgrade.Apply(PresetUpgrade.Apply(DesignListUpgrade.Apply(Sanitize(s))));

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

        private static OverlaySettings Sanitize(OverlaySettings s)
        {
            var d = OverlaySettings.Default;
            double Finite(double v, double fallback) => double.IsNaN(v) || double.IsInfinity(v) ? fallback : v;

            double width = Math.Max(OverlaySettings.MinWidth, Finite(s.Width, d.Width));
            double height = Math.Max(OverlaySettings.MinHeight, Finite(s.Height, d.Height));
            // no monitor may show this place now: the window finds one that is there and goes back when its own is on again
            bool placed = double.IsFinite(s.Left) && double.IsFinite(s.Top);
            double left = placed ? LayoutPieces.Place(s.Left) : d.Left, top = placed ? LayoutPieces.Place(s.Top) : d.Top;

            double cardGB = s.GpuRamGB is > 0 and < 10000 ? s.GpuRamGB : 0;
            var (library, active) = ComponentCatalog.SanitizeLibrary(s.CustomLayouts, s.ActiveCustom);
            return s with
            {
                TileOpacity = Math.Min(1.0, Math.Max(OverlaySettings.MinBoxOpacity, Finite(s.TileOpacity, 1.0))),
                VisibleHotkey = CleanHotkey(s.VisibleHotkey),
                LockHotkey = CleanHotkey(s.LockHotkey),
                NextHotkey = CleanHotkey(s.NextHotkey),
                PieceHotkey = CleanHotkey(s.PieceHotkey) is { Length: > 0 } first ? Input.PieceHotkeys.Of(first, 0) : CleanHotkey(s.PieceHotkey),
                SettingsHotkey = CleanHotkey(s.SettingsHotkey),
                ActionHotkeys = CleanActions(s.ActionHotkeys),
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
                AtSide = Enum.IsDefined(typeof(SideColumn), s.AtSide) ? s.AtSide : SideColumn.Ask,
                GraphMotion = Enum.IsDefined(typeof(GraphMotion), s.GraphMotion) ? s.GraphMotion : GraphMotion.Balanced,
                MenuColours = Enum.IsDefined(typeof(MenuColours), s.MenuColours) ? s.MenuColours : MenuColours.SameAsWindows,
                WithGames = Enum.IsDefined(typeof(GameMode), s.WithGames) ? s.WithGames : GameMode.Change,
                KnownGames = s.KnownGames == null ? null : ComponentCatalog.RememberGames(s.KnownGames),
                HiddenGames = s.HiddenGames == null ? null : ComponentCatalog.RememberGames(s.HiddenGames, ComponentCatalog.MaxRemovedGames),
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
        private static Dictionary<string, string>? CleanActions(Dictionary<string, string>? saved)
        {
            var known = new Dictionary<string, string>();
            foreach (var action in Enum.GetNames<Input.HotkeyAction>())
                if (saved != null && saved.TryGetValue(action, out var text) && CleanHotkey(text) is { } keys) known[action] = keys;
            return known.Count > 0 ? known : null;
        }

        private static string? CleanHotkey(string? text) =>
            string.IsNullOrEmpty(text) ? text : Input.HotkeyGesture.TryParse(text, out var g) && g.IsValid ? g.ToString() : null;
    }
}
