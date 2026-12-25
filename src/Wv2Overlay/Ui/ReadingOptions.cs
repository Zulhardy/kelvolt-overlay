using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// A reading's name, colours, limits and alert, open below its line on the Readings page. Each change goes straight to the overlay, which
    /// is the preview. The limits are the same in every layout, tiles, the bar and the text line each have their own colours, and the name belongs to the layout.
    /// </summary>
    public sealed class ReadingOptions : Border
    {
        private readonly OverlayViewModel _overlay;
        private readonly BoxStyleEditor _editor;
        private readonly Dictionary<BoxLevel, (SwitchBox On, TextBox Number, Button Square, ColourChoice Choice, Button Reset)> _levels = new();
        private readonly StackPanel _lines = new StackPanel(), _more = new StackPanel { Visibility = Visibility.Collapsed };
        private readonly bool _inWindow;
        private StackPanel _into;
        private readonly List<SwitchBox> _extras = new List<SwitchBox>();
        private Border? _extrasLine, _firstLevel;
        private readonly List<Button> _buttons = new List<Button>();

        /// <param name="inWindow">True in the reading's own menu, which has the name itself. This is its Alarm tab then, and <see cref="Look"/> goes on another.</param>
        public ReadingOptions(OverlayViewModel overlay, string id, bool inWindow = false)
        {
            _overlay = overlay;
            _inWindow = inWindow;
            _into = _lines;
            _editor = new BoxStyleEditor(overlay, id);
            Background = FaultViewModel.Frozen("#18222D");
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(12, 0, 12, 0);
            Margin = new Thickness(0, 2, 0, 8);
            Child = _lines;

            if (!inWindow) AddLine(NameLine = new ReadingName(overlay.Custom, id));
            Colour = new ColourChoice("Colour", () => _editor.Style.Normal, _editor.SetNormalColour);
            ColourReset = new ResetButton("Reset colours", "Reset to this reading's usual colours, also for Warning and Critical") { Margin = new Thickness(0, 0, 6, 0) };
            ColourReset.Click += (_, __) => { Commit(); _editor.ApplyPreset(StylePreset.Default); ShowColours(); };
            var colours = new DockPanel();      // not a row that grows, so the box for a typed colour still wraps
            colours.Children.Add(ColourReset);
            colours.Children.Add(Colour);
            if (inWindow) _into = Look;
            AddLine(Text("Colour"), colours);
            OrderNote = new TextBlock { Foreground = FaultViewModel.Frozen("#F2C200"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 7) };
            AlertTick = new SwitchBox { ToolTip = "Used by alert mode, where the overlay stays hidden until a watched reading needs attention" };
            AlarmTick = new SwitchBox();
            AlarmTiming = new AlarmTiming(id);
            ResetButton = new ResetButton { Words = "Reset to default", ToolTip = "This reading's colours, limits, tile alarm and alert mode choice as they came with the app. Its name, size and opacity stay.", Margin = new Thickness(0, 3, 6, 3) };
            ResetButton.Click += (_, __) => ResetAll();
            if (inWindow)
            {
                AddExtras();
                _into = _lines;
                AddAlarm();
                AddLevels();
                AddLine(MoreButton = FoldButton());
                _lines.Children.Add(_more);
                _into = _more;
                AddWatch();
                AddPresets();
                _into = _lines;
            }
            else
            {
                AddLevels();
                AddWatch();
                AddAlarm();
                AddExtras();
                AddPresets();
                var reset = new WrapPanel();
                reset.Children.Add(ResetButton);
                AddLine(reset);
            }

            void AddLevels()
            {
                AddLevel(BoxLevel.Warning, "Warning");
                AddLevel(BoxLevel.Critical, "Critical");
                _into.Children.Add(OrderNote);
            }

            void AddWatch()
            {
                AlertTick.SetResourceReference(StyleProperty, "Switch");
                AlertTick.Content = InfoTip.Beside(Text("Watch in alert mode"), AlertTick);
                AutomationProperties.SetName(AlertTick, "Watch in alert mode");
                AlertTick.Click += (_, __) => _overlay.SetWatched(id, AlertTick.IsChecked == true);
                var alert = new StackPanel();
                alert.Children.Add(AlertTick);
                alert.Children.Add(AlertNote);
                AddLine(alert);
            }

            void AddAlarm()
            {
                AlarmTick.SetResourceReference(StyleProperty, "Switch");
                var alarmWords = new StackPanel();
                alarmWords.Children.Add(Text("Tile alarm"));
                alarmWords.Children.Add(AlarmNote);
                AlarmTick.Content = alarmWords;
                AutomationProperties.SetName(AlarmTick, "Tile alarm");
                AlarmTick.Click += (_, __) => _overlay.Alerts = _overlay.Alerts.WithAlarm(id, _overlay.Alerts.AlarmOf(id) with { On = AlarmTick.IsChecked == true });
                AddLine(AlarmTick);
                AlarmTiming.Attach(overlay);
                _into.Children.Add(AlarmTiming);
            }

            void AddExtras()
            {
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
            }

            void AddPresets()
            {
                void Button(Panel into, string text, string tip, Action action)
                {
                    var b = new Button { Content = text, ToolTip = tip, FontSize = 12, Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 3, 6, 3) };
                    b.Click += (_, __) => { Commit(); action(); ShowNumbers(); ShowColours(); };
                    _buttons.Add(b);
                    into.Children.Add(b);
                }
                var row = new WrapPanel();
                Button(row, "Colour-blind safe", "Blue, orange and magenta instead of green, yellow and red", () => _editor.ApplyPreset(StylePreset.ColourBlindSafe));
                Button(row, "One colour", "Every level in the normal colour; the limits stay as they are", () => _editor.ApplyPreset(StylePreset.SingleColour));
                if (_editor.IsTemperature)
                    Button(row, "Copy limits to all temperatures", "Gives every other temperature these Warning and Critical levels. Each one keeps its own colour.", _editor.CopyToAllTemperatureBoxes);
                AddLine(row);
            }

            _overlay.StylesChanged += Refresh;
            _overlay.AlertSettingsChanged += Refresh;
            _overlay.Custom.Changed += OnLayout;
            ShowNumbers();
            Refresh();
        }

        public ReadingName? NameLine { get; }

        /// <summary>In the reading's own menu: its colour and what is drawn on its graph.</summary>
        public StackPanel Look { get; } = new StackPanel();

        /// <summary>In the reading's own menu: opens what is used less, to keep it short.</summary>
        public Button? MoreButton { get; }
        public TextBlock MoreSummary { get; } = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap };
        private readonly OpenMark _moreArrow = new OpenMark();

        /// <summary>Closes everything that folds open.</summary>
        public void Fold()
        {
            OpenMore(false);
            AlarmTiming.Open(false);
            foreach (var level in _levels.Values) level.Choice.Visibility = Visibility.Collapsed;
        }

        private void OpenMore(bool open)
        {
            _more.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            _moreArrow.IsOpen = open;
        }

        /// <summary>Colours, limits, tile alarm and the alert mode choice as they came with the app.</summary>
        public void ResetAll()
        {
            Commit();
            _editor.Reset();
            ShowNumbers();
            ShowColours();
        }

        public ColourChoice Colour { get; }
        public Button ColourReset { get; }
        public SwitchBox AlertTick { get; }
        public TextBlock OrderNote { get; }
        public Button ResetButton { get; }

        /// <summary>The tile pulses past its limits while alert mode is off.</summary>
        public SwitchBox AlarmTick { get; }
        public AlarmTiming AlarmTiming { get; }

        /// <summary>What the tile alarm does, or why it does nothing now.</summary>
        public TextBlock AlarmNote { get; } = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap };

        /// <summary>Says that a watched reading has to be on the overlay to alert.</summary>
        public TextBlock AlertNote { get; } = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = FaultViewModel.Frozen("#F2C200"), Visibility = Visibility.Collapsed };
        public IReadOnlyList<SwitchBox> Extras => _extras;
        public IReadOnlyList<Button> Buttons => _buttons;
        public SwitchBox LevelSwitch(BoxLevel level) => _levels[level].On;
        public TextBox LimitBox(BoxLevel level) => _levels[level].Number;
        public Button LimitReset(BoxLevel level) => _levels[level].Reset;
        public Button LevelColour(BoxLevel level) => _levels[level].Square;
        public ColourChoice LevelChoice(BoxLevel level) => _levels[level].Choice;

        /// <summary>No longer on the page.</summary>
        public void Detach()
        {
            _overlay.StylesChanged -= Refresh;
            _overlay.AlertSettingsChanged -= Refresh;
            _overlay.Custom.Changed -= OnLayout;
            NameLine?.Detach();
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
            NameLine?.Commit();
            var numbers = _levels.Select(l => (l.Key, l.Value.Number.Text)).ToArray();
            var colours = _levels.Select(l => (l.Key, l.Value.Choice.Pending)).Append((BoxLevel.Normal, Colour.Pending)).ToArray();
            foreach (var (level, text) in numbers) _editor.SetLimit(level, text);
            foreach (var (level, text) in colours) if (text != null) _editor.SetLevelColour(level, text);
            ShowNumbers();
        }

        public void ShowAlertNote(bool show) => AlertNote.Visibility = show ? Visibility.Visible : Visibility.Collapsed;

        private void ShowNumbers()
        {
            foreach (var (level, line) in _levels) line.Number.Text = _editor.LimitText(level);
        }

        private Button FoldButton()
        {
            MoreSummary.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var words = new StackPanel();
            words.Children.Add(new TextBlock { Text = "More" });
            words.Children.Add(MoreSummary);
            var line = new DockPanel();
            line.Children.Add(_moreArrow);
            line.Children.Add(words);
            var button = new Button { Content = line, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            button.SetResourceReference(StyleProperty, "OpenLine");
            button.Click += (_, __) => OpenMore(_more.Visibility != Visibility.Visible);
            return button;
        }

        private void SumUpMore(bool watched)
        {
            if (MoreButton == null) return;
            MoreSummary.Text = (watched ? "Watched in alert mode" : "Alert mode") + ", colour sets" + (_editor.IsTemperature ? ", copy limits" : "");
            AutomationProperties.SetName(MoreButton, "More: " + MoreSummary.Text);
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
            line.SetResourceReference(StyleProperty, _into == _lines && _lines.Children.Count == 0 ? "FirstLine" : "Line");
            if (right == null) line.Child = left;
            else
            {
                var dock = new DockPanel { LastChildFill = false };
                DockPanel.SetDock(right, Dock.Right);
                dock.Children.Add(left);
                dock.Children.Add(right);
                line.Child = dock;
            }
            _into.Children.Add(line);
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
            var reset = new ResetButton($"Reset {name} number", $"Reset to this reading's usual {name} number") { Margin = new Thickness(0, 0, 6, 0) };
            reset.Click += (_, __) =>
            {
                bool focused = reset.IsKeyboardFocused;
                Commit();
                _editor.ResetLimit(level);
                number.Text = _editor.LimitText(level);
                if (focused) number.Focus();      // the button is switched off now
            };
            _levels[level] = (on, number, square, choice, reset);

            var line = new DockPanel { LastChildFill = false };
            void Put(UIElement e, Dock side) { DockPanel.SetDock(e, side); line.Children.Add(e); }
            Put(square, Dock.Left);
            Put(Text(name), Dock.Left);
            Put(on, Dock.Right);
            Put(reset, Dock.Right);
            Put(new TextBlock { Text = _editor.Unit, Width = 34, Margin = new Thickness(6, 0, 0, 0), Foreground = grey, VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
            Put(number, Dock.Right);
            Put(new TextBlock { Text = _editor.HigherIsWorse ? "above" : "below", Margin = new Thickness(0, 0, 8, 0), Foreground = grey, VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
            var stack = new StackPanel();
            stack.Children.Add(line);
            stack.Children.Add(choice);
            var added = AddLine(stack);
            _firstLevel ??= added;
        }

        private ReadingView _view;

        /// <summary>The colours follow a switch between tiles, bar and text line. Any other change must leave what is being typed alone.</summary>
        private void OnLayout()
        {
            if (_view != _overlay.ViewOf(_editor.Id)) Refresh(); else { ShowExtras(); ShowAlarm(); }
        }

        /// <summary>The switch, and its times only while they do something. The bar and the text line have no tiles to pulse.</summary>
        private void ShowAlarm()
        {
            var alerts = _overlay.Alerts;
            bool tiles = _overlay.ViewOf(_editor.Id) == ReadingView.Tiles, on = alerts.AlarmOn(_editor.Id), limit = _overlay.HasLimit(_editor.Id);
            AlarmTick.IsChecked = on;
            AlarmNote.Text = alerts.On ? "Not used while alert mode is on" : on && !limit ? "Switch on Warning or Critical to use it" : "Pulses while it is past its limits";
            if (!alerts.On && on && !limit) AlarmNote.Foreground = FaultViewModel.Frozen("#F2C200"); else AlarmNote.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            if (_inWindow) _firstLevel!.SetResourceReference(StyleProperty, tiles ? "Line" : "FirstLine");      // it is at the top then
            ((Border)AlarmTick.Parent).Visibility = tiles ? Visibility.Visible : Visibility.Collapsed;
            AlarmTiming.Visibility = tiles && on && limit && !alerts.On ? Visibility.Visible : Visibility.Collapsed;
            AlarmTiming.Refresh();
        }

        /// <summary>Offers only what the tile's design draws, and nothing on the bar, the text line or for a reading that is off.</summary>
        private void ShowExtras()
        {
            if (_extrasLine == null) return;
            var layout = _overlay.Custom;
            var tile = layout.FormatOf(_editor.Id).ShowAs != ShowAs.Tiles ? null : layout.Tiles.FirstOrDefault(t => t.Id == _editor.Id);
            var (lines, others) = tile == null ? (false, false) : BoxArt.ExtrasOf(tile);
            lines &= _editor.Style.Warning.On || _editor.Style.Critical.On;      // nothing to draw without a limit
            static Visibility Seen(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            _extras[0].Visibility = Seen(lines);
            _extras[1].Visibility = _extras[2].Visibility = Seen(others);
            _extrasLine.Visibility = Seen(lines || others);
        }

        private void ShowColours()
        {
            Colour.ShowTyped();
            foreach (var level in _levels.Values) level.Choice.ShowTyped();
        }

        private void Refresh()
        {
            _view = _overlay.ViewOf(_editor.Id);
            var style = _editor.Style;
            bool watched = _overlay.IsWatched(_editor.Id);
            ColourReset.IsEnabled = !_editor.ColoursAreDefault;
            foreach (var (level, line) in _levels)
            {
                var rule = level == BoxLevel.Warning ? style.Warning : style.Critical;
                if (!line.Number.IsKeyboardFocused) line.Number.Text = _editor.LimitText(level);
                line.Number.IsEnabled = rule.On || (level == BoxLevel.Warning && watched);   // an alert uses the Warning number either way
                line.On.IsChecked = rule.On;
                line.Reset.IsEnabled = !_editor.LimitIsDefault(level);
                line.Square.Background = FaultViewModel.Frozen(rule.Color);
                line.Choice.Refresh();
            }
            Colour.Refresh();
            AlertTick.IsChecked = watched;
            ShowAlarm();
            if (_extras.Count > 0)
            {
                _extras[0].IsChecked = style.LimitLines;
                _extras[1].IsChecked = style.StatsStrip;
                _extras[2].IsChecked = style.Timeline;
                ShowExtras();
            }
            SumUpMore(watched);
            OrderNote.Text = _editor.OrderNote ?? "";
            OrderNote.Visibility = _editor.OrderNote == null ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
