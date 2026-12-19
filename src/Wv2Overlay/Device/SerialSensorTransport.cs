using System;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Threading;

namespace Wv2Overlay.Device
{
    /// <summary>
    /// Real serial access, using the same pattern as WireView2: take the shared named mutex, open the port,
    /// write one command byte, read the fixed reply, close, release. Only read-only commands are allowed.
    /// </summary>
    public sealed class SerialSensorTransport : ISensorTransport, IDisposable
    {
        private const string MutexName = "Global\\Access_USB_Sensors";
        private const int MutexWaitMs = 100;
        // The shared lock is held while talking to the device, so keep the whole exchange short:
        // a 100-byte reply takes ~10 ms at 115200 baud; anything beyond this cap is a stalled device.
        private const int ReplyTimeoutMs = 300;
        private const int PortTimeoutMs = 150;
        private readonly Func<Mutex> _mutexFactory;
        private Mutex? _mutex;

        public SerialSensorTransport() : this(() => new Mutex(false, MutexName)) { }

        /// <summary>The mutex is opened lazily so a failure to open it cannot crash start-up.</summary>
        public SerialSensorTransport(Func<Mutex> mutexFactory) => _mutexFactory = mutexFactory;

        public TransportResult Transact(byte command, int responseSize, out byte[] response)
        {
            if (command != DevicePoller.CmdReadVendorData && command != DevicePoller.CmdReadSensorValues)
                throw new ArgumentException($"Command 0x{command:X2} is not a permitted read-only command.", nameof(command));

            response = Array.Empty<byte>();
            if (_mutex == null)
            {
                try { _mutex = _mutexFactory(); }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is WaitHandleCannotBeOpenedException)
                {
                    return TransportResult.Failed; // cannot coordinate with WireView2, so do not touch the device
                }
            }

            string? portName = PortFinder.FindPortName();
            if (portName == null) return TransportResult.NoDevice;

            bool haveMutex;
            try { haveMutex = _mutex.WaitOne(MutexWaitMs); }
            catch (AbandonedMutexException) { haveMutex = true; } // previous owner died; the lock is ours now
            if (!haveMutex) return TransportResult.Busy;

            try
            {
                using var port = new SerialPort(portName, 115200, Parity.None, 8, StopBits.One)
                {
                    ReadTimeout = PortTimeoutMs,
                    WriteTimeout = PortTimeoutMs,
                };
                try { port.Open(); }
                catch (UnauthorizedAccessException) { return TransportResult.Busy; } // another program has the port
                catch (IOException) { return TransportResult.Failed; }

                try
                {
                    port.DiscardInBuffer();
                    port.Write(new[] { command }, 0, 1);

                    var buffer = new byte[responseSize];
                    int got = 0;
                    var clock = Stopwatch.StartNew();
                    while (got < responseSize && clock.ElapsedMilliseconds < ReplyTimeoutMs)
                    {
                        try { got += port.Read(buffer, got, responseSize - got); }
                        catch (TimeoutException) { break; }
                    }
                    if (got != responseSize) return TransportResult.Failed;
                    response = buffer;
                    return TransportResult.Ok;
                }
                catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is TimeoutException || ex is UnauthorizedAccessException)
                {
                    return TransportResult.Failed;
                }
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }

        public void Dispose() => _mutex?.Dispose();
    }
}
