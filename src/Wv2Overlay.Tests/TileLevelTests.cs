using Wv2Overlay.Display;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class TileLevelTests
    {
        [Theory]
        [InlineData(0.0, TileLevel.Blue)]
        [InlineData(1.3, TileLevel.Blue)]
        [InlineData(9.5, TileLevel.Blue)]      // exactly 9.5 is not "over" 9.5
        [InlineData(9.51, TileLevel.Yellow)]
        [InlineData(10.0, TileLevel.Yellow)]   // exactly 10.0 is not "over" 10
        [InlineData(10.01, TileLevel.Red)]
        [InlineData(25.0, TileLevel.Red)]
        [InlineData(double.NaN, TileLevel.Blue)]
        public void Classifies_current(double amps, TileLevel expected)
        {
            Assert.Equal(expected, TileClassifier.Classify(amps));
        }
    }
}
