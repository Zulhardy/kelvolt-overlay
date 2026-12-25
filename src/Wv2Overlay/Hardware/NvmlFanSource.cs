using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>
    /// Every fan of an NVIDIA card straight from its driver (nvml.dll). Drivers from before late 2024 know only the percentage.
    /// A failed read gives nothing, and <see cref="NvmlSession"/> finds the driver again; a missing DLL or function marks the source unavailable for good.
    /// </summary>
    public sealed class NvmlFanSource : IGpuSensorSource
    {
        private const uint MostFans = 8;

        [StructLayout(LayoutKind.Sequential)] private struct FanSpeedInfo { public uint Version, Fan, Rpm; }
        private const uint FanSpeedInfoV1 = 12 | 1u << 24;      // the size of the structure, and its version

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetNumFans(IntPtr device, out uint count);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetFanSpeed_v2(IntPtr device, uint fan, out uint percent);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] private static extern int nvmlDeviceGetFanSpeedRPM(IntPtr device, ref FanSpeedInfo info);

        private readonly Func<IReadOnlyList<(double Rpm, double Percent)>?> _readFans;
        private bool _unavailable, _noRpm;

        public NvmlFanSource() => _readFans = ReadFromDriver;

        /// <param name="readFans">Each fan's speed and percentage, NaN for what the driver does not know; null when the read failed.</param>
        public NvmlFanSource(Func<IReadOnlyList<(double Rpm, double Percent)>?> readFans) => _readFans = readFans;

        public GpuSensorReading Read()
        {
            if (_unavailable) return GpuSensorReading.Unavailable;
            try { return _readFans() is { } fans ? GpuFans.Reading(fans) : GpuSensorReading.Unavailable; }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException
                                       || ex is MarshalDirectiveException || ex is SEHException)
            {
                _unavailable = true;
                System.Diagnostics.Trace.TraceWarning("GPU fans unavailable: " + ex.Message);
                return GpuSensorReading.Unavailable;
            }
        }

        private IReadOnlyList<(double Rpm, double Percent)>? ReadFromDriver()
        {
            var fans = new List<(double, double)>();
            bool answered = NvmlSession.Shared.Ask(device =>      // one question for all of it, so a card without fans is one failed answer and not several
            {
                int result = nvmlDeviceGetNumFans(device, out uint count);
                for (uint i = 0; result == 0 && i < Math.Min(count, MostFans); i++)
                    fans.Add((RpmOf(device, i), nvmlDeviceGetFanSpeed_v2(device, i, out uint percent) == 0 ? percent : double.NaN));
                return result;
            });
            return answered ? fans : null;
        }

        private double RpmOf(IntPtr device, uint fan)
        {
            if (_noRpm) return double.NaN;
            var info = new FanSpeedInfo { Version = FanSpeedInfoV1, Fan = fan };
            try { return nvmlDeviceGetFanSpeedRPM(device, ref info) == 0 ? info.Rpm : double.NaN; }
            catch (EntryPointNotFoundException) { _noRpm = true; return double.NaN; }
        }
    }

    /// <summary>What a card's fans become as a reading, whatever driver they come from.</summary>
    internal static class GpuFans
    {
        /// <summary>Fans whose speed is not known are left out, but if all of them are, only the percentage is given.</summary>
        public static GpuSensorReading Reading(IReadOnlyList<(double Rpm, double Percent)> fans)
        {
            var speeds = new List<double>();
            double percent = double.NaN;
            foreach (var (rpm, share) in fans)
            {
                if (!double.IsNaN(GpuLimits.Rpm(rpm))) speeds.Add(rpm);
                if (share >= 0 && share <= 200 && !(share <= percent)) percent = share;
            }
            return GpuSensorReading.Unavailable with { FanRpms = speeds.Count > 0 ? speeds : null, FanPct = percent };
        }
    }
}
