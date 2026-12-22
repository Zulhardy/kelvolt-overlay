using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    /// <summary>Draws a Custom layout set to "Text line": every reading as a label and its value in a fixed cell, flowing as a Grid, Row or Column.</summary>
    public sealed class TextLineArt : FrameworkElement
    {
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Brush Dim = Frozen("#8FA3B8"), White = Brushes.White;

        public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
            nameof(Overlay), typeof(OverlayViewModel), typeof(TextLineArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty RevisionProperty = DependencyProperty.Register(
            nameof(Revision), typeof(int), typeof(TextLineArt), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public OverlayViewModel? Overlay { get => (OverlayViewModel?)GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }

        /// <summary>Changes whenever a reading does, so the text is drawn again.</summary>
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }

        private static Brush Frozen(string hex) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }

        protected override void OnRender(DrawingContext dc)
        {
            var vm = Overlay;
            if (vm == null || ActualWidth <= 0) return;
            var custom = vm.Custom;
            var readings = TextReadings.Build(vm);
            double design = TextLineLayout.DesignWidth(custom.Shape, readings.Count) - TextLineLayout.SidePadding;
            double s = ActualWidth / design;                               // the window scales everything alike, so draw in design units and scale once
            dc.PushTransform(new ScaleTransform(s, s));
            for (int i = 0; i < readings.Count; i++)
            {
                var cell = TextLineLayout.Cell(custom.Shape, readings.Count, i, custom.Roomy);
                var r = readings[i];
                var valueBrush = r.Level != BoxLevel.Normal && r.Accent != null ? r.Accent : White;
                DrawCell(dc, cell, r.Label, r.Value, valueBrush);
            }
            dc.Pop();
        }

        private void DrawCell(DrawingContext dc, Rect cell, string label, string value, Brush valueBrush)
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var l = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 13, Dim, dpi);
            var v = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 15, valueBrush, dpi);
            double room = cell.Width - 12, need = l.Width + 8 + v.Width;
            if (need > room)                                                // a long label or value shrinks instead of running into the next cell
            {
                double k = room / need;
                l.SetFontSize(13 * k); v.SetFontSize(15 * k);
            }
            double mid = cell.Top + cell.Height / 2;
            dc.DrawText(l, new Point(cell.Left + 6, mid - l.Height / 2));
            dc.DrawText(v, new Point(cell.Right - 6 - v.Width, mid - v.Height / 2));
        }
    }
}
