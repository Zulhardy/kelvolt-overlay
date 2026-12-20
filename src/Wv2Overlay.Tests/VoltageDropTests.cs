using Wv2Overlay.Display;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class VoltageDropTests
    {
        [Fact]
        public void Compute_finds_lowest_valid_pin()
        {
            var (drop, pin) = VoltageDrop.Compute(new[] { 12.0, 12.0, 11.97, 12.0, 12.0, 12.0 });
            Assert.Equal(0.03, drop, 6);
            Assert.Equal(3, pin);
        }

        [Fact]
        public void Compute_ignores_zero_and_nan_pins()
        {
            var (drop, pin) = VoltageDrop.Compute(new[] { 0, 12.0, double.NaN, 11.9, 0, 0 });
            Assert.Equal(0.1, drop, 6);
            Assert.Equal(4, pin);

            var (none, nonePin) = VoltageDrop.Compute(new double[6]);
            Assert.True(double.IsNaN(none));
            Assert.Equal(0, nonePin);
        }

        [Fact]
        public void Compute_clamps_above_reference_to_zero()
        {
            var (drop, pin) = VoltageDrop.Compute(new[] { 12.1, 12.1, 12.1, 12.1, 12.1, 12.1 });
            Assert.Equal(0.0, drop);
            Assert.Equal(1, pin);
        }

        [Fact]
        public void Compute_rounds_to_the_millivolt_so_exactly_0_3_stays_blue()
        {
            var (drop, _) = VoltageDrop.Compute(new[] { 12.0, 12.0, 11.7, 12.0, 12.0, 12.0 });
            Assert.Equal(0.3, drop);
            Assert.Equal(TileLevel.Blue, VoltageDrop.Classify(drop));
            var (red, _) = VoltageDrop.Compute(new[] { 12.0, 11.4, 12.0, 12.0, 12.0, 12.0 });
            Assert.Equal(0.6, red);
            Assert.Equal(TileLevel.Yellow, VoltageDrop.Classify(red));
        }

        [Theory]
        [InlineData(0.30, TileLevel.Blue)]
        [InlineData(0.31, TileLevel.Yellow)]
        [InlineData(0.60, TileLevel.Yellow)]
        [InlineData(0.61, TileLevel.Red)]
        [InlineData(double.NaN, TileLevel.Blue)]
        public void Classify_thresholds(double drop, TileLevel expected) =>
            Assert.Equal(expected, VoltageDrop.Classify(drop));

        [Theory]
        [InlineData(0.3, 0.5)]
        [InlineData(0.6, 1.0)]
        [InlineData(0.9, 1.0)]
        [InlineData(0.0, 0.0)]
        [InlineData(double.NaN, 0.0)]
        public void Fraction_scales_to_0_6_volts(double drop, double expected) =>
            Assert.Equal(expected, VoltageDrop.Fraction(drop), 6);

        [Theory]
        [InlineData(0.034, "\u22120.03 V")]
        [InlineData(0.004, "0.00 V")]
        [InlineData(0.0, "0.00 V")]
        [InlineData(double.NaN, "—")]
        public void Format_text(double drop, string expected) =>
            Assert.Equal(expected, VoltageDrop.Format(drop));
    }
}
