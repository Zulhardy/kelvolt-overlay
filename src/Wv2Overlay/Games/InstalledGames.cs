using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Wv2Overlay.Games
{
    /// <summary>A game a store has a record of. Exe is its program's name without ".exe", where the record says.</summary>
    public sealed record InstalledGame(string Title, string Store, string StoreId, string Folder, string? Exe);

    /// <summary>The parts of the registry and the disk the stores write their records in. Only ever read.</summary>
    public interface IStoreRecords
    {
        /// <summary>A key begins with HKLM\ or HKCU\.</summary>
        string? Value(string key, string name);
        IReadOnlyList<string> SubKeys(string key);
        IReadOnlyList<string> Files(string folder, string pattern);
        IReadOnlyList<string> Folders(string folder);
        /// <summary>Null when the file is missing or refused.</summary>
        byte[]? Read(string path);
        bool FolderExists(string folder);
        IReadOnlyList<string> Drives();
        string ProgramData { get; }
    }

    /// <summary>The games installed on this PC, as Steam, Epic, GOG, Ubisoft, EA, Battle.net and Xbox record them.</summary>
    public static class InstalledGames
    {
        private const string Gog = @"HKLM\SOFTWARE\WOW6432Node\GOG.com\Games", Ubisoft = @"HKLM\SOFTWARE\WOW6432Node\Ubisoft\Launcher\Installs";
        private static readonly string[] Uninstall = { @"HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };

        public static IReadOnlyList<InstalledGame> Find(IStoreRecords records)
        {
            var found = new List<InstalledGame>();
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var store in new Func<IStoreRecords, IEnumerable<InstalledGame?>>[] { Steam, Epic, GogGames, UbisoftGames, Installed, Xbox })
                try
                {
                    foreach (var game in store(records))
                    {
                        if (game == null) continue;
                        var folder = Tidy(game.Folder);
                        var title = game.Title.Replace("™", "").Replace("®", "").Trim();
                        if (title.Length == 0 || folder.Length == 0 || !records.FolderExists(folder) || !folders.Add(folder)) continue;
                        found.Add(game with { Title = title, Folder = folder });
                    }
                }
                catch (Exception) { }      // records written by other programs: a store that cannot be read is left out
            return found.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static string Tidy(string folder)
        {
            var tidy = folder.Trim().Replace('/', '\\').TrimEnd('\\');
            return tidy.Length == 2 && tidy[1] == ':' ? tidy + "\\" : tidy;      // a drive's root keeps its slash
        }

        private static string? Program(string? path)
        {
            var name = Path.GetFileNameWithoutExtension((path ?? "").Trim().Replace('/', '\\'));
            return name.Length == 0 ? null : name;
        }

        /// <summary>One entry that cannot be read does not take the rest of its store with it.</summary>
        private static InstalledGame? Try(Func<InstalledGame?> read)
        {
            try { return read(); }
            catch (Exception) { return null; }
        }

        private static string? Text(IStoreRecords r, string path) => r.Read(path) is { } bytes ? Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF') : null;

        /// <summary>The values of a name in Steam's own text format.</summary>
        private static IEnumerable<string> Vdf(string text, string name) =>
            Regex.Matches(text, "\"" + name + "\"\\s+\"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.IgnoreCase).Select(m => m.Groups[1].Value.Replace("\\\\", "\\").Replace("\\\"", "\""));

        private static IEnumerable<InstalledGame?> Steam(IStoreRecords r)
        {
            var steam = r.Value(@"HKCU\Software\Valve\Steam", "SteamPath") ?? r.Value(@"HKLM\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
            if (steam == null) yield break;
            steam = Tidy(steam);
            var libraries = new[] { steam }.Concat(Vdf(Text(r, Path.Combine(steam, "steamapps", "libraryfolders.vdf")) ?? "", "path").Select(Tidy))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            foreach (var apps in libraries.Select(l => Path.Combine(l, "steamapps")))
                foreach (var manifest in r.Files(apps, "appmanifest_*.acf"))
                    yield return Try(() =>
                    {
                        var text = Text(r, manifest) ?? "";
                        string? id = Vdf(text, "appid").FirstOrDefault(), name = Vdf(text, "name").FirstOrDefault(), dir = Vdf(text, "installdir").FirstOrDefault();
                        return id is null or "228980" || name == null || string.IsNullOrEmpty(dir) ? null : new InstalledGame(name, "Steam", id, Path.Combine(apps, "common", dir), null);
                    });
        }

        private static IEnumerable<InstalledGame?> Epic(IStoreRecords r)
        {
            foreach (var item in r.Files(Path.Combine(r.ProgramData, "Epic", "EpicGamesLauncher", "Data", "Manifests"), "*.item"))
                yield return Try(() =>
                {
                    using var json = JsonDocument.Parse(Text(r, item) ?? "");
                    string Get(string name) => json.RootElement.TryGetProperty(name, out var v) ? v.GetString() ?? "" : "";
                    string app = Get("AppName"), main = Get("MainGameAppName");
                    return app.Length == 0 || main.Length > 0 && app != main ? null : new InstalledGame(Get("DisplayName"), "Epic", app, Get("InstallLocation"), Program(Get("LaunchExecutable")));
                });
        }

        private static IEnumerable<InstalledGame?> GogGames(IStoreRecords r) => r.SubKeys(Gog).Select(id => Try(() =>
        {
            var key = Gog + "\\" + id;
            string? name = r.Value(key, "gameName"), path = r.Value(key, "path");
            return !string.IsNullOrEmpty(r.Value(key, "dependsOn")) || name == null || path == null ? null
                : new InstalledGame(name, "GOG", id, path, Program(r.Value(key, "exe") ?? r.Value(key, "exeFile")));
        }));

        private static IEnumerable<InstalledGame?> UbisoftGames(IStoreRecords r) => r.SubKeys(Ubisoft).Select(id => Try(() =>
        {
            if (r.Value(Ubisoft + "\\" + id, "InstallDir") is not { } dir) return null;
            var title = Uninstall.Select(u => r.Value(u + "\\Uplay Install " + id, "DisplayName")).FirstOrDefault(t => t != null) ?? Path.GetFileName(Tidy(dir));
            return new InstalledGame(title, "Ubisoft", id, dir, null);
        }));

        /// <summary>EA's and Blizzard's games are known from Windows' own list of installed programs.</summary>
        private static IEnumerable<InstalledGame?> Installed(IStoreRecords r) => Uninstall.SelectMany(root => r.SubKeys(root).Select(id => Try(() =>
        {
            var key = root + "\\" + id;
            string publisher = r.Value(key, "Publisher") ?? "", name = r.Value(key, "DisplayName") ?? "", folder = Tidy(r.Value(key, "InstallLocation") ?? "");
            if (folder.Length == 0) return null;
            if (publisher.Contains("Electronic Arts", StringComparison.OrdinalIgnoreCase))
                return name != "EA app" && r.FolderExists(Path.Combine(folder, "__Installer")) ? new InstalledGame(name, "EA", id, folder, null) : null;
            return publisher == "Blizzard Entertainment" && name != "Battle.net" ? new InstalledGame(name, "Battle.net", id, folder, null) : null;
        })));

        private static IEnumerable<InstalledGame?> Xbox(IStoreRecords r)
        {
            foreach (var drive in r.Drives())
            {
                var mark = r.Read(Path.Combine(drive, ".GamingRoot"));
                if (mark == null || mark.Length < 10 || Encoding.ASCII.GetString(mark, 0, 4) != "RGBX") continue;
                foreach (var root in Encoding.Unicode.GetString(mark, 8, (mark.Length - 8) & ~1).Split('\0', StringSplitOptions.RemoveEmptyEntries))
                    foreach (var game in r.Folders(Path.Combine(drive, root.TrimStart('\\'))))
                        yield return Try(() =>
                        {
                            var content = Path.Combine(game, "Content");
                            if (Text(r, Path.Combine(content, "MicrosoftGame.config")) is not { } config) return null;
                            var xml = XDocument.Parse(config).Root!;
                            var folder = Path.GetFileName(game);
                            var title = (string?)xml.Element("ShellVisuals")?.Attribute("DefaultDisplayName");
                            if (string.IsNullOrWhiteSpace(title) || title.StartsWith("ms-resource", StringComparison.OrdinalIgnoreCase)) title = folder;
                            return new InstalledGame(title, "Xbox", (string?)xml.Element("Identity")?.Attribute("Name") ?? folder, content,
                                Program((string?)xml.Element("ExecutableList")?.Element("Executable")?.Attribute("Name")));
                        });
            }
        }
    }
}
