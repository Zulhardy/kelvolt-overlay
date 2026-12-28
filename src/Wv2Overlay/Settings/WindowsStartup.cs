using System;
using System.IO;
using Microsoft.Win32;

namespace Wv2Overlay.Settings
{
    public enum StartupState { Off, On, Blocked }

    /// <summary>What Windows keeps about starting KelVolt at sign-in.</summary>
    public interface IStartupKeys
    {
        /// <summary>The command Windows runs; setting null removes it.</summary>
        string? Run { get; set; }
        /// <summary>Written when the user turns it off in Task Manager or Windows Settings. Microsoft does not document it.</summary>
        byte[]? Approved { get; }
        void ClearApproved();
    }

    public sealed class RegistryStartupKeys : IStartupKeys
    {
        private const string Name = "KelVolt";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        public string? Run
        {
            get
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                return key?.GetValue(Name) as string;
            }
            set
            {
                using var key = Registry.CurrentUser.CreateSubKey(RunKey);
                if (value == null) key.DeleteValue(Name, throwOnMissingValue: false);
                else key.SetValue(Name, value);
            }
        }

        public byte[]? Approved
        {
            get
            {
                using var key = Registry.CurrentUser.OpenSubKey(ApprovedKey);
                return key?.GetValue(Name) as byte[];
            }
        }

        public void ClearApproved()
        {
            using var key = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true);
            key?.DeleteValue(Name, throwOnMissingValue: false);
        }
    }

    /// <summary>Whether KelVolt starts when the user signs in to Windows. Windows' own list holds it; nothing goes into the settings file.</summary>
    public sealed class WindowsStartup
    {
        private readonly IStartupKeys _keys;
        private readonly string _exe;
        private readonly Func<string, bool> _exists;

        public WindowsStartup(IStartupKeys keys, string exe, Func<string, bool>? exists = null)
        {
            _keys = keys;
            _exe = exe;
            _exists = exists ?? File.Exists;
        }

        /// <summary>The real list, for the exe that is running; null where there is no exe to name.</summary>
        public static WindowsStartup? ForThisApp() =>
            Usable(Environment.ProcessPath) ? new WindowsStartup(new RegistryStartupKeys(), Environment.ProcessPath!) : null;

        /// <summary>Started as "dotnet KelVolt.dll" the process is dotnet.exe, which by itself would start nothing.</summary>
        internal static bool Usable(string? exe) =>
            !string.IsNullOrEmpty(exe) && !Path.GetFileName(exe).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase);

        public StartupState State
        {
            get
            {
                try
                {
                    if (_keys.Run == null) return StartupState.Off;
                    return _keys.Approved is { Length: > 0 } approved && (approved[0] & 1) == 1 ? StartupState.Blocked : StartupState.On;
                }
                catch (Exception ex) when (IsRefusal(ex)) { return StartupState.Off; }
            }
        }

        /// <summary>False when Windows, or something guarding it, refuses.</summary>
        public bool Set(bool on)
        {
            try
            {
                if (on) _keys.ClearApproved();
                _keys.Run = on ? Command : null;
                return true;
            }
            catch (Exception ex) when (IsRefusal(ex)) { return false; }
        }

        /// <summary>An entry naming a file that is gone (moved, renamed) is pointed at this one. A file that is still there keeps it.</summary>
        public void Repair()
        {
            try
            {
                if (_keys.Run is { } run && !_exists(FileOf(run))) _keys.Run = Command;
            }
            catch (Exception ex) when (IsRefusal(ex)) { }
        }

        private string Command => "\"" + _exe + "\"";

        private static string FileOf(string run)
        {
            run = run.Trim();
            int end = run.StartsWith('"') ? run.IndexOf('"', 1) : -1;
            return end > 0 ? run.Substring(1, end - 1) : run;
        }

        private static bool IsRefusal(Exception ex) =>
            ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException;
    }
}
