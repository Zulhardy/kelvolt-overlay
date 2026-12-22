using System;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace Wv2Overlay.Hardware
{
    public static class CpuNameProvider
    {
        private const string Key = @"HARDWARE\DESCRIPTION\System\CentralProcessor\0";

        /// <summary>The processor's name from the registry ("13th Gen Intel(R) Core(TM) i7-14700K"); null if it cannot be read.</summary>
        public static string? Detect()
        {
            try
            {
                using var k = Registry.LocalMachine.OpenSubKey(Key);
                return k?.GetValue("ProcessorNameString") is string name && !string.IsNullOrWhiteSpace(name) ? name.Trim() : null;
            }
            catch (Exception ex) when (ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException)
            {
                return null;
            }
        }
    }
}
