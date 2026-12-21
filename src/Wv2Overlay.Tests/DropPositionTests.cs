using System.Windows;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class DropPositionTests
    {
        // Row 0: A(0-100) B(100-200) [empty 200-300]   Row 1: C(0-100)   each tile 100x50, row height 50
        private static readonly Rect[] Tiles =
        {
            new Rect(0, 0, 100, 50), new Rect(100, 0, 100, 50), new Rect(0, 50, 100, 50),
        };

        [Theory]
        [InlineData(10, 20, 0)]    // left half of A -> before A
        [InlineData(90, 20, 1)]    // right half of A -> after A
        [InlineData(150, 20, 1)]   // left half of B
        [InlineData(250, 20, 2)]   // empty space at the end of row 0 -> after B, before C
        [InlineData(250, 70, 3)]   // empty space right of C -> end
        [InlineData(50, 200, 3)]   // below everything -> end
        [InlineData(10, 60, 2)]    // left half of C
        public void Insert_index_follows_reading_order(double x, double y, int expected) =>
            Assert.Equal(expected, DropPosition.InsertIndex(Tiles, new Point(x, y)));

        [Fact]
        public void Empty_list_inserts_at_zero() =>
            Assert.Equal(0, DropPosition.InsertIndex(new Rect[0], new Point(5, 5)));

        [Fact]
        public void Indicator_is_after_the_previous_tile_when_in_its_row_else_before_the_next()
        {
            var end = DropPosition.IndicatorRect(Tiles, 2, new Point(250, 20));   // end of row 0
            Assert.InRange(end.X, 198, 206);
            Assert.Equal(0, end.Y);
            var next = DropPosition.IndicatorRect(Tiles, 2, new Point(10, 60));   // left of C
            Assert.True(next.X <= 0.5 && next.Y == 50);
        }
    }
}
