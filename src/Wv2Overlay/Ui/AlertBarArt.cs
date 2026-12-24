using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Draws one reading's alert as a strip on a dark panel: its name and its value, or for the pins their six small bars.</summary>
    public sealed class AlertBarArt : FrameworkElement
    {
        private const double Pad = 11, Gap = 10;
        private static readonly Brush Panel = FaultViewModel.Frozen("#0B131B"), Shadow = FaultViewModel.Frozen("#B0000000");

        public static readonly DependencyProperty BoxProperty = DependencyProperty.Register(
            nameof(Box), typeof(CustomItemViewModel), typeof(AlertBarArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
            nameof(Overlay), typeof(OverlayViewModel), typeof(AlertBarArt), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty RevisionProperty = DependencyProperty.Register(
            nameof(Revision), typeof(int), typeof(AlertBarArt), new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        public CustomItemViewModel? Box { get => (CustomItemViewModel?)GetValue(BoxProperty); set => SetValue(BoxProperty, value); }
        public OverlayViewModel? Overlay { get => (OverlayViewModel?)GetValue(OverlayProperty); set => SetValue(OverlayProperty, value); }

        /// <summary>Changes whenever a reading does, so the strip is drawn again.</summary>
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }

        private static string NameOf(OverlayViewModel vm, string id)
        {
            if (vm.TileOf(id) is not { } tile) return ComponentCatalog.Find(id)!.Title;
            string tool = TextReadings.Tool(id, tile);
            return tool.Length == 0 ? tile.PinLabel : $"{tile.PinLabel} ({tool})";
        }

        /// <summary>The strip's size in design units: room for the longest value to expect, so it does not change while it is up.</summary>
        public static Size SizeOf(OverlayViewModel vm, string id)
        {
            double value = 6 * BarLayout.PinWidth + 5 * BarLayout.PinGap;
            if (id != "pins")
            {
                var (widest, unit) = BarModel.Widest(id, vm.Decimals);
                value = BarLayout.Measure($"{widest} {(ComponentCatalog.Find(id)!.Group == ComponentGroup.Performance && unit.Length == 0 ? "FPS" : unit)}".TrimEnd(), BarLayout.LargeSize);
            }
            return new Size(Math.Ceiling(2 * Pad + BarLayout.Measure(NameOf(vm, id), BarLayout.NameSize) + Gap + value), BarLayout.Height);
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (Box is not { } box || Overlay is not { } vm || ActualWidth <= 0 || box.Box.Width <= 0) return;
            double width = box.Box.Width, s = ActualWidth / width;
            var tile = box.Tile ?? vm.Tiles[0];      // the pin block follows the pins' opacity
            dc.PushTransform(new ScaleTransform(s, s));
            dc.PushOpacity(tile.BoxOpacity);
            dc.DrawRoundedRectangle(Panel, null, new Rect(1, 1, width - 2, BarLayout.Height - 2), 6, 6);
            dc.Pop();
            dc.PushOpacity(tile.ContentOpacity);
            double left = Pad + BarLayout.Measure(NameOf(vm, box.Id), BarLayout.NameSize);
            Write(dc, NameOf(vm, box.Id), Pad, BarLayout.NameSize, TextLineArt.LabelBrush);
            if (box.Id == "pins") BarArt.DrawPins(dc, vm, left + Gap, vm.Look);
            else if (TextReadings.Of(vm, box, box.Ink).FirstOrDefault() is { } reading)
            {
                double natural = BarLayout.Measure(reading.Value, BarLayout.LargeSize), room = width - Pad - left - Gap;
                double size = BarLayout.LargeSize * Math.Min(1, room / Math.Max(1, natural));      // a longer value than expected shrinks
                Write(dc, reading.Value, width - Pad - BarLayout.Measure(reading.Value, size), size, reading.Ink);
            }
            dc.Pop();
            dc.Pop();
        }

        /// <summary>Text starting at x in the middle of the strip, with a soft dark copy behind it for see-through panels.</summary>
        private void Write(DrawingContext dc, string text, double x, double size, Brush brush)
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            FormattedText Of(Brush b) => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, BarLayout.Face, size, b, dpi);
            var drawn = Of(brush);
            var at = new Point(x, (BarLayout.Height - drawn.Height) / 2);
            dc.DrawText(Of(Shadow), new Point(at.X + 1, at.Y + 1));
            dc.DrawText(drawn, at);
        }
    }
}
