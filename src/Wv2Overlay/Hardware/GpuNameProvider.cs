using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Win32;

namespace Wv2Overlay.Hardware
{
    public sealed record GpuAdapter(string Name, string PnpDeviceId);

    public static class GpuNameProvider
    {
        private const string DisplayClassKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";

        /// <summary>Chooses the adapter name to show: discrete NVIDIA/AMD first, Intel integrated next, generic Microsoft adapters last.</summary>
        public static string? Pick(IEnumerable<GpuAdapter> adapters)
        {
            return adapters
                .Where(a => !string.IsNullOrWhiteSpace(a.Name))
                .Select((a, index) => (a, index))
                .OrderBy(x => Rank(x.a)).ThenBy(x => x.index)
                .Select(x => x.a.Name.Trim())
                .FirstOrDefault();
        }

        private static int Rank(GpuAdapter a)
        {
            string id = a.PnpDeviceId.ToUpperInvariant();
            if (a.Name.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)) return 3;
            if (id.Contains("VEN_10DE") || id.Contains("VEN_1002")) return 0;
            if (id.Contains("VEN_8086")) return 2;
            return 1;
        }

        /// <summary>Reads installed display adapters from the registry; null if none can be read.</summary>
        public static string? Detect()
        {
            try
            {
                using var root = Registry.LocalMachine.OpenSubKey(DisplayClassKey);
                if (root == null) return null;
                var found = new List<GpuAdapter>();
                foreach (var sub in root.GetSubKeyNames().Where(n => n.Length == 4 && n.All(char.IsDigit)))
                {
                    using var k = root.OpenSubKey(sub);
                    if (k?.GetValue("DriverDesc") is string name)
                        found.Add(new GpuAdapter(name, k.GetValue("MatchingDeviceId") as string ?? ""));
                }
                return Pick(found);
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)
            {
                return null;
            }
        }
    }
}
