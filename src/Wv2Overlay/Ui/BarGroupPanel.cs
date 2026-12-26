using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>A reading in a group's options: its number, its name and its switch. While the order is being set, all of it is one button instead.</summary>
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
        public TextBlock Number { get; } = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

        /// <summary>Number 0 is a reading not clicked yet.</summary>
        public void Set(string title, int number, bool on, bool ordering)
        {
            Pick.IsEnabled = ordering;
            Pick.Cursor = ordering ? Cursors.Hand : null;
            Switch.Visibility = ordering ? Visibility.Collapsed : Visibility.Visible;
            Padding = new Thickness(0, 1, ordering ? 0 : 9, 1);
            _name.Text = title;
            _name.SetResourceReference(TextBlock.ForegroundProperty, on ? "Text" : "Secondary");
            Number.Text = number > 0 ? number.ToString() : "";
            Number.Ink(on ? "OnAccent" : "Text");
            if (number > 0) _circle.SetResourceReference(BackgroundProperty, on ? "Accent" : "Edge"); else _circle.Background = null;
            if (number > 0) _circle.BorderBrush = null; else _circle.SetResourceReference(BorderBrushProperty, "ControlEdge");
            Switch.IsChecked = on;
            AutomationProperties.SetName(Pick, number > 0 ? $"{title}, number {number}" : $"{title}, no number yet");
            AutomationProperties.SetName(Switch, "Show " + title);
        }
    }

    /// <summary>The options of one group on the bar: switch readings on and off, set their order by clicking them one after another, and see the group as it will be.</summary>
    public sealed class BarGroupPanel : Border
    {
        private readonly CustomLayoutViewModel _vm;
        private readonly OverlayViewModel _overlay;
        private readonly string _group;
        private readonly List<string> _picked = new();      // clicked since Set order
        private bool _ordering;                             // a click on a reading gives it its number, and the switches are away
        private readonly Border _well;

        public BarGroupPanel(OverlayViewModel overlay, string group)
        {
            _overlay = overlay;
            _vm = overlay.Custom;
            _group = group;
            SetResourceReference(BackgroundProperty, "Hover");
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(12, 10, 12, 10);
            Margin = new Thickness(0, 2, 0, 9);

            Preview = new BarArt { Overlay = overlay, Only = group, IsHitTestVisible = false };
            _well = new Border { Child = Preview, Background = System.Windows.Media.Brushes.Black, CornerRadius = new CornerRadius(7), Padding = new Thickness(5, 3, 5, 3) };
            NothingText.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var stage = new Border
            {
                CornerRadius = new CornerRadius(5), Padding = new Thickness(10), MinHeight = 66, Margin = new Thickness(0, 9, 0, 10),
                Child = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { _well, NothingText } },
            };
            stage.SetResourceReference(BackgroundProperty, "Track");

            var grid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, -6, 0) };
            Cells = BarOrder.Groups.First(g => g.Name == group).Ids.Select(id => new BarGroupCell(id)).ToList();      // they stay put; only their numbers change
            foreach (var cell in Cells)
            {
                cell.Pick.Click += (_, __) => Click(cell.Id);
                cell.Switch.Click += (_, __) => _vm.SetEnabled(cell.Id, cell.Switch.IsChecked == true);
                grid.Children.Add(cell);
            }

            OrderButton.Click += (_, __) => SetOrdering(!_ordering);
            ResetButton.Click += (_, __) => { _vm.OrderReadings(_group, BarOrder.Groups.First(g => g.Name == _group).Ids); Refresh(); };
            AutomationProperties.SetName(ResetButton, $"Reset the order of {group} to default");
            var foot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0), Children = { OrderButton, ResetButton } };

            Child = new StackPanel
            {
                Children =
                {
                    HowText, stage, grid, foot,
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
        public TextBlock HowText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap };
        public Button OrderButton { get; } = new Button { Margin = new Thickness(0, 0, 8, 0) };
        public Button ResetButton { get; } = new ResetButton { Words = "Reset to default" };

        private void OnOverlay(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(OverlayViewModel.Revision)) Preview.InvalidateVisual();
        }

        private void SetOrdering(bool on)
        {
            _ordering = on;
            _picked.Clear();
            Refresh();
        }

        /// <summary>Gives a reading the next number, or takes away the one it has. The last number ends setting the order.</summary>
        private void Click(string id)
        {
            if (!_picked.Remove(id)) _picked.Add(id);
            _vm.OrderReadings(_group, _picked.ToList());
            if (_picked.Count < Cells.Count(c => c.Visibility == Visibility.Visible)) { Refresh(); return; }
            OrderButton.Focus();      // before the reading clicked stops being a button
            SetOrdering(false);
        }

        public void Refresh()
        {
            var order = _vm.BarReadings(_group).ToList();
            if (!order.Take(_picked.Count).SequenceEqual(_picked)) { _picked.Clear(); _ordering = false; }      // Undo, or another layout
            foreach (var cell in Cells) cell.Visibility = _vm.IsElsewhere(cell.Id) ? Visibility.Collapsed : Visibility.Visible;
            foreach (var cell in Cells) cell.Set(_vm.TitleOf(cell.Id), (_ordering ? _picked : order).IndexOf(cell.Id) + 1, _vm.IsEnabled(cell.Id), _ordering);
            HowText.Text = !_ordering ? "Use the switches to show or hide a reading."
                : _picked.Count == 0 ? "Click the reading you want first." : "Now click the next one. Click a number again to take it away.";
            HowText.SetResourceReference(TextBlock.ForegroundProperty, _ordering ? "Accent" : "Text");
            OrderButton.Content = _ordering ? "Finish" : "Set order";
            AutomationProperties.SetName(OrderButton, _ordering ? $"Finish the order of {_group}" : $"Set the order of {_group}");
            ResetButton.Visibility = _ordering ? Visibility.Hidden : Visibility.Visible;
            ResetButton.IsEnabled = !_vm.HasStartingOrder(_group);

            bool shown = _vm.AnyShows(ShowAs.Bar) && _vm.IsGroupOn(_group);
            _well.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
            NothingText.Visibility = shown ? Visibility.Collapsed : Visibility.Visible;
            if (!shown) return;
            const double Zoom = 1.3;
            Preview.Piece = _vm.BarPiece;      // only what is on the bar
            Preview.Height = BarLayout.Height * Zoom;
            Preview.Width = Math.Min(410, Preview.NaturalWidth * Zoom);
            Preview.InvalidateVisual();
        }
    }
}
