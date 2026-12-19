using System.Windows;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class PlacementMathTests
    {
        private static readonly Rect[] One = { new Rect(0, 0, 1920, 1040) };
        private static readonly Rect[] Two = { new Rect(0, 0, 1920, 1040), new Rect(1920, 0, 1920, 1040) };
        private const double MinW = 180, MinH = 60;

        // ---- Clamp: keep the whole window on a monitor's working area ----

        [Fact]
        public void Window_already_inside_is_unchanged()
        {
            var r = new Rect(200, 180, 520, 150);
            Assert.Equal(r, PlacementMath.Clamp(r, One, MinW, MinH));
        }

        [Theory]
        [InlineData(-300, -50, 0, 0)]        // off the top-left
        [InlineData(1800, 1000, 1400, 890)]  // off the bottom-right (520 x 150)
        [InlineData(-10, 500, 0, 500)]       // slightly off the left
        public void Window_pushed_back_inside(double left, double top, double expLeft, double expTop)
        {
            var c = PlacementMath.Clamp(new Rect(left, top, 520, 150), One, MinW, MinH);
            Assert.Equal(expLeft, c.Left);
            Assert.Equal(expTop, c.Top);
            Assert.Equal(520, c.Width);
            Assert.Equal(150, c.Height);
        }

        [Fact]
        public void Window_larger_than_the_screen_is_shrunk_to_fit()
        {
            var c = PlacementMath.Clamp(new Rect(0, 0, 1920, 1080), One, MinW, MinH);
            Assert.Equal(new Rect(0, 0, 1920, 1040), c);
        }

        [Fact]
        public void Monitor_with_the_most_overlap_wins()
        {
            // mostly on the second monitor, hanging a little over the first
            var c = PlacementMath.Clamp(new Rect(1900, 100, 520, 150), Two, MinW, MinH);
            Assert.Equal(1920, c.Left);
            Assert.Equal(100, c.Top);
        }

        [Fact]
        public void Window_far_off_every_monitor_goes_to_the_nearest_one()
        {
            var c = PlacementMath.Clamp(new Rect(9000, 300, 520, 150), Two, MinW, MinH);
            Assert.Equal(3840 - 520, c.Left);
            Assert.Equal(300, c.Top);
        }

        [Fact]
        public void No_monitors_leaves_the_window_alone()
        {
            var r = new Rect(5, 5, 300, 100);
            Assert.Equal(r, PlacementMath.Clamp(r, new Rect[0], MinW, MinH));
        }

        // ---- Resize: pure edge/corner arithmetic, opposite edge stays put ----

        [Fact]
        public void Dragging_right_edge_widens()
        {
            var r = PlacementMath.Resize(new Rect(100, 100, 400, 150), ResizeEdge.Right, new Vector(50, 999), MinW, MinH);
            Assert.Equal(new Rect(100, 100, 450, 150), r);
        }

        [Fact]
        public void Dragging_left_edge_moves_left_and_keeps_right_edge_fixed()
        {
            var r = PlacementMath.Resize(new Rect(100, 100, 400, 150), ResizeEdge.Left, new Vector(-40, 0), MinW, MinH);
            Assert.Equal(60, r.Left);
            Assert.Equal(500, r.Right);
        }

        [Fact]
        public void Left_edge_cannot_shrink_below_minimum_and_right_edge_stays()
        {
            var r = PlacementMath.Resize(new Rect(100, 100, 400, 150), ResizeEdge.Left, new Vector(900, 0), MinW, MinH);
            Assert.Equal(MinW, r.Width);
            Assert.Equal(500, r.Right);
        }

        [Fact]
        public void Top_left_corner_resizes_both_ways()
        {
            var r = PlacementMath.Resize(new Rect(100, 100, 400, 150), ResizeEdge.Top | ResizeEdge.Left, new Vector(-20, -30), MinW, MinH);
            Assert.Equal(new Rect(80, 70, 420, 180), r);
        }

        [Fact]
        public void Bottom_cannot_shrink_below_minimum_height()
        {
            var r = PlacementMath.Resize(new Rect(100, 100, 400, 150), ResizeEdge.Bottom, new Vector(0, -500), MinW, MinH);
            Assert.Equal(MinH, r.Height);
            Assert.Equal(100, r.Top);
        }

        [Fact]
        public void Move_only_translates()
        {
            var r = PlacementMath.Resize(new Rect(100, 100, 400, 150), ResizeEdge.Move, new Vector(25, -10), MinW, MinH);
            Assert.Equal(new Rect(125, 90, 400, 150), r);
        }
    }
}
