using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>While a tile is dragged: a translucent copy that follows the pointer, plus an outline on the tile it would drop onto.</summary>
    public sealed class DragGhostAdorner : Adorner
    {
        private readonly Brush _ghost;
        private readonly Size _size;
        private readonly Vector _grab;
        private Point _pointer;
        private Rect _target = Rect.Empty;

        public DragGhostAdorner(UIElement adorned, FrameworkElement source, Point grabOffset) : base(adorned)
        {
            IsHitTestVisible = false;
            _size = new Size(source.ActualWidth, source.ActualHeight);
            _grab = new Vector(grabOffset.X, grabOffset.Y);
            _ghost = new VisualBrush(source) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
        }

        public void Update(Point pointer, Rect target)
        {
            _pointer = pointer; _target = target;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (!_target.IsEmpty)
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0x30, 0x17, 0xA9, 0xE1)), new Pen(new SolidColorBrush(Color.FromRgb(0x17, 0xA9, 0xE1)), 2.5), _target, 8, 8);
            var rect = new Rect(_pointer - _grab, _size);
            dc.PushOpacity(0.75);
            dc.DrawRoundedRectangle(null, new Pen(new SolidColorBrush(Color.FromRgb(0x17, 0xA9, 0xE1)), 1.5), rect, 8, 8);
            dc.DrawRectangle(_ghost, null, rect);
            dc.Pop();
        }
    }
}
