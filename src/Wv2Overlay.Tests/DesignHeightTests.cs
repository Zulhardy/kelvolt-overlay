using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class DesignHeightTests
    {
        [Fact]
        public void Fixed_layouts()
        {
            Assert.Equal(150, MainWindow.DesignHeightFor(OverlayLayout.Basic));
            Assert.Equal(240, MainWindow.DesignHeightFor(OverlayLayout.Power));
            Assert.Equal(440, MainWindow.DesignHeightFor(OverlayLayout.All));
        }

        [Fact]
        public void Custom_follows_rows_and_fault_line()
        {
            Assert.Equal(150, MainWindow.DesignHeightFor(OverlayLayout.Custom, 0));
            Assert.Equal(282, MainWindow.DesignHeightFor(OverlayLayout.Custom, 3));
            Assert.Equal(308, MainWindow.DesignHeightFor(OverlayLayout.Custom, 3, customFaultLine: true));
        }
    
        [Fact]
        public void A_click_is_not_a_drag_but_a_real_move_is()
        {
            Assert.False(MainWindow.IsDragGesture(new System.Windows.Point(10, 10), new System.Windows.Point(11, 11)));
            Assert.True(MainWindow.IsDragGesture(new System.Windows.Point(10, 10), new System.Windows.Point(60, 10)));
        }
}
}
