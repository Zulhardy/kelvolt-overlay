using Wv2Overlay.Hardware;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class NvapiThermalDecoderTests
    {
        [Fact]
        public void Decodes_core_and_memory()
        {
            var raw = new int[32];
            raw[1] = (int)(54.5 * 256);
            raw[2] = 66 * 256;
            var (core, mem) = NvapiThermalDecoder.Decode(raw);
            Assert.Equal(54.5, core, 2);
            Assert.Equal(66.0, mem, 2);
        }

        [Fact]
        public void Invalid_marker_zero_and_out_of_range_are_nan()
        {
            var raw = new int[32];
            raw[1] = 255 * 256;   // the driver's "no sensor" marker
            raw[2] = 0;
            var (core, mem) = NvapiThermalDecoder.Decode(raw);
            Assert.True(double.IsNaN(core));
            Assert.True(double.IsNaN(mem));

            raw[1] = -50 * 256;
            raw[2] = 200 * 256;
            (core, mem) = NvapiThermalDecoder.Decode(raw);
            Assert.True(double.IsNaN(core));
            Assert.True(double.IsNaN(mem));
        }

        [Fact]
        public void Short_array_is_nan()
        {
            var (core, mem) = NvapiThermalDecoder.Decode(new int[2]);
            Assert.True(double.IsNaN(core));
            Assert.True(double.IsNaN(mem));
        }

        [Fact]
        public void Unavailable_reading_is_all_nan()
        {
            var r = GpuSensorReading.Unavailable;
            Assert.True(double.IsNaN(r.CoreC) && double.IsNaN(r.HotSpotC) && double.IsNaN(r.MemoryC));
        }
    }
}
