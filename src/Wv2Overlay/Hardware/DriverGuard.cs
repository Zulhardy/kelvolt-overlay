using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Wv2Overlay.Hardware
{
    /// <summary>Readings from a driver that could bring the app down.</summary>
    public interface IDriverSource : IGpuSensorSource
    {
        /// <summary>True when the next read calls the driver without it having answered since it was last set up.</summary>
        bool Untried { get; }
    }

    public static class DriverGuard
    {
        /// <summary>The version of a driver file in System32; empty when it is not installed.</summary>
        public static string VersionOf(string dll)
        {
            string path = Path.Combine(Environment.SystemDirectory, dll);
            if (!File.Exists(path)) return "";
            string? version = FileVersionInfo.GetVersionInfo(path).FileVersion;
            return string.IsNullOrWhiteSpace(version) ? "unknown" : version.Trim();
        }
    }

    /// <summary>
    /// Keeps a graphics driver that brings the app down from doing so at every start. A wrong driver call can end the program
    /// without an exception to catch, so a note is left before each call to a driver that has not answered yet, and removed after it. A note found at
    /// the next start means that call never came back, and the driver is left alone until its version changes.
    /// </summary>
    public sealed class GuardedGpuSource : IGpuSensorSource
    {
        private readonly IDriverSource _inner;
        private readonly string _notePath, _driverVersion;
        private bool _checked, _off;

        /// <param name="driverVersion">Empty when the driver is not installed, and then it is never called.</param>
        public GuardedGpuSource(IDriverSource inner, string notePath, string driverVersion)
        {
            _inner = inner;
            _notePath = notePath;
            _driverVersion = driverVersion;
            _off = driverVersion.Length == 0;
        }

        public GpuSensorReading Read()
        {
            if (_off) return GpuSensorReading.Unavailable;
            if (!_inner.Untried) return _inner.Read();
            try
            {
                if (!_checked && File.Exists(_notePath) && File.ReadAllText(_notePath) == _driverVersion)
                {
                    Trace.TraceWarning("Graphics driver not used: the app closed while calling it before.");
                    _off = true;
                    return GpuSensorReading.Unavailable;
                }
                _checked = true;
                LeaveNote();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Trace.TraceWarning("Graphics driver not used: no note could be left first (" + ex.GetType().Name + ").");
                _off = true;
                return GpuSensorReading.Unavailable;
            }

            var reading = _inner.Read();
            try { File.Delete(_notePath); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Trace.TraceWarning("The graphics driver note could not be removed (" + ex.GetType().Name + ").");
            }
            return reading;
        }

        private void LeaveNote()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_notePath)!);
            using var file = new FileStream(_notePath, FileMode.Create, FileAccess.Write);
            file.Write(Encoding.UTF8.GetBytes(_driverVersion));
            file.Flush(true);      // on the disk before the call, or it would be lost with the program
        }
    }
}
