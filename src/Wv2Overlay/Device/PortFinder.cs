using System;
using System.IO.Ports;
using System.Linq;
using Microsoft.Win32;

namespace Wv2Overlay.Device
{
    /// <summary>Finds the COM port of the WireView (STM32 USB serial, VID_0483&amp;PID_5740).</summary>
    public static class PortFinder
    {
        private const string EnumKey = @"SYSTEM\CurrentControlSet\Enum\USB\VID_0483&PID_5740";

        public static string? FindPortName() => FindPortNames().FirstOrDefault();

        /// <summary>
        /// Every COM port that exists right now and carries this VID/PID. The ID is the generic STM32 serial one,
        /// so a caller must still confirm which port is really a WireView.
        /// </summary>
        public static System.Collections.Generic.IReadOnlyList<string> FindPortNames()
        {
            var found = new System.Collections.Generic.List<string>();
            try
            {
                var present = SerialPort.GetPortNames().ToHashSet(StringComparer.OrdinalIgnoreCase);
                using var root = Registry.LocalMachine.OpenSubKey(EnumKey);
                if (root == null) return found;
                foreach (var instance in root.GetSubKeyNames())
                {
                    using var p = root.OpenSubKey(instance + @"\Device Parameters");
                    // Registry keeps entries for unplugged devices; only a port that exists right now counts.
                    if (p?.GetValue("PortName") is string name && present.Contains(name) && !found.Contains(name, StringComparer.OrdinalIgnoreCase))
                        found.Add(name);
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)
            {
            }
            return found;
        }
    }
}
