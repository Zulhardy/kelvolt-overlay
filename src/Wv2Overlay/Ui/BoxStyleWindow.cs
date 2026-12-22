using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// "Colours and limits" for one box. Built in code so every control can be found by the tests. Each change goes straight to the
    /// overlay behind it, which is the preview; there is no Save or Cancel.
    /// </summary>
    public sealed class BoxStyleWindow : Window
    {
        private readonly OverlayViewModel _overlay;
        private readonly BoxStyleEditor _editor;
        private readonly Dictionary<BoxLevel, TextBox> _limits = new Dictionary<BoxLevel, TextBox>();
        private readonly Dictionary<BoxLevel, CheckBox> _switches = new Dictionary<BoxLevel, CheckBox>();
        private readonly Dictionary<BoxLevel, TextBox> _hexes = new Dictionary<BoxLevel, TextBox>();
        private readonly List<Action> _refreshers = new List<Action>();
        private readonly TextBlock _orderNote = new TextBlock { Foreground = Frozen("#F2C200"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
        private readonly Dictionary<string, CheckBox> _extras = new Dictionary<string, CheckBox>();
        private bool _syncing;

        /// <summary>The collapsed "Graph extras" section; null for the pin block, which has no graph.</summary>
        public Expander? ExtrasExpander { get; private set; }

        /// <summary>The collapsed "Several readings" section; null for the pin block.</summary>
        public Expander? ReadingsExpander { get; private set; }

        private readonly Dictionary<string, CheckBox> _readingTicks = new Dictionary<string, CheckBox>();

        public CheckBox ReadingTick(string id) => _readingTicks[id];

        public BoxStyleWindow(OverlayViewModel overlay, string id)
        {
            _overlay = overlay;
            _editor = new BoxStyleEditor(overlay, id);
            Title = "Colours and limits \u2013 " + _editor.Title;
            Width = 360; SizeToContent = SizeToContent.Height; MaxHeight = 720;
            Topmost = true; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Background = Frozen("#161F29"); Foreground = Frozen("#DFE7EF");
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Wv2Overlay;component/Ui/DarkTheme.xaml", UriKind.Relative) });

            var root = new StackPanel { Margin = new Thickness(14, 12, 14, 12) };
            root.Children.Add(new TextBlock { Text = _editor.Title, FontSize = 15, FontWeight = FontWeights.SemiBold });
            root.Children.Add(new TextBlock
            {
                Text = "The overlay changes as you do. Choose a colour for each level, and the number where a level starts.",
                Foreground = Frozen("#8FA3B8"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 8),
            });

            root.Children.Add(PresetRow());
            root.Children.Add(LevelCard(BoxLevel.Normal));
            root.Children.Add(LevelCard(BoxLevel.Warning));
            root.Children.Add(LevelCard(BoxLevel.Critical));
            root.Children.Add(_orderNote);
            if (_editor.HasGraph) { root.Children.Add(ExtrasSection()); root.Children.Add(ReadingsSection()); }

            if (_editor.IsTemperature)
            {
                var copy = new Button { Content = "Use these limits on all temperature boxes", Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
                copy.ToolTip = "Copies the Warning and Critical levels to every other temperature box. Each box keeps its own colour.";
                copy.Click += (_, __) => _editor.CopyToAllTemperatureBoxes();
                root.Children.Add(copy);
            }

            var footer = new DockPanel { Margin = new Thickness(0, 10, 0, 0), LastChildFill = false };
            var close = new Button { Content = "Close", Style = (Style)FindResource("PrimaryButton") };
            close.Click += (_, __) => Close();
            DockPanel.SetDock(close, Dock.Right);
            var reset = new Button { Content = "Reset to default" };
            reset.Click += (_, __) => _editor.Reset();
            footer.Children.Add(close);
            footer.Children.Add(reset);
            root.Children.Add(footer);
            Content = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };   // the readings list can outgrow the window

            _overlay.StylesChanged += Refresh;
            Closed += (_, __) => _overlay.StylesChanged -= Refresh;
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
            Refresh();
        }

        public TextBox LimitBox(BoxLevel level) => _limits[level];

        /// <summary>"Show the overlay when this reaches Warning", the box's alert mode switch.</summary>
        public CheckBox AlertTick { get; private set; } = null!;

        /// <summary>Takes what was typed in a limit box; a number that cannot be used is put back as it was.</summary>
        public void CommitLimit(BoxLevel level)
        {
            _editor.SetLimit(level, _limits[level].Text);
            Refresh();
        }

        private static Brush Frozen(string hex) => FaultViewModel.Frozen(hex);

        /// <summary>Tick boxes for what a Large box's graph adds. Collapsed, so a new user does not meet them unless they open it.</summary>
        private UIElement ExtrasSection()
        {
            var stack = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            stack.Children.Add(new TextBlock { Text = "Shown on Large boxes.", Foreground = Frozen("#8FA3B8"), FontSize = 11, Margin = new Thickness(0, 0, 0, 4) });
            void Add(string key, string text, string tip, Action<bool> set)
            {
                var tick = new CheckBox { Content = text, ToolTip = tip, Style = (Style)FindResource("Switch") };
                tick.Checked += (_, __) => { if (!_syncing) set(true); };
                tick.Unchecked += (_, __) => { if (!_syncing) set(false); };
                _extras[key] = tick;
                stack.Children.Add(tick);
            }
            Add("lines", "Limit lines", "Draw the Warning and Critical numbers as lines on a Large graph", _editor.SetLimitLines);
            Add("strip", "Stats strip", "Now, average, highest, lowest and time over Warning under a Large graph", _editor.SetStatsStrip);
            Add("timeline", "Status timeline", "A thin colour band showing Normal, Warning and Critical over the last minute", _editor.SetTimeline);
            ExtrasExpander = new Expander
            {
                Header = "Graph extras", Content = stack, IsExpanded = false, Margin = new Thickness(0, 6, 0, 0),
                Foreground = Frozen("#DFE7EF"),
            };
            return ExtrasExpander;
        }

        /// <summary>Which readings the Several readings design draws on this box: presets, then a tick for every reading. Collapsed, like the extras.</summary>
        private UIElement ReadingsSection()
        {
            var stack = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            stack.Children.Add(new TextBlock
            {
                Text = "Used by the Several readings design: step through a Large box's designs with the \u25C0 \u25B6 arrows until you see it. Up to four readings that share a unit.",
                Foreground = Frozen("#8FA3B8"), FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4),
            });
            var presets = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            foreach (var (name, _) in MultiReadings.Presets)
            {
                var b = new Button { Content = name, Margin = new Thickness(0, 0, 6, 4) };
                b.Click += (_, __) => _editor.ApplyReadingsPreset(name);
                presets.Children.Add(b);
            }
            stack.Children.Add(presets);
            var list = new StackPanel();
            foreach (var (group, items) in _editor.ReadingChoices)
            {
                list.Children.Add(new TextBlock { Text = group, Foreground = Frozen("#8FA3B8"), FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 2) });
                foreach (var (id, title) in items)
                {
                    var tick = new CheckBox { Content = title, Style = (Style)FindResource("Switch"), Tag = title };
                    ToolTipService.SetShowOnDisabled(tick, true);
                    string readingId = id;
                    tick.Checked += (_, __) => { if (_syncing) return; _editor.SetReading(readingId, true); Refresh(); };
                    tick.Unchecked += (_, __) => { if (_syncing) return; _editor.SetReading(readingId, false); Refresh(); };
                    _readingTicks[id] = tick;
                    list.Children.Add(tick);
                }
            }
            stack.Children.Add(list);
            ReadingsExpander = new Expander
            {
                Header = "Several readings", Content = stack, IsExpanded = false, Margin = new Thickness(0, 6, 0, 0),
                Foreground = Frozen("#DFE7EF"),
            };
            return ReadingsExpander;
        }

        private UIElement PresetRow()
        {
            var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            void Add(string text, StylePreset preset, string tip)
            {
                var b = new Button { Content = text, Margin = new Thickness(0, 0, 6, 0), ToolTip = tip };
                b.Click += (_, __) => _editor.ApplyPreset(preset);
                row.Children.Add(b);
            }
            Add("Default colours", StylePreset.Default, "Back to this box's own colours");
            Add("Colour-blind safe", StylePreset.ColourBlindSafe, "Blue, orange and magenta instead of green, yellow and red");
            Add("One colour", StylePreset.SingleColour, "Every level in the Normal colour; the limits stay as they are");
            return row;
        }

        private UIElement LevelCard(BoxLevel level)
        {
            var card = new Border { Background = (Brush)FindResource("Card"), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 6) };
            var stack = new StackPanel();
            card.Child = stack;

            if (level == BoxLevel.Normal)
            {
                stack.Children.Add(new TextBlock { Text = "Normal colour", FontWeight = FontWeights.SemiBold });
            }
            else
            {
                string verb = level == BoxLevel.Warning ? "Warning" : "Critical";
                var on = new CheckBox { Style = (Style)FindResource("Switch"), Tag = level, ToolTip = "Turn this level on or off" };
                on.Content = new TextBlock { Text = verb, FontWeight = FontWeights.SemiBold };
                on.Checked += (_, __) => { if (!_syncing) _editor.SetLevelOn(level, true); };
                on.Unchecked += (_, __) => { if (!_syncing) _editor.SetLevelOn(level, false); };
                _switches[level] = on;
                stack.Children.Add(on);

                var line = new DockPanel { Margin = new Thickness(0, 4, 0, 2), LastChildFill = false };
                var when = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Foreground = Frozen("#8FA3B8"), Margin = new Thickness(0, 0, 8, 0) };
                var box = new TextBox { Width = 70, MaxLength = 8, ToolTip = "Type a number" };
                box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { CommitLimit(level); e.Handled = true; } };
                box.LostFocus += (_, __) => CommitLimit(level);
                _limits[level] = box;
                var unit = new TextBlock { Text = _editor.Unit, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0), Foreground = Frozen("#8FA3B8") };
                line.Children.Add(when); line.Children.Add(box); line.Children.Add(unit);
                stack.Children.Add(line);
                _refreshers.Add(() => when.Text = _editor.HigherIsWorse ? "when above" : "when below");
                if (level == BoxLevel.Warning)
                {
                    AlertTick = new CheckBox { Style = (Style)FindResource("Switch"), Content = "Show the overlay when this is reached", Margin = new Thickness(0, 4, 0, 4),
                        ToolTip = "Used by alert mode, where the overlay stays hidden until a watched box needs attention", IsChecked = _overlay.IsWatched(_editor.Id) };
                    AlertTick.Click += (_, __) => _overlay.SetWatched(_editor.Id, AlertTick.IsChecked == true);
                    stack.Children.Add(AlertTick);
                }
            }

            stack.Children.Add(ColourPicker(level));
            return card;
        }

        private UIElement ColourPicker(BoxLevel level)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            var row = new UniformGrid { Columns = BoxStyles.Swatches.Count, HorizontalAlignment = HorizontalAlignment.Left, Width = 22 * BoxStyles.Swatches.Count };
            var swatches = new List<(Border Border, string Hex)>();
            foreach (var hex in BoxStyles.Swatches)
            {
                var swatch = new Border
                {
                    Width = 18, Height = 18, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 4, 4), Background = Frozen(hex),
                    BorderThickness = new Thickness(2), BorderBrush = Brushes.Transparent, Cursor = Cursors.Hand, ToolTip = hex,
                };
                swatch.MouseLeftButtonUp += (_, __) => _editor.SetLevelColour(level, hex);
                swatches.Add((swatch, hex));
                row.Children.Add(swatch);
            }
            panel.Children.Add(row);
            var typed = new TextBox { Width = 76, MaxLength = 7, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "Or type a colour like #FF8800" };
            typed.KeyDown += (_, e) => { if (e.Key == Key.Enter) { _editor.SetLevelColour(level, typed.Text); Refresh(); e.Handled = true; } };
            typed.LostFocus += (_, __) => { _editor.SetLevelColour(level, typed.Text); Refresh(); };
            _hexes[level] = typed;
            panel.Children.Add(typed);

            _refreshers.Add(() =>
            {
                string current = ColourOf(level);
                typed.Text = current;
                foreach (var (border, hex) in swatches) border.BorderBrush = string.Equals(hex, current, StringComparison.OrdinalIgnoreCase) ? Brushes.White : Brushes.Transparent;
            });
            return panel;
        }

        private string ColourOf(BoxLevel level)
        {
            var s = _editor.Style;
            return level == BoxLevel.Warning ? s.Warning.Color : level == BoxLevel.Critical ? s.Critical.Color : s.Normal;
        }

        private void Refresh()
        {
            _syncing = true;
            var s = _editor.Style;
            foreach (var (level, box) in _limits)
            {
                var rule = level == BoxLevel.Warning ? s.Warning : s.Critical;
                box.Text = rule.Limit.ToString("0.##", CultureInfo.InvariantCulture);
                box.IsEnabled = rule.On;
                _switches[level].IsChecked = rule.On;
            }
            foreach (var refresh in _refreshers) refresh();
            if (_extras.Count > 0)
            {
                _extras["lines"].IsChecked = s.LimitLines;
                _extras["strip"].IsChecked = s.StatsStrip;
                _extras["timeline"].IsChecked = s.Timeline;
                _extras["lines"].Visibility = s.Warning.On || s.Critical.On ? Visibility.Visible : Visibility.Collapsed;   // nothing to draw without a limit
            }
            if (_readingTicks.Count > 0)
            {
                var chosen = _editor.Readings;
                foreach (var (id, tick) in _readingTicks)
                {
                    bool isChosen = chosen.Contains(id);
                    string? note = isChosen ? (chosen.Length == 1 ? "Keep at least one reading." : null) : _editor.ReadingNote(id);
                    tick.IsChecked = isChosen;
                    tick.IsEnabled = _editor.CanSelect(id);
                    tick.ToolTip = note ?? tick.Tag;
                }
            }
            _orderNote.Text = _editor.OrderNote ?? "";
            _orderNote.Visibility = _editor.OrderNote == null ? Visibility.Collapsed : Visibility.Visible;
            _syncing = false;
        }
    }
}
