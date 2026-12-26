using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Wv2Overlay.Ui
{
    /// <summary>A row of the quick buttons of a tile. It keeps clear of the tile's corners, which size it; in a tile too narrow for that it goes as near to them as it has to.</summary>
    public sealed class TileButtons : Panel
    {
        private const double Clear = 20;

        /// <summary>The last one stands at the right and all of them stay. Otherwise they stand together, and the last ones go when there is no room.</summary>
        public bool Spread { get; set; }

        protected override Size MeasureOverride(Size available)
        {
            foreach (UIElement child in InternalChildren) child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var all = InternalChildren.Cast<UIElement>().ToList();
            double wide = all.Sum(c => c.DesiredSize.Width);
            return new Size(double.IsInfinity(available.Width) ? wide : Math.Min(available.Width, wide + 2 * Clear), all.Select(c => c.DesiredSize.Height).DefaultIfEmpty(0).Max());
        }

        protected override Size ArrangeOverride(Size size)
        {
            var shown = InternalChildren.Cast<UIElement>().Where(c => c.Visibility != Visibility.Collapsed).ToList();
            double Wide() => shown.Sum(c => c.DesiredSize.Width);
            while (!Spread && shown.Count > 1 && Wide() + 2 * Clear > size.Width)
            {
                shown[^1].Arrange(new Rect());
                shown.RemoveAt(shown.Count - 1);
            }
            double side = Math.Clamp((size.Width - Wide()) / 2, 0, Clear), x = side;
            foreach (var child in shown)
            {
                double at = Spread && child == shown[^1] ? Math.Max(x, size.Width - side - child.DesiredSize.Width) : x;
                child.Arrange(new Rect(at, 0, child.DesiredSize.Width, size.Height));
                x = at + child.DesiredSize.Width;
            }
            return size;
        }
    }
}
