using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The Readings menu: what is on the overlay at the top, everything else folded into its category, and at the bottom where the readings come from. Which
    /// readings show belongs to the layout, and waits for Save while Settings is open.
    /// </summary>
    public sealed class ReadingsPanel : SideMenu
    {
        private const string Sources = "sources";
        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly ISet<string> _open;
        private readonly Dictionary<string, ReadingRow> _rows = new();
        private readonly List<(FrameworkElement Heading, TextBlock Words, StackPanel Rows)> _overlays = new();
        private readonly Dictionary<ComponentGroup, (Border Card, TextBlock More, StackPanel Rows, IReadOnlyList<string> Ids)> _categories = new();
        private readonly Dictionary<string, (Button Button, OpenMark Mark, UIElement Inside)> _folds = new();
        private readonly TextBlock _nothingOn = Small("Nothing yet. Open a category below and switch a reading on."), _nothingLeft = Small("Every reading is on the overlay.");
        private readonly Border _nothingLeftCard;
        private bool _syncing;

        /// <param name="open">What is folded open. The caller keeps it, for coming back from the menu of a reading.</param>
        /// <param name="openReading">Opens the menu of a reading.</param>
        public ReadingsPanel(OverlayViewModel overlay, ISet<string> open, Action<string> openReading, Action<HotSpotProvider>? chooseHotSpot = null, Action? setUpFps = null, Action? undoFpsSetup = null)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _open = open;
            Heading = "Readings";
            foreach (var info in ComponentCatalog.Groups().SelectMany(g => g.Items)) _rows[info.Id] = new ReadingRow(overlay, info, openReading);

            var all = new StackPanel();
            FpsCard.Margin = new Thickness(14, 0, 14, 2);
            FpsCard.SetUpClicked += () => setUpFps?.Invoke();
            all.Children.Add(FpsCard);

            // On the overlay
            all.Children.Add(Section("On the overlay"));
            var on = new StackPanel { Children = { _nothingOn } };
            _nothingOn.Margin = new Thickness(0, 9, 0, 9);
            for (int piece = 0; piece < LayoutPieces.Max; piece++)
            {
                var words = new TextBlock { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
                var heading = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 2), Children = { Number(piece + 1), words } };
                var rows = new StackPanel();
                on.Children.Add(heading);
                on.Children.Add(rows);
                _overlays.Add((heading, words, rows));
            }
            all.Children.Add(Card(on));

            // More readings
            all.Children.Add(Section("More readings"));
            foreach (var group in ComponentCatalog.Groups().SelectMany(g => g.Items).GroupBy(ComponentCatalog.CardOf))
            {
                var rows = new StackPanel();
                var inside = new StackPanel { Margin = new Thickness(OpenMark.Room, 0, 0, 6), Children = { rows } };
                if (group.Key == ComponentGroup.WvpPower) inside.Children.Insert(0, PinsNote);
                if (group.Key == ComponentGroup.WvpTemps) inside.Children.Insert(0, BoardNote);
                if (group.Key == ComponentGroup.Performance) inside.Children.Add(FpsLine = Line("FPS is not set up yet", GoToFpsButton = new Button { Content = "Go to setup", VerticalAlignment = VerticalAlignment.Center }, Small("The steps are at the top of this menu")));
                var more = Small();
                var card = Fold(group.Key.ToString(), ComponentCatalog.GroupTitle(group.Key), inside, more);
                _folds[group.Key.ToString()].Button.ToolTip = ComponentCatalog.GroupNote(group.Key);
                _categories[group.Key] = (card, more, rows, group.Select(i => i.Id).ToList());
                all.Children.Add(card);
            }
            GoToFpsButton!.Click += (_, __) => ShowFpsSetup();
            _nothingLeft.Margin = new Thickness(0, 9, 0, 9);
            all.Children.Add(_nothingLeftCard = Card(_nothingLeft));

            // Where readings come from
            HotSpotBox = new ComboBox
            {
                Width = 130, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ItemsSource = new[] { "GPU-Z", "HWiNFO64", "AIDA64" },
                ToolTip = "A program you run that reads more from the graphics card. GPU-Z: keep it running. HWiNFO64: switch on Shared Memory Support. AIDA64: switch on shared memory.",
            };
            AutomationProperties.SetName(HotSpotBox, "GPU tool");
            HotSpotBox.SelectionChanged += (_, __) => { if (!_syncing && HotSpotBox.SelectedIndex >= 0) chooseHotSpot?.Invoke((HotSpotProvider)HotSpotBox.SelectedIndex); };
            FpsUndoButton = new Button { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            FpsUndoButton.Click += (_, __) => undoFpsSetup?.Invoke();
            var undo = new DockPanel();
            DockPanel.SetDock(FpsUndoButton, Dock.Right);
            undo.Children.Add(FpsUndoButton);
            undo.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { FpsUndoText, FpsUndoNote } });
            FpsUndoLine = new Border { Child = undo };
            FpsUndoLine.SetResourceReference(StyleProperty, "Line");
            var sources = Fold(Sources, "Where readings come from", new StackPanel { Children = { PinPanel, Line("GPU readings", GpuSourceText, Small("From the driver of your graphics card, or from Windows")), Line("GPU tool", HotSpotBox, Small("For Hot Spot, and for power readings when there is no pin source")), FpsUndoLine } });
            sources.Margin = new Thickness(14, 10, 14, 12);
            all.Children.Add(sources);

            Build(null, all);
            all.RequestBringIntoView += (_, e) => { if (_keepsStill) e.Handled = true; };      // before it gets to the scroller
            PinPanel.Attach(overlay);
            ShowSources();
            ShowFps();
            Refresh();

            _layout.Changed += Refresh;
            _overlay.StylesChanged += Refresh;
            _overlay.AlertSettingsChanged += Refresh;
            _overlay.PropertyChanged += OnOverlayChanged;
            Closed += (_, __) =>
            {
                _layout.Changed -= Refresh;
                _overlay.StylesChanged -= Refresh;
                _overlay.AlertSettingsChanged -= Refresh;
                _overlay.PropertyChanged -= OnOverlayChanged;
            };
        }

        public FpsSetupCard FpsCard { get; } = new FpsSetupCard();
        public PinSourcePanel PinPanel { get; } = new PinSourcePanel();
        public ComboBox HotSpotBox { get; }

        /// <summary>The driver the GPU readings come from, or Windows.</summary>
        public TextBlock GpuSourceText { get; } = new TextBlock { VerticalAlignment = VerticalAlignment.Center };

        /// <summary>In the category of FPS while its setup, at the top of the menu, is still to be done: that may be out of sight.</summary>
        public Border? FpsLine { get; }
        public Button? GoToFpsButton { get; }

        /// <summary>The way back out of the FPS setup.</summary>
        public Border FpsUndoLine { get; }
        public TextBlock FpsUndoText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap };
        public TextBlock FpsUndoNote { get; } = Small();
        public Button FpsUndoButton { get; }

        /// <summary>Why the connector's or the WireView's readings have no numbers, or some of them.</summary>
        public TextBlock PinsNote { get; } = Small();
        public TextBlock BoardNote { get; } = Small();

        public ReadingRow Row(string id) => _rows[id];

        /// <summary>The readings listed under one overlay, in order.</summary>
        public IReadOnlyList<string> Shown(int piece) => Ids(_overlays[piece].Rows);

        /// <summary>The readings that are off, in a category.</summary>
        public IReadOnlyList<string> Off(ComponentGroup category) => Ids(_categories[category].Rows);

        private IReadOnlyList<string> Ids(Panel rows) => rows.Children.Cast<ReadingRow>().Select(r => _rows.First(p => p.Value == r).Key).ToList();

        /// <summary>The line that opens a category; not on screen when nothing is left in it.</summary>
        public Button Category(ComponentGroup category) => _folds[category.ToString()].Button;
        public string CountText(ComponentGroup category) => _categories[category].More.Text;
        public Button SourcesButton => _folds[Sources].Button;

        /// <summary>The FPS card in sight.</summary>
        public void ShowFpsSetup() => Scroll!.ScrollToTop();

        private static TextBlock Section(string text)
        {
            var title = new TextBlock { Text = text };
            title.SetResourceReference(StyleProperty, "CardTitle");
            title.Margin = new Thickness(16, 4, 14, 6);
            return title;
        }

        private Border Fold(string key, string title, UIElement inside, TextBlock? more = null)
        {
            var mark = new OpenMark();
            var line = new DockPanel { Children = { mark } };
            if (more != null) { DockPanel.SetDock(more, Dock.Right); more.VerticalAlignment = VerticalAlignment.Center; line.Children.Add(more); }
            line.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var button = new Button { Content = line, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 3, 0, 3) };
            button.SetResourceReference(StyleProperty, "OpenLine");
            _folds[key] = (button, mark, inside);
            void Show()
            {
                mark.IsOpen = _open.Contains(key);
                inside.Visibility = mark.IsOpen ? Visibility.Visible : Visibility.Collapsed;
                AutomationProperties.SetName(button, title + (mark.IsOpen ? ", open" : ", closed"));
            }
            button.Click += (_, __) => { if (!_open.Remove(key)) _open.Add(key); Show(); };
            Show();
            var card = Card(new StackPanel { Children = { button, inside } });
            card.Margin = new Thickness(14, 0, 14, 6);
            return card;
        }

        /// <summary>The number of an overlay, as beside the overlay itself.</summary>
        private static Border Number(int number) => new Border
        {
            Width = 20, Height = 20, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 8, 0), Background = FaultViewModel.Frozen("#17A9E1"),
            Child = new TextBlock { Text = number.ToString(), FontSize = 12, FontWeight = FontWeights.Bold, Foreground = FaultViewModel.Frozen("#0B131B"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };

        private void Refresh()
        {
            if (IsClosing || IsUndoing) return;
            SyncUndo();
            foreach (var row in _rows.Values) row.Refresh();      // a probe's name belongs to the layout
            var held = _rows.Values.FirstOrDefault(r => r.Switch.IsKeyboardFocused);
            int count = _layout.PieceCount, on = 0;
            for (int piece = 0; piece < _overlays.Count; piece++)
            {
                var (heading, words, rows) = _overlays[piece];
                var ids = piece < count ? _layout.ReadingsOf(piece) : Array.Empty<string>();
                on += ids.Count;
                heading.Visibility = count > 1 && piece < count ? Visibility.Visible : Visibility.Collapsed;
                words.Text = $"Overlay {piece + 1}" + (piece < count && _layout.IsHidden(piece) ? ", hidden" : "");
                Fill(rows, ids);
            }
            bool left = false;
            foreach (var (card, more, rows, ids) in _categories.Values)
            {
                var off = ids.Where(id => !_layout.IsEnabled(id)).ToList();
                left |= off.Count > 0;
                card.Visibility = off.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                more.Text = $"{off.Count} more";
                Fill(rows, off);
            }
            _nothingOn.Visibility = on == 0 ? Visibility.Visible : Visibility.Collapsed;
            _nothingLeftCard.Visibility = left ? Visibility.Collapsed : Visibility.Visible;
            if (held != null) KeepKeyboardOn(held);
        }

        /// <summary>A line that went to the other list takes the keyboard along, or leaves it on the category it went into when that is closed. The list stays where it is.</summary>
        private void KeepKeyboardOn(ReadingRow row)
        {
            _keepsStill = true;
            UpdateLayout();
            if (row.Switch.IsVisible) row.Switch.Focus();
            else Category(ComponentCatalog.CardOf(ComponentCatalog.Find(_rows.First(r => r.Value == row).Key)!)).Focus();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, () => _keepsStill = false);      // Windows looks at the focus once more by itself
        }

        private bool _keepsStill;

        private void Fill(Panel into, IReadOnlyList<string> ids)
        {
            var rows = ids.Select(id => _rows[id]).ToList();
            if (into.Children.Cast<UIElement>().SequenceEqual(rows)) return;
            into.Children.Clear();
            foreach (var row in rows)
            {
                (row.Parent as Panel)?.Children.Remove(row);
                into.Children.Add(row);
            }
        }

        protected override void Undone() => Refresh();

        private void OnOverlayChanged(object? sender, PropertyChangedEventArgs e)
        {
            PinPanel.OnOverlayChanged(e);
            if (e.PropertyName is nameof(OverlayViewModel.FpsStatus) or nameof(OverlayViewModel.FpsSetupRequested) or nameof(OverlayViewModel.FpsChange)) ShowFps();
            if (e.PropertyName is nameof(OverlayViewModel.PinsFrom) or nameof(OverlayViewModel.WireViewConnected) or nameof(OverlayViewModel.StatusText) or nameof(OverlayViewModel.HotSpotProvider) or nameof(OverlayViewModel.GpuSource)) ShowSources();
        }

        private void ShowSources()
        {
            _syncing = true;
            HotSpotBox.SelectedIndex = (int)_overlay.HotSpotProvider;
            _syncing = false;
            GpuSourceText.Text = _overlay.GpuSource;
            static void Say(TextBlock note, string text)
            {
                note.Text = text;
                note.Margin = new Thickness(0, 0, 0, 4);
                note.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            Say(PinsNote, _overlay.PinsFrom != PinsFrom.None ? "" : $"No pin source. Total Power, Total Current and Average Voltage come from {_overlay.ToolName}; the others stay empty.");
            Say(BoardNote, !_overlay.WireViewConnected ? "These come only from a WireView connected over USB" : _overlay.WireViewModel?.StartsWith("WireView II") == true ? "A WireView II has no probes" : "");
        }

        private void ShowFps()
        {
            var status = _overlay.FpsStatus;
            bool failed = _overlay.FpsChange == FpsChange.Failed;

            double Room() => FpsCard.IsVisible ? FpsCard.ActualHeight + FpsCard.Margin.Bottom : 0;
            double before = Room(), offset = Scroll!.VerticalOffset;
            FpsCard.Show(status, failed);
            if (offset > 0 && FpsCard.IsVisible != before > 0)   // the switch that was just clicked, further down, stays under the pointer
            {
                Scroll.UpdateLayout();
                Scroll.ScrollToVerticalOffset(offset + Room() - before);
            }
            FpsLine!.Visibility = status is SetupStatus.NeedsSetup or SetupStatus.NeedsSignOut ? Visibility.Visible : Visibility.Collapsed;

            bool allowed = _overlay.FpsSetupRequested || _overlay.FpsInGroup;
            var (text, note, button) = status != SetupStatus.Ready ? ("", "", "")
                : _overlay.FpsChange == FpsChange.Undone ? ("FPS permission removed", "FPS stops working after you sign out of Windows", "")
                : !allowed ? ("", "", "")
                : failed ? ("FPS permission is on", "That didn't go through. Try again and choose Yes. Already undone? Sign out of Windows and back in.", "Try again")
                : ("FPS permission is on", $"Your account is in {FpsSetup.GroupName()}. Other FPS tools may use this too.", "Undo FPS setup");
            FpsUndoLine.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            FpsUndoText.Text = text;
            FpsUndoNote.Text = note;
            if (failed && status == SetupStatus.Ready) FpsUndoNote.Foreground = FpsSetupCard.FailedColour; else FpsUndoNote.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            FpsUndoButton.Content = button;
            FpsUndoButton.Visibility = button.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
