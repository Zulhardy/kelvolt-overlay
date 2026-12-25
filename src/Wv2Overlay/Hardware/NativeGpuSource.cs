using System;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>What readings from a card's driver must look like to be believed.</summary>
    internal static class GpuLimits
    {
        public static double Celsius(double c) => c > 0 && c < 150 ? c : double.NaN;
        /// <summary>0 is a fan that stands still, as on a cool card.</summary>
        public static double Rpm(double rpm) => rpm >= 0 && rpm < 20000 ? rpm : double.NaN;
        public static double Watts(double w) => w > 0 && w < 2000 ? w : double.NaN;
    }

    /// <summary>
    /// Readings from a graphics maker's own driver file. A missing file or function turns the source off for good; a call that
    /// fails sets the driver up again some polls later, as after a driver restart or sleep.
    /// </summary>
    public abstract class NativeGpuSource : IDriverSource
    {
        /// <summary>Polls to wait after a failure, so a card that never answers does not set its driver up every second.</summary>
        public const int RetryAfter = 10;

        private bool _ready, _answered, _worked, _off;
        private int _wait;

        public bool Untried => !_off && !_answered && _wait <= 1;

        /// <summary>Gets the driver ready, letting go of what an earlier call held; false when that does not work now.</summary>
        protected abstract bool SetUp();

        /// <summary>One reading; null when the driver gave an error.</summary>
        protected abstract GpuSensorReading? Ask();

        public GpuSensorReading Read()
        {
            if (_off) return GpuSensorReading.Unavailable;
            if (_wait > 0 && --_wait > 0) return GpuSensorReading.Unavailable;
            try
            {
                if (!_ready) _ready = SetUp();
                if (_ready && Ask() is { } reading)
                {
                    _answered = _worked = true;      // also when the chip has nothing to tell: the calls themselves work
                    return reading;
                }
                AskLater();
            }
            catch (SEHException ex) when (_worked)      // it can do this while its driver is being replaced
            {
                AskLater();
                System.Diagnostics.Trace.TraceWarning("Graphics driver failed, asked again later: " + ex.Message);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException
                                       || ex is MarshalDirectiveException || ex is SEHException)
            {
                _off = true;
                System.Diagnostics.Trace.TraceWarning("Graphics driver readings unavailable: " + ex.Message);
            }
            return GpuSensorReading.Unavailable;
        }

        private void AskLater()
        {
            _ready = _answered = false;
            _wait = RetryAfter;
        }
    }
}
