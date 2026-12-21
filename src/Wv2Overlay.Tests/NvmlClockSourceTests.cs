using System;
using Wv2Overlay.Hardware;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class NvmlClockSourceTests
    {
        [Fact]
        public void Memory_is_divided_by_8_and_temps_stay_unavailable()
        {
            var r = new NvmlClockSource(type => type == 0 ? 2850 : 14001).Read();
            Assert.Equal(2850, r.CoreMHz);
            Assert.Equal(1750.125, r.MemoryMHz);
            Assert.True(double.IsNaN(r.CoreC) && double.IsNaN(r.HotSpotC) && double.IsNaN(r.MemoryC));
        }

        [Fact]
        public void A_failed_read_recovers_on_the_next_one()
        {
            bool fail = true;
            var source = new NvmlClockSource(_ => fail ? double.NaN : 800);
            Assert.True(double.IsNaN(source.Read().CoreMHz));
            fail = false;
            Assert.Equal(800, source.Read().CoreMHz);
        }

        [Fact]
        public void A_missing_driver_gives_NaN_and_does_not_throw()
        {
            var r = new NvmlClockSource(_ => throw new DllNotFoundException()).Read();
            Assert.True(double.IsNaN(r.CoreMHz) && double.IsNaN(r.MemoryMHz));
        }
    }
}
