using System;
using System.Threading;

namespace Wv2Overlay.Device
{
    public enum LinkState { Disconnected, Connected, Unsupported, LockDenied }

    /// <summary>
    /// Polls the device and turns transport results into a connection state plus the latest valid frame.
    /// A few missed cycles (device busy, bad frame) keep the last value; after
    /// <c>missedCyclesBeforeDisconnect</c> in a row the link is reported Disconnected and the frame is cleared.
    /// </summary>
    public sealed class DevicePoller : IDisposable
    {
        public const byte CmdReadVendorData = 0x01;
        public const byte CmdReadSensorValues = 0x04;
        public const byte CmdReadFanSpeed = 0x12;      // reply: the speed in RPM, two bytes, low first
        private const int FanSpeedTries = 3, MaxFanRpm = 20_000;
        public const string DeviceName = "WireView Pro II";
        public const byte VendorId = 0xEF;

        private readonly ISensorTransport _transport;
        private readonly TimeSpan _interval;
        private readonly int _missedLimit;
        private readonly object _gate = new object();
        private LinkState? _published;
        private bool _vendorVerified;
        private byte _product, _firmware;
        private int _fanMissed;          // fan speed reads in a row that were not answered
        private double _fanRpm = double.NaN;
        private int _size, _orSize;      // of the reply with the readings
        private int _missed;
        private Thread? _thread;
        private readonly ManualResetEventSlim _stop = new ManualResetEventSlim();

        public DevicePoller(ISensorTransport transport, TimeSpan interval, int missedCyclesBeforeDisconnect = 3)
        {
            _transport = transport;
            _interval = interval;
            _missedLimit = missedCyclesBeforeDisconnect;
        }

        public LinkState State { get; private set; } = LinkState.Disconnected;
        public SensorFrame? LastFrame { get; private set; }

        /// <summary>The last unexpected exception from a poll cycle (also written to Trace), for diagnosis.</summary>
        public Exception? LastError { get; private set; }

        /// <summary>Raised on the polling thread when the state changes or a new valid frame arrives.</summary>
        public event Action<LinkState, SensorFrame?>? Updated;

        public void Start()
        {
            if (_thread != null) return;
            _thread = new Thread(Loop) { IsBackground = true, Name = "WV2 poller" };
            _thread.Start();
        }

        private void Loop()
        {
            while (!_stop.Wait(_interval))
            {
                try { PollOnce(); }
                catch (Exception ex)
                {
                    LastError = ex;
                    System.Diagnostics.Trace.TraceError("WV2 poll failed: " + ex);
                    lock (_gate) { FailedCycle(); }
                }
            }
        }

        public void PollOnce()
        {
            lock (_gate)
            {
                if (!_vendorVerified)
                {
                    var r = _transport.Transact(CmdReadVendorData, 3, out var vendor);
                    if (r == TransportResult.NoDevice) { Disconnect(); return; }
                    if (r == TransportResult.AccessDenied) { LockDenied(); return; }
                    if (r != TransportResult.Ok || vendor.Length < 3) { FailedCycle(); return; }
                    if (vendor[0] != VendorId || WireViewModels.NameOf(vendor[1]) == null)
                    {
                        LastFrame = null; _missed = 0;
                        Publish(LinkState.Unsupported, null);
                        return;
                    }
                    _vendorVerified = true;
                    _product = vendor[1];
                    _firmware = vendor[2];
                    _fanMissed = 0;
                    _fanRpm = double.NaN;
                    (_size, _orSize) = WireViewModels.IsII(_product) ? (SensorParser.FrameSizeII, SensorParser.FrameSizeIIShort) : (SensorParser.FrameSize, SensorParser.FrameSize);
                }

                var result = _transport.Transact(CmdReadSensorValues, _size, _orSize, out var bytes);
                if (result == TransportResult.NoDevice) { Disconnect(); return; }
                if (result == TransportResult.AccessDenied) { LockDenied(); return; }
                if (result != TransportResult.Ok || !SensorParser.TryParse(bytes, out var frame))
                {
                    FailedCycle();
                    return;
                }

                _missed = 0;
                _size = _orSize = bytes.Length;      // it keeps to one size, and waiting for a longer one takes time
                frame = frame with { Model = WireViewModels.NameOf(_product)!, FanRpm = ReadFanSpeed() };
                LastFrame = frame;
                Publish(LinkState.Connected, frame);
            }
        }

        /// <summary>A WireView that does not answer is not asked again until it is reconnected. A port in use by another program is no answer either way.</summary>
        private double ReadFanSpeed()
        {
            if (!WireViewModels.TellsFanSpeed(_product, _firmware) || _fanMissed >= FanSpeedTries) return double.NaN;
            var result = _transport.Transact(CmdReadFanSpeed, 2, out var reply);
            if (result == TransportResult.Ok && reply.Length == 2 && (reply[0] | reply[1] << 8) is var rpm && rpm < MaxFanRpm)
            {
                _fanMissed = 0;
                return _fanRpm = rpm;
            }
            if (result != TransportResult.Busy && ++_fanMissed >= FanSpeedTries) _fanRpm = double.NaN;
            return _fanRpm;
        }

        private void FailedCycle()
        {
            _missed++;
            if (_missed >= _missedLimit) Disconnect();
        }

        private void LockDenied()
        {
            _vendorVerified = false;
            _missed = 0;
            LastFrame = null;
            Publish(LinkState.LockDenied, null);
        }

        private void Disconnect()
        {
            _vendorVerified = false;
            _missed = 0;
            LastFrame = null;
            Publish(LinkState.Disconnected, null);
        }

        private void Publish(LinkState state, SensorFrame? frame)
        {
            State = state;
            if (_published == state && state != LinkState.Connected) return;
            _published = state;
            Updated?.Invoke(state, frame);
        }

        public void Dispose()
        {
            _stop.Set();
            // If the thread is still stuck in a slow serial call, leave the event alone: disposing it would make
            // the thread's next Wait throw. It is a background thread and dies with the process.
            if (_thread == null || _thread.Join(2000)) _stop.Dispose();
        }
    }
}
