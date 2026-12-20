using System;
using System.IO;
using System.Linq;
using Wv2Overlay.Device;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class SensorParserTests
    {
        private static byte[] Fixture() =>
            File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "frame-proii-fw6.bin"));

        private static byte[] Blank() => new byte[SensorParser.FrameSize];

        private static void PutU32(byte[] b, int offset, uint v) => BitConverter.GetBytes(v).CopyTo(b, offset);

        [Fact]
        public void Parses_real_captured_frame()
        {
            Assert.True(SensorParser.TryParse(Fixture(), out var f));
            // Values recorded in Fixtures/frame-proii-fw6.txt (mA / mV)
            double[] expectedA = { 1.083, 1.199, 1.204, 1.223, 1.210, 1.286 };
            Assert.Equal(6, f.PinCurrentA.Length);
            for (int i = 0; i < 6; i++) Assert.Equal(expectedA[i], f.PinCurrentA[i], 3);
            Assert.Equal(7.205, f.TotalCurrentA, 3);
            Assert.Equal(12.035, f.AvgVoltageV, 3);
            Assert.True(Math.Abs(f.PinCurrentA.Sum() - f.TotalCurrentA) < 0.05);
        }

        [Fact]
        public void Parses_temperatures_and_power_from_real_frame()
        {
            Assert.True(SensorParser.TryParse(Fixture(), out var f));
            Assert.Equal(new[] { 38.4, 45.3, 33.3, 32.8 }, f.TemperaturesC!);
            Assert.Equal(86.714, f.TotalPowerW, 3);
            Assert.Equal(0, f.FaultStatus);
            Assert.Equal(0, f.FaultLog);
        }

        [Fact]
        public void Implausible_temperature_becomes_NaN()
        {
            var b = Blank();
            BitConverter.GetBytes((short)-32768).CopyTo(b, 4);
            Assert.True(SensorParser.TryParse(b, out var f));
            Assert.True(double.IsNaN(f.TemperaturesC![2]));
        }

        [Fact]
        public void Parses_synthetic_frame()
        {
            var b = Blank();
            PutU32(b, 16 + 12 * 2, 9500);
            Assert.True(SensorParser.TryParse(b, out var f));
            Assert.Equal(9.5, f.PinCurrentA[2], 6);
            Assert.Equal(0.0, f.PinCurrentA[0], 6);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(99)]
        [InlineData(101)]
        public void Rejects_wrong_length(int length)
        {
            Assert.False(SensorParser.TryParse(new byte[length], out _));
        }

        [Theory]
        [InlineData(0xFFFFFFFFu)]
        [InlineData(100_000u)]
        public void Rejects_implausible_current(uint mA)
        {
            var b = Blank();
            PutU32(b, 16 + 12 * 4, mA);
            Assert.False(SensorParser.TryParse(b, out _));
        }
    }
}
