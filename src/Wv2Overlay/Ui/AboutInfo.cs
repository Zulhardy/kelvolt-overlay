using System.Collections.Generic;
using System.Reflection;

namespace Wv2Overlay.Ui
{
    /// <summary>A project this app owes something to. Author is empty for one made by many.</summary>
    public sealed record Credit(string Project, string Author, string What, string Url);

    /// <summary>What the About dialog shows: version (from the assembly), author and licence.</summary>
    public static class AboutInfo
    {
        public const string Author = "Zulhardy Rahim";
        public const string IssuesPage = "https://github.com/Zulhardy/kelvolt-overlay/issues";
        /// <summary>Also in the README, under Credits.</summary>
        public static IReadOnlyList<Credit> Credits { get; } = new[]
        {
            new Credit("RTXLens", "Codeh4ck", "Which graphics cards have pin sensors, and how to read them", "https://github.com/Codeh4ck/RTXLens"),
            new Credit("LibreHardwareMonitor", "", "What the WireView models send", "https://github.com/LibreHardwareMonitor/LibreHardwareMonitor"),
            new Credit("wireview-linux", "emaspa", "What the WireView II models send", "https://github.com/emaspa/wireview-linux"),
        };

        public const string SupportPage = "https://ko-fi.com/zulhardy";

        public static string Version
        {
            get
            {
                var info = typeof(AboutInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                if (string.IsNullOrEmpty(info)) return "1.11.1";
                int plus = info.IndexOf('+');
                return plus >= 0 ? info.Substring(0, plus) : info;      // drop the source-revision suffix the SDK appends
            }
        }

        public const string About = "An always-on-top pin overlay for Thermal Grizzly WireViews and graphics cards with pin sensors.";

        public static string Text =>
            "KelVolt Overlay " + Version + "\r\n" +
            About + "\r\n\r\n" +
            "Author: " + Author + "\r\n" +
            "Licence: MIT\r\n" +
            "Thanks to Codeh4ck, whose RTXLens showed how to read the pins of graphics cards";
    }
}
