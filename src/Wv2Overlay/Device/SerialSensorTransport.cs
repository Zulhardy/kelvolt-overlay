using System;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Linq;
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
        private string? _verifiedPort; // the COM port whose identity reply was the WireView's

        /// <summary>Joins the existing shared lock if WireView2 already created it, otherwise creates it.</summary>
        public SerialSensorTransport() : this(() => Mutex.TryOpenExisting(MutexName, out var existing) ? existing : new Mutex(false, MutexName)) { }

        /// <summary>The mutex is opened lazily so a failure to open it cannot crash start-up.</summary>
        public SerialSensorTransport(Func<Mutex> mutexFactory) => _mutexFactory = mutexFactory;

        public TransportResult Transact(byte command, int responseSize, out byte[] response) => Transact(command, responseSize, responseSize, out response);

        public TransportResult Transact(byte command, int responseSize, int orSize, out byte[] response)
        {
            if (command != DevicePoller.CmdReadVendorData && command != DevicePoller.CmdReadSensorValues && command != DevicePoller.CmdReadFanSpeed)
                throw new ArgumentException($"Command 0x{command:X2} is not a permitted read-only command.", nameof(command));

            response = Array.Empty<byte>();
            if (_mutex == null)
            {
                try { _mutex = _mutexFactory(); }
                catch (UnauthorizedAccessException)
                {
                    return TransportResult.AccessDenied; // the lock belongs to another user/elevation; do not touch the device
                }
                catch (Exception ex) when (ex is IOException || ex is WaitHandleCannotBeOpenedException)
                {
                    return TransportResult.Failed; // cannot coordinate with WireView2, so do not touch the device
                }
            }

            var ports = PortFinder.FindPortNames();
            if (ports.Count == 0) return TransportResult.NoDevice;

            bool haveMutex;
            try { haveMutex = _mutex.WaitOne(MutexWaitMs); }
            catch (AbandonedMutexException) { haveMutex = true; } // previous owner died; the lock is ours now
            if (!haveMutex) return TransportResult.Busy;

            try
            {
                // 0x04 goes only to the port already confirmed as a WireView. Until then (0x01) every candidate is
                // asked, because 0483:5740 is the generic STM32 serial ID and other boards can share it.
                if (command != DevicePoller.CmdReadVendorData && _verifiedPort != null
                    && ports.Contains(_verifiedPort, StringComparer.OrdinalIgnoreCase))
                    return Exchange(_verifiedPort, command, responseSize, orSize, out response);

                if (command == DevicePoller.CmdReadFanSpeed) return TransportResult.Failed;      // never to a board not known to be a WireView

                var last = TransportResult.Failed;
                foreach (var port in ports)
                {
                    last = Exchange(port, command, responseSize, orSize, out var reply);
                    if (last != TransportResult.Ok) continue;
                    if (command == DevicePoller.CmdReadVendorData && reply.Length > 0 && reply[0] != DevicePoller.VendorId)
                    {
                        response = reply; // keep looking, but remember what a non-WireView device said
                        continue;
                    }
                    if (command == DevicePoller.CmdReadVendorData) _verifiedPort = port;
                    response = reply;
                    return TransportResult.Ok;
                }
                return response.Length > 0 ? TransportResult.Ok : last;
            }
            finally
            {
                _mutex.ReleaseMutex();
            }
        }

        /// <summary>One command/reply exchange on one port. The caller holds the shared mutex.</summary>
        private static TransportResult Exchange(string portName, byte command, int responseSize, int orSize, out byte[] response)
        {
            response = Array.Empty<byte>();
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
                if (got != responseSize && got != orSize) return TransportResult.Failed;
                response = buffer[..got];
                return TransportResult.Ok;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is TimeoutException || ex is UnauthorizedAccessException)
            {
                return TransportResult.Failed;
            }
        }

        public void Dispose() => _mutex?.Dispose();
    }
}
