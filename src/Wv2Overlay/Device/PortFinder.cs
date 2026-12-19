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

        public static string? FindPortName()
        {
            try
            {
                var present = SerialPort.GetPortNames().ToHashSet(StringComparer.OrdinalIgnoreCase);
                using var root = Registry.LocalMachine.OpenSubKey(EnumKey);
                if (root == null) return null;
                foreach (var instance in root.GetSubKeyNames())
                {
                    using var p = root.OpenSubKey(instance + @"\Device Parameters");
                    // Registry keeps entries for unplugged devices; only a port that exists right now counts.
                    if (p?.GetValue("PortName") is string name && present.Contains(name)) return name;
                }
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)
            {
            }
            return null;
        }
    }
}
