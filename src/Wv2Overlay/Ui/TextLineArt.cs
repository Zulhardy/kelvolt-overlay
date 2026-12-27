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

        private int? _piece;

        /// <summary>The piece of the layout whose readings to write; null for all of them.</summary>
        public int? Piece { get => _piece; set { if (_piece == value) return; _piece = value; InvalidateVisual(); } }

        private static readonly Brush PanelBrush = Frozen("#0B131B"), LineBrush = Frozen("#46586A"), FaintBrush = Frozen("#2A3947");

        /// <summary>Changes whenever a reading does, so the text is drawn again.</summary>
        public int Revision { get => (int)GetValue(RevisionProperty); set => SetValue(RevisionProperty, value); }

        private static Brush Frozen(string hex) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }

        private static readonly Pen Mark = FrozenPen();
        private static Pen FrozenPen() { var pen = new Pen(Frozen("#17A9E1"), 1.5); pen.Freeze(); return pen; }

        /// <summary>Every cell of the text line with its reading, in this element's own units.</summary>
        private IEnumerable<(string Id, Rect Place)> Cells()
        {
            if (Overlay is not { } vm || !IsText || ActualWidth <= 0) yield break;
            var (plan, k) = Placed(vm);
            foreach (var (item, cell) in plan.Items.Zip(plan.Cells)) yield return (item.Id, new Rect(cell.X * k, cell.Y * k, cell.Width * k, cell.Height * k));
        }

        /// <summary>Where everything goes, and the scale: whichever of width and height runs out first.</summary>
        private (TextPlan Plan, double Scale) Placed(OverlayViewModel vm)
        {
            var plan = TextLineLayout.Plan(vm, _piece);
            return (plan, Math.Min(ActualWidth / plan.Size.Width, ActualHeight / plan.Size.Height));
        }

        /// <summary>The group or reading being dragged.</summary>
        public StripHand Hand { get; }

        public TextLineArt()
        {
            Hand = new StripHand(this, Groups, ReadingAt, () => Overlay is { } vm && vm.Edits(_piece ?? 0) && Box == null ? vm.Custom : null, () => _piece ?? 0);
            AddVisualChild(Alarms);
        }

        /// <summary>Changes on every step of an alarm; only the blocks behind the numbers are drawn again.</summary>
        public static readonly DependencyProperty AlarmRevisionProperty = DependencyProperty.Register(
            nameof(AlarmRevision), typeof(int), typeof(TextLineArt), new PropertyMetadata(0, (d, _) => ((TextLineArt)d).DrawAlarms()));
        public int AlarmRevision { get => (int)GetValue(AlarmRevisionProperty); set => SetValue(AlarmRevisionProperty, value); }

        /// <summary>The readings that pulse, on top of the text.</summary>
        public StripAlarm Alarms { get; } = new StripAlarm();
        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => Alarms;

        /// <summary>Text written as this piece of the layout, not as an alert and not hidden behind a bar or tiles.</summary>
        private bool IsText => Box == null && Overlay is { } vm && (_piece is { } p ? vm.Custom.FormatOf(p).ShowAs == Wv2Overlay.Settings.ShowAs.Text : vm.ShowCustomText);

        /// <summary>A block in the alarm's colour behind each value that is past its limit; every pin has its own.</summary>
        private void DrawAlarms()
        {
            using var dc = Alarms.Begin();
            if (Overlay is not { AlarmGlows: true } vm || ActualWidth <= 0) return;
            if (Box != null) { DrawAlert(dc, vm, Box, alarms: true); return; }
            if (!IsText) return;
            var (plan, s) = Placed(vm);
            dc.PushTransform(new ScaleTransform(s, s));
            for (int i = 0; i < plan.Items.Count; i++)
            {
                string id = plan.Items[i].Id;
                if (id == "pins" ? vm.Tiles.Any(t => t.Glow > 0) : vm.TileOf(id) is { Glow: > 0 }) DrawItem(dc, plan.Beside?[i] ?? plan.Across, plan.Cells[i], plan.Items[i], s);
            }
            dc.Pop();
        }

        /// <summary>The groups as they are written, in this element's own units. On the one line of a Row there are no names, so a reading stands for its group.</summary>
        private IReadOnlyList<StripGroup> Groups()
        {
            var cells = Cells().ToList();
            if (cells.Count == 0) return Array.Empty<StripGroup>();
            var (plan, k) = Placed(Overlay!);
            var rows = Overlay!.Custom.StripRows(_piece ?? 0);
            if (plan.Heads.Count == 0)
                return cells.GroupBy(c => BarOrder.GroupOf(c.Id)).Select(g => new StripGroup(g.Key, 0,
                    cells.SkipWhile(c => c.Id != g.First().Id).TakeWhile(c => BarOrder.GroupOf(c.Id) == g.Key).Select(c => c.Place).Aggregate(Rect.Union),
                    new[] { g.Select(c => c.Id).ToList() }, Array.Empty<StripReading>())).ToList();
            return plan.Heads.Select((h, n) =>
            {
                var own = cells.Where(c => BarOrder.GroupOf(c.Id) == h.Name).ToList();
                var lines = own.GroupBy(c => c.Place.Y).Select(l => l.Select(c => c.Id).ToList()).ToList();
                var area = own.Select(c => c.Place).Append(new Rect(h.Place.X * k, h.Place.Y * k, h.Place.Width * k, h.Place.Height * k)).Aggregate(Rect.Union);
                int row = rows?.ToList().FindIndex(r => r.Any(b => b.Group == h.Name)) ?? plan.Heads.Take(n).Count(o => !plan.Across && o.Place.X == h.Place.X);      // columns become rows
                return new StripGroup(h.Name, row, area, lines, own.Select(c => new StripReading(c.Id, lines.FindIndex(l => l.Contains(c.Id)), c.Place)).ToList());
            }).ToList();
        }

        /// <summary>The reading at a point; null for empty space.</summary>
        public string? ReadingAt(Point at) => Cells().FirstOrDefault(c => c.Place.Contains(at)).Id;

        /// <summary>Where a reading is, in this element's own units; null when it is not there.</summary>
        public Rect? AreaOf(string id) => Cells().Where(c => c.Id == id).Select(c => c.Place).ToList() is { Count: > 0 } cells ? cells.Aggregate(Rect.Union) : null;

        protected override void OnRender(DrawingContext dc)
        {
            var vm = Overlay;
            DrawAlarms();
            if (vm == null || ActualWidth <= 0) return;
            if (Box != null) { DrawAlert(dc, vm, Box); return; }
            var custom = vm.Custom;
            var (plan, s) = Placed(vm);
            dc.PushTransform(new ScaleTransform(s, s));
            double inset = plan.Across ? 6 : 0;
            foreach (double x in plan.Dividers) dc.DrawRectangle(LineBrush, null, new Rect(x, inset, 1, plan.Size.Height - 2 * inset));
            foreach (var rule in plan.Rules) dc.DrawRectangle(LineBrush, null, rule);
            for (int i = 0; i < plan.Heads.Count; i++) DrawHead(dc, plan.Heads[i].Name, vm.GroupColourOf(plan.Heads[i].Name), plan.Heads[i].Place, underlined: !(plan.InFront?[i] ?? plan.Across));
            for (int i = 0; i < plan.Items.Count; i++) DrawItem(dc, plan.Beside?[i] ?? plan.Across, plan.Cells[i], plan.Items[i]);
            dc.Pop();
            if (vm.Edits(_piece ?? 0))
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));      // the space between the words can be taken hold of too
                Hand.Draw(dc);
            }
            if (custom.ChosenReading is { } chosen)
                foreach (var (_, place) in Cells().Where(c => c.Id == chosen)) dc.DrawRoundedRectangle(null, Mark, Rect.Inflate(place, -1, -1), 4, 4);
        }

        /// <summary>A group's name in its colour on the bar, with a faint line below it on top of a list.</summary>
        private void DrawHead(DrawingContext dc, string name, string colour, Rect place, bool underlined)
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var drawn = new FormattedText(name, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, TextLineLayout.HeadSize, FaultViewModel.Frozen(colour), dpi);
            var at = new Point(place.X + TextLineLayout.Pad, place.Y + (place.Height - drawn.Height) / 2);
            dc.DrawText(Shadow(name, TextLineLayout.HeadSize, dpi), new Point(at.X + 1, at.Y + 1));
            dc.DrawText(drawn, at);
            if (underlined) dc.DrawRectangle(FaintBrush, null, new Rect(at.X, place.Bottom, place.Width - 2 * TextLineLayout.Pad, 1));
        }

        /// <summary>Name, value and unit on one baseline. A line keeps the value beside its name; a list puts it at the right. The pins have no name where their group's is shown.</summary>
        /// <param name="alarms">The scale, to draw only the values that pulse, on their blocks; null writes all of it.</param>
        private void DrawItem(DrawingContext dc, bool across, Rect cell, TextItem item, double? alarms = null)
        {
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            FormattedText Of(string text, double size, Brush brush) => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, brush, dpi);
            var label = Of(item.Label, TextLineLayout.LabelSize, LabelBrush);
            var values = item.Values.Select(v => (Text: Of(v.Text, TextLineLayout.ValueSize, v.Ink), Own: v.Text)).ToList();
            double baseline = cell.Y + cell.Height / 2 - values[0].Text.Height / 2 + values[0].Text.Baseline;
            void Write(FormattedText drawn, string text, double size, double x)
            {
                var at = new Point(x, baseline - drawn.Baseline);
                if (alarms == null) dc.DrawText(Shadow(text, size, dpi), new Point(at.X + 1, at.Y + 1));
                dc.DrawText(drawn, at);
            }
            double left = cell.X + TextLineLayout.Pad;
            double length = values.Sum(v => v.Text.Width) + TextLineLayout.ValueGap * (values.Count - 1) + TextLineLayout.UnitWidth(item.Unit);
            double x = item.Label.Length == 0 ? left : across ? left + label.WidthIncludingTrailingWhitespace + TextLineLayout.LabelGap : cell.Right - TextLineLayout.Pad - length;
            double room = cell.Right - 4 - left, needs = x + length - left;
            bool tight = needs > room;                  // several pins at 10 A or more
            if (tight) dc.PushTransform(new ScaleTransform(room / needs, room / needs, left, baseline));
            if (alarms is { } scale)
            {
                double tall = Math.Min(20, cell.Height - 2), top = cell.Y + (cell.Height - tall) / 2;
                for (int i = 0; i < values.Count; i++)
                {
                    var (drawn, own) = values[i];
                    var ink = item.Values[i].Ink;
                    double at = x;
                    bool pin = item.Id == "pins";
                    Alarms.Add(dc, item.Id, i, pin ? Overlay!.Tiles[i] : Overlay!.TileOf(item.Id)!, new Rect(x - 3, top, drawn.Width + (pin ? 0 : TextLineLayout.UnitWidth(item.Unit)) + 6, tall), scale, on =>
                    {
                        Write(Of(own, TextLineLayout.ValueSize, on(ink)), own, TextLineLayout.ValueSize, at);
                        if (!pin && item.Unit.Length > 0) Write(Of(item.Unit, TextLineLayout.UnitSize, on(LabelBrush)), item.Unit, TextLineLayout.UnitSize, at + drawn.Width + TextLineLayout.UnitGap);
                    });
                    x += drawn.Width + TextLineLayout.ValueGap;
                }
                if (tight) dc.Pop();
                return;
            }
            Write(label, item.Label, TextLineLayout.LabelSize, left);
            foreach (var (drawn, own) in values)
            {
                Write(drawn, own, TextLineLayout.ValueSize, x);
                x += drawn.Width + TextLineLayout.ValueGap;
            }
            if (item.Unit.Length > 0) Write(Of(item.Unit, TextLineLayout.UnitSize, LabelBrush), item.Unit, TextLineLayout.UnitSize, x - TextLineLayout.ValueGap + TextLineLayout.UnitGap);
            if (tight) dc.Pop();
        }

        /// <param name="alarms">Draws only the values that pulse, on their blocks.</param>
        private void DrawAlert(DrawingContext dc, OverlayViewModel vm, CustomItemViewModel box, bool alarms = false)
        {
            if (box.Box.Width <= 0) return;
            double s = ActualWidth / box.Box.Width;
            dc.PushTransform(new ScaleTransform(s, s));
            var fade = vm.FadeOf(box.Tile);
            if (!alarms)
            {
                dc.PushOpacity(fade.Box);
                dc.DrawRoundedRectangle(PanelBrush, null, new Rect(1, 1, box.Box.Width - 2, box.Box.Height - 2), 6, 6);
                dc.Pop();
            }
            dc.PushOpacity(alarms ? 1 : fade.Content);
            var readings = TextReadings.Of(vm, box, box.Ink).ToList();
            double line = box.Box.Height / Math.Max(1, (readings.Count + TextLineLayout.AlertPerLine - 1) / TextLineLayout.AlertPerLine);
            for (int i = 0; i < readings.Count; i++)
            {
                var r = readings[i];
                var cell = new Rect(i % TextLineLayout.AlertPerLine * TextLineLayout.AlertCellWidth + 2, i / TextLineLayout.AlertPerLine * line, TextLineLayout.AlertCellWidth - 4, line);
                if (alarms)
                {
                    if ((box.Id == "pins" ? vm.Tiles[i] : vm.TileOf(box.Id)) is { } tile) DrawCell(dc, cell, r.Label, r.Value, r.Ink, (box.Id, i, tile, s));
                    continue;
                }
                if (i % TextLineLayout.AlertPerLine > 0) dc.DrawRectangle(LineBrush, null, new Rect(cell.X - 2, cell.Y + 6, 1, line - 12));
                DrawCell(dc, cell, r.Label, r.Value, r.Ink);
            }
            dc.Pop();
            dc.Pop();
        }

        private FormattedText Shadow(string text, double size, double dpi) =>
            new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, size, ShadowBrush, dpi);

        private void DrawCell(DrawingContext dc, Rect cell, string label, string value, Brush valueBrush, (string Id, int At, TileViewModel Tile, double Scale)? alarm = null)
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
            if (alarm is { } a)
            {
                double tall = Math.Min(20, cell.Height - 4);
                Alarms.Add(dc, a.Id, a.At, a.Tile, new Rect(vp.X - 4, mid - tall / 2, v.Width + 8, tall), a.Scale, on => { v.SetForegroundBrush(on(valueBrush)); dc.DrawText(v, vp); });
                return;
            }
            dc.DrawText(Shadow(label, ls, dpi), new Point(lp.X + 1, lp.Y + 1));
            dc.DrawText(Shadow(value, vs, dpi), new Point(vp.X + 1, vp.Y + 1));
            dc.DrawText(l, lp);
            dc.DrawText(v, vp);
        }
    }
}
