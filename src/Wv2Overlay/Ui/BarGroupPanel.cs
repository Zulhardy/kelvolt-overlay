using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>A reading in a group's options: its number and name, clicked to set the order, and its switch.</summary>
    public sealed class BarGroupCell : Border
    {
        private readonly Border _circle = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Margin = new Thickness(5, 0, 8, 0) };
        private readonly TextBlock _name = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };

        public BarGroupCell(string id)
        {
            Id = id;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(5);
            Margin = new Thickness(0, 0, 6, 6);
            Padding = new Thickness(0, 1, 9, 1);
            SetResourceReference(BorderBrushProperty, "Edge");
            _circle.Child = Number;
            var label = new DockPanel();
            label.Children.Add(_circle);
            label.Children.Add(_name);
            Pick = new Button { Content = label, HorizontalContentAlignment = HorizontalAlignment.Left };
            Pick.SetResourceReference(StyleProperty, "OpenLine");
            Switch = new SwitchBox { VerticalAlignment = VerticalAlignment.Center };
            Switch.SetResourceReference(StyleProperty, "Switch");
            var line = new DockPanel();
            DockPanel.SetDock(Switch, Dock.Right);
            line.Children.Add(Switch);
            line.Children.Add(Pick);
            Child = line;
        }

        public string Id { get; }
        public Button Pick { get; }
        public SwitchBox Switch { get; }
        public TextBlock Number { get; } = new TextBlock { FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

        /// <summary>Number 0 is a reading not clicked yet.</summary>
        public void Set(string title, int number, bool on)
        {
            _name.Text = title;
            _name.SetResourceReference(TextBlock.ForegroundProperty, on ? "Text" : "Secondary");
            Number.Text = number > 0 ? number.ToString() : "";
            Number.Foreground = FaultViewModel.Frozen(on ? "#06121A" : "#DFE7EF");
            if (number > 0) _circle.SetResourceReference(BackgroundProperty, on ? "Accent" : "Edge"); else _circle.Background = null;
            _circle.BorderBrush = number > 0 ? null : FaultViewModel.Frozen("#5A6D81");
            Switch.IsChecked = on;
            AutomationProperties.SetName(Pick, number > 0 ? $"{title}, number {number}" : $"{title}, no number yet");
            AutomationProperties.SetName(Switch, "Show " + title);
        }
    }

    /// <summary>The options of one group on the bar: click the names in the order wanted, switch readings on and off, and see the group as it will be.</summary>
    public sealed class BarGroupPanel : Border
    {
        private readonly CustomLayoutViewModel _vm;
        private readonly OverlayViewModel _overlay;
        private readonly string _group;
        private readonly List<string> _picked = new();      // clicked since the order was last started
        private readonly TextBlock _hint = new TextBlock { FontSize = 11, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        private readonly Border _well;

        public BarGroupPanel(OverlayViewModel overlay, string group)
        {
            _overlay = overlay;
            _vm = overlay.Custom;
            _group = group;
            Background = FaultViewModel.Frozen("#18222D");
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(12, 10, 12, 10);
            Margin = new Thickness(0, 2, 0, 9);

            Preview = new BarArt { Overlay = overlay, Only = group, IsHitTestVisible = false };
            _well = new Border { Child = Preview, Background = System.Windows.Media.Brushes.Black, CornerRadius = new CornerRadius(7), Padding = new Thickness(5, 3, 5, 3) };
            NothingText.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var stage = new Border
            {
                Background = FaultViewModel.Frozen("#2B3C4D"), CornerRadius = new CornerRadius(5), Padding = new Thickness(10), MinHeight = 66, Margin = new Thickness(0, 9, 0, 10),
                Child = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { _well, NothingText } },
            };

            var grid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, -6, 0) };
            Cells = BarOrder.Groups.First(g => g.Name == group).Ids.Select(id => new BarGroupCell(id)).ToList();      // they stay put; only their numbers change
            foreach (var cell in Cells)
            {
                cell.Pick.Click += (_, __) => Click(cell.Id);
                cell.Switch.Click += (_, __) => _vm.SetEnabled(cell.Id, cell.Switch.IsChecked == true);
                grid.Children.Add(cell);
            }

            _hint.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            ResetButton.Click += (_, __) => { _picked.Clear(); _vm.OrderReadings(_group, BarOrder.Groups.First(g => g.Name == _group).Ids); Refresh(); };
            AutomationProperties.SetName(ResetButton, $"Reset the order of {group} to default");
            var foot = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
            DockPanel.SetDock(ResetButton, Dock.Right);
            foot.Children.Add(ResetButton);
            foot.Children.Add(_hint);

            Child = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = "Click the names in the order you want them. Use the switches to show or hide a reading.", TextWrapping = TextWrapping.Wrap },
                    stage, grid, foot,
                },
            };
            _overlay.PropertyChanged += OnOverlay;
            Unloaded += (_, __) => _overlay.PropertyChanged -= OnOverlay;
            Loaded += (_, __) => { _overlay.PropertyChanged -= OnOverlay; _overlay.PropertyChanged += OnOverlay; };
            Refresh();
        }

        public BarArt Preview { get; }
        public IReadOnlyList<BarGroupCell> Cells { get; }
        public BarGroupCell Cell(string id) => Cells.First(c => c.Id == id);
        public TextBlock NothingText { get; } = new TextBlock { Text = "Nothing shown", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        public Button ResetButton { get; } = new Button { Content = "Reset to default" };

        private void OnOverlay(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(OverlayViewModel.Revision)) Preview.InvalidateVisual();
        }

        /// <summary>The first click starts a new order; one more on a numbered reading takes its number away.</summary>
        private void Click(string id)
        {
            if (_picked.Count == Cells.Count) _picked.Clear();
            if (!_picked.Remove(id)) _picked.Add(id);
            _vm.OrderReadings(_group, _picked.ToList());
            Refresh();
        }

        public void Refresh()
        {
            var order = _vm.BarReadings(_group).ToList();
            if (!order.Take(_picked.Count).SequenceEqual(_picked)) _picked.Clear();      // Undo, or another layout
            bool all = _picked.Count == 0 || _picked.Count == Cells.Count;
            foreach (var cell in Cells) cell.Set(_vm.TitleOf(cell.Id), (all ? order : _picked).IndexOf(cell.Id) + 1, _vm.IsEnabled(cell.Id));
            _hint.Text = _picked.Count == 0 ? "The first click starts a new order." : all ? "All in order. Click again to start over." : "The ones you do not click stay after these.";
            ResetButton.Visibility = _vm.HasStartingOrder(_group) ? Visibility.Hidden : Visibility.Visible;

            bool shown = _vm.Bar && _vm.IsGroupOn(_group);
            _well.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            NothingText.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
            if (!shown) return;
            const double Zoom = 1.3;
            Preview.Height = BarLayout.Height * Zoom;
            Preview.Width = Math.Min(410, Preview.NaturalWidth * Zoom);
            Preview.InvalidateVisual();
        }
    }
}
