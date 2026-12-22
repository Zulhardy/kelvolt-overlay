using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    /// <summary>Draws a Custom layout set to "Text line": every reading as a label and its value in a fixed cell, flowing as a Grid, Row or Column.</summary>
    public sealed class TextLineArt : FrameworkElement
    {
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        /// <summary>Lighter than the captions in boxes: a text line sits straight on the panel, which can be translucent over a bright background.</summary>
        public static readonly Brush LabelBrush = Frozen("#D3DEE9");

        /// <summary>A soft dark copy drawn just behind the text so it stands out on any background.</summary>
        public static readonly Brush ShadowBrush = Frozen("#B0000000");

        private static readonly Brush White = Brushes.White;

        public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
            nameof(Overlay), typeof(OverlayViewModel), typeof(TextLineArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty RevisionProperty = DependencyProperty.Register(
            nameof(Revision), typeof(int), typeof(TextLineArt), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public OverlayViewModel? Overlay { get => (OverlayViewModel?)GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }

        public static readonly DependencyProperty BoxProperty = DependencyProperty.Register(
            nameof(Box), typeof(CustomItemViewModel), typeof(TextLineArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>The box of an alert to write, on a dark panel of its own; null writes the whole layout.</summary>
        public CustomItemViewModel? Box { get => (CustomItemViewModel?)GetValue(BoxProperty); set => SetValue(BoxProperty, value); }

        private static readonly Brush PanelBrush = Frozen("#0B131B");

        /// <summary>Changes whenever a reading does, so the text is drawn again.</summary>
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }

        private static Brush Frozen(string hex) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }

        protected override void OnRender(DrawingContext dc)
        {
            var vm = Overlay;
            if (vm == null || ActualWidth <= 0) return;
            if (Box != null) { DrawAlert(dc, vm, Box); return; }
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

        private void DrawAlert(DrawingContext dc, OverlayViewModel vm, CustomItemViewModel box)
        {
            if (box.Box.Width <= 0) return;
            double s = ActualWidth / box.Box.Width;
            dc.PushTransform(new ScaleTransform(s, s));
            var tile = box.Tile ?? vm.Tiles[0];                            // the pin block follows the pins' opacity
            dc.PushOpacity(tile.BoxOpacity);
            dc.DrawRoundedRectangle(PanelBrush, null, new Rect(1, 1, box.Box.Width - 2, box.Box.Height - 2), 6, 6);
            dc.Pop();
            dc.PushOpacity(tile.ContentOpacity);
            var readings = TextReadings.Of(vm, box).ToList();
            double line = box.Box.Height / Math.Max(1, (readings.Count + TextLineLayout.AlertPerLine - 1) / TextLineLayout.AlertPerLine);
            for (int i = 0; i < readings.Count; i++)
            {
                var r = readings[i];
                var cell = new Rect(i % TextLineLayout.AlertPerLine * TextLineLayout.AlertCellWidth + 2, i / TextLineLayout.AlertPerLine * line, TextLineLayout.AlertCellWidth - 4, line);
                DrawCell(dc, cell, r.Label, r.Value, r.Level != BoxLevel.Normal && r.Accent != null ? r.Accent : White);
            }
            dc.Pop();
            dc.Pop();
        }

        private FormattedText Shadow(string text, double size, double dpi) =>
            new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, ShadowBrush, dpi);

        private void DrawCell(DrawingContext dc, Rect cell, string label, string value, Brush valueBrush)
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var l = new FormattedText(label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 13, LabelBrush, dpi);
            var v = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 15, valueBrush, dpi);
            double ls = 13, vs = 15, room = cell.Width - 12, need = l.Width + 8 + v.Width;
            if (need > room)                                                // a long label or value shrinks instead of running into the next cell
            {
                double k = room / need;
                ls = 13 * k; vs = 15 * k; l.SetFontSize(ls); v.SetFontSize(vs);
            }
            double mid = cell.Top + cell.Height / 2;
            var lp = new Point(cell.Left + 6, mid - l.Height / 2);
            var vp = new Point(cell.Right - 6 - v.Width, mid - v.Height / 2);
            dc.DrawText(Shadow(label, ls, dpi), new Point(lp.X + 1, lp.Y + 1));
            dc.DrawText(Shadow(value, vs, dpi), new Point(vp.X + 1, vp.Y + 1));
            dc.DrawText(l, lp);
            dc.DrawText(v, vp);
        }
    }
}
