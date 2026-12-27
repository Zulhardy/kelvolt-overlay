using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>One setting in a menu: a card of its own with an icon in front. The icon is drawn, so what the line holds is just its child.</summary>
    public class SettingLine : Border
    {
        private const double IconSize = 18, Gap = 14, Lowest = 26;

        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(SettingLine),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, (line, _) => line.CoerceValue(PaddingProperty)));

        public static readonly DependencyProperty IconBrushProperty = DependencyProperty.Register(nameof(IconBrush), typeof(Brush), typeof(SettingLine),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        static SettingLine() => PaddingProperty.OverrideMetadata(typeof(SettingLine), new FrameworkPropertyMetadata(new Thickness(),
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, null, MakeRoom));

        public SettingLine()
        {
            SetResourceReference(StyleProperty, "Line");
            SetResourceReference(IconBrushProperty, "Secondary");
        }

        /// <summary>One of <see cref="IconArt"/>; null for a line without.</summary>
        public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
        public Brush? IconBrush { get => (Brush?)GetValue(IconBrushProperty); set => SetValue(IconBrushProperty, value); }

        private static object MakeRoom(DependencyObject line, object padding)
        {
            var room = (Thickness)padding;
            return ((SettingLine)line).Icon == null ? room : new Thickness(room.Left + IconSize + Gap, room.Top, room.Right, room.Bottom);
        }

        /// <summary>Where the icon is drawn: in the middle, but near the top of a line that is long or folded open.</summary>
        public Rect IconSpot => new Rect(BorderThickness.Left + Padding.Left - IconSize - Gap, Math.Min((ActualHeight - IconSize) / 2, Lowest), IconSize, IconSize);

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            if (Icon == null || IconBrush == null) return;
            var spot = IconSpot;
            double scale = IconSize / 24;      // as large as they are drawn in IconArt
            dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, spot.X, spot.Y));
            dc.DrawGeometry(null, new Pen(IconBrush, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, Icon);
            dc.Pop();
        }
    }
}
