using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Wv2Overlay.Settings
{
    /// <summary>The last crashes, as text in a file beside the settings. It stays on this PC until its owner exports it.</summary>
    public sealed class CrashLog
    {
        private const int Kept = 10, LongestEntry = 8000;
        private const string Start = "=== ";

        private readonly string _path;
        private readonly object _writing = new object();
        private Exception? _last;

        public CrashLog(string path) => _path = path;

        public static string Beside(string settingsPath) => Path.Combine(Path.GetDirectoryName(settingsPath)!, "crash-log.txt");

        public static string FileName(DateTime now) => $"KelVolt-crash-log-{now:yyyy-MM-dd}.txt";

        public bool HasEntries => File.Exists(_path) && new FileInfo(_path).Length > 0;

        /// <summary>Adds one crash. The app is on its way down: nothing here may throw.</summary>
        public void Record(Exception crash, DateTime now, string? graphicsCard)
        {
            lock (_writing)
            {
                if (ReferenceEquals(crash, _last)) return;      // WPF tells of one crash in two places
                _last = crash;
                try
                {
                    var os = Environment.OSVersion.Version;
                    string what = crash.ToString();
                    if (what.Length > LongestEntry) what = what.Substring(0, LongestEntry) + " …";
                    string entry = $"{Start}{now:yyyy-MM-dd HH:mm:ss} ==={Environment.NewLine}" +
                        $"KelVolt {Ui.AboutInfo.Version}{Environment.NewLine}" +
                        $"Windows {(os.Build >= 22000 ? 11 : os.Major)} (build {os.Build}){Environment.NewLine}" +
                        $"Graphics card: {graphicsCard ?? "unknown"}{Environment.NewLine}{Environment.NewLine}" +
                        WithoutUserName(what) + Environment.NewLine + Environment.NewLine;
                    var entries = Entries().Append(entry).ToList();
                    Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                    File.WriteAllText(_path, string.Concat(entries.Skip(Math.Max(0, entries.Count - Kept))));
                }
                catch (Exception) { }
            }
        }

        public void Export(string path) => File.Copy(_path, path, overwrite: true);

        private IEnumerable<string> Entries() => File.Exists(_path)
            ? Regex.Split(File.ReadAllText(_path), $"(?m)^(?={Start})").Where(e => e.StartsWith(Start, StringComparison.Ordinal))
            : Enumerable.Empty<string>();

        private static string WithoutUserName(string text)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return home.Length == 0 ? text : text.Replace(home, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase);
        }
    }
}
