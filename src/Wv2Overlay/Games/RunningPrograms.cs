using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Games
{
    /// <summary>What Windows says about the programs that are running. Only their names and window titles are read.</summary>
    public interface IRunningPrograms
    {
        bool IsRunning(string exe);
        /// <summary>The program in front; KelVolt itself counts as whatever was there before. Null where that cannot be told.</summary>
        string? Front();
        /// <summary>The programs with a window, to choose a game from: without KelVolt and Windows' own.</summary>
        IReadOnlyList<GameTie> WithWindows();
    }

    public sealed class WindowsPrograms : IRunningPrograms
    {
        private static readonly HashSet<string> Shell = new(StringComparer.OrdinalIgnoreCase) { "explorer", "ApplicationFrameHost", "TextInputHost", "SystemSettings", "ShellExperienceHost" };

        private readonly Func<int> _foreground;
        private readonly int _ownPid;
        private string? _front;

        public WindowsPrograms() : this(FpsTargetPicker.ForegroundProcessId, Environment.ProcessId) { }

        internal WindowsPrograms(Func<int> foreground, int ownPid)
        {
            _foreground = foreground;
            _ownPid = ownPid;
        }

        public bool IsRunning(string exe)
        {
            var found = Process.GetProcessesByName(exe);
            foreach (var p in found) p.Dispose();
            return found.Length > 0;
        }

        public string? Front()
        {
            int pid = _foreground();
            if (pid == _ownPid) return _front;
            if (pid == 0) return _front = null;
            try
            {
                using var p = Process.GetProcessById(pid);
                return _front = p.ProcessName;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is Win32Exception) { return _front = null; }      // gone, or protected
        }

        internal static bool Listed(string name) => !Shell.Contains(name);

        public IReadOnlyList<GameTie> WithWindows()
        {
            var found = new SortedDictionary<string, GameTie>(StringComparer.CurrentCultureIgnoreCase);
            foreach (var p in Process.GetProcesses())
                using (p)
                {
                    try
                    {
                        if (p.Id == _ownPid || p.MainWindowHandle == IntPtr.Zero || !Listed(p.ProcessName) || string.IsNullOrWhiteSpace(p.MainWindowTitle)) continue;
                        found.TryAdd(p.ProcessName, ComponentCatalog.CleanGame(new GameTie(p.ProcessName, p.MainWindowTitle))!);
                    }
                    catch (Exception ex) when (ex is InvalidOperationException || ex is Win32Exception) { }      // it ended meanwhile
                }
            return found.Values.OrderBy(g => g.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
    }
}
