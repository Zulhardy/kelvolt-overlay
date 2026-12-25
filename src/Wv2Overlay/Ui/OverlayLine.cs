using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Wv2Overlay.Ui
{
    /// <summary>One of several overlays in the Layout menu: its number, whether it is on screen, its readings, a wrench that opens its menu, and a switch that hides it.</summary>
    public sealed class OverlayLine : Border
    {
        private readonly TextBlock _state = new TextBlock(), _readings = new TextBlock { FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly int _number;

        public OverlayLine(int number, Style switchStyle, Action<bool> show, Action menu)
        {
            _number = number;
            SetResourceReference(StyleProperty, "Line");
            _readings.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _state, _readings } };
            var mark = new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, Background = FaultViewModel.Frozen("#33445A"),
                Child = new TextBlock { Text = number.ToString(), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            };
            Switch = new SwitchBox { Style = switchStyle, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            Switch.Click += (_, __) => show(Switch.IsChecked == true);
            ToolTipService.SetShowOnDisabled(Switch, true);
            Wrench = new Button { Content = IconArt.Icon(IconArt.Wrench, 14), Width = 28, Padding = new Thickness(0, 5, 0, 5), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), ToolTip = $"Overlay {number} settings" };
            AutomationProperties.SetName(Wrench, $"Overlay {number} settings");
            Wrench.Click += (_, __) => menu();
            DockPanel.SetDock(Wrench, Dock.Right);
            DockPanel.SetDock(mark, Dock.Left);
            DockPanel.SetDock(Switch, Dock.Right);
            Child = new DockPanel { Children = { mark, Switch, Wrench, words } };
        }

        public SwitchBox Switch { get; }
        public Button Wrench { get; }
        public string State => _state.Text;
        public string Readings => _readings.Text;

        /// <param name="canChange">False for the last one on screen.</param>
        /// <param name="own">What it does not take from the global settings.</param>
        public void Show(bool on, bool canChange, string readings, string own = "")
        {
            _state.Text = !on ? "Hidden" : canChange ? "On screen" : "On screen. The last one on screen stays on";
            string words = own.Length > 0 ? $"{own}. {readings}" : readings;      // first, as a long list of readings is cut off
            _readings.Text = words;
            _readings.ToolTip = words;
            Switch.IsChecked = on;
            Switch.IsEnabled = canChange;
            Switch.ToolTip = canChange ? null : "The last one on screen stays on";
            AutomationProperties.SetName(Switch, $"Overlay {_number} on screen");
        }
    }
}
