using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>A small screen with the alerts of all watched readings on it, each at its warning number.</summary>
    public sealed class AlertPreview : Border
    {
        /// <summary>How wide the small screen is in design units: two Large tiles side by side.</summary>
        private const double ScreenWidth = 2 * ShapeLayout.DesignWidthUnits;
        private readonly Canvas _screen = new Canvas();
        private string _shown = "";

        public AlertPreview()
        {
            Background = FaultViewModel.Frozen("#0A0E13");
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(8);
            Margin = new Thickness(0, 0, 0, 10);
            Child = new Viewbox { Child = _screen, MaxHeight = 170, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(this, "Preview of the alerts");
        }

        /// <summary>The readings on it, in order.</summary>
        public IReadOnlyList<CustomItemViewModel> Shown { get; private set; } = new List<CustomItemViewModel>();

        public void Refresh(OverlayViewModel overlay, IReadOnlyList<string> ids)
        {
            var boxes = ids.Select(id => overlay.AlertBox(id, overlay.Alerts.LookOf(id))).ToList();
            string now = string.Join("\n", boxes.Select(b => $"{AlertSample.Key(overlay, b.Id)} {b.Shown} {b.Design} {b.Swapped} {b.IsText} {b.IsBar} {b.Ink} {b.Box.Size}"));
            if (now == _shown) return;
            _shown = now;
            _screen.Children.Clear();
            var drawn = new List<CustomItemViewModel>();
            foreach (var id in ids)
            {
                var sample = AlertSample.Of(overlay, id);
                var box = overlay.AlertBox(id, overlay.Alerts.LookOf(id), sample);
                drawn.Add(box);
                _screen.Children.Add(AlertSample.Draw(box, sample));
            }
            Shown = drawn;
            var (places, total) = AlertLayout.Arrange(drawn.Select(b => b.Box.Size).ToList(), ScreenWidth, AlertPlace.TopLeft);
            for (int i = 0; i < places.Count; i++)
            {
                Canvas.SetLeft(_screen.Children[i], places[i].X);
                Canvas.SetTop(_screen.Children[i], places[i].Y);
            }
            (_screen.Width, _screen.Height) = (total.Width, total.Height);
        }
    }
}
