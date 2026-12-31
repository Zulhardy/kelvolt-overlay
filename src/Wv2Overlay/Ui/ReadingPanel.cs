using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The menu of the reading that was clicked on the overlay, all on one page: how it looks, its alarm and how see-through it is. Its name is typed at the top.
    /// Name, size, design, opacity and Remove belong to the layout and wait for Save; the rest saves itself.
    /// </summary>
    public sealed class ReadingPanel : SideMenu
    {
        private static readonly (string Name, string Letter, int Span)[] Sizes = { ("Small", "S", ComponentCatalog.Small), ("Medium", "M", 6), ("Large", "L", ComponentCatalog.Columns) };

        /// <summary>The size closest to a width in columns; <paramref name="now"/> stays while it is as close as any.</summary>
        internal static int SpanNearest(double columns, int now) => Sizes.Select(s => s.Span).OrderBy(s => Math.Abs(s - columns)).ThenBy(s => s != now).First();

        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private readonly BoxStyleEditor _style;
        private readonly List<Button> _sizes = new List<Button>();
        private readonly List<Button> _unitButtons = new List<Button>();
        private readonly Border? _units;

        /// <summary>Speed or percent, on the WireView's fan only; greyed out unless its speed is measured.</summary>
        public FrameworkElement? UnitLine { get; private set; }
        public IReadOnlyList<Button> UnitButtons => _unitButtons;
        private readonly Border _sizeLine, _designLine, _swapLine, _fadeLine;
        private readonly SettingNote _fadeNote;
        private readonly Rectangle _colour = new Rectangle { Width = 14, Height = 14, RadiusX = 4, RadiusY = 4, Margin = new Thickness(0, 2, 9, 0), VerticalAlignment = VerticalAlignment.Center };
        private readonly StackPanel _all = new StackPanel { Margin = new Thickness(14, 0, 14, 6) };

        /// <summary>Takes the reading off the layout, as the Remove button does.</summary>
        public void RemoveFromLayout() => RemoveButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

        /// <param name="options">The global settings; without them it shows those of the overlay.</param>
        /// <param name="remove">Takes it off the layout; left out, that is all it does.</param>
        /// <param name="back">Goes back to the menu of its overlay, when it was opened from there.</param>
        public ReadingPanel(OverlayViewModel overlay, string id, IOverlayOptions? options = null, Action<string>? remove = null, Action? back = null)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _options = options;
            _style = new BoxStyleEditor(overlay, id);
            Id = id;

            NameLine = new ReadingName(_layout, id) { VerticalAlignment = VerticalAlignment.Center };

            var look = Section("Look");
            _headings.Add(look);
            look.Margin = new Thickness(2, 0, 0, 4);
            if (id != "wvFan") _all.Children.Add(look);
            else
            {
                // On the heading's own line: a line of its own would make this menu too tall for a small laptop.
                _units = Choice(new (string, Action)[] { ("RPM", () => _style.SetPercent(false)), ("%", () => _style.SetPercent(true)) }, _unitButtons);
                foreach (var button in _unitButtons) { button.FontSize = 11; button.Padding = new Thickness(9, 0, 9, 1); button.MinHeight = 0; }
                ToolTipService.SetShowOnDisabled(_units, true);
                var words = new TextBlock { Text = "Fan speed in", FontSize = 12, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }.Ink("Secondary");
                var unit = UnitLine = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -5, 0, -1), Children = { words, _units } };
                DockPanel.SetDock(unit, Dock.Right);
                _all.Children.Add(new DockPanel { Children = { unit, look } });
                _overlay.FanSpeedKnownChanged += Refresh;
                Closed += (_, __) => _overlay.FanSpeedKnownChanged -= Refresh;
            }
            _all.Children.Add(_sizeLine = Line("Size", Choice(Sizes.Select(s => (s.Name, (Action)(() => _layout.SetSpan(id, s.Span)))), _sizes), icon: IconArt.Size));

            Button Step(string arrow, string name, int step)
            {
                var button = new Button { Content = arrow, ToolTip = name, Padding = new Thickness(8, 4, 8, 4) };
                AutomationProperties.SetName(button, name);
                button.Click += (_, __) => _layout.ToggleStyle(id, step);
                return button;
            }
            PreviousDesign = Step("\u25C0", "Previous design", -1);
            NextDesign = Step("\u25B6", "Next design", 1);
            DesignButton = new Button { Content = DesignText, Padding = new Thickness(2, 3, 2, 3), Margin = new Thickness(4, 0, 4, 0), ToolTip = "See all designs" };
            DesignButton.Click += (_, __) => { _overlay.DesignsOpen = !_overlay.DesignsOpen; Refresh(); };
            var designs = new StackPanel { Orientation = Orientation.Horizontal, Children = { PreviousDesign, DesignButton, NextDesign } };
            _all.Children.Add(_designLine = Line("Design", designs, icon: IconArt.Bars));
            var row = _designLine.Child;
            _designLine.Child = null;
            _designLine.Child = new StackPanel { Children = { row, _pictures } };

            SwapButton = new Button { Content = "\u21C4  Swap sides", ToolTip = "Puts the picture on the other side of the words. Grey while they are not beside each other" };
            ToolTipService.SetShowOnDisabled(SwapButton, true);
            SwapButton.Click += (_, __) => _layout.SwapSides(id);
            _all.Children.Add(_swapLine = Line("Words and picture", SwapButton, icon: IconArt.Swap));

            OverlayTrack.SetResourceReference(StyleProperty, "Segments");
            _all.Children.Add(OverlayLine = Line("Overlay", OverlayTrack, icon: IconArt.Layout));

            if (id != "checks")      // words in fixed colours, and no limits
            {
                Options = new ReadingOptions(overlay, id);
                _all.Children.Add(Options.Look);
                var head = new DockPanel();
                AlarmsLink.Click += (_, __) => overlay.OpenSetting(GlobalSetting.Alarms);
                var all = new TextBlock(AlarmsLink) { FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(all, Dock.Right);
                head.Children.Add(all);
                var alarm = AlarmHeading = Section($"{_layout.TitleOf(id)} Alarm");
                alarm.TextTrimming = TextTrimming.CharacterEllipsis;
                _headings.Add(alarm);
                head.Children.Add(alarm);
                _all.Children.Add(head);
                _all.Children.Add(Options);
            }

            _headings.Add(ThroughTitle);
            _all.Children.Add(ThroughTitle);
            UseForAllButton = new Button { Content = "Use for all", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
            AutomationProperties.SetName(UseForAllButton, "Use for all tiles in this overlay");
            UseForAllButton.ToolTip = "Every tile in this overlay gets this opacity. Other overlays stay as they are";
            ToolTipService.SetShowOnDisabled(UseForAllButton, true);
            UseForAllButton.Click += (_, __) => _layout.ShareOpacity(id);
            TileLine = new OpacityLine("This tile", OverlaySettings.MinBoxOpacity, value => _layout.SetOpacity(id, value), () => overlay.OpenSetting(GlobalSetting.TileOpacity), 112, UseForAllButton);
            AutomationProperties.SetName(TileLine.Slider, "Tile opacity");
            AutomationProperties.SetName(TileLine.Reset, "Reset Tile opacity");
            _all.Children.Add(TileLine);

            TileFade = new SwitchBox { VerticalAlignment = VerticalAlignment.Center };
            TileFade.SetResourceReference(StyleProperty, "Switch");
            AutomationProperties.SetName(TileFade, "Fade its text and bars too");
            TileFade.Click += (_, __) => _layout.SetFade(id, TileFade.IsChecked == true);
            FadeAutoButton = new ResetButton("Reset Fade its text and bars too", OpacityLine.Again) { Margin = new Thickness(0, 0, 10, 0) };
            FadeAutoButton.Click += (_, __) => _layout.SetFade(id, null);
            var fadeRow = new StackPanel { Orientation = Orientation.Horizontal, Children = { FadeAutoButton, TileFade } };
            _fadeNote = new SettingNote(() => overlay.OpenSetting(GlobalSetting.FadeTiles));
            _all.Children.Add(_fadeLine = Line("Fade its text and bars too", fadeRow, _fadeNote, IconArt.Text));

            _all.Resources["Line"] = FindResource("ShortLine");      // so all of it is in sight on a laptop

            RemoveButton = new Button { Content = "Remove", ToolTip = "Take it off this overlay (Del)" }.Ink("Danger");
            RemoveButton.Click += (_, __) => { if (remove != null) remove(id); else _layout.SetEnabled(id, false); };      // which closes this
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key != System.Windows.Input.Key.Delete || e.OriginalSource is TextBox) return;      // in a box it takes a letter away
                e.Handled = true;
                RemoveFromLayout();
            };
            ResetButton = new ResetButton { Words = "Reset to default", ToolTip = id == "checks" ? "Its usual name, and the global opacity" : "Its usual name, colours, limits and alarm, and the global opacity. Its size and design stay." };
            ResetButton.Click += (_, __) =>
            {
                NameLine.ResetName();
                _layout.SetOpacity(id, null);
                _layout.SetFade(id, null);
                Options?.ResetAll();
            };
            FrameworkElement? mark = Options == null ? null : _colour;
            if (back != null)
            {
                BackButton = new Button { Content = "\u2039 Back", ToolTip = "Back to this overlay's menu", Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = System.Windows.Input.Cursors.Arrow };
                AutomationProperties.SetName(BackButton, "Back to this overlay's menu");
                BackButton.Click += (_, __) => back();
                var both = new StackPanel { Orientation = Orientation.Horizontal, Children = { BackButton } };
                if (mark != null) both.Children.Add(mark);
                mark = both;
            }
            Build(mark, _all, RemoveButton, ResetButton);
            PutForTitle(NameLine);

            _layout.Changed += Refresh;
            _overlay.StylesChanged += Refresh;
            _overlay.AlertSettingsChanged += Refresh;
            if (_options != null) _options.Changed += Refresh;
            Closed += (_, __) =>
            {
                _layout.Changed -= Refresh;
                _overlay.StylesChanged -= Refresh;
                _overlay.AlertSettingsChanged -= Refresh;
                if (_options != null) _options.Changed -= Refresh;
                NameLine.Detach();
                Options?.Detach();
            };
            Refresh();
        }

        public string Id { get; }

        public ReadingName NameLine { get; }

        public OpacityLine TileLine { get; }
        public Slider TileOpacity => TileLine.Slider;

        /// <summary>Lets the tile follow the global opacity again; greyed out while it does.</summary>
        public Button AutoButton => TileLine.Reset;

        /// <summary>Whether this tile's text and bars fade along with it; <see cref="FadeAutoButton"/> lets it follow the global setting again.</summary>
        public SwitchBox TileFade { get; }
        public Button FadeAutoButton { get; }
        public SettingNote FadeNote => _fadeNote;

        /// <summary>Above how see-through it is, which only a tile has.</summary>
        /// <summary>The heading over the alarm, which says whose it is; null for a reading that has none.</summary>
        public TextBlock? AlarmHeading { get; private set; }

        public TextBlock ThroughTitle { get; } = Section("Opacity");

        private readonly System.Collections.Generic.List<FrameworkElement> _headings = new();

        /// <summary>The headings of its parts, top to bottom.</summary>
        public System.Collections.Generic.IReadOnlyList<FrameworkElement> Headings => _headings;

        /// <summary>Null for the WireView checks, which have none.</summary>
        public ReadingOptions? Options { get; }

        /// <summary>Goes straight to the Alerts page, instead of through Back and Settings.</summary>
        public Hyperlink AlarmsLink { get; } = new Hyperlink(new Run("Sound and other alarm settings")) { ToolTip = "Opens the Alarms and alerts menu in Settings: sound, timing and on-screen alerts" };
        public IReadOnlyList<Button> SizeButtons => _sizes;
        public TextBlock DesignText { get; } = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, MinWidth = DesignWidth };

        /// <summary>Room for the longest name, so the arrows stay under the mouse while it steps through the designs.</summary>
        internal const double DesignWidth = 196;
        public Button PreviousDesign { get; }
        public Button NextDesign { get; }

        /// <summary>The name of the design; it folds out a picture of each.</summary>
        public Button DesignButton { get; private set; } = null!;
        public Button SwapButton { get; }
        public Button RemoveButton { get; }

        /// <summary>Null when it was not opened from another menu.</summary>
        public Button? BackButton { get; }

        /// <summary>The numbers of the overlays, with the one the reading is in; there while there are several.</summary>
        public Border OverlayLine { get; }
        public Border OverlayTrack { get; } = new GlidingTrack();
        public IReadOnlyList<Button> OverlayButtons => _overlays;
        private readonly List<Button> _overlays = new List<Button>();

        /// <summary>Gives every tile in the same overlay the opacity of this one.</summary>
        public Button UseForAllButton { get; }
        public Button ResetButton { get; }

        public override void Commit()
        {
            NameLine.Commit();
            Options?.Commit();
        }

        private void Refresh()
        {
            if (IsClosing || IsUndoing) return;
            if (!_layout.IsEnabled(Id)) { Close(); return; }
            SyncUndo();
            var tile = _layout.Tiles.FirstOrDefault(t => t.Id == Id);
            bool tiles = tile != null && _layout.FormatOf(Id).ShowAs == ShowAs.Tiles;
            Heading = $"{_layout.TitleOf(Id)} {(tiles ? "Tile" : "Reading")}";
            if (AlarmHeading != null) AlarmHeading.Text = $"{_layout.TitleOf(Id)} Alarm";
            _sizeLine.Visibility = TileLine.Visibility = _fadeLine.Visibility = ThroughTitle.Visibility = Seen(tiles);
            ShowOverlays();
            if (_units != null)
            {
                bool known = _overlay.FanSpeedKnown;
                _units.IsEnabled = known;
                _units.ToolTip = known ? null : "Only the WireView Pro II Noctua Edition measures its fan speed";
                Mark(_unitButtons[0], known && !_style.Style.Percent);
                Mark(_unitButtons[1], !known || _style.Style.Percent);
            }
            UseForAllButton.IsEnabled = _layout.CanShareOpacity(Id);
            _designLine.Visibility = _swapLine.Visibility = Seen(tiles && tile!.HasChoice);
            if (tile != null) SwapButton.SetBinding(IsEnabledProperty, new System.Windows.Data.Binding(nameof(tile.CanSwap)) { Source = tile });      // known once the tile is drawn
            if (Options != null) _colour.Fill = FaultViewModel.Frozen(_style.Style.Normal);
            _colour.SetResourceReference(Shape.StrokeProperty, "KnobEdge");
            TileLine.Show(tile?.Opacity ?? _options?.BoxOpacity ?? _overlay.TileOpacity, tile?.Opacity != null);
            if (!tiles) return;
            TileFade.IsChecked = tile!.Fade ?? _options?.FadeBoxContent ?? _overlay.FadeBoxContent;
            FadeAutoButton.IsEnabled = tile.Fade != null;
            _fadeNote.Show(tile.Fade != null);
            for (int i = 0; i < Sizes.Length; i++) Mark(_sizes[i], tile.SizeText == Sizes[i].Letter);
            int count = BoxDesigns.Count(Id);
            string name = BoxDesigns.Name(BoxDesigns.At(BoxDesigns.For(Id, tile.Variant), tile.Shown));      // in a small tile the name of its sign
            DesignText.Text = $"{name} \u00B7 {Math.Min(tile.Variant, count - 1) + 1} of {count}";
            AutomationProperties.SetName(DesignButton, $"{DesignText.Text}, see all designs");
            ShowPictures(tile);
        }

        private readonly WrapPanel _pictures = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) };
        private string _drawn = "";

        /// <summary>A picture for each design, while they are folded out; none before that.</summary>
        public IReadOnlyList<Button> Pictures => _pictures.Children.OfType<Button>().ToList();

        private void ShowPictures(CustomItemViewModel tile)
        {
            _pictures.Visibility = Seen(_overlay.DesignsOpen);
            if (!_overlay.DesignsOpen) return;
            var designs = BoxDesigns.Options(Id);
            var shape = tile.SizeText == "S" ? Settings.AlertShape.Small : tile.SizeText == "M" ? Settings.AlertShape.Medium : Settings.AlertShape.Large;
            string key = $"{shape} {AlertSample.Key(_overlay, Id)}";
            if (key != _drawn)
            {
                _drawn = key;
                _pictures.Children.Clear();
                var sample = AlertSample.Of(_overlay, Id, calm: true);
                double width = shape switch { Settings.AlertShape.Small => 72, Settings.AlertShape.Medium => 116, _ => 176 };
                for (int i = 0; i < designs.Length; i++)
                {
                    int to = i;
                    var look = new Settings.AlertLook(shape, designs[i].ToString());
                    string name = BoxDesigns.Name(BoxDesigns.At(designs[i], tile.Shown));
                    var words = new TextBlock { Text = name, FontSize = 11, Width = width, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
                    var art = new Viewbox { Width = width, Child = AlertSample.Draw(_overlay.AlertBox(Id, look, sample), sample) };
                    var picture = new Button { Content = new StackPanel { Children = { art, words } }, ToolTip = name, Padding = new Thickness(3), Margin = new Thickness(0, 0, 5, 5) };
                    AutomationProperties.SetName(picture, $"{name}, design {i + 1} of {designs.Length}");
                    picture.Click += (_, __) =>
                    {
                        if (_layout.Tiles.FirstOrDefault(t => t.Id == Id) is { } now) _layout.ToggleStyle(Id, to - Math.Min(now.Variant, designs.Length - 1));
                    };
                    _pictures.Children.Add(picture);
                }
            }
            int chosen = Math.Min(tile.Variant, designs.Length - 1);
            for (int i = 0; i < _pictures.Children.Count; i++)
            {
                var picture = (Button)_pictures.Children[i];
                picture.SetResourceReference(StyleProperty, i == chosen ? "PictureOn" : "Picture");
                AutomationProperties.SetItemStatus(picture, i == chosen ? "Chosen" : "");
            }
        }

        protected override void Undone() => Refresh();

        private static Visibility Seen(bool on) => on ? Visibility.Visible : Visibility.Collapsed;

        private static TextBlock Section(string text)
        {
            var title = new TextBlock { Text = text, Margin = new Thickness(2, 5, 0, 4), HorizontalAlignment = HorizontalAlignment.Left };      // no wider than its word, for a lesson to ring
            title.SetResourceReference(StyleProperty, "CardTitle");
            return title;
        }

        private void ShowOverlays()
        {
            int count = _layout.PieceCount, piece = _layout.PieceOf(Id);
            OverlayLine.Visibility = count > 1 ? Visibility.Visible : Visibility.Collapsed;
            if (_overlays.Count != count)
            {
                _overlays.Clear();
                OverlayTrack.Child = NumberRow(count, p => _layout.MoveTo(Id, p), _overlays);
            }
            for (int i = 0; i < count; i++) Mark(_overlays[i], i == piece);
        }
    }
}
