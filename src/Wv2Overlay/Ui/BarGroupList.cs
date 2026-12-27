using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>One group on the Layout page: a grip to drag it by, its colour, what it shows, its options and its switch.</summary>
    public sealed class BarGroupRow : StackPanel
    {
        private readonly CustomLayoutViewModel _vm;
        private readonly OverlayViewModel _overlay;
        private readonly TextBlock _name;
        private readonly Border _divider = new Border { Height = 1 };
        private readonly Border _frame = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Margin = new Thickness(-7, 0, -7, 0), Padding = new Thickness(6, 5, 6, 5), MinHeight = 40, Cursor = Cursors.SizeNS };

        public BarGroupRow(OverlayViewModel overlay, string group)
        {
            _overlay = overlay;
            _vm = overlay.Custom;
            Group = group;
            _divider.SetResourceReference(Border.BackgroundProperty, "Edge");

            var dots = new System.Windows.Shapes.Path { Data = Dots, Width = 8, Height = 13, VerticalAlignment = VerticalAlignment.Center };
            dots.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Secondary");
            Grip = new Button { Content = dots, Padding = new Thickness(0), Width = 18, Margin = new Thickness(0, 0, 6, 0), Cursor = Cursors.SizeNS, ToolTip = "Drag to move this group, or press the up and down arrow keys" };
            Grip.SetResourceReference(StyleProperty, "OpenLine");
            AutomationProperties.SetName(Grip, "Move " + group);
            AutomationProperties.SetHelpText(Grip, "Press the up and down arrow keys");

            _name = new TextBlock { Text = group, Width = 52, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            Square = new Button { ToolTip = "Change this group's colour, on the bar and in the text line", Margin = new Thickness(0, 0, 8, 0) };
            Square.SetResourceReference(StyleProperty, "Swatch");
            AutomationProperties.SetName(Square, group + " colour");
            Colour = new ColourChoice(group + " colour", () => _overlay.GroupColourOf(group), text => { _overlay.SetGroupColour(group, text); Refresh(); });
            DefaultColour = new ResetButton($"Reset the colour of {group}", "Reset to the colour this group started with") { Margin = new Thickness(4, 0, 0, 0) };
            DefaultColour.Click += (_, __) => { _overlay.SetGroupColour(group, BarModel.DefaultColourOf(group)); Refresh(); Colour.ShowTyped(); };
            Colour.Children.Add(DefaultColour);
            Colour.Margin = new Thickness(24, 0, 0, 8);
            Colour.Visibility = Visibility.Collapsed;
            Change = new Button { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 12, 0), Cursor = Cursors.Arrow };
            Switch = new SwitchBox { VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Arrow };
            Switch.SetResourceReference(StyleProperty, "Switch");
            Switch.Click += (_, __) => _vm.SetGroupOn(group, Switch.IsChecked == true);
            AutomationProperties.SetName(Switch, $"Show {group} on the bar");

            var line = new DockPanel { Background = Brushes.Transparent };
            DockPanel.SetDock(Switch, Dock.Right); DockPanel.SetDock(Change, Dock.Right);
            foreach (UIElement part in new UIElement[] { Switch, Change, Grip, Square, _name, ReadingsText }) line.Children.Add(part);
            _frame.Child = line;
            Children.Add(_divider);
            Children.Add(_frame);
            Children.Add(Colour);
            Refresh();
        }

        private static readonly Geometry Dots = MakeDots();

        private static Geometry MakeDots()
        {
            var dots = new GeometryGroup();
            for (int i = 0; i < 6; i++) dots.Children.Add(new EllipseGeometry(new Point(1.3 + i % 2 * 5.2, 1.5 + i / 2 * 5), 1.3, 1.3));
            dots.Freeze();
            return dots;
        }

        public string Group { get; }
        public Button Grip { get; }
        /// <summary>The group's colour; opens the colours below the line.</summary>
        public Button Square { get; }
        public ColourChoice Colour { get; }
        public Button DefaultColour { get; }
        public Button Change { get; }
        public SwitchBox Switch { get; }
        public TextBlock ReadingsText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

        /// <summary>The options below the line; null while they are closed.</summary>
        public BarGroupPanel? Panel { get; private set; }

        /// <summary>True for a press that takes hold of the line, and not one of the things on it.</summary>
        public bool Holds(DependencyObject pressed) => _frame.IsAncestorOf(pressed) && !Within(Square, pressed) && !Within(Change, pressed) && !Within(Switch, pressed);

        private static bool Within(Visual part, DependencyObject pressed) => part == pressed || part.IsAncestorOf(pressed);

        public void ShowColours(bool open)
        {
            if (!open) Colour.Commit();
            Colour.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        }

        public void Show(bool open)
        {
            if (open == (Panel != null)) return;
            if (open) Children.Add(Panel = new BarGroupPanel(_overlay, Group));
            else { Children.Remove(Panel); Panel = null; }
            Refresh();
        }

        public void Mark(bool first, bool held)
        {
            _divider.Visibility = first ? Visibility.Hidden : Visibility.Visible;
            if (held) _frame.SetResourceReference(Border.BorderBrushProperty, "Accent"); else _frame.BorderBrush = Brushes.Transparent;
            if (held) _frame.SetResourceReference(Border.BackgroundProperty, "Hover"); else _frame.Background = Brushes.Transparent;
        }

        public void Refresh()
        {
            Visibility = _vm.IsGroupElsewhere(Group) ? Visibility.Collapsed : Visibility.Visible;
            bool on = _vm.IsGroupOn(Group);
            ReadingsText.Text = string.Join(", ", _vm.GroupList(Group).Select(_vm.TitleOf));
            ReadingsText.SetResourceReference(TextBlock.ForegroundProperty, on ? "Text" : "Secondary");
            Square.Background = FaultViewModel.Frozen(_overlay.GroupColourOf(Group));
            _name.Opacity = Square.Opacity = on ? 1 : 0.5;
            Colour.Refresh();
            Switch.IsChecked = on;
            Change.Content = Panel == null ? "Change" : "Close";
            AutomationProperties.SetName(Change, $"{Change.Content} {Group}");
            Panel?.Refresh();
        }
    }

    /// <summary>The bar's groups from top to bottom as they are from left to right. A drag moves the group on the overlay straight away.</summary>
    public sealed class BarGroupList : StackPanel
    {
        private CustomLayoutViewModel? _vm;
        private string? _held;
        private IReadOnlyList<string> _before = Array.Empty<string>();      // the order to go back to when a drag is cut short
        private (string Group, Point At)? _pressed;

        public void Attach(OverlayViewModel overlay)
        {
            _vm = overlay.Custom;
            Background = Brushes.Transparent;      // also catches the pointer between the lines
            foreach (var group in _vm.BarGroups)
            {
                var row = new BarGroupRow(overlay, group);
                row.Change.Click += (_, __) => OpenGroup(Open == group ? null : group);
                row.Square.Click += (_, __) => OpenColours(row.Colour.Visibility == Visibility.Visible ? null : group);
                row.Grip.PreviewKeyDown += (_, e) =>
                {
                    if (e.Key is not (Key.Up or Key.Down)) return;
                    e.Handled = true;
                    Step(group, e.Key == Key.Up ? -1 : 1);
                };
                Children.Add(row);
            }
            IsVisibleChanged += (_, __) => Mark();
            Refresh();
        }

        public IReadOnlyList<BarGroupRow> Rows => Children.Cast<BarGroupRow>().ToList();
        private IReadOnlyList<BarGroupRow> Seen => Rows.Where(r => r.Visibility == Visibility.Visible).ToList();      // a group in another overlay has no line
        public BarGroupRow Row(string group) => Rows.First(r => r.Group == group);

        /// <summary>The group whose options are open; null for none.</summary>
        public string? Open => Rows.FirstOrDefault(r => r.Panel != null)?.Group;

        private void OpenColours(string? group)
        {
            foreach (var row in Rows) row.ShowColours(row.Group == group);
            if (group == null) return;
            UpdateLayout();
            Row(group).BringIntoView();
        }

        /// <summary>Takes a colour that is still being typed.</summary>
        public void Commit() { foreach (var row in Rows) row.Colour.Commit(); }

        private void OpenGroup(string? group)
        {
            foreach (var row in Rows) row.Show(row.Group == group);
            Mark();
            if (group == null) return;
            UpdateLayout();
            Row(group).BringIntoView();
        }

        public void Refresh()
        {
            if (_vm == null) return;
            var groups = _vm.BarGroups;
            for (int i = 0; i < groups.Count; i++)
            {
                var row = Row(groups[i]);
                if (Children.IndexOf(row) == i) continue;
                Children.Remove(row);
                Children.Insert(i, row);
            }
            foreach (var row in Rows) row.Refresh();
            Mark();
        }

        /// <summary>Outlines the group held, or the one with its options open, here and on the overlay.</summary>
        private void Mark()
        {
            foreach (var row in Rows) row.Mark(first: row == Seen.FirstOrDefault(), held: row.Group == _held);
            _vm!.MarkedGroup = IsVisible ? _held ?? Open : null;
        }

        private void Step(string group, int by)
        {
            var groups = Seen.Select(r => r.Group).ToList();
            var others = groups.Where(g => g != group).ToList();
            int at = groups.IndexOf(group) + by;
            if (at < 0 || at > others.Count) return;
            _vm!.PlaceGroup(group, others, at);
            Row(group).Grip.Focus();                // moving the line in the list takes the focus away
            Row(group).BringIntoView();
        }

        // ---- Dragging -----------------------------------------------------------------------------------

        /// <summary>The group a press at this part takes hold of; null for a button, a switch or the options.</summary>
        public string? HeldBy(DependencyObject pressed) => Rows.FirstOrDefault(r => r.Holds(pressed))?.Group;

        public void Grab(string group)
        {
            _before = _vm!.AllOnBar;
            OpenGroup(null);
            OpenColours(null);
            _held = group;
            Mark();
        }

        /// <summary>The pointer is at this height in the list.</summary>
        public void DragTo(double y)
        {
            if (_held == null) return;
            var others = Seen.Where(r => r.Group != _held).ToList();
            int at = others.Count(r => r.TranslatePoint(new Point(0, r.ActualHeight / 2), this).Y < y);
            _vm!.PlaceGroup(_held, others.Select(r => r.Group).ToList(), at);
            Row(_held).BringIntoView();
        }

        public void Drop()
        {
            if (_held == null) return;
            _held = null;
            Mark();
        }

        /// <summary>A drag cut short changes nothing.</summary>
        public void Cancel()
        {
            if (_held == null) return;
            _held = null;
            _vm!.SetBarOrder(_before);
            Mark();
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            _pressed = e.OriginalSource is Visual pressed && HeldBy(pressed) is { } group ? (group, e.GetPosition(this)) : null;
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (e.LeftButton != MouseButtonState.Pressed) { _pressed = null; return; }
            var at = e.GetPosition(this);
            if (_held == null)
            {
                if (_pressed is not { } start || (at - start.At).Length < 4) return;
                Grab(start.Group);
                if (!CaptureMouse()) { Cancel(); return; }
            }
            DragTo(e.GetPosition(this).Y);
        }

        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonUp(e);
            _pressed = null;
            if (_held == null) return;
            Drop();
            ReleaseMouseCapture();
            e.Handled = true;
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (!IsMouseCaptured) Cancel();      // the grip losing it to this list is not the end of the drag
        }
    }
}
