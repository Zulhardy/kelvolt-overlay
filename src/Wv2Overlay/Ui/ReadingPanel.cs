using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The options of the reading that was clicked on the overlay, in a small window beside it: its size, design and opacity as a tile, what the Readings page has,
    /// and last how see-through the whole overlay is. Name, size, design, opacity and Remove belong to the layout and wait for Save; the rest saves itself.
    /// </summary>
    public sealed class ReadingPanel : Window
    {
        private static readonly (string Name, string Letter, int Span)[] Sizes = { ("Small", "S", ComponentCatalog.Small), ("Medium", "M", 6), ("Large", "L", ComponentCatalog.Columns) };

        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private readonly TextBlock _title = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly List<Button> _sizes = new List<Button>();
        private readonly Border _designLine, _fadeLine;
        private readonly TextBlock _tileOpacityNote = Small(), _tileFadeNote = Small(), _heading = Heading("");
        private readonly StackPanel _tileLines = new StackPanel();
        private bool _closing, _placed, _showing;

        /// <param name="options">The settings of the whole overlay; without them its part is left out.</param>
        public ReadingPanel(OverlayViewModel overlay, string id, IOverlayOptions? options = null)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _options = options;
            MoveWithMouse = DragMove;
            Id = id;
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/KelVolt;component/Ui/DarkTheme.xaml", UriKind.Relative) });
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 420;
            SizeToContent = SizeToContent.Height;
            SetResourceReference(BackgroundProperty, "Back");
            SetResourceReference(ForegroundProperty, "Text");

            CloseButton = new Button { Content = "\u2715", ToolTip = "Close", Padding = new Thickness(7, 1, 7, 1) };
            AutomationProperties.SetName(CloseButton, "Close");
            CloseButton.Click += (_, __) => Close();
            var head = new DockPanel { Margin = new Thickness(0, 0, 0, 8), Background = System.Windows.Media.Brushes.Transparent, Cursor = Cursors.SizeAll, ToolTip = "Drag to move" };
            CloseButton.Cursor = Cursors.Arrow;
            DockPanel.SetDock(CloseButton, Dock.Right);
            head.Children.Add(CloseButton);
            head.Children.Add(_title);

            var segments = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var (name, _, span) in Sizes)
            {
                var button = new Button { Content = name };
                button.Click += (_, __) => _layout.SetSpan(id, span);
                _sizes.Add(button);
                segments.Children.Add(button);
            }
            var frame = new Border { Child = segments };
            frame.SetResourceReference(StyleProperty, "Segments");
            _tileLines.Children.Add(Line("Size", frame));

            Button Step(string arrow, string name, int step)
            {
                var button = new Button { Content = arrow, ToolTip = name, Padding = new Thickness(8, 2, 8, 2) };
                AutomationProperties.SetName(button, name);
                button.Click += (_, __) => _layout.ToggleStyle(id, step);
                return button;
            }
            PreviousDesign = Step("\u25C0", "Previous design", -1);
            NextDesign = Step("\u25B6", "Next design", 1);
            var designs = new StackPanel { Orientation = Orientation.Horizontal };
            designs.Children.Add(PreviousDesign);
            designs.Children.Add(DesignText);
            designs.Children.Add(NextDesign);
            _tileLines.Children.Add(_designLine = Line("Design", designs));

            TileOpacity = Slide("Tile opacity", OverlaySettings.MinBoxOpacity, value => _layout.SetOpacity(id, value));
            AutoButton = Auto("Tile opacity", "Follow Tiles on the Appearance page again", () => _layout.SetOpacity(id, null));
            _tileLines.Children.Add(Line("Tile opacity", SliderRow(TileOpacity, AutoButton), _tileOpacityNote));

            TileFade = new SwitchBox { VerticalAlignment = VerticalAlignment.Center };
            TileFade.SetResourceReference(StyleProperty, "Switch");
            AutomationProperties.SetName(TileFade, "Fade this tile's text and bars too");
            TileFade.Click += (_, __) => _layout.SetFade(id, TileFade.IsChecked == true);
            FadeAutoButton = Auto("Fade text and bars too", "Follow Fade text and bars too on the Appearance page again", () => _layout.SetFade(id, null));
            var fadeRow = new StackPanel { Orientation = Orientation.Horizontal };
            fadeRow.Children.Add(FadeAutoButton);
            fadeRow.Children.Add(TileFade);
            _tileLines.Children.Add(Line("Fade text and bars too", fadeRow, _tileFadeNote));

            NameLine = new ReadingName(_layout, id);
            var nameFrame = new Border { Child = NameLine };
            nameFrame.SetResourceReference(StyleProperty, "FirstLine");
            var own = new StackPanel();
            own.Children.Add(nameFrame);
            own.Children.Add(_tileLines);
            if (id != "checks")      // words in fixed colours, and no limits
                own.Children.Add(Options = new ReadingOptions(overlay, id, inWindow: true) { Background = null, Padding = new Thickness(0), Margin = new Thickness(0) });

            var all = new StackPanel { Margin = new Thickness(14, 10, 14, 12) };
            all.Children.Add(head);
            all.Children.Add(_heading);
            all.Children.Add(Section(own));
            if (Options != null)
            {
                var note = Small("Limits are the same in every layout. Tiles, the bar and the text line each have their own colours.");
                note.Margin = new Thickness(2, 0, 0, 8);
                all.Children.Add(note);
            }
            RemoveButton = new Button { Content = "Remove from overlay", Foreground = FaultViewModel.Frozen("#FF8A80"), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 3, 10, 3) };
            RemoveButton.Click += (_, __) => _layout.SetEnabled(id, false);      // which closes this
            all.Children.Add(RemoveButton);

            BackgroundOpacity = Slide("Background opacity", 0.2, value => _options!.Opacity = value);
            FadeSwitch = new SwitchBox();
            var fadeWords = new StackPanel();
            fadeWords.Children.Add(new TextBlock { Text = "Fade text and bars too" });
            fadeWords.Children.Add(Small("A tile alarm always shows in full"));
            FadeSwitch.Content = fadeWords;
            FadeSwitch.SetResourceReference(StyleProperty, "Switch");
            AutomationProperties.SetName(FadeSwitch, "Fade text and bars too");
            FadeSwitch.Click += (_, __) => _options!.FadeBoxContent = FadeSwitch.IsChecked == true;
            _fadeLine = new Border { Child = FadeSwitch };
            _fadeLine.SetResourceReference(StyleProperty, "Line");
            if (_options != null)
            {
                var whole = new StackPanel();
                var background = Line("Background opacity", SliderRow(BackgroundOpacity));
                background.SetResourceReference(StyleProperty, "FirstLine");
                whole.Children.Add(background);
                whole.Children.Add(_fadeLine);
                var title = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
                title.Children.Add(Heading("Whole overlay"));
                var where = Small("Also on the Appearance page");
                where.Margin = new Thickness(8, 6, 0, 6);
                title.Children.Add(where);
                all.Children.Add(title);
                var section = Section(whole);
                section.Margin = new Thickness(0);
                all.Children.Add(section);
                _options.Changed += Refresh;
                Closed += (_, __) => _options.Changed -= Refresh;
            }

            // not focusable: a focusable one keeps every press for itself, and the window could not be dragged
            var edge = new Border { BorderThickness = new Thickness(1), Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = all } };
            edge.SetResourceReference(Border.BorderBrushProperty, "Accent");
            Content = edge;

            // anywhere that is not a button, a switch or a box to type in: those keep their own press
            MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) { e.Handled = true; Drag(); } };
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
            Deactivated += (_, __) => { if (!_closing) Commit(); };      // a click in Settings or on the overlay: what was typed counts
            Closing += (_, __) => { _closing = true; Commit(); };
            SizeChanged += (_, __) => StayOnScreen();                    // the colours of a level open below it
            _layout.Changed += Refresh;
            Closed += (_, __) => { _layout.Changed -= Refresh; NameLine.Detach(); Options?.Detach(); };
            Refresh();
        }

        public string Id { get; }

        public ReadingName NameLine { get; }
        public Slider TileOpacity { get; }

        /// <summary>Puts the tile's opacity back on Auto; greyed out while it is.</summary>
        public Button AutoButton { get; }

        /// <summary>Whether this tile's text and bars fade along with it; <see cref="FadeAutoButton"/> lets it follow the whole overlay again.</summary>
        public SwitchBox TileFade { get; }
        public Button FadeAutoButton { get; }
        public Slider BackgroundOpacity { get; }
        public SwitchBox FadeSwitch { get; }

        /// <summary>Null for the WireView checks, which have none.</summary>
        public ReadingOptions? Options { get; }
        public IReadOnlyList<Button> SizeButtons => _sizes;
        public TextBlock DesignText { get; } = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, MinWidth = 48 };
        public Button PreviousDesign { get; }
        public Button NextDesign { get; }
        public Button RemoveButton { get; }
        public Button CloseButton { get; }

        /// <summary>Takes everything still being typed.</summary>
        public void Commit()
        {
            NameLine.Commit();
            Options?.Commit();
        }

        /// <summary>Moves the window with the mouse until the button is let go; replaceable for tests.</summary>
        public Action MoveWithMouse { get; set; }

        /// <summary>The user put the window somewhere else.</summary>
        public event Action? Moved;

        private void Drag()
        {
            var from = new Point(Left, Top);
            MoveWithMouse();
            if (new Point(Left, Top) == from) return;
            StayOnScreen();
            Moved?.Invoke();
        }

        /// <summary>Shows the window where the user put the one before it, or else beside the overlay. Its height is known only once it is laid out.</summary>
        public void Open(Rect overlay, Rect reading, Rect settings, Point? chosen)
        {
            Left = Top = -32000;
            LimitHeight(chosen is { } at ? new Rect(at, new Size(Width, 1)) : reading);
            Show();
            UpdateLayout();
            if (chosen is { } spot) { Left = spot.X; Top = spot.Y; }
            else Place(overlay, reading, settings);
            _placed = true;
            StayOnScreen();
        }

        public void Place(Rect overlay, Rect reading, Rect settings)
        {
            LimitHeight(reading);
            var spot = PlacementMath.PanelSpot(overlay, reading, new Size(ActualWidth, ActualHeight), settings, MainWindow.WorkAreasDip());
            Left = spot.X; Top = spot.Y;
        }

        private void LimitHeight(Rect reading)
        {
            var areas = MainWindow.WorkAreasDip();
            if (areas.Count > 0) MaxHeight = PlacementMath.PickArea(reading, areas).Height;
        }

        private void StayOnScreen()
        {
            if (!_placed) return;
            var kept = PlacementMath.Clamp(new Rect(Left, Top, ActualWidth, ActualHeight), MainWindow.WorkAreasDip(), 0, 0);
            Left = kept.Left; Top = kept.Top;
        }

        private static Border Line(string name, UIElement right, TextBlock? note = null)
        {
            var dock = new DockPanel { LastChildFill = false };
            DockPanel.SetDock(right, Dock.Right);
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(new TextBlock { Text = name });
            if (note != null) words.Children.Add(note);
            dock.Children.Add(words);
            dock.Children.Add(right);
            var line = new Border { Child = dock };
            line.SetResourceReference(StyleProperty, "Line");
            return line;
        }

        private static TextBlock Small(string text = "")
        {
            var small = new TextBlock { Text = text, FontSize = 11, TextWrapping = TextWrapping.Wrap };
            small.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            return small;
        }

        private static TextBlock Heading(string text)
        {
            var heading = new TextBlock { Text = text };
            heading.SetResourceReference(StyleProperty, "CardTitle");
            return heading;
        }

        private static Border Section(UIElement lines) =>
            new Border { Child = lines, Background = FaultViewModel.Frozen("#18222D"), CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(0, 0, 0, 8) };

        /// <summary>An opacity from <paramref name="least"/> to 100% in steps of 5. Showing a value is not a choice, so only the user's moves are passed on.</summary>
        private Slider Slide(string name, double least, Action<double> chosen)
        {
            var slider = new Slider { Minimum = least, Maximum = 1, TickFrequency = 0.05, IsSnapToTickEnabled = true };
            slider.SetResourceReference(StyleProperty, "ThinSlider");
            slider.Width = 130;
            AutomationProperties.SetName(slider, name);
            slider.ValueChanged += (_, e) => { if (!_showing && !_closing) chosen(Math.Round(e.NewValue, 2)); };
            return slider;
        }

        private static Button Auto(string setting, string tip, Action follow)
        {
            var button = new Button { ToolTip = tip, FontSize = 12, Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(button, setting + ": Auto");
            button.Click += (_, __) => follow();
            return button;
        }

        private void ShowAuto(Button button, TextBlock note, bool auto)
        {
            button.IsEnabled = !auto;
            button.Content = auto ? "Auto" : "\u21BA Auto";
            note.Text = auto ? "Follows Appearance" : Id == "pins" ? "Only the pins" : "Only this tile";
        }

        private static StackPanel SliderRow(Slider slider, Button? before = null)
        {
            var value = new TextBlock();
            value.SetResourceReference(StyleProperty, "SliderValue");
            value.SetBinding(TextBlock.TextProperty, new Binding(nameof(Slider.Value)) { Source = slider, StringFormat = "{0:0%}" });
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            if (before != null) row.Children.Add(before);
            row.Children.Add(slider);
            row.Children.Add(value);
            return row;
        }

        private void Refresh()
        {
            if (_closing) return;
            if (!_layout.IsEnabled(Id)) { Close(); return; }
            _title.Text = _layout.TitleOf(Id);
            Title = _title.Text;
            var tile = _layout.Tiles.FirstOrDefault(t => t.Id == Id);
            bool tiles = tile != null && !_layout.Bar && !_layout.TextLine;
            _heading.Text = tiles ? "This tile" : "This reading";
            _tileLines.Visibility = _fadeLine.Visibility = tiles ? Visibility.Visible : Visibility.Collapsed;
            _showing = true;
            if (_options != null)
            {
                BackgroundOpacity.Value = _options.Opacity;
                FadeSwitch.IsChecked = _options.FadeBoxContent;
            }
            TileOpacity.Value = tile?.Opacity ?? _options?.BoxOpacity ?? _overlay.TileOpacity;
            _showing = false;
            if (!tiles) return;
            TileFade.IsChecked = tile!.Fade ?? _options?.FadeBoxContent ?? _overlay.FadeBoxContent;
            ShowAuto(AutoButton, _tileOpacityNote, tile.Opacity == null);
            ShowAuto(FadeAutoButton, _tileFadeNote, tile.Fade == null);
            for (int i = 0; i < Sizes.Length; i++) _sizes[i].SetResourceReference(StyleProperty, tile!.SizeText == Sizes[i].Letter ? "SegmentOn" : "Segment");
            _designLine.Visibility = tile!.HasChoice ? Visibility.Visible : Visibility.Collapsed;
            int count = BoxDesigns.Count(Id, tile.Shown);
            DesignText.Text = $"{Math.Min(tile.Variant, count - 1) + 1} of {count}";
        }
    }
}
