using System;
using System.Collections.Generic;
using Wv2Overlay.Hardware;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class GpuSensorPollerTests
    {
        private sealed class Fake : IGpuSensorSource
        {
            private readonly Func<GpuSensorReading> _read;
            public Fake(Func<GpuSensorReading> read) => _read = read;
            public GpuSensorReading Read() => _read();
        }

        private static readonly double N = double.NaN;

        [Fact]
        public void Merge_takes_first_available_per_field()
        {
            var merged = GpuSensorPoller.Merge(new[]
            {
                new GpuSensorReading(50, N, N),
                new GpuSensorReading(60, 70, 66),
            });
            Assert.Equal(new GpuSensorReading(50, 70, 66), merged);
        }

        [Fact]
        public void Merge_carries_clocks()
        {
            var merged = GpuSensorPoller.Merge(new[] { new GpuSensorReading(50, N, N), new GpuSensorReading(N, N, N, 2850, 1750) });
            Assert.Equal(new GpuSensorReading(50, N, N, 2850, 1750), merged);
        }

        [Fact]
        public void Merge_of_nothing_is_unavailable()
        {
            Assert.True(double.IsNaN(GpuSensorPoller.Merge(new GpuSensorReading[0]).CoreC));
        }

        [Fact]
        public void PollOnce_survives_a_throwing_source()
        {
            GpuSensorReading? got = null;
            var poller = new GpuSensorPoller(new IGpuSensorSource[]
            {
                new Fake(() => throw new InvalidOperationException("boom")),
                new Fake(() => new GpuSensorReading(55, N, 66)),
            }, TimeSpan.FromSeconds(1));
            poller.Updated += r => got = r;
            poller.PollOnce();
            Assert.Equal(new GpuSensorReading(55, N, 66), got);
        }
    }
}
