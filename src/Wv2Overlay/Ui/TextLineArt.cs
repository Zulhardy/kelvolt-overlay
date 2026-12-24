using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Draws a Custom layout set to "Text line": every reading as a name and its value, with lines between them, flowing as a Grid, Row or Column.</summary>
    public sealed class TextLineArt : FrameworkElement
    {
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        /// <summary>Lighter than the captions in boxes: a text line sits straight on the panel, which can be translucent over a bright background.</summary>
        public static readonly Brush LabelBrush = Frozen("#D3DEE9");

        /// <summary>A soft dark copy drawn just behind the text so it stands out on any background.</summary>
        public static readonly Brush ShadowBrush = Frozen("#B0000000");

        public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
            nameof(Overlay), typeof(OverlayViewModel), typeof(TextLineArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty RevisionProperty = DependencyProperty.Register(
            nameof(Revision), typeof(int), typeof(TextLineArt), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public OverlayViewModel? Overlay { get => (OverlayViewModel?)GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }

        public static readonly DependencyProperty BoxProperty = DependencyProperty.Register(
            nameof(Box), typeof(CustomItemViewModel), typeof(TextLineArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>The box of an alert to write, on a dark panel of its own; null writes the whole layout.</summary>
        public CustomItemViewModel? Box { get => (CustomItemViewModel?)GetValue(BoxProperty); set => SetValue(BoxProperty, value); }

        private static readonly Brush PanelBrush = Frozen("#0B131B"), LineBrush = Frozen("#46586A"), FaintBrush = Frozen("#2A3947");

        /// <summary>Changes whenever a reading does, so the text is drawn again.</summary>
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }

        private static Brush Frozen(string hex) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }

        private static readonly Pen Mark = FrozenPen();
        private static Pen FrozenPen() { var pen = new Pen(Frozen("#17A9E1"), 1.5); pen.Freeze(); return pen; }

        /// <summary>Every cell of the text line with its reading, in this element's own units. The pins are one reading with a cell each.</summary>
        private IEnumerable<(string Id, Rect Place)> Cells()
        {
            if (Overlay is not { ShowCustomText: true } vm || Box != null || ActualWidth <= 0) yield break;
            var (items, cells, k) = Placed(vm);
            for (int i = 0; i < items.Count; i++) yield return (items[i].Id, new Rect(cells[i].X * k, cells[i].Y * k, cells[i].Width * k, cells[i].Height * k));
        }

        /// <summary>The readings, their cells in design units, and the scale: whichever of width and height runs out first.</summary>
        private (IReadOnlyList<TextItem> Items, IReadOnlyList<Rect> Cells, double Scale) Placed(OverlayViewModel vm)
        {
            var custom = vm.Custom;
            var items = TextLineLayout.Items(vm, custom.Tiles);
            double tall = Math.Max(1, TextLineLayout.Lines(custom.Shape, items.Count)) * TextLineLayout.LineHeight(custom.Roomy);
            double wide = TextLineLayout.DesignWidth(custom.Shape, items) - TextLineLayout.SidePadding;
            return (items, TextLineLayout.Cells(custom.Shape, items, custom.Roomy), Math.Min(ActualWidth / wide, ActualHeight / tall));
        }

        /// <summary>The reading at a point; null for empty space.</summary>
        public string? ReadingAt(Point at) => Cells().FirstOrDefault(c => c.Place.Contains(at)).Id;

        /// <summary>Where a reading is, in this element's own units; null when it is not there.</summary>
        public Rect? AreaOf(string id) => Cells().Where(c => c.Id == id).Select(c => c.Place).ToList() is { Count: > 0 } cells ? cells.Aggregate(Rect.Union) : null;

        protected override void OnRender(DrawingContext dc)
        {
            var vm = Overlay;
            if (vm == null || ActualWidth <= 0) return;
            if (Box != null) { DrawAlert(dc, vm, Box); return; }
            var custom = vm.Custom;
            var (items, cells, s) = Placed(vm);
            dc.PushTransform(new ScaleTransform(s, s));
            Lines(dc, custom.Shape, cells);
            for (int i = 0; i < items.Count; i++) DrawItem(dc, custom.Shape, cells[i], items[i]);
            dc.Pop();
            if (custom.ChosenReading is { } chosen)
                foreach (var (_, place) in Cells().Where(c => c.Id == chosen)) dc.DrawRoundedRectangle(null, Mark, Rect.Inflate(place, -1, -1), 4, 4);
        }

        /// <summary>A line between two readings side by side, and a fainter one between two lines of a Grid or Column.</summary>
        private static void Lines(DrawingContext dc, LayoutShape shape, IReadOnlyList<Rect> cells)
        {
            foreach (var cell in cells)
            {
                double inset = shape == LayoutShape.Row ? 6 : 0;
                if (cell.X > 0) dc.DrawRectangle(LineBrush, null, new Rect(cell.X, cell.Y + inset, 1, cell.Height - 2 * inset));
                if (cell.Y > 0) dc.DrawRectangle(FaintBrush, null, new Rect(cell.X, cell.Y, cell.Width, 1));
            }
        }

        /// <summary>Name, value and unit on one baseline. A Row keeps the value beside its name; a table puts it at the right.</summary>
        private void DrawItem(DrawingContext dc, LayoutShape shape, Rect cell, TextItem item)
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            FormattedText Of(string text, double size, Brush brush) => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, brush, dpi);
            var label = Of(item.Label, TextLineLayout.LabelSize, LabelBrush);
            var values = item.Values.Select(v => (Text: Of(v.Text, TextLineLayout.ValueSize, v.Ink), Own: v.Text)).ToList();
            double baseline = cell.Y + cell.Height / 2 - values[0].Text.Height / 2 + values[0].Text.Baseline;
            void Write(FormattedText drawn, string text, double size, double x)
            {
                var at = new Point(x, baseline - drawn.Baseline);
                dc.DrawText(Shadow(text, size, dpi), new Point(at.X + 1, at.Y + 1));
                dc.DrawText(drawn, at);
            }
            double left = cell.X + TextLineLayout.Pad;
            double length = values.Sum(v => v.Text.Width) + TextLineLayout.ValueGap * (values.Count - 1) + TextLineLayout.UnitWidth(item.Unit);
            double x = shape == LayoutShape.Row ? left + label.WidthIncludingTrailingWhitespace + TextLineLayout.LabelGap : cell.Right - TextLineLayout.Pad - length;
            double room = cell.Right - 4 - left, needs = x + length - left;
            bool tight = shape == LayoutShape.Row && needs > room;                  // several pins at 10 A or more
            if (tight) dc.PushTransform(new ScaleTransform(room / needs, room / needs, left, baseline));
            Write(label, item.Label, TextLineLayout.LabelSize, left);
            foreach (var (drawn, own) in values)
            {
                Write(drawn, own, TextLineLayout.ValueSize, x);
                x += drawn.Width + TextLineLayout.ValueGap;
            }
            if (item.Unit.Length > 0) Write(Of(item.Unit, TextLineLayout.UnitSize, LabelBrush), item.Unit, TextLineLayout.UnitSize, x - TextLineLayout.ValueGap + TextLineLayout.UnitGap);
            if (tight) dc.Pop();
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
            var readings = TextReadings.Of(vm, box, vm.View == ReadingView.Bar ? ReadingView.Bar : ReadingView.Text).ToList();
            double line = box.Box.Height / Math.Max(1, (readings.Count + TextLineLayout.AlertPerLine - 1) / TextLineLayout.AlertPerLine);
            for (int i = 0; i < readings.Count; i++)
            {
                var r = readings[i];
                var cell = new Rect(i % TextLineLayout.AlertPerLine * TextLineLayout.AlertCellWidth + 2, i / TextLineLayout.AlertPerLine * line, TextLineLayout.AlertCellWidth - 4, line);
                if (i % TextLineLayout.AlertPerLine > 0) dc.DrawRectangle(LineBrush, null, new Rect(cell.X - 2, cell.Y + 6, 1, line - 12));
                DrawCell(dc, cell, r.Label, r.Value, r.Ink);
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
