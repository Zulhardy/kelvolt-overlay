using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// A reading's name (the probes), colours, limits and alert, open below its line on the Readings page. Each change goes straight to the overlay, which
    /// is the preview. The limits are the same in every layout, tiles, the bar and the text line each have their own colours, and a probe's name belongs to the layout.
    /// </summary>
    public sealed class ReadingOptions : Border
    {
        private readonly OverlayViewModel _overlay;
        private readonly BoxStyleEditor _editor;
        private readonly Dictionary<BoxLevel, (SwitchBox On, TextBox Number, Button Square, ColourChoice Choice)> _levels = new();
        private readonly StackPanel _lines = new StackPanel();
        private readonly List<SwitchBox> _extras = new List<SwitchBox>();
        private readonly Border? _extrasLine;
        private readonly List<Button> _buttons = new List<Button>();

        public ReadingOptions(OverlayViewModel overlay, string id)
        {
            _overlay = overlay;
            _editor = new BoxStyleEditor(overlay, id);
            Background = FaultViewModel.Frozen("#18222D");
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(12, 0, 12, 0);
            Margin = new Thickness(0, 2, 0, 8);
            Child = _lines;

            if (id is "external1" or "external2")
            {
                NameBox = new TextBox { Width = 170, MaxLength = ComponentCatalog.MaxNameLength, ToolTip = "In this layout" };
                NameBox.SetBinding(TextBox.TextProperty, new Binding(id == "external1" ? nameof(CustomLayoutViewModel.External1Name) : nameof(CustomLayoutViewModel.External2Name))
                { Source = overlay.Custom, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus });
                NameBox.KeyDown += (_, e) => { if (e.Key == Key.Enter) { CommitName(); e.Handled = true; } };
                AutomationProperties.SetName(NameBox, "Name");
                AddLine(Text("Name"), NameBox);
            }
            Colour = new ColourChoice("Colour", () => _editor.Style.Normal, _editor.SetNormalColour);
            AddLine(Text("Colour"), Colour);
            AddLevel(BoxLevel.Warning, "Warning");
            AddLevel(BoxLevel.Critical, "Critical");
            OrderNote = new TextBlock { Foreground = FaultViewModel.Frozen("#F2C200"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 7) };
            _lines.Children.Add(OrderNote);

            AlertTick = new SwitchBox { ToolTip = "Used by alert mode, where the overlay stays hidden until a watched reading needs attention" };
            AlertTick.SetResourceReference(StyleProperty, "Switch");
            AlertTick.Content = InfoTip.Beside(Text("Alert me at the warning number"), AlertTick);
            AutomationProperties.SetName(AlertTick, "Alert me at the warning number");
            AlertTick.Click += (_, __) => _overlay.SetWatched(id, AlertTick.IsChecked == true);
            var alert = new StackPanel();
            alert.Children.Add(AlertTick);
            alert.Children.Add(AlertNote);
            AddLine(alert);

            if (_editor.HasGraph)
            {
                var chips = new WrapPanel();
                void Add(string text, string tip, Action<bool> set)
                {
                    var chip = Chip(text, tip);
                    chip.Click += (_, __) => set(chip.IsChecked == true);
                    _extras.Add(chip);
                    chips.Children.Add(chip);
                }
                Add("Limit lines", "Draw the Warning and Critical numbers as lines on the graph", _editor.SetLimitLines);
                Add("Stats strip", "Now, average, highest, lowest and time over Warning under the graph", _editor.SetStatsStrip);
                Add("Status timeline", "A thin colour band showing Normal, Warning and Critical over the last minute", _editor.SetTimeline);
                _extrasLine = AddLine(Text("On the graph"), chips);
            }

            var row = new WrapPanel();
            void Button(string text, string tip, Action action)
            {
                var b = new Button { Content = text, ToolTip = tip, FontSize = 12, Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 3, 6, 3) };
                b.Click += (_, __) => { Commit(); action(); ShowNumbers(); Colour.ShowTyped(); foreach (var level in _levels.Values) level.Choice.ShowTyped(); };
                _buttons.Add(b);
                row.Children.Add(b);
            }
            Button("Default colours", "Back to this reading's own colours", () => _editor.ApplyPreset(StylePreset.Default));
            Button("Colour-blind safe", "Blue, orange and magenta instead of green, yellow and red", () => _editor.ApplyPreset(StylePreset.ColourBlindSafe));
            Button("One colour", "Every level in the normal colour; the limits stay as they are", () => _editor.ApplyPreset(StylePreset.SingleColour));
            if (_editor.IsTemperature)
                Button("Copy limits to all temperatures", "Gives every other temperature these Warning and Critical levels. Each one keeps its own colour.", _editor.CopyToAllTemperatureBoxes);
            Button("Reset", "This reading's own colours and limits again", _editor.Reset);
            AddLine(row);

            _overlay.StylesChanged += Refresh;
            _overlay.AlertSettingsChanged += Refresh;
            _overlay.Custom.Changed += OnLayout;
            ShowNumbers();
            Refresh();
        }

        public TextBox? NameBox { get; }
        public ColourChoice Colour { get; }
        public SwitchBox AlertTick { get; }
        public TextBlock OrderNote { get; }

        /// <summary>Says that a watched reading has to be on the overlay to alert.</summary>
        public TextBlock AlertNote { get; } = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = FaultViewModel.Frozen("#F2C200"), Visibility = Visibility.Collapsed };
        public IReadOnlyList<SwitchBox> Extras => _extras;
        public IReadOnlyList<Button> Buttons => _buttons;
        public SwitchBox LevelSwitch(BoxLevel level) => _levels[level].On;
        public TextBox LimitBox(BoxLevel level) => _levels[level].Number;
        public Button LevelColour(BoxLevel level) => _levels[level].Square;
        public ColourChoice LevelChoice(BoxLevel level) => _levels[level].Choice;

        /// <summary>No longer on the page.</summary>
        public void Detach()
        {
            _overlay.StylesChanged -= Refresh;
            _overlay.AlertSettingsChanged -= Refresh;
            _overlay.Custom.Changed -= OnLayout;
        }

        /// <summary>Takes a number that was typed; one that cannot be used is put back as it was.</summary>
        public void CommitLimit(BoxLevel level)
        {
            _editor.SetLimit(level, _levels[level].Number.Text);
            _levels[level].Number.Text = _editor.LimitText(level);
        }

        /// <summary>Takes everything still being typed. All of it is read first: taking one shows the others as they were.</summary>
        public void Commit()
        {
            CommitName();
            var numbers = _levels.Select(l => (l.Key, l.Value.Number.Text)).ToArray();
            var colours = _levels.Select(l => (l.Key, l.Value.Choice.Pending)).Append((BoxLevel.Normal, Colour.Pending)).ToArray();
            foreach (var (level, text) in numbers) _editor.SetLimit(level, text);
            foreach (var (level, text) in colours) if (text != null) _editor.SetLevelColour(level, text);
            ShowNumbers();
        }

        public void ShowAlertNote(bool show) => AlertNote.Visibility = show ? Visibility.Visible : Visibility.Collapsed;

        private void CommitName() => NameBox?.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

        private void ShowNumbers()
        {
            foreach (var (level, line) in _levels) line.Number.Text = _editor.LimitText(level);
        }

        private static TextBlock Text(string text) => new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };

        internal static SwitchBox Chip(string text, string? tip = null)
        {
            var chip = new SwitchBox { Content = text, ToolTip = tip };
            chip.SetResourceReference(StyleProperty, "Chip");
            return chip;
        }

        private Border AddLine(FrameworkElement left, FrameworkElement? right = null)
        {
            var line = new Border();
            line.SetResourceReference(StyleProperty, _lines.Children.Count == 0 ? "FirstLine" : "Line");
            if (right == null) line.Child = left;
            else
            {
                var dock = new DockPanel { LastChildFill = false };
                DockPanel.SetDock(right, Dock.Right);
                dock.Children.Add(left);
                dock.Children.Add(right);
                line.Child = dock;
            }
            _lines.Children.Add(line);
            return line;
        }

        /// <summary>One level: a square with its colour, the number it starts at, and its switch. The square opens the colours below the line.</summary>
        private void AddLevel(BoxLevel level, string name)
        {
            var grey = FaultViewModel.Frozen("#8FA3B8");
            var on = new SwitchBox { ToolTip = "Turn this level on or off", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            on.SetResourceReference(StyleProperty, "Switch");
            AutomationProperties.SetName(on, name);
            on.Click += (_, __) => _editor.SetLevelOn(level, on.IsChecked == true);

            var number = new TextBox { Width = 64, MaxLength = 8, ToolTip = "Type a number", VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(number, name + " number");
            number.KeyDown += (_, e) => { if (e.Key == Key.Enter) { CommitLimit(level); e.Handled = true; } };
            number.LostKeyboardFocus += (_, __) => CommitLimit(level);   // also when another window is clicked

            var square = new Button { ToolTip = "Change this level's colour", Margin = new Thickness(0, 0, 8, 0) };
            square.SetResourceReference(StyleProperty, "Swatch");
            AutomationProperties.SetName(square, name + " colour");
            var choice = new ColourChoice(name + " colour", () => level == BoxLevel.Warning ? _editor.Style.Warning.Color : _editor.Style.Critical.Color,
                text => _editor.SetLevelColour(level, text)) { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 7, 0, 0) };
            square.Click += (_, __) =>
            {
                foreach (var other in _levels.Values)
                    other.Choice.Visibility = other.Choice == choice && !choice.IsVisible ? Visibility.Visible : Visibility.Collapsed;
            };
            _levels[level] = (on, number, square, choice);

            var line = new DockPanel { LastChildFill = false };
            void Put(UIElement e, Dock side) { DockPanel.SetDock(e, side); line.Children.Add(e); }
            Put(square, Dock.Left);
            Put(Text(name), Dock.Left);
            Put(on, Dock.Right);
            Put(new TextBlock { Text = _editor.Unit, Width = 34, Margin = new Thickness(6, 0, 0, 0), Foreground = grey, VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
            Put(number, Dock.Right);
            Put(new TextBlock { Text = _editor.HigherIsWorse ? "above" : "below", Margin = new Thickness(0, 0, 8, 0), Foreground = grey, VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
            var stack = new StackPanel();
            stack.Children.Add(line);
            stack.Children.Add(choice);
            AddLine(stack);
        }

        private ReadingView _view;

        /// <summary>The colours follow a switch between tiles, bar and text line. Any other change must leave what is being typed alone.</summary>
        private void OnLayout()
        {
            if (_view != _overlay.View) Refresh(); else ShowExtras();
        }

        /// <summary>Offers only what the tile's design draws, and nothing on the bar, the text line or for a reading that is off.</summary>
        private void ShowExtras()
        {
            if (_extrasLine == null) return;
            var layout = _overlay.Custom;
            var tile = layout.Bar || layout.TextLine ? null : layout.Tiles.FirstOrDefault(t => t.Id == _editor.Id);
            var (lines, others) = tile == null ? (false, false) : BoxArt.ExtrasOf(tile);
            lines &= _editor.Style.Warning.On || _editor.Style.Critical.On;      // nothing to draw without a limit
            static Visibility Seen(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            _extras[0].Visibility = Seen(lines);
            _extras[1].Visibility = _extras[2].Visibility = Seen(others);
            _extrasLine.Visibility = Seen(lines || others);
        }

        private void Refresh()
        {
            _view = _overlay.View;
            var style = _editor.Style;
            bool watched = _overlay.IsWatched(_editor.Id);
            foreach (var (level, line) in _levels)
            {
                var rule = level == BoxLevel.Warning ? style.Warning : style.Critical;
                if (!line.Number.IsKeyboardFocused) line.Number.Text = _editor.LimitText(level);
                line.Number.IsEnabled = rule.On || (level == BoxLevel.Warning && watched);   // an alert uses the Warning number either way
                line.On.IsChecked = rule.On;
                line.Square.Background = FaultViewModel.Frozen(rule.Color);
                line.Choice.Refresh();
            }
            Colour.Refresh();
            AlertTick.IsChecked = watched;
            if (_extras.Count > 0)
            {
                _extras[0].IsChecked = style.LimitLines;
                _extras[1].IsChecked = style.StatsStrip;
                _extras[2].IsChecked = style.Timeline;
                ShowExtras();
            }
            OrderNote.Text = _editor.OrderNote ?? "";
            OrderNote.Visibility = _editor.OrderNote == null ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
