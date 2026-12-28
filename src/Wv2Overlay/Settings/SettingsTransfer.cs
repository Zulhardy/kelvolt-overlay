using System;
using System.IO;
using System.Text.Json;

namespace Wv2Overlay.Settings
{
    /// <summary>All settings as one file, to keep a copy or to move to another PC.</summary>
    public static class SettingsTransfer
    {
        public const string FileFilter = "KelVolt settings (*.json)|*.json";
        private const long LargestFile = 5_000_000;      // real ones are some thousands of bytes

        public static string FileName(DateTime now) => $"KelVolt-settings-{now:yyyy-MM-dd}.json";

        /// <summary>What only says something about this PC is left out.</summary>
        public static void Export(OverlaySettings s, string path) =>
            new SettingsStore(path).Save(s with { FpsSetupRequested = false, FirstRunPending = false });

        /// <summary>The settings in the file, brought up to this version; null when it is no KelVolt settings file or comes from a newer one.</summary>
        public static OverlaySettings? Read(string path)
        {
            try
            {
                if (new FileInfo(path).Length > LargestFile) return null;
                string text = File.ReadAllText(path);
                using (var json = JsonDocument.Parse(text))
                {
                    // anything in braces would load, with everything at zero
                    var root = json.RootElement;
                    if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Left", out _) || !root.TryGetProperty("Opacity", out _) || !root.TryGetProperty("Decimals", out _)) return null;
                    if (root.TryGetProperty("DesignList", out var list) && list.GetInt32() > OverlaySettings.CurrentDesignList) return null;
                }
                var s = JsonSerializer.Deserialize<OverlaySettings>(text);
                return s == null ? null : SettingsStore.Upgrade(s);
            }
            catch (Exception)      // a file from anywhere: whatever is wrong with it, it is refused
            {
                return null;
            }
        }

        /// <summary>Replaces the settings at <paramref name="settingsPath"/>, keeping a copy of them beside it.</summary>
        public static void Apply(OverlaySettings imported, string settingsPath)
        {
            var store = new SettingsStore(settingsPath);
            bool fps = false;
            if (File.Exists(settingsPath))
            {
                string copy = Path.Combine(Path.GetDirectoryName(settingsPath)!, $"{Path.GetFileNameWithoutExtension(settingsPath)}.before-import-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
                File.Copy(settingsPath, copy);
                fps = store.Load().FpsSetupRequested;
            }
            store.Save(imported with { FpsSetupRequested = fps, FirstRunPending = false });
        }
    }
}
