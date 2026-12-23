using System;
using System.Linq;
using System.Runtime.InteropServices;

namespace Wv2Overlay.Hardware
{
    /// <summary>What Windows says about a card, in its own units; 0 or NaN where it has nothing to say.</summary>
    public readonly record struct WindowsGpuSample(double TempTenthsC, double CoreHz, double CoreMaxHz, double MemoryHz, double LoadPct, double OwnUsedBytes, double SharedUsedBytes);

    public static class WindowsGpuDecoder
    {
        private const double MiB = 1048576, MaxPlausibleC = 150, MaxPlausibleMHz = 5000;

        /// <summary>Below this a chip is taken to have no memory of its own, only a small reserved part, and to work in the PC's memory.</summary>
        private const double OwnMemoryNeededMiB = 1024;

        public static GpuSensorReading Decode(GpuCard card, WindowsGpuSample s)
        {
            double celsius = s.TempTenthsC / 10, limit = s.CoreMaxHz > 0 ? 2 * s.CoreMaxHz : MaxPlausibleMHz * 1e6;
            bool shares = card.OwnMemoryMiB < OwnMemoryNeededMiB;
            return GpuSensorReading.Unavailable with
            {
                CoreC = celsius > 0 && celsius < MaxPlausibleC ? celsius : double.NaN,
                CoreMHz = s.CoreHz > 0 && s.CoreHz <= limit ? s.CoreHz / 1e6 : double.NaN,
                MemoryMHz = s.MemoryHz > 0 ? s.MemoryHz / 1e6 : double.NaN,
                GpuLoadPct = s.LoadPct,
                VramUsedMiB = (shares ? s.OwnUsedBytes + s.SharedUsedBytes : s.OwnUsedBytes) / MiB,
                VramTotalMiB = shares ? card.OwnMemoryMiB + card.SharedMemoryMiB : card.OwnMemoryMiB,
            };
        }
    }

    /// <summary>
    /// Load, memory, clocks and core temperature of any brand of card, from Windows. When the card stops answering, as it does
    /// after its driver restarts, it is looked up again under its new id. A part of Windows that is missing turns the source off for good.
    /// </summary>
    public sealed class WindowsGpuSource : IGpuSensorSource, IDisposable
    {
        private const int Kind = 15, Engine = 61, Performance = 62;

        private readonly Func<GpuCard, WindowsGpuSample?> _read;
        private readonly Func<GpuCard?> _findAgain;
        private readonly GpuCounters _counters = new GpuCounters();
        private GpuCard _card;
        private bool _unavailable;

        public WindowsGpuSource(GpuCard card)
        {
            _card = card;
            _read = Ask;
            _findAgain = () => GpuCards.List().FirstOrDefault(c => c.Name == card.Name && c.Bus == card.Bus);
        }

        /// <param name="read">What Windows says about the card; null when the card is not there under that id.</param>
        /// <param name="findAgain">Looks the card up again; null when it is not there.</param>
        public WindowsGpuSource(GpuCard card, Func<GpuCard, WindowsGpuSample?> read, Func<GpuCard?> findAgain)
        {
            _card = card;
            _read = read;
            _findAgain = findAgain;
        }

        public GpuSensorReading Read()
        {
            if (_unavailable) return GpuSensorReading.Unavailable;
            try
            {
                if (_read(_card) is { } sample) return WindowsGpuDecoder.Decode(_card, sample);
                if (_findAgain() is { } found && found.Name == _card.Name) _card = found;
                return GpuSensorReading.Unavailable;
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is BadImageFormatException
                                       || ex is MarshalDirectiveException || ex is SEHException)
            {
                _unavailable = true;
                System.Diagnostics.Trace.TraceWarning("Windows graphics readings unavailable: " + ex.Message);
                return GpuSensorReading.Unavailable;
            }
        }

        private WindowsGpuSample? Ask(GpuCard card)
        {
            if (!Kmt.Query(card.Luid, Kind, new byte[4])) return null;
            byte[] performance = new byte[64], engine = new byte[56];
            bool hasPerformance = Kmt.Query(card.Luid, Performance, performance), hasEngine = Kmt.Query(card.Luid, Engine, engine);
            var (load, own, shared) = _counters.Read(card.Luid);
            return new WindowsGpuSample(
                hasPerformance ? BitConverter.ToUInt32(performance, 56) : 0,
                hasEngine ? BitConverter.ToUInt64(engine, 8) : 0, hasEngine ? BitConverter.ToUInt64(engine, 16) : 0,
                hasPerformance ? BitConverter.ToUInt64(performance, 8) : 0,
                load, own, shared);
        }

        public void Dispose() => _counters.Dispose();
    }
}
