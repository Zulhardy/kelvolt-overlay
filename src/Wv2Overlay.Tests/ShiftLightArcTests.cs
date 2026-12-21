using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class ShiftLightArcTests
    {
        [Theory]
        [InlineData(0, 3500, SegmentState.Lit)]      // first segment at full scale
        [InlineData(17, 3500, SegmentState.Yellow)]  // 18/24 = 0.75
        [InlineData(23, 3500, SegmentState.Red)]     // 24/24 above 3100/3500
        [InlineData(23, 5000, SegmentState.Red)]     // past the maximum
        [InlineData(12, 1750, SegmentState.Off)]     // half scale lights 0..11
        [InlineData(11, 1750, SegmentState.Lit)]
        [InlineData(0, double.NaN, SegmentState.Off)]
        public void Segment_states(int index, double value, SegmentState expected)
            => Assert.Equal(expected, ShiftLightArc.Segment(index, value, 3500, 3100));
    }
}
