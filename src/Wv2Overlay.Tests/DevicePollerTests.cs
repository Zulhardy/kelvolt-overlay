using System;
using System.Collections.Generic;
using System.IO;
using Wv2Overlay.Device;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class DevicePollerTests
    {
        private static readonly byte[] ProIiVendor = { 0xEF, 0x05, 0x06 };
        private static byte[] GoodFrame() =>
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "frame-proii-fw6.bin"));
        private static byte[] ImplausibleFrame()
        {
            var b = new byte[SensorParser.FrameSize];
            BitConverter.GetBytes(0xFFFFFFFFu).CopyTo(b, 16);
            return b;
        }

        private sealed class FakeTransport : ISensorTransport
        {
            public readonly List<byte> Sent = new List<byte>();
            public Func<byte, (TransportResult, byte[])> Responder = _ => (TransportResult.NoDevice, Array.Empty<byte>());
            public TransportResult Transact(byte command, int responseSize, out byte[] response)
            {
                Sent.Add(command);
                var (r, bytes) = Responder(command);
                response = bytes;
                return r;
            }
        }

        private static (DevicePoller poller, FakeTransport t, List<(LinkState, SensorFrame?)> events) Make()
        {
            var t = new FakeTransport();
            var p = new DevicePoller(t, TimeSpan.FromMilliseconds(500));
            var events = new List<(LinkState, SensorFrame?)>();
            p.Updated += (s, f) => events.Add((s, f));
            return (p, t, events);
        }

        private static void Healthy(FakeTransport t) =>
            t.Responder = c => c == 0x01 ? (TransportResult.Ok, ProIiVendor) : (TransportResult.Ok, GoodFrame());

        [Fact]
        public void Valid_frame_gives_connected_with_values()
        {
            var (p, t, ev) = Make(); Healthy(t);
            p.PollOnce();
            Assert.Equal(LinkState.Connected, p.State);
            var (state, frame) = Assert.Single(ev);
            Assert.Equal(LinkState.Connected, state);
            Assert.Equal(1.083, frame!.PinCurrentA[0], 3);
            Assert.Equal(new byte[] { 0x01, 0x04 }, t.Sent.ToArray());
        }

        [Fact]
        public void Vendor_is_checked_once_per_connection()
        {
            var (p, t, _) = Make(); Healthy(t);
            p.PollOnce(); p.PollOnce(); p.PollOnce();
            Assert.Equal(new byte[] { 0x01, 0x04, 0x04, 0x04 }, t.Sent.ToArray());
        }

        [Fact]
        public void One_busy_cycle_keeps_last_value_and_state()
        {
            var (p, t, ev) = Make(); Healthy(t);
            p.PollOnce();
            t.Responder = _ => (TransportResult.Busy, Array.Empty<byte>());
            p.PollOnce();
            Assert.Equal(LinkState.Connected, p.State);
            Assert.NotNull(p.LastFrame);
            Assert.Single(ev); // nothing new published for the missed cycle
        }

        [Fact]
        public void Three_busy_cycles_disconnect_and_clear_frame()
        {
            var (p, t, ev) = Make(); Healthy(t);
            p.PollOnce();
            t.Responder = _ => (TransportResult.Busy, Array.Empty<byte>());
            p.PollOnce(); p.PollOnce(); p.PollOnce();
            Assert.Equal(LinkState.Disconnected, p.State);
            Assert.Null(p.LastFrame);
            Assert.Equal((LinkState.Disconnected, (SensorFrame?)null), ev[^1]);
        }

        [Fact]
        public void No_device_disconnects_immediately_and_publishes_once()
        {
            var (p, t, ev) = Make();
            p.PollOnce(); p.PollOnce();
            Assert.Equal(LinkState.Disconnected, p.State);
            Assert.Single(ev); // initial state is announced once, not every cycle
        }

        [Fact]
        public void Implausible_frames_count_as_failed_cycles()
        {
            var (p, t, _) = Make();
            t.Responder = c => c == 0x01 ? (TransportResult.Ok, ProIiVendor) : (TransportResult.Ok, ImplausibleFrame());
            p.PollOnce(); p.PollOnce(); p.PollOnce();
            Assert.Equal(LinkState.Disconnected, p.State);
            Assert.Null(p.LastFrame);
        }

        [Fact]
        public void Other_device_is_unsupported()
        {
            var (p, t, ev) = Make();
            t.Responder = c => (TransportResult.Ok, new byte[] { 0xEF, 0x07, 0x01 });
            p.PollOnce();
            Assert.Equal(LinkState.Unsupported, p.State);
            Assert.Null(p.LastFrame);
            Assert.DoesNotContain((byte)0x04, t.Sent);
        }

        [Fact]
        public void Recovers_after_disconnect_and_rechecks_vendor()
        {
            var (p, t, ev) = Make();
            p.PollOnce(); // NoDevice
            Healthy(t);
            p.PollOnce();
            Assert.Equal(LinkState.Connected, p.State);
            Assert.NotNull(p.LastFrame);
        }

        [Fact]
        public void Unplug_mid_run_shows_disconnected_immediately()
        {
            var (p, t, ev) = Make(); Healthy(t);
            p.PollOnce();
            t.Responder = _ => (TransportResult.NoDevice, Array.Empty<byte>());
            p.PollOnce();
            Assert.Equal(LinkState.Disconnected, p.State);
            Assert.Null(p.LastFrame);
            Assert.Equal((LinkState.Disconnected, (SensorFrame?)null), ev[^1]);
        }

        [Fact]
        public void Three_failed_reads_disconnect()
        {
            var (p, t, _) = Make(); Healthy(t);
            p.PollOnce();
            t.Responder = _ => (TransportResult.Failed, Array.Empty<byte>());
            p.PollOnce(); p.PollOnce(); p.PollOnce();
            Assert.Equal(LinkState.Disconnected, p.State);
            Assert.Null(p.LastFrame);
        }

        [Fact]
        public void Transport_survives_a_shared_lock_that_cannot_be_opened()
        {
            // e.g. WV2 runs elevated and created the named mutex with a restrictive ACL
            var transport = new SerialSensorTransport(() => throw new UnauthorizedAccessException());
            Assert.Equal(TransportResult.AccessDenied, transport.Transact(DevicePoller.CmdReadSensorValues, 100, out var response));
            Assert.Empty(response);
        }

        [Fact]
        public void Denied_shared_lock_is_reported_as_its_own_state()
        {
            var (p, t, _) = Make();
            t.Responder = _ => (TransportResult.AccessDenied, Array.Empty<byte>());
            p.PollOnce();
            Assert.Equal(LinkState.LockDenied, p.State);
            Assert.Null(p.LastFrame);
        }

        [Fact]
        public void Transport_only_allows_read_only_commands()
        {
            var transport = new SerialSensorTransport();
            foreach (byte forbidden in new byte[] { 0x00, 0x06, 0x08, 0x09, 0x0B, 0x0E, 0xF0, 0xF1, 0xF2, 0xFF })
                Assert.Throws<ArgumentException>(() => transport.Transact(forbidden, 4, out _));
        }
    }
}
