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

        public AlertBarArt() => AddVisualChild(Alarms);

        public static readonly DependencyProperty AlarmRevisionProperty = DependencyProperty.Register(
            nameof(AlarmRevision), typeof(int), typeof(AlertBarArt), new PropertyMetadata(0, (d, _) => ((AlertBarArt)d).DrawAlarms()));

        /// <summary>Changes on every step of an alarm; only the block behind the value is drawn again.</summary>
        public int AlarmRevision { get => (int)GetValue(AlarmRevisionProperty); set => SetValue(AlarmRevisionProperty, value); }

        public StripAlarm Alarms { get; } = new StripAlarm();
        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => Alarms;

        private void DrawAlarms()
        {
            using var dc = Alarms.Begin();
            if (Overlay is not { AlarmGlows: true } vm || Box is not { } box || ActualWidth <= 0 || box.Box.Width <= 0) return;
            double width = box.Box.Width, s = ActualWidth / width, left = ValueStart(vm, box.Id);
            dc.PushTransform(new ScaleTransform(s, s));
            if (box.Id == "pins")
                Alarms.Add(dc, box.Id, 0, vm.AlarmTile(null), new Rect(left - 3, 2, width - Pad - left + 6, BarLayout.Height - 4), s, _ => BarArt.DrawPins(dc, vm, left, BoxLook.Flat, alarm: true));
            else if (vm.TileOf(box.Id) is { } tile && ValueOf(vm, box, left) is { } value)
                Alarms.Add(dc, box.Id, 0, tile, new Rect(value.X - 5, 2, width - Pad - value.X + 10, BarLayout.Height - 4), s, on => Write(dc, value.Text, value.X, value.Size, on(value.Ink), shadow: false));
            dc.Pop();
        }

        private static double ValueStart(OverlayViewModel vm, string id) => Pad + BarLayout.Measure(NameOf(vm, id), BarLayout.NameSize) + Gap;

        /// <summary>The value at the right of the strip; one that is longer than expected shrinks.</summary>
        private static (string Text, double X, double Size, Brush Ink)? ValueOf(OverlayViewModel vm, CustomItemViewModel box, double left)
        {
            if (TextReadings.Of(vm, box, box.Ink).FirstOrDefault() is not { } reading) return null;
            double right = box.Box.Width - Pad, natural = BarLayout.Measure(reading.Value, BarLayout.LargeSize);
            double size = BarLayout.LargeSize * Math.Min(1, (right - left) / Math.Max(1, natural));
            return (reading.Value, right - BarLayout.Measure(reading.Value, size), size, reading.Ink);
        }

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
            DrawAlarms();
            if (Box is not { } box || Overlay is not { } vm || ActualWidth <= 0 || box.Box.Width <= 0) return;
            double width = box.Box.Width, s = ActualWidth / width, left = ValueStart(vm, box.Id);
            var fade = vm.FadeOf(box.Tile);
            dc.PushTransform(new ScaleTransform(s, s));
            dc.PushOpacity(fade.Box);
            dc.DrawRoundedRectangle(Panel, null, new Rect(1, 1, width - 2, BarLayout.Height - 2), 6, 6);
            dc.Pop();
            dc.PushOpacity(fade.Content);
            Write(dc, NameOf(vm, box.Id), Pad, BarLayout.NameSize, TextLineArt.LabelBrush);
            if (box.Id == "pins") BarArt.DrawPins(dc, vm, left, vm.Look);
            else if (ValueOf(vm, box, left) is { } value) Write(dc, value.Text, value.X, value.Size, value.Ink);
            dc.Pop();
            dc.Pop();
        }

        /// <summary>Text starting at x in the middle of the strip, with a soft dark copy behind it for see-through panels.</summary>
        private void Write(DrawingContext dc, string text, double x, double size, Brush brush, bool shadow = true)
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            FormattedText Of(Brush b) => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, BarLayout.Face, size, b, dpi);
            var drawn = Of(brush);
            var at = new Point(x, (BarLayout.Height - drawn.Height) / 2);
            if (shadow) dc.DrawText(Of(Shadow), new Point(at.X + 1, at.Y + 1));
            dc.DrawText(drawn, at);
        }
    }
}
