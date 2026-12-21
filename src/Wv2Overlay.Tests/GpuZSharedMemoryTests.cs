using System;
using System.Text;
using Wv2Overlay.Hardware;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class GpuZSharedMemoryTests
    {
        private const int Header = 12, KeyValueBytes = 128 * 1024, RecordSize = 540, Total = Header + KeyValueBytes + 128 * RecordSize;

        private static byte[] Block(uint busy = 0)
        {
            var b = new byte[Total];
            BitConverter.GetBytes(1u).CopyTo(b, 0);
            BitConverter.GetBytes(busy).CopyTo(b, 4);
            return b;
        }

        private static void Put(byte[] b, int index, string name, double value)
        {
            int o = Header + KeyValueBytes + index * RecordSize;
            Encoding.Unicode.GetBytes(name).CopyTo(b, o);
            Encoding.Unicode.GetBytes("°C").CopyTo(b, o + 512);
            BitConverter.GetBytes(1u).CopyTo(b, o + 528);
            BitConverter.GetBytes(value).CopyTo(b, o + 532);
        }

        [Fact]
        public void Reads_hot_spot_by_exact_name()
        {
            var b = Block();
            Put(b, 5, "GPU Temperature", 54.0);
            Put(b, 6, "Hot Spot", 59.125);
            Assert.True(GpuZSharedMemoryParser.TryGetSensor(b, "Hot Spot", out double v));
            Assert.Equal(59.125, v);

            var other = Block();
            Put(other, 6, "Hot Spot #2", 70.0);
            Assert.False(GpuZSharedMemoryParser.TryGetSensor(other, "Hot Spot", out _));
        }

        [Fact]
        public void Busy_flag_set_returns_false()
        {
            var b = Block(busy: 1);
            Put(b, 6, "Hot Spot", 59.0);
            Assert.False(GpuZSharedMemoryParser.TryGetSensor(b, "Hot Spot", out _));
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(255.0)]
        [InlineData(-50.0)]
        public void Implausible_value_returns_false(double value)
        {
            var b = Block();
            Put(b, 6, "Hot Spot", value);
            Assert.False(GpuZSharedMemoryParser.TryGetSensor(b, "Hot Spot", out _));
        }

        [Fact]
        public void Missing_name_returns_false()
        {
            Assert.False(GpuZSharedMemoryParser.TryGetSensor(Block(), "Hot Spot", out _));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(100)]
        [InlineData(Header + KeyValueBytes + 540 * 6)] // ends before the 7th record is complete
        public void Short_or_empty_block_returns_false(int length)
        {
            var b = Block();
            Put(b, 6, "Hot Spot", 59.0);
            Assert.False(GpuZSharedMemoryParser.TryGetSensor(b.AsSpan(0, length), "Hot Spot", out _));
        }
    }
}
