using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;

namespace Wv2Overlay.Hardware
{
    /// <summary>What the editor tells the user about FPS permission.</summary>
    public enum SetupStatus { Ready, NeedsSetup, NeedsSignOut, Unavailable }

    /// <summary>How the last attempt to change the permission ended, when there is something to say about it.</summary>
    public enum FpsChange { None, Failed, Undone }

    /// <summary>
    /// Listening for frame events needs administrator rights or membership of the Windows group "Performance Log Users".
    /// This adds (or removes) the current user from that group through one elevated <c>net.exe</c> call; the change applies after signing in again.
    /// </summary>
    public static class FpsSetup
    {
        private static readonly SecurityIdentifier PerformanceLogUsers = new SecurityIdentifier(WellKnownSidType.BuiltinPerformanceLoggingUsersSid, null);
        private const int ErrorCancelled = 1223;

        /// <summary>The group's name in the user's language (for example "Performance Log Users"), without the BUILTIN prefix.</summary>
        public static string GroupName()
        {
            try
            {
                string full = PerformanceLogUsers.Translate(typeof(NTAccount)).Value;
                int slash = full.LastIndexOf('\\');
                return slash >= 0 ? full[(slash + 1)..] : full;
            }
            catch (Exception ex) when (ex is IdentityNotMappedException || ex is SystemException)
            {
                return "Performance Log Users";
            }
        }

        /// <summary>The signed-in user as DOMAIN\name (or PC\name).</summary>
        public static string CurrentUser() => WindowsIdentity.GetCurrent().Name;

        public static string AddArguments(string group, string user) => Arguments(group, user, "/add");
        public static string RemoveArguments(string group, string user) => Arguments(group, user, "/delete");

        // Windows account names cannot contain a quote, so removing it keeps a name from closing its own argument.
        private static string Arguments(string group, string user, string action) =>
            $"localgroup \"{group.Replace("\"", "")}\" \"{user.Replace("\"", "")}\" {action}";

        /// <summary>True when this sign-in carries the group itself, however the account got into it.</summary>
        public static bool InGroup() => TokenHas(principal => principal.IsInRole(PerformanceLogUsers));

        /// <summary>True when this sign-in already carries the group, or the app runs as administrator.</summary>
        public static bool TokenHasGroup() => InGroup() || TokenHas(principal => principal.IsInRole(WindowsBuiltInRole.Administrator));

        private static bool TokenHas(Func<WindowsPrincipal, bool> role)
        {
            try
            {
                return role(new WindowsPrincipal(WindowsIdentity.GetCurrent()));
            }
            catch (Exception ex) when (ex is SystemException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>The full path matters: by name alone Windows looks in the current folder first, and a planted <c>net.exe</c> there would run as administrator.</summary>
        public static ProcessStartInfo Elevated(string arguments) =>
            new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "net.exe"), arguments) { WorkingDirectory = Environment.SystemDirectory, Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden };

        /// <summary>Runs <c>net.exe</c> with the given arguments after one Windows permission prompt. False if the prompt is declined or the command fails; never throws.</summary>
        public static bool RunElevated(string arguments)
        {
            try
            {
                using var process = Process.Start(Elevated(arguments));
                if (process == null) return false;
                process.WaitForExit();
                return process.ExitCode == 0;
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
            {
                return false;   // the user declined the prompt: not an error
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                Trace.TraceError("FPS setup failed: " + ex.Message);
                return false;
            }
        }

        public static SetupStatus Describe(FpsState state, bool setupRequested, bool tokenHasGroup) => state switch
        {
            FpsState.NeedsSetup => setupRequested && !tokenHasGroup ? SetupStatus.NeedsSignOut : SetupStatus.NeedsSetup,
            FpsState.Unavailable => SetupStatus.Unavailable,
            _ => SetupStatus.Ready,
        };
    }
}
