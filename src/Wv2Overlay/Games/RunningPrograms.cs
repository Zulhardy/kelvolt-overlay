using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Games
{
    /// <summary>What Windows says about the programs that are running. Only their names, window titles and file paths are read.</summary>
    public interface IRunningPrograms
    {
        bool IsRunning(string exe);
        /// <summary>The same, run from this folder. A program whose folder cannot be read counts by its name.</summary>
        bool IsRunning(string exe, string? folder) => IsRunning(exe);
        /// <summary>A store's game is known by the folder, whatever its program is called.</summary>
        bool IsRunning(GameTie game) => IsRunning(game.Exe, game.Folder);
        /// <summary>The folder of the program in front; null where that cannot be told.</summary>
        string? FrontFolder() => null;
        /// <summary>A game's saved folder is no longer on this PC.</summary>
        bool FolderGone(string folder) => false;
        /// <summary>The program in front; KelVolt itself counts as whatever was there before. Null where that cannot be told.</summary>
        string? Front();
        /// <summary>The programs with a window, to choose a game from: without KelVolt and Windows' own.</summary>
        IReadOnlyList<GameTie> WithWindows();
        /// <summary>The program in front if it fills its whole screen, as games do; null otherwise.</summary>
        GameTie? FullScreen() => null;
    }

    public sealed class WindowsPrograms : IRunningPrograms
    {
        /// <summary>Known not to be games. Only these are left out, so that a game can never go missing from the list.</summary>
        private static readonly HashSet<string> NotGames = new(StringComparer.OrdinalIgnoreCase)
        {
            "explorer", "ApplicationFrameHost", "TextInputHost", "SystemSettings", "ShellExperienceHost",      // Windows
            "msedge", "chrome", "firefox", "brave", "opera", "vivaldi", "msedgewebview2",      // browsers, and web windows inside other apps
            "Arc", "steam", "steamwebhelper", "EpicGamesLauncher", "Battle.net", "EADesktop", "upc", "UbisoftConnect", "GalaxyClient",      // game launchers
            "NVIDIA Overlay", "claude", "Discord", "Taskmgr", "Task Manager",
        };

        private readonly Func<int> _foreground;
        private readonly int _ownPid;
        private string? _front, _frontFolder;

        public WindowsPrograms() : this(FpsTargetPicker.ForegroundProcessId, Environment.ProcessId) { }

        internal WindowsPrograms(Func<int> foreground, int ownPid)
        {
            _foreground = foreground;
            _ownPid = ownPid;
        }

        public bool IsRunning(string exe) => IsRunning(exe, null);

        public bool IsRunning(string exe, string? folder)
        {
            if (exe.Length == 0) return false;      // Windows would answer with every program
            bool running = false;
            foreach (var p in Process.GetProcessesByName(exe))
                using (p)
                    running = running || folder == null || (FolderOf(p.Id) is not { } from || from.Equals(folder, StringComparison.OrdinalIgnoreCase));
            return running;
        }

        public bool IsRunning(GameTie game)
        {
            bool anyName = game.Store != null && game.Folder != null;      // the folder says it, whatever the program is called
            return All().Any(p => (anyName || string.Equals(p.Exe, game.Exe, StringComparison.OrdinalIgnoreCase)) && game.Runs(p.Exe, p.Folder.Value));
        }

        private (string Exe, Lazy<string?> Folder)[] _all = Array.Empty<(string, Lazy<string?>)>();
        private long _looked = -1;

        /// <summary>Every program; one look serves every game of one step, and a folder is asked for only where it matters.</summary>
        private (string Exe, Lazy<string?> Folder)[] All()
        {
            if (_looked >= 0 && Environment.TickCount64 - _looked < 500) return _all;
            var found = new List<(string, Lazy<string?>)>();
            foreach (var p in Process.GetProcesses())
                using (p)
                {
                    try
                    {
                        int id = p.Id;
                        found.Add((p.ProcessName, new Lazy<string?>(() => FolderOf(id))));
                    }
                    catch (Exception ex) when (ex is InvalidOperationException || ex is Win32Exception) { }      // it ended meanwhile
                }
            _looked = Environment.TickCount64;
            return _all = found.ToArray();
        }

        public string? FrontFolder() => _frontFolder;

        /// <summary>A folder on the network is never looked up, as in <see cref="StoreRecords.Local"/>.</summary>
        public bool FolderGone(string folder) => StoreRecords.Local(folder) && !Directory.Exists(folder);

        /// <summary>Only Windows is asked, as Task Manager does: the program itself is not opened for reading or writing.</summary>
        private static string? FolderOf(int pid)
        {
            var process = OpenProcess(QueryLimitedInformation, false, pid);
            if (process == IntPtr.Zero) return null;      // refused
            try
            {
                var path = new StringBuilder(1024);
                int length = path.Capacity;
                return QueryFullProcessImageName(process, 0, path, ref length) ? Path.GetDirectoryName(path.ToString()) : null;
            }
            finally { CloseHandle(process); }
        }

        private const int QueryLimitedInformation = 0x1000;
        [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder name, ref int size);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

        public string? Front()
        {
            int pid = _foreground();
            if (pid == _ownPid) return _front;
            if (pid == 0) return _frontFolder = _front = null;
            try
            {
                using var p = Process.GetProcessById(pid);
                _front = p.ProcessName;
                _frontFolder = FolderOf(pid);
                return _front;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) { return _frontFolder = _front = null; }      // gone, or protected
        }

        internal static bool Listed(string name) => !NotGames.Contains(name);

        internal static bool Covers(Rectangle window, Rectangle screen) => window.Contains(screen);

        /// <summary>The window's title, unless it says nothing (Guild Wars 2 calls its own "Untitled"): then what the program's file or its folder calls it.</summary>
        internal static string NameFor(string window, string exe, string? folder, Func<(string? Product, string? Description)> file)
        {
            if (!string.IsNullOrWhiteSpace(window) && !window.Trim().Equals("Untitled", StringComparison.OrdinalIgnoreCase)) return window;
            var (product, description) = file();
            return !string.IsNullOrWhiteSpace(product) ? product : !string.IsNullOrWhiteSpace(description) ? description : FolderName(folder, exe);
        }

        /// <summary>Folders inside a game's own, which do not name it.</summary>
        private static readonly HashSet<string> Inner = new(StringComparer.OrdinalIgnoreCase)
            { "bin", "bin32", "bin64", "x64", "x86", "binaries", "win32", "win64", "retail", "live", "game", "release", "shipping" };
        /// <summary>Folders that hold many programs.</summary>
        private static readonly HashSet<string> Holding = new(StringComparer.OrdinalIgnoreCase)
            { "games", "program files", "program files (x86)", "common", "steamapps", "downloads", "desktop", "windowsapps" };

        /// <summary>The name of the folder the game is in; the program's file name where no folder says more.</summary>
        internal static string FolderName(string? folder, string exe)
        {
            for (var at = folder?.TrimEnd('\\'); !string.IsNullOrEmpty(at); at = Path.GetDirectoryName(at))
            {
                var name = Path.GetFileName(at);
                if (Inner.Contains(name)) continue;
                return name.Length == 0 || Holding.Contains(name) ? exe : name;
            }
            return exe;
        }

        private static (string?, string?) FileNames(string? folder, string exe)
        {
            if (folder == null || !StoreRecords.Local(folder)) return (null, null);
            try
            {
                var info = FileVersionInfo.GetVersionInfo(Path.Combine(folder, exe + ".exe"));
                return (info.ProductName, info.FileDescription);
            }
            catch (IOException) { return (null, null); }
        }

        /// <summary>A window with no title counts only from a folder that can be read and is not Windows' own.</summary>
        private static bool Windows(string? folder) => folder == null || (folder + "\\").StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\", StringComparison.OrdinalIgnoreCase);

        public GameTie? FullScreen()
        {
            var window = GetForegroundWindow();
            if (window == IntPtr.Zero || !GetWindowRect(window, out var at)) return null;
            if (!Covers(Rectangle.FromLTRB(at.Left, at.Top, at.Right, at.Bottom), System.Windows.Forms.Screen.FromHandle(window).Bounds)) return null;
            GetWindowThreadProcessId(window, out int pid);
            if (pid == _ownPid) return null;
            try
            {
                using var p = Process.GetProcessById(pid);
                if (!Listed(p.ProcessName) || GameTie.IsHelper(p.ProcessName)) return null;
                string name = p.ProcessName;
                var folder = FolderOf(pid);
                if (string.IsNullOrWhiteSpace(p.MainWindowTitle) && Windows(folder)) return null;
                return ComponentCatalog.CleanGame(new GameTie(name, NameFor(p.MainWindowTitle, name, folder, () => FileNames(folder, name)), folder));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) { return null; }      // gone, or protected
        }

        [StructLayout(LayoutKind.Sequential)] private struct Edges { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Edges edges);
        [DllImport("user32.dll")] private static extern int GetWindowThreadProcessId(IntPtr window, out int pid);

        public IReadOnlyList<GameTie> WithWindows()
        {
            var found = new SortedDictionary<string, GameTie>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var p in Process.GetProcesses())
                using (p)
                {
                    try
                    {
                        if (p.Id == _ownPid || p.MainWindowHandle == IntPtr.Zero || !Listed(p.ProcessName)) continue;
                        string name = p.ProcessName;
                        var folder = FolderOf(p.Id);
                        if (string.IsNullOrWhiteSpace(p.MainWindowTitle) && Windows(folder)) continue;
                        var game = ComponentCatalog.CleanGame(new GameTie(name, NameFor(p.MainWindowTitle, name, folder, () => FileNames(folder, name)), folder))!;
                        found.TryAdd(game.Key, game);
                    }
                    catch (Exception ex) when (ex is InvalidOperationException || ex is Win32Exception) { }      // it ended meanwhile
                }
            return found.Values.OrderBy(g => g.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
    }
}
