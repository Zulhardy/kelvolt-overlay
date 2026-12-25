using System.Reflection;

namespace Wv2Overlay.Ui
{
    /// <summary>What the About dialog shows: version (from the assembly), author and licence.</summary>
    public static class AboutInfo
    {
        public const string Author = "Zulhardy Rahim";
        public const string IssuesPage = "https://github.com/Zulhardy/kelvolt-overlay/issues";
        public const string RtxLensPage = "https://github.com/Codeh4ck/RTXLens";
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
