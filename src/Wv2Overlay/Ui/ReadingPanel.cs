using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The options of the reading that was clicked on the overlay, in a small window beside it: its size and design as a tile, and what the Readings page has.
    /// Size, design and Remove belong to the layout and wait for Save; colours and limits save themselves.
    /// </summary>
    public sealed class ReadingPanel : Window
    {
        private static readonly (string Name, string Letter, int Span)[] Sizes = { ("Small", "S", ComponentCatalog.Small), ("Medium", "M", 6), ("Large", "L", ComponentCatalog.Columns) };

        private readonly CustomLayoutViewModel _layout;
        private readonly TextBlock _title = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly List<Button> _sizes = new List<Button>();
        private readonly Border _sizeLine, _designLine;
        private readonly StackPanel _tileLines = new StackPanel();
        private bool _closing, _placed;

        public ReadingPanel(OverlayViewModel overlay, string id)
        {
            _layout = overlay.Custom;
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
            _sizeLine = Line("Size", frame, "FirstLine");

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
            _designLine = Line("Design", designs, "Line");
            _tileLines.Children.Add(_sizeLine);
            _tileLines.Children.Add(_designLine);
            _tileLines.Margin = new Thickness(12, 0, 12, 4);

            var all = new StackPanel { Margin = new Thickness(14, 10, 14, 12) };
            all.Children.Add(head);
            all.Children.Add(_tileLines);
            if (id != "checks")      // words in fixed colours, and no limits
            {
                all.Children.Add(Options = new ReadingOptions(overlay, id));
                var note = new TextBlock { Text = "Limits are the same in every layout. Tiles, the bar and the text line each have their own colours.", FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
                note.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
                all.Children.Add(note);
            }
            RemoveButton = new Button { Content = "Remove from overlay", Foreground = FaultViewModel.Frozen("#FF8A80"), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 3, 10, 3) };
            RemoveButton.Click += (_, __) => _layout.SetEnabled(id, false);      // which closes this
            all.Children.Add(RemoveButton);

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
            Closed += (_, __) => { _layout.Changed -= Refresh; Options?.Detach(); };
            Refresh();
        }

        public string Id { get; }

        /// <summary>Null for the WireView checks, which have none.</summary>
        public ReadingOptions? Options { get; }
        public IReadOnlyList<Button> SizeButtons => _sizes;
        public TextBlock DesignText { get; } = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, MinWidth = 48 };
        public Button PreviousDesign { get; }
        public Button NextDesign { get; }
        public Button RemoveButton { get; }
        public Button CloseButton { get; }

        /// <summary>Takes everything still being typed.</summary>
        public void Commit() => Options?.Commit();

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

        private static Border Line(string name, UIElement right, string style)
        {
            var dock = new DockPanel { LastChildFill = false };
            DockPanel.SetDock(right, Dock.Right);
            dock.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
            dock.Children.Add(right);
            var line = new Border { Child = dock };
            line.SetResourceReference(StyleProperty, style);
            return line;
        }

        private void Refresh()
        {
            if (_closing) return;
            if (!_layout.IsEnabled(Id)) { Close(); return; }
            _title.Text = _layout.TitleOf(Id);
            Title = _title.Text;
            var tile = _layout.Tiles.FirstOrDefault(t => t.Id == Id);
            bool tiles = tile != null && !_layout.Bar && !_layout.TextLine;
            _tileLines.Visibility = tiles ? Visibility.Visible : Visibility.Collapsed;
            if (!tiles) return;
            for (int i = 0; i < Sizes.Length; i++) _sizes[i].SetResourceReference(StyleProperty, tile!.SizeText == Sizes[i].Letter ? "SegmentOn" : "Segment");
            _designLine.Visibility = tile!.HasChoice ? Visibility.Visible : Visibility.Collapsed;
            int count = BoxDesigns.Count(Id, tile.Shown);
            DesignText.Text = $"{Math.Min(tile.Variant, count - 1) + 1} of {count}";
        }
    }
}
