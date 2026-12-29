using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using Microsoft.Win32;

namespace Wv2Overlay.Games
{
    /// <summary>This PC's registry and disks, for reading only. Whatever is missing or refused is simply not there.</summary>
    public sealed class StoreRecords : IStoreRecords
    {
        private const long LargestFile = 2_000_000;      // a store's record is some thousands of bytes

        public string ProgramData => Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

        public string? Value(string key, string name) => Guard(() =>
        {
            using var open = Open(key);
            return open?.GetValue(name)?.ToString();
        });

        public IReadOnlyList<string> SubKeys(string key) => Guard(() =>
        {
            using var open = Open(key);
            return open?.GetSubKeyNames();
        }) ?? Array.Empty<string>();

        public IReadOnlyList<string> Files(string folder, string pattern) => Guard(() => Local(folder) ? Directory.GetFiles(folder, pattern) : null) ?? Array.Empty<string>();

        public IReadOnlyList<string> Folders(string folder) => Guard(() => Local(folder) ? Directory.GetDirectories(folder) : null) ?? Array.Empty<string>();

        public byte[]? Read(string path) => Guard(() => Local(path) && new FileInfo(path) is { Exists: true, Length: <= LargestFile } ? File.ReadAllBytes(path) : null);

        public bool FolderExists(string folder) => Local(folder) && Directory.Exists(folder);

        public IReadOnlyList<string> Drives() => Guard(() => DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).Select(d => d.Name).ToArray()) ?? Array.Empty<string>();

        /// <summary>
        /// Only a path that begins with a drive letter is looked up. A network path has many spellings,
        /// and a record or an imported file must not make Windows sign in somewhere.
        /// </summary>
        internal static bool Local(string path) => path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] is '\\' or '/';

        private static RegistryKey? Open(string key)
        {
            var at = key.IndexOf('\\');
            var hive = key[..at] == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine;
            return hive.OpenSubKey(key[(at + 1)..]);
        }

        private static T? Guard<T>(Func<T?> read) where T : class
        {
            try { return read(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException || ex is ArgumentException || ex is NotSupportedException) { return null; }
        }
    }
}
