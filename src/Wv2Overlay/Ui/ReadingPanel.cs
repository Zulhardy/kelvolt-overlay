using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public enum TileTab { Look, SeeThrough, Alarm }

    /// <summary>
    /// The menu of the reading that was clicked on the overlay: how it looks, how see-through it is and its alarm, on three tabs of one height. Name, size,
    /// design, opacity and Remove belong to the layout and wait for Save; the rest saves itself.
    /// </summary>
    public sealed class ReadingPanel : SideMenu
    {
        private static readonly (string Name, string Letter, int Span)[] Sizes = { ("Small", "S", ComponentCatalog.Small), ("Medium", "M", 6), ("Large", "L", ComponentCatalog.Columns) };

        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private readonly BoxStyleEditor _style;
        private readonly List<Button> _sizes = new List<Button>();
        private readonly Border _sizeLine, _designLine, _swapLine, _fadeLine, _allLine;
        private readonly SettingNote _fadeNote;
        private readonly Rectangle _colour = new Rectangle { Width = 14, Height = 14, RadiusX = 4, RadiusY = 4, Margin = new Thickness(0, 2, 9, 0), VerticalAlignment = VerticalAlignment.Center };
        private readonly Dictionary<TileTab, (Button Button, StackPanel Page)> _tabs = new();
        private readonly Ellipse _alarmDot = new Ellipse { Width = 6, Height = 6, Margin = new Thickness(5, 2, 0, 0), Fill = FaultViewModel.Frozen("#F2C200"), VerticalAlignment = VerticalAlignment.Center };

        /// <param name="options">The global settings; without them the background of the overlay is left out.</param>
        /// <param name="remove">Takes it off the layout; left out, that is all it does.</param>
        /// <param name="back">Goes back to the menu of its overlay, when it was opened from there.</param>
        public ReadingPanel(OverlayViewModel overlay, string id, IOverlayOptions? options = null, Action<string>? remove = null, Action? back = null)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _options = options;
            _style = new BoxStyleEditor(overlay, id);
            Id = id;

            // Look
            var look = new StackPanel();
            NameLine = new ReadingName(_layout, id);
            var nameFrame = new Border { Child = NameLine };
            nameFrame.SetResourceReference(StyleProperty, "FirstLine");
            look.Children.Add(nameFrame);
            look.Children.Add(_sizeLine = Line("Size", Choice(Sizes.Select(s => (s.Name, (Action)(() => _layout.SetSpan(id, s.Span)))), _sizes)));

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
            look.Children.Add(_designLine = Line("Design", designs));

            SwapButton = new Button { Content = "\u21C4  Swap sides", ToolTip = "Puts the picture on the other side of the words. Grey while they are not beside each other" };
            ToolTipService.SetShowOnDisabled(SwapButton, true);
            SwapButton.Click += (_, __) => _layout.SwapSides(id);
            look.Children.Add(_swapLine = Line("Words and picture", SwapButton));

            OverlayTrack.SetResourceReference(StyleProperty, "Segments");
            look.Children.Add(OverlayLine = Line("Overlay", OverlayTrack, Small("Moves the reading to another overlay")));

            // See-through
            var through = new StackPanel();
            TileLine = new OpacityLine("This tile", OverlaySettings.MinBoxOpacity, "this tile", value => _layout.SetOpacity(id, value), () => overlay.OpenSetting(GlobalSetting.TileOpacity));
            TileLine.SetResourceReference(StyleProperty, "FirstLine");
            AutomationProperties.SetName(TileLine.Slider, "Tile opacity");
            AutomationProperties.SetName(TileLine.Reset, "Reset Tile opacity");
            through.Children.Add(TileLine);

            UseForAllButton = new Button { Content = "Use for all", ToolTip = "Every tile gets this opacity, also those with their own" };
            AutomationProperties.SetName(UseForAllButton, "Use for all tiles");
            UseForAllButton.Click += (_, __) =>
            {
                if (_layout.Tiles.FirstOrDefault(t => t.Id == id)?.Opacity is { } own) _options!.BoxOpacity = own;
                _layout.ClearTileOpacities();
            };
            _allLine = Line("Use for all tiles", UseForAllButton, Small("Makes this the opacity of every tile"));
            if (_options != null) through.Children.Add(_allLine);

            TileFade = new SwitchBox { VerticalAlignment = VerticalAlignment.Center };
            TileFade.SetResourceReference(StyleProperty, "Switch");
            AutomationProperties.SetName(TileFade, "Fade its text and bars too");
            TileFade.Click += (_, __) => _layout.SetFade(id, TileFade.IsChecked == true);
            FadeAutoButton = new ResetButton("Reset Fade its text and bars too", OpacityLine.Again) { Margin = new Thickness(0, 0, 10, 0) };
            FadeAutoButton.Click += (_, __) => _layout.SetFade(id, null);
            var fadeRow = new StackPanel { Orientation = Orientation.Horizontal };
            fadeRow.Children.Add(FadeAutoButton);
            fadeRow.Children.Add(TileFade);
            _fadeNote = new SettingNote("this tile", () => overlay.OpenSetting(GlobalSetting.FadeTiles));
            through.Children.Add(_fadeLine = Line("Fade its text and bars too", fadeRow, _fadeNote));

            BackgroundLine = new OpacityLine("Overlay background", OverlaySettings.MinOpacity, "this overlay", value =>
            {
                if (_layout.PieceCount > 1) _layout.SetOwnOpacity(_layout.PieceOf(id), value); else if (value is { } v) _options!.Opacity = v;
            }, () => overlay.OpenSetting(GlobalSetting.BackgroundOpacity));
            if (_options != null) through.Children.Add(BackgroundLine);

            // Alarm
            var alarm = new StackPanel();
            if (id != "checks")      // words in fixed colours, and no limits
            {
                Options = new ReadingOptions(overlay, id);
                look.Children.Add(Options.Look);
                alarm.Children.Add(Options);
                alarm.Children.Add(new Border { Child = LimitsNote, Padding = new Thickness(0, 8, 0, 8) });
                ((Border)LimitsNote.Parent).SetResourceReference(Border.BorderBrushProperty, "Edge");
                ((Border)LimitsNote.Parent).BorderThickness = new Thickness(0, 1, 0, 0);
            }

            var strip = new StackPanel { Orientation = Orientation.Horizontal };
            var pages = new Grid();      // all of them take their room, so the window keeps its height
            void AddTab(TileTab tab, string name, StackPanel page)
            {
                var words = new StackPanel { Orientation = Orientation.Horizontal };
                words.Children.Add(new TextBlock { Text = name });
                if (tab == TileTab.Alarm) words.Children.Add(_alarmDot);
                var button = new Button { Content = words };
                AutomationProperties.SetName(button, name);
                button.Click += (_, __) => Show(tab);
                _tabs[tab] = (button, page);
                strip.Children.Add(button);
                pages.Children.Add(page);
            }
            AddTab(TileTab.Look, "Look", look);
            AddTab(TileTab.SeeThrough, "See-through", through);
            if (Options != null) AddTab(TileTab.Alarm, "Alarm", alarm);
            var track = new Border { Child = strip, BorderThickness = new Thickness(0, 0, 0, 1), Margin = new Thickness(14, 0, 14, 10) };
            track.SetResourceReference(Border.BorderBrushProperty, "Edge");
            var all = new StackPanel();
            all.Children.Add(track);
            all.Children.Add(Card(pages));

            RemoveButton = new Button { Content = "Remove", ToolTip = "Take it off this layout", Foreground = FaultViewModel.Frozen("#FF8A80") };
            RemoveButton.Click += (_, __) => { if (remove != null) remove(id); else _layout.SetEnabled(id, false); };      // which closes this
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
            Build(mark, all, RemoveButton, ResetButton);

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
            Show(TileTab.Look);
            Refresh();
        }

        public string Id { get; }

        public TileTab Tab { get; private set; }

        public Button TabButton(TileTab tab) => _tabs[tab].Button;

        public void Show(TileTab tab)
        {
            if (!_tabs.ContainsKey(tab)) tab = TileTab.Look;
            Commit();
            if (tab != Tab) Options?.Fold();      // or the other tabs would keep the height of what was open
            Tab = tab;
            foreach (var (key, (button, page)) in _tabs)
            {
                button.SetResourceReference(StyleProperty, key == tab ? "TabOn" : "Tab");
                page.Visibility = key == tab ? Visibility.Visible : Visibility.Hidden;
            }
        }

        public ReadingName NameLine { get; }

        public OpacityLine TileLine { get; }
        public Slider TileOpacity => TileLine.Slider;

        /// <summary>Lets the tile follow the global opacity again; greyed out while it does.</summary>
        public Button AutoButton => TileLine.Reset;

        /// <summary>Whether this tile's text and bars fade along with it; <see cref="FadeAutoButton"/> lets it follow the global setting again.</summary>
        public SwitchBox TileFade { get; }
        public Button FadeAutoButton { get; }
        public SettingNote FadeNote => _fadeNote;

        /// <summary>The background of the overlay the reading is in.</summary>
        public OpacityLine BackgroundLine { get; }
        public Slider BackgroundOpacity => BackgroundLine.Slider;

        /// <summary>Null for the WireView checks, which have none.</summary>
        public ReadingOptions? Options { get; }
        public TextBlock LimitsNote { get; } = Small("Limits are global: the same in every layout.");
        public IReadOnlyList<Button> SizeButtons => _sizes;
        public TextBlock DesignText { get; } = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center, MinWidth = DesignWidth };

        /// <summary>Room for the longest name, so the arrows stay under the mouse while it steps through the designs.</summary>
        internal const double DesignWidth = 196;
        public Button PreviousDesign { get; }
        public Button NextDesign { get; }
        public Button SwapButton { get; }
        public Button RemoveButton { get; }

        /// <summary>Null when it was not opened from another menu.</summary>
        public Button? BackButton { get; }

        /// <summary>The numbers of the overlays, with the one the reading is in; there while there are several.</summary>
        public Border OverlayLine { get; }
        public Border OverlayTrack { get; } = new Border();
        public IReadOnlyList<Button> OverlayButtons => _overlays;
        private readonly List<Button> _overlays = new List<Button>();

        /// <summary>Gives every tile the opacity of this one.</summary>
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
            static Visibility Seen(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
            _sizeLine.Visibility = TileLine.Visibility = _fadeLine.Visibility = _allLine.Visibility = Seen(tiles);
            ShowOverlays();
            UseForAllButton.IsEnabled = _layout.AllTiles().Any(t => t.Opacity != null);
            BackgroundLine.SetResourceReference(StyleProperty, tiles ? "Line" : "FirstLine");
            _designLine.Visibility = _swapLine.Visibility = Seen(tiles && tile!.HasChoice);
            if (tile != null) SwapButton.SetBinding(IsEnabledProperty, new System.Windows.Data.Binding(nameof(tile.CanSwap)) { Source = tile });      // known once the tile is drawn
            if (Options != null)
            {
                _colour.Fill = FaultViewModel.Frozen(_style.Style.Normal);
                _alarmDot.Visibility = Seen(tiles && _overlay.Alerts.AlarmOn(Id));
            }
            if (_options != null)
            {
                int piece = _layout.PieceOf(Id);
                bool several = _layout.PieceCount > 1;
                var own = _layout.OwnOpacityOf(piece);
                BackgroundLine.Name = several ? $"Overlay {piece + 1} background" : "Overlay background";
                BackgroundLine.Show(own ?? _options.Opacity, own != null, several);
            }
            TileLine.Show(tile?.Opacity ?? _options?.BoxOpacity ?? _overlay.TileOpacity, tile?.Opacity != null);
            if (!tiles) return;
            TileFade.IsChecked = tile!.Fade ?? _options?.FadeBoxContent ?? _overlay.FadeBoxContent;
            FadeAutoButton.IsEnabled = tile.Fade != null;
            _fadeNote.Show(tile.Fade != null);
            for (int i = 0; i < Sizes.Length; i++) Mark(_sizes[i], tile.SizeText == Sizes[i].Letter);
            int count = BoxDesigns.Count(Id);
            string name = BoxDesigns.Name(BoxDesigns.At(BoxDesigns.For(Id, tile.Variant), tile.Shown));      // in a small tile the name of its sign
            DesignText.Text = $"{name} \u00B7 {Math.Min(tile.Variant, count - 1) + 1} of {count}";
        }

        protected override void Undone() => Refresh();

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
