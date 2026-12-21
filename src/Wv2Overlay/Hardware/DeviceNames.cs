using System;
using System.Text.RegularExpressions;

namespace Wv2Overlay.Hardware
{
    /// <summary>Names of this PC and its chips, shortened so they fit a small box.</summary>
    public static class DeviceNames
    {
        /// <summary>The computer's name as Windows shows it; never blank.</summary>
        public static string PcName()
        {
            string name = Environment.MachineName;
            return string.IsNullOrWhiteSpace(name) ? "This PC" : name.Trim();
        }

        /// <summary>"NVIDIA GeForce RTX 5090" becomes "RTX 5090"; empty for none.</summary>
        public static string ShortGpu(string? full)
        {
            string s = Tidy(full);
            s = Regex.Replace(s, @"^(NVIDIA GeForce|NVIDIA|AMD Radeon|AMD|Intel) ", "", RegexOptions.IgnoreCase);
            return s.Trim();
        }

        /// <summary>"13th Gen Intel(R) Core(TM) i7-14700K" becomes "Core i7-14700K"; empty for none.</summary>
        public static string ShortCpu(string? full)
        {
            string s = Tidy(full);
            s = Regex.Replace(s, @"^\d+(st|nd|rd|th) Gen ", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"^(Intel|AMD) ", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+CPU\s*@.*$", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+@\s*[\d.]+\s*GHz$", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+with Radeon .*$", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+\d+-Core Processor$", "", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\s+Processor$", "", RegexOptions.IgnoreCase);
            return s.Trim();
        }

        private static string Tidy(string? name) =>
            Regex.Replace((name ?? "").Replace("(R)", "").Replace("(TM)", "").Replace("(tm)", ""), @"\s+", " ").Trim();
    }
}
