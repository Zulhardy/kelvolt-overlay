using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Wv2Overlay.Ui
{
    /// <summary>Lays children out on a 12-column grid by their <see cref="SpanProperty"/>; rows share the height equally.</summary>
    public sealed class SpanPanel : Panel
    {
        public const double DefaultRowHeight = 78;

        public static readonly DependencyProperty SpanProperty = DependencyProperty.RegisterAttached(
            "Span", typeof(int), typeof(SpanPanel),
            new FrameworkPropertyMetadata(4, FrameworkPropertyMetadataOptions.AffectsParentMeasure | FrameworkPropertyMetadataOptions.AffectsParentArrange));

        public static int GetSpan(DependencyObject d) => (int)d.GetValue(SpanProperty);
        public static void SetSpan(DependencyObject d, int value) => d.SetValue(SpanProperty, value);

        private IReadOnlyList<(int Row, int Column, int Span)> Place() =>
            SpanLayout.Place(InternalChildren.Cast<UIElement>().Select(c => GetSpan(c)).ToList());

        protected override Size MeasureOverride(Size availableSize)
        {
            var placed = Place();
            int rows = placed.Count == 0 ? 0 : placed[placed.Count - 1].Row + 1;
            double width = double.IsInfinity(availableSize.Width) ? 520 : availableSize.Width;
            double rowH = rows == 0 ? 0 : double.IsInfinity(availableSize.Height) ? DefaultRowHeight : availableSize.Height / rows;
            double colW = width / SpanLayout.Columns;
            for (int i = 0; i < placed.Count; i++)
                InternalChildren[i].Measure(new Size(colW * placed[i].Span, rowH));
            return new Size(width, rowH * rows);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var placed = Place();
            int rows = placed.Count == 0 ? 0 : placed[placed.Count - 1].Row + 1;
            double rowH = rows == 0 ? 0 : finalSize.Height / rows;
            double colW = finalSize.Width / SpanLayout.Columns;
            for (int i = 0; i < placed.Count; i++)
                InternalChildren[i].Arrange(new Rect(colW * placed[i].Column, rowH * placed[i].Row, colW * placed[i].Span, rowH));
            return finalSize;
        }
    }
}
