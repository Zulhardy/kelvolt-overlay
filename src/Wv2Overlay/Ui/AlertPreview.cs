using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The alerts of all watched readings, each at its warning number and as large as it will be on the screen. Dragging the corner of one gives it another size.</summary>
    public sealed class AlertPreview : Border
    {
        private static readonly Brush Accent = FaultViewModel.Frozen("#4CC2FF"), Dark = FaultViewModel.Frozen("#0A0E13");

        /// <summary>One alert: its picture, and over it the outline with the corner to drag.</summary>
        private sealed record Item(CustomItemViewModel Box, FrameworkElement Art, Grid Frame, Border Corner, TextBlock Percent)
        {
            public double Scale { get; set; }
        }

        private readonly Canvas _screen = new Canvas { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        private readonly ScrollViewer _scroll;
        private readonly List<Item> _items = new List<Item>();
        private OverlayViewModel? _overlay;
        private string _shown = "";
        private string? _pressed;
        private (string Id, Point From, Size Size, double Scale, IReadOnlyList<IReadOnlyList<int>> Rows)? _drag;

        public AlertPreview()
        {
            Background = Dark;
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(8);
            Margin = new Thickness(0, 0, 0, 10);
            Height = 230;      // always the same, so nothing below it moves while an alert is resized
            Child = _scroll = new ScrollViewer { Content = _screen, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
            AutomationProperties.SetName(this, "Preview of the alerts");
            SizeChanged += (_, e) => { if (e.WidthChanged) ArrangeAlerts(); };
            _scroll.PreviewMouseWheel += PassWheel;
            MouseMove += (_, e) => { if (_drag != null) DragTo(e.GetPosition(this)); };
            MouseLeftButtonUp += (_, __) => ReleaseMouseCapture();
            LostMouseCapture += (_, __) => LetGo();
        }

        /// <summary>A reading was clicked, not dragged.</summary>
        public event Action<string>? Clicked;

        /// <summary>The readings on it, in order.</summary>
        public IReadOnlyList<CustomItemViewModel> Shown => _items.Select(i => i.Box).ToList();

        /// <summary>The corner to drag, and the picture, of a reading.</summary>
        public FrameworkElement Corner(string id) => _items.First(i => i.Box.Id == id).Corner;
        public FrameworkElement Art(string id) => _items.First(i => i.Box.Id == id).Art;

        /// <summary>How large a reading's alert is.</summary>
        public double ScaleOf(string id) => _items.First(i => i.Box.Id == id).Scale;

        public void Refresh(OverlayViewModel overlay, IReadOnlyList<string> ids)
        {
            _overlay = overlay;
            var boxes = ids.Select(id => overlay.AlertBox(id, overlay.Alerts.LookOf(id))).ToList();
            string now = string.Join("\n", boxes.Select(b => $"{AlertSample.Key(overlay, b.Id)} {b.Shown} {b.Design} {b.Swapped} {b.IsText} {b.IsBar} {b.Ink} {b.Box.Size}"));
            if (now != _shown)
            {
                _shown = now;
                _screen.Children.Clear();
                _items.Clear();
                foreach (var id in ids) Add(overlay, id);
            }
            ArrangeAlerts();
        }

        private void Add(OverlayViewModel overlay, string id)
        {
            var sample = AlertSample.Of(overlay, id);
            var box = overlay.AlertBox(id, overlay.Alerts.LookOf(id), sample);
            var percent = new TextBlock { Foreground = Dark, Background = Accent, FontSize = 12, Padding = new Thickness(5, 1, 5, 1), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };
            var outline = new Border { BorderBrush = Accent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
            var knob = new Border { Width = 11, Height = 11, Background = Accent, BorderBrush = Brushes.White, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom };
            var corner = new Border      // larger than what is seen, so a near miss still grabs it
            {
                Width = 22, Height = 22, Background = Brushes.Transparent, Child = knob, Cursor = Cursors.SizeNWSE, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, ToolTip = "Drag to resize the alert",
            };
            var marks = new Grid { Children = { outline, corner, percent }, Opacity = 0 };
            var frame = new Grid { Background = Brushes.Transparent, Children = { marks }, Cursor = Cursors.Hand, ToolTip = "Click to customise appearance" };
            frame.MouseEnter += (_, __) => marks.Opacity = 1;
            frame.MouseLeave += (_, __) => { if (_drag?.Id != id) marks.Opacity = 0; };
            frame.MouseLeftButtonDown += (_, __) => _pressed = id;
            frame.MouseLeftButtonUp += (_, __) => { if (_pressed == id) Clicked?.Invoke(id); _pressed = null; };
            corner.MouseLeftButtonDown += (_, e) =>
            {
                Grab(id, e.GetPosition(this));
                e.Handled = true;
            };
            var item = new Item(box, AlertSample.Draw(box, sample), frame, corner, percent);
            _items.Add(item);
            _screen.Children.Add(item.Art);
            _screen.Children.Add(frame);
        }

        private List<Size> Sizes() => _items.Select(i => new Size(i.Box.Box.Width * i.Scale, i.Box.Box.Height * i.Scale)).ToList();

        /// <summary>Gives every alert its size and its place. While one is dragged the rows stay as they were, so its corner stays under the pointer.</summary>
        private void ArrangeAlerts()
        {
            if (_overlay is not { } overlay || _items.Count == 0) return;
            var (scale, room) = overlay.AlertScreen;
            var each = AlertLayout.Scales(_items.Select(i => i.Box).ToList(), overlay.Alerts, scale, room).Each;
            var changed = _items.Where((item, i) => item.Scale > 0 && Math.Abs(item.Scale - each[i]) > 0.001).ToList();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Scale == each[i]) continue;
                _items[i].Scale = each[i];
                AlertSample.Resize(_items[i].Art, _items[i].Box, each[i]);
            }
            var sizes = Sizes();
            double width = Math.Max(1, ActualWidth - Padding.Left - Padding.Right - SystemParameters.VerticalScrollBarWidth);
            var rows = _drag is { } drag && drag.Rows.Sum(r => r.Count) == _items.Count ? drag.Rows : AlertLayout.Rows(sizes, width);
            var (places, total) = AlertLayout.Put(sizes, rows, AlertPlace.TopLeft);
            for (int i = 0; i < places.Count; i++)
            {
                var (item, place) = (_items[i], places[i]);
                foreach (var part in new FrameworkElement[] { item.Art, item.Frame }) { Canvas.SetLeft(part, place.X); Canvas.SetTop(part, place.Y); }
                (item.Frame.Width, item.Frame.Height) = (place.Width, place.Height);
                item.Percent.Text = $"{item.Scale * 100:0}%";
            }
            (_screen.Width, _screen.Height) = (total.Width, total.Height);
            if (_drag == null && changed.Count == 1) Reveal(places[_items.IndexOf(changed[0])]);      // resized with the slider
        }

        private void Reveal(Rect place)
        {
            _scroll.UpdateLayout();
            static double Into(double offset, double view, double from, double to) => from < offset || to - from > view ? from : to > offset + view ? to - view : offset;
            _scroll.ScrollToHorizontalOffset(Into(_scroll.HorizontalOffset, _scroll.ViewportWidth, place.Left, place.Right));
            _scroll.ScrollToVerticalOffset(Into(_scroll.VerticalOffset, _scroll.ViewportHeight, place.Top, place.Bottom));
        }

        private void Grab(string id, Point at)
        {
            var item = _items.First(i => i.Box.Id == id);
            var sizes = Sizes();
            double width = Math.Max(1, ActualWidth - Padding.Left - Padding.Right - SystemParameters.VerticalScrollBarWidth);
            _drag = (id, at, sizes[_items.IndexOf(item)], item.Scale, AlertLayout.Rows(sizes, width));
            item.Percent.Visibility = Visibility.Visible;
            Cursor = Cursors.SizeNWSE;
            if (!CaptureMouse()) LetGo();
        }

        /// <summary>The alert keeps its proportions: only the way along its diagonal counts.</summary>
        private void DragTo(Point at)
        {
            if (_drag is not { } drag || _overlay is not { } overlay || _items.FirstOrDefault(i => i.Box.Id == drag.Id) is not { } item) return;
            var (way, size) = (at - drag.From, drag.Size);
            double grown = 1 + (way.X * size.Width + way.Y * size.Height) / (size.Width * size.Width + size.Height * size.Height), least = AlertLayout.LeastScale(item.Box);
            double scale = Math.Round(Math.Clamp(drag.Scale * grown, least, Math.Max(least, AlertLayout.MostScale(item.Box, overlay.AlertScreen.Room))), 2);
            if (Math.Abs(scale - item.Scale) >= 0.005) overlay.Alerts = overlay.Alerts.WithSize(drag.Id, scale);
        }

        private void LetGo()
        {
            if (_drag is not { } drag) return;
            _drag = null;
            _pressed = null;
            ClearValue(CursorProperty);
            foreach (var item in _items.Where(i => i.Box.Id == drag.Id))
            {
                item.Percent.Visibility = Visibility.Collapsed;
                if (!item.Frame.IsMouseOver) item.Frame.Children[0].Opacity = 0;
            }
            ArrangeAlerts();
            if (_items.Any(i => i.Box.Id == drag.Id && i.Scale == drag.Scale)) Clicked?.Invoke(drag.Id);      // a click on the corner: it covers much of a small alert
        }

        /// <summary>At its end the wheel scrolls the page again.</summary>
        private void PassWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta > 0 ? _scroll.VerticalOffset > 0 : _scroll.VerticalOffset < _scroll.ScrollableHeight) return;
            e.Handled = true;
            RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = this });
        }
    }
}
