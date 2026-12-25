using System.Windows;
using System.Windows.Controls;

namespace Wv2Overlay.Ui
{
    /// <summary>Lays children out where their <see cref="BoxProperty"/> says, measured against <see cref="CanvasSize"/> and scaled to the panel.</summary>
    public sealed class FreePanel : Panel
    {
        public static readonly DependencyProperty BoxProperty = DependencyProperty.RegisterAttached(
            "Box", typeof(Rect), typeof(FreePanel),
            new FrameworkPropertyMetadata(new Rect(), FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange));

        public static readonly DependencyProperty CanvasSizeProperty = DependencyProperty.Register(
            nameof(CanvasSize), typeof(Size), typeof(FreePanel),
            new FrameworkPropertyMetadata(new Size(520, 102), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsArrange));

        /// <summary>The part of the canvas that is shown, when that is not all of it.</summary>
        public static readonly DependencyProperty AreaProperty = DependencyProperty.Register(nameof(Area), typeof(Rect), typeof(FreePanel),
            new FrameworkPropertyMetadata(new Rect(), (d, e) => ((FreePanel)d).CanvasSize = ((Rect)e.NewValue).Size) { AffectsMeasure = true, AffectsArrange = true });

        public Rect Area { get => (Rect)GetValue(AreaProperty); set => SetValue(AreaProperty, value); }

        public Size CanvasSize { get => (Size)GetValue(CanvasSizeProperty); set => SetValue(CanvasSizeProperty, value); }

        public static Rect GetBox(DependencyObject d) => (Rect)d.GetValue(BoxProperty);
        public static void SetBox(DependencyObject d, Rect value) => d.SetValue(BoxProperty, value);

        private Rect Scaled(UIElement child, Size size)
        {
            var b = GetBox(child);
            double sx = CanvasSize.Width > 0 ? size.Width / CanvasSize.Width : 0, sy = CanvasSize.Height > 0 ? size.Height / CanvasSize.Height : 0;
            return new Rect((b.X - Area.X) * sx, (b.Y - Area.Y) * sy, b.Width * sx, b.Height * sy);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var size = new Size(double.IsInfinity(availableSize.Width) ? CanvasSize.Width : availableSize.Width,
                                double.IsInfinity(availableSize.Height) ? CanvasSize.Height : availableSize.Height);
            foreach (UIElement child in InternalChildren) child.Measure(Scaled(child, size).Size);
            return size;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            foreach (UIElement child in InternalChildren) child.Arrange(Scaled(child, finalSize));
            return finalSize;
        }
    }
}
