using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The pages in the settings window's sidebar.</summary>
    public enum SettingsPage { Layout, Boxes, Appearance, Alerts, Controls, Help, About }

    /// <summary>The settings window: the layout being edited, its boxes, the overlay's own options, Help and About.</summary>
    public partial class LayoutEditorWindow : Window
    {
        private readonly CustomLayoutViewModel _vm;
        private readonly Dictionary<string, CheckBox> _boxes = new Dictionary<string, CheckBox>();
        private bool _syncing;
        private readonly Dictionary<ComponentGroup, Expander> _groups = new Dictionary<ComponentGroup, Expander>();
        private readonly Dictionary<ComponentGroup, (TextBlock Count, List<string> Ids)> _counts = new Dictionary<ComponentGroup, (TextBlock, List<string>)>();

        /// <summary>The collapsible cards, in the order shown.</summary>
        public IReadOnlyDictionary<ComponentGroup, Expander> GroupPanels => _groups;

        /// <summary>The "2 of 4" text on a card's header.</summary>
        public string CountText(ComponentGroup group) => _counts[group].Count.Text;

        private readonly Dictionary<ComponentGroup, (TextBlock Source, TextBlock Device)> _labels = new Dictionary<ComponentGroup, (TextBlock, TextBlock)>();

        /// <summary>The coloured label on a card's header saying where its readings come from; empty for none.</summary>
        public string SourceText(ComponentGroup group) => _labels[group].Source.Text;

        /// <summary>The name of the device a card is about (the graphics card, the processor); empty for none.</summary>
        public string DeviceText(ComponentGroup group) => _labels[group].Device.Text;
        private readonly Dictionary<string, TextBlock> _notes = new Dictionary<string, TextBlock>();
        /// <summary>Why the WireView card has no numbers, or some of them.</summary>
        public TextBlock? BoardNote { get; private set; }

        public string NoteText(string id) => _notes[id].Text;
        private readonly OverlayViewModel? _overlay;
        private readonly Action<HotSpotProvider>? _chooseHotSpot;

        /// <summary>Asked before unsaved changes would be lost: true saves them, false drops them, null stops what was about to happen.</summary>
        public Func<string, bool?> AskSave { get; set; }

        /// <summary>Confirms deleting a layout; replaceable for tests.</summary>
        public Func<string, bool> AskDelete { get; set; }

        /// <summary>Yes/No question asked by Done: lock the overlay, and do the same from now on?</summary>
        public Func<LockAnswer> AskLock { get; set; }

        /// <summary>The last line of the Game performance card; null when the editor has no overlay.</summary>
        public Border? FpsLine { get; private set; }
        public TextBlock? FpsLineText { get; private set; }
        public TextBlock? FpsLineNote { get; private set; }
        public Button? FpsLineButton { get; private set; }

        public LayoutEditorWindow(CustomLayoutViewModel vm, OverlayViewModel? overlay = null, Action<HotSpotProvider>? chooseHotSpot = null,
            Action? setUpFps = null, Action? undoFpsSetup = null, IOverlayOptions? options = null,
            SettingsPage page = SettingsPage.Layout)
        {
            _options = options;
            _vm = vm;
            _overlay = overlay;
            _chooseHotSpot = chooseHotSpot;
            AskSave = question => Ask(new QuestionWindow("Save layout", question, _saveNote));
            AskDelete = question => Ask(new QuestionWindow("Delete layout", question, "This can\u2019t be undone.", "Delete", no: null, danger: true)) == true;
            AskLock = () =>
            {
                var prompt = new LockPromptWindow { Owner = this };
                prompt.ShowDialog();
                return prompt.Answer;
            };
            InitializeComponent();
            AddStartButtons();
            _shortest = Height = Math.Min(Height, SystemParameters.WorkArea.Height - 24);   // no taller than the screen allows
            _savedTimer.Tick += (_, __) => HideSaved();
            Closed += (_, __) => _savedTimer.Stop();
            PageHelp.PageWanted += ShowPage;
            if (_overlay != null)
            {
                GpuToolCard.Visibility = Visibility.Visible;
                HotSpotBox.ItemsSource = new[] { "GPU-Z", "HWiNFO64", "AIDA64" };
                ShowGpuTool();
                PinPanel.Attach(_overlay);
            }
            foreach (var (group, items) in ComponentCatalog.Groups())
            {
                foreach (var info in items)
                {
                    // Hot Spot (another tool feeds it) joins the GPU's card.
                    var card = ComponentCatalog.CardOf(info);
                    if (!_groups.ContainsKey(card)) AddCard(card);
                    ((StackPanel)_groups[card].Content).Children.Add(MakeRow(info));
                    _counts[card].Ids.Add(info.Id);
                }
            }
            if (_overlay != null && _groups.TryGetValue(ComponentGroup.Performance, out var performance))
            {
                FpsCard.SetUpClicked += () => setUpFps?.Invoke();
                AddFpsLine((StackPanel)performance.Content, undoFpsSetup);
                UpdateFpsSetup();
            }
            if (_overlay != null && _groups.TryGetValue(ComponentGroup.WvpPower, out var connector))
                ((StackPanel)connector.Content).Children.Add(new TextBlock
                {
                    Text = "Without a pin source, the totals are read from the GPU tool above", FontSize = 11, Opacity = 0.65,
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0),
                });
            if (_overlay != null && _groups.TryGetValue(ComponentGroup.WvpTemps, out var board))
            {
                BoardNote = new TextBlock { FontSize = 11, Opacity = 0.65, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 4) };
                ((StackPanel)board.Content).Children.Insert(0, BoardNote);
            }
            UpdateConnectorSources();
            UpdateGpuSource();
            if (_overlay != null) BarList.Attach(_overlay);
            // Decided once: afterwards only a click on a header opens or closes a card.
            foreach (var pair in _groups) pair.Value.IsExpanded = _counts[pair.Key].Ids.Exists(_vm.IsEnabled);
            Sync();
            _vm.Changed += Sync;
            _vm.PropertyChanged += OnEditedPiece;
            if (_overlay != null)
            {
                NavAlerts.Visibility = Visibility.Visible;
                WatchList.Attach(_overlay);
                SharedTiming.Attach(_overlay);
                _overlay.SettingWanted += ShowSetting;
                Closed += (_, __) => _overlay.SettingWanted -= ShowSetting;
                SyncAlerts();
                _overlay.AlertSettingsChanged += SyncAlerts;
                _overlay.StylesChanged += WatchList.Refresh;
                _overlay.StylesChanged += SyncAlertPicture;
                AlertPicture.IsVisibleChanged += (_, __) => SyncAlertPicture();
                _vm.Changed += SyncAlerts;   // ticking a box changes how many are watched
                IsVisibleChanged += (_, __) => SyncSpot();
                Closed += (_, __) => { _overlay.AlertSettingsChanged -= SyncAlerts; _vm.Changed -= SyncAlerts; _overlay.StylesChanged -= WatchList.Refresh; _overlay.StylesChanged -= SyncAlertPicture; };
            }
            if (_options != null)
            {
                NavAppearance.Visibility = NavControls.Visibility = Visibility.Visible;
                Hotkeys.Attach(_options);
                PageAbout.Attach(_options);
                Closed += (_, __) => Hotkeys.Stop();
                SyncOptions();
                _options.Changed += SyncOptions;
                Closed += (_, __) => _options.Changed -= SyncOptions;
            }
            Closing += (_, e) => { CommitNames(); SideMenu?.Close(); if (!SaveOrDiscard(leaving: true)) e.Cancel = true; };
            Closed += (_, __) => { _vm.Changed -= Sync; _vm.PropertyChanged -= OnEditedPiece; _vm.EndEdit(); _vm.MarkedGroup = null; foreach (var row in _rows.Values) row.Show(false); };
            if (_overlay != null)
            {
                _overlay.PropertyChanged += OnOverlayChanged;
                _overlay.StylesChanged += RefreshReadings;
                _overlay.AlertSettingsChanged += RefreshReadings;
                Closed += (_, __) => { _overlay.PropertyChanged -= OnOverlayChanged; _overlay.StylesChanged -= RefreshReadings; _overlay.AlertSettingsChanged -= RefreshReadings; };
            }
            ShowUsage();
            ShowPage(page);
        }

        private readonly double _shortest;      // the height it opens at

        /// <summary>The bottom edge follows the pointer, down to the bottom of the screen.</summary>
        private void OnHeightDrag(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
        {
            double room = PlacementMath.PickArea(Bounds(this), MainWindow.WorkAreasDip()).Bottom - Top;
            Height = Math.Max(_shortest, Math.Min(Height + e.VerticalChange, room));
        }

        private readonly System.Windows.Threading.DispatcherTimer _savedTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };

        /// <summary>Says for a few seconds that a change is saved. Changes that still wait for Save go first.</summary>
        public void ShowSaved()
        {
            if (_vm.HasUnsavedChanges) return;
            SavedNote.Visibility = Visibility.Visible;
            _savedTimer.Stop();
            _savedTimer.Start();
        }

        private void HideSaved()
        {
            _savedTimer.Stop();
            SavedNote.Visibility = Visibility.Collapsed;
        }

        /// <summary>Keeps the sidebar's processor and memory numbers current while the window is open.</summary>
        private void ShowUsage()
        {
            var usage = new AppUsage();
            UsageMemory.Text = AppUsage.MemoryText(AppUsage.MemoryMB());
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (_, __) =>
            {
                timer.Interval = TimeSpan.FromSeconds(2);   // the first number comes sooner
                UsageProcessor.Text = AppUsage.PercentText(usage.ProcessorPercent());
                UsageMemory.Text = AppUsage.MemoryText(AppUsage.MemoryMB());
            };
            timer.Start();
            Closed += (_, __) => timer.Stop();
        }

        /// <summary>The page on show.</summary>
        public SettingsPage Page { get; private set; }

        /// <summary>True once Layout or Readings was shown. The other pages leave the layout and the lock alone, so editing waits for this, and then lasts
        /// until the window closes.</summary>
        public bool EditingStarted { get; private set; }

        /// <summary>The first page that edits the layout was opened, after the window itself was.</summary>
        public event Action? EditingBegan;

        private bool _overlayWanted;

        /// <summary>The first page other than Help and About was opened, after the window itself was: what is changed there should be seen on the overlay.</summary>
        public event Action? OverlayWanted;

        /// <summary>Help and About: nothing to change there.</summary>
        public static bool OnlyRead(SettingsPage page) => page is SettingsPage.Help or SettingsPage.About;

        /// <summary>The pages that change the layout itself.</summary>
        public static bool Edits(SettingsPage page) => page is SettingsPage.Layout or SettingsPage.Boxes;

        private RadioButton NavFor(SettingsPage page) => page switch
        {
            SettingsPage.Boxes => NavBoxes,
            SettingsPage.Appearance => NavAppearance,
            SettingsPage.Alerts => NavAlerts,
            SettingsPage.Controls => NavControls,
            SettingsPage.Help => NavHelp,
            SettingsPage.About => NavAbout,
            _ => NavLayout,
        };

        public void ShowPage(SettingsPage page) => NavFor(page).IsChecked = true;   // OnNav does the rest

        private void OnNav(object sender, RoutedEventArgs e)
        {
            CommitNames();   // a name still being typed counts, as it does when the window closes
            foreach (var (page, body) in new (SettingsPage, FrameworkElement)[]
                { (SettingsPage.Layout, PageLayout), (SettingsPage.Boxes, PageBoxes), (SettingsPage.Appearance, PageAppearance),
                  (SettingsPage.Alerts, PageAlerts), (SettingsPage.Controls, PageControls), (SettingsPage.Help, PageHelp), (SettingsPage.About, PageAbout) })
            {
                bool shown = NavFor(page) == sender;
                body.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
                if (shown) Page = page;
            }
            PageScroll.ScrollToTop();
            SyncSpot();
            if (!OnlyRead(Page)) WantOverlay();
            if (Edits(Page)) StartEditing();
        }

        private void WantOverlay()
        {
            if (_overlayWanted) return;
            _overlayWanted = true;
            OverlayWanted?.Invoke();
        }

        /// <summary>Starts editing the layout, whichever page is open; it lasts until the window closes.</summary>
        public void StartEditing()
        {
            WantOverlay();
            if (EditingStarted) return;
            EditingStarted = true;
            _vm.BeginEdit();
            EditingBegan?.Invoke();
        }

        // ---- The options of a reading clicked on the overlay ---------------------------------------------

        private Rect _panelReading;
        private Point? _panelSpot;      // where the user put it; the options opened after it go there too, until Settings closes

        /// <summary>The menu of a tile or an overlay that is open beside the overlay; null for none.</summary>
        public SideMenu? SideMenu { get; private set; }
        public ReadingPanel? Panel => SideMenu as ReadingPanel;
        public OverlayPanel? OverlayPanel => SideMenu as OverlayPanel;

        /// <summary>Puts one overlay back at its starting place and size.</summary>
        public Action<int>? ResetOverlay { get; set; }

        /// <summary>Asks whether to remove one overlay, and does it.</summary>
        public Action<int>? RemoveOverlay { get; set; }

        /// <summary>Opens a reading's options beside the overlay, in place of the ones that were open. Both places are in the overlay's own screen units.</summary>
        public void ShowReading(string id, Rect reading, Rect overlay)
        {
            _panelReading = reading;
            if (Panel?.Id == id) { Panel.Activate(); return; }
            var tab = Panel?.Tab ?? TileTab.Look;      // comparing tiles, one stays on the same tab
            SideMenu?.Close();
            _vm.ChosenReading = id;
            var panel = new ReadingPanel(_overlay!, id, _options);
            panel.Show(tab);
            Open(panel, overlay);
        }

        /// <summary>Opens the settings of one overlay beside it.</summary>
        public void ShowOverlay(int piece, Rect overlay)
        {
            _panelReading = overlay;
            if (OverlayPanel?.Piece == piece) { SideMenu!.Activate(); return; }
            SideMenu?.Close();
            Open(new OverlayPanel(_overlay!, piece, _options, ResetOverlay, RemoveOverlay), overlay);
        }

        private void Open(SideMenu menu, Rect overlay)
        {
            menu.Owner = this;
            SideMenu = menu;
            menu.Closed += (_, __) =>
            {
                if (SideMenu != menu) return;
                SideMenu = null;
                _vm.ChosenReading = null;
            };
            menu.Moved += () => _panelSpot = new Point(menu.Left, menu.Top);
            menu.Open(overlay, _panelReading, Bounds(this), _panelSpot);
        }

        /// <summary>Goes to a global setting and lights it up for a moment.</summary>
        public void ShowSetting(GlobalSetting setting)
        {
            ShowPage(setting switch { GlobalSetting.AlarmTiming => SettingsPage.Alerts, GlobalSetting.OverlayFormats => SettingsPage.Layout, _ => SettingsPage.Appearance });
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            UpdateLayout();
            FrameworkElement line = setting switch { GlobalSetting.BackgroundOpacity => PanelLine, GlobalSetting.TileOpacity => BoxLine, GlobalSetting.FadeTiles => FadeLine, GlobalSetting.OverlayFormats => FormatsLine, _ => SharedTiming };
            line.BringIntoView();
            var light = new SolidColorBrush(Color.FromRgb(0x17, 0xA9, 0xE1)) { Opacity = 0 };
            if (line is Border border) border.Background = light; else ((System.Windows.Controls.Panel)line).Background = light;
            var fade = new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames { FillBehavior = System.Windows.Media.Animation.FillBehavior.Stop };
            foreach (var (at, value) in new[] { (0.0, 0.35), (1.0, 0.35), (1.8, 0.0) })
                fade.KeyFrames.Add(new System.Windows.Media.Animation.LinearDoubleKeyFrame(value, System.Windows.Media.Animation.KeyTime.FromTimeSpan(TimeSpan.FromSeconds(at))));
            light.BeginAnimation(Brush.OpacityProperty, fade);
            Highlighted = line;
        }

        /// <summary>The line a link went to last.</summary>
        public FrameworkElement? Highlighted { get; private set; }

        /// <summary>The overlay changed size: options it now covers move aside, unless the user chose their place.</summary>
        public void KeepPanelClear(Rect overlay)
        {
            if (_panelSpot == null && SideMenu is { } panel && Bounds(panel).IntersectsWith(overlay)) panel.Place(overlay, _panelReading, Bounds(this));
        }

        private static Rect Bounds(Window w) => new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight);

        /// <summary>Marks the chosen one of a few options.</summary>
        private void Choose(Button button, bool on) => button.Style = (Style)FindResource(on ? "SegmentOn" : "Segment");

        private readonly IOverlayOptions? _options;
        private bool _showingOptions = true;   // building the sliders moves them to their minimum, which is not a choice

        /// <summary>Puts the current values on the Appearance and hotkey cards.</summary>
        private void SyncOptions()
        {
            var o = _options!;
            _showingOptions = true;   // showing a value must not set it again
            PanelSlider.Value = o.Opacity;
            BoxSlider.Value = o.BoxOpacity;
            CloseWaitSlider.Value = o.CloseWaitSeconds;
            FadeBox.IsChecked = o.FadeBoxContent;
            PcNameBox.IsChecked = OverlayNameBox.IsEnabled = o.ShowPcName;
            FlowingBox.IsChecked = o.FlowingGraphs;
            GridBox.IsChecked = o.GraphGrid;
            HideHeaderBox.IsChecked = o.HideHeader;
            WakeSlider.Value = o.WakeSeconds;
            WakeLine.Visibility = o.HideHeader ? Visibility.Visible : Visibility.Collapsed;
            if (!OverlayNameBox.IsKeyboardFocused) OverlayNameBox.Text = o.OverlayName;   // a name still being typed stays
            foreach (var button in new[] { Decimals1, Decimals2, Decimals3 })
                Choose(button, int.Parse((string)button.Tag) == o.Decimals);
            foreach (var button in new[] { MotionSmooth, MotionBalanced, MotionOff })
                Choose(button, int.Parse((string)button.Tag) == (int)o.GraphMotion);
            foreach (var button in new[] { LookFlat, LookDepth, LookGlow })
                Choose(button, int.Parse((string)button.Tag) == (int)o.Look);
            foreach (var button in new[] { DoneAsks, DoneLocks, DoneLeaves })
                Choose(button, int.Parse((string)button.Tag) == (int)o.LockWhenDone);
            SyncOpacities();
            Hotkeys.Sync();
            PageAbout.Sync();
            PageHelp.SetHotkeys(o.VisibleHotkey ?? "", o.LockHotkey ?? "");
            SyncHelpTimes();
            _showingOptions = false;
        }

        private readonly List<OverlayLine> _overlayLines = new();

        /// <summary>The overlays of a layout with several, each with a switch that hides it.</summary>
        public IReadOnlyList<OverlayLine> OverlayLines => _overlayLines;

        private void SyncOverlayLines()
        {
            int count = _vm.PieceCount > 1 ? _vm.PieceCount : 0;
            while (_overlayLines.Count > count) { PiecesList.Children.Remove(_overlayLines[^1]); _overlayLines.RemoveAt(_overlayLines.Count - 1); }
            while (_overlayLines.Count < count)
            {
                int piece = _overlayLines.Count;
                _overlayLines.Add(new OverlayLine(piece + 1, (Style)FindResource("Switch"), on => _vm.SetHidden(piece, !on)));
                PiecesList.Children.Add(_overlayLines[^1]);
            }
            for (int p = 0; p < count; p++)
                _overlayLines[p].Show(!_vm.IsHidden(p), _vm.CanRemove(p), string.Join(", ", _vm.ReadingsOf(p).Select(_vm.TitleOf)));
        }

        private readonly List<OpacityLine> _each = new();

        /// <summary>The sliders of the single overlays.</summary>
        public IReadOnlyList<OpacityLine> EachOverlay => _each;

        /// <summary>Which tiles and overlays do not follow the sliders on the Appearance page.</summary>
        private void SyncOpacities()
        {
            if (_options == null) return;
            int count = _vm.PieceCount;
            var overlays = Enumerable.Range(0, count).Where(p => _vm.OwnOpacityOf(p) != null).Select(p => (p + 1).ToString()).ToList();
            PanelReset.IsEnabled = overlays.Count > 0;
            PanelReset.Visibility = EachPart.Visibility = count > 1 ? Visibility.Visible : Visibility.Collapsed;
            EachNote.Text = overlays.Count switch
            {
                0 => "All use the global setting",
                1 => $"Overlay {overlays[0]} has its own. Kept with this layout",
                _ => $"Overlays {string.Join(", ", overlays.Take(overlays.Count - 1))} and {overlays[^1]} have their own. Kept with this layout",
            };
            while (_each.Count > count) { EachLines.Children.Remove(_each[^1]); _each.RemoveAt(_each.Count - 1); }
            while (_each.Count < count)
            {
                int piece = _each.Count;
                _each.Add(new OpacityLine($"Overlay {piece + 1}", OverlaySettings.MinOpacity, "this overlay", value => _vm.SetOwnOpacity(piece, value), width: 190));
                EachLines.Children.Add(_each[^1]);
            }
            for (int p = 0; p < count; p++) _each[p].Show(_vm.OwnOpacityOf(p) ?? _options.Opacity, _vm.OwnOpacityOf(p) != null);

            var tiles = _vm.Tiles.Where(t => t.Opacity != null).ToList();
            BoxReset.IsEnabled = tiles.Count > 0;
            BoxNote.Text = tiles.Count switch { 0 => "Global, for every tile", 1 => $"Global. {_vm.TitleOf(tiles[0].Id)} has its own", _ => $"Global. {tiles.Count} tiles have their own" };
        }

        private void OnEach(object sender, RoutedEventArgs e)
        {
            EachMark.IsOpen = !EachMark.IsOpen;
            EachLines.Visibility = EachMark.IsOpen ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnPanelReset(object sender, RoutedEventArgs e) => _vm.ClearOwnOpacities();
        private void OnBoxReset(object sender, RoutedEventArgs e) => _vm.ClearTileOpacities();

        private void OnPanelOpacity(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_showingOptions && _options != null) _options.Opacity = e.NewValue;
        }

        private void OnBoxOpacity(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_showingOptions && _options != null) _options.BoxOpacity = e.NewValue;
        }

        private void OnCloseWait(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_showingOptions && _options != null) _options.CloseWaitSeconds = (int)Math.Round(e.NewValue);
        }

        private void OnFade(object sender, RoutedEventArgs e) => _options!.FadeBoxContent = FadeBox.IsChecked == true;
        private void OnPcName(object sender, RoutedEventArgs e) => _options!.ShowPcName = OverlayNameBox.IsEnabled = PcNameBox.IsChecked == true;

        private void OnFlowing(object sender, RoutedEventArgs e) => _options!.FlowingGraphs = FlowingBox.IsChecked == true;

        private void OnGrid(object sender, RoutedEventArgs e) => _options!.GraphGrid = GridBox.IsChecked == true;

        private void OnDecimals(object sender, RoutedEventArgs e)
        {
            _options!.Decimals = int.Parse((string)((Button)sender).Tag);
            SyncOptions();
        }

        private void OnOverlayName(object sender, RoutedEventArgs e) => CommitOverlayName();

        private void OnOverlayNameKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter) { CommitOverlayName(); e.Handled = true; }
        }

        private void CommitOverlayName()
        {
            if (_options == null || OverlayNameBox.Text == _options.OverlayName) return;
            _options.OverlayName = OverlayNameBox.Text;
            SyncOptions();
            OverlayNameBox.Text = _options.OverlayName;   // the cleaned name, or the PC name again
        }

        private void OnLockWhenDone(object sender, RoutedEventArgs e)
        {
            _options!.LockWhenDone = (Settings.LockWhenDone)int.Parse((string)((Button)sender).Tag);
            SyncOptions();
        }

        private void OnMotion(object sender, RoutedEventArgs e)
        {
            _options!.GraphMotion = (Settings.GraphMotion)int.Parse((string)((Button)sender).Tag);
            SyncOptions();
        }

        private void OnHideHeader(object sender, RoutedEventArgs e)
        {
            _options!.HideHeader = HideHeaderBox.IsChecked == true;
            SyncOptions();
        }

        private void OnWake(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_showingOptions && _options != null) _options.WakeSeconds = e.NewValue;
        }

        private void OnLook(object sender, RoutedEventArgs e)
        {
            _options!.Look = (Settings.BoxLook)int.Parse((string)((Button)sender).Tag);
            SyncOptions();
        }

        private void OnResetPosition(object sender, RoutedEventArgs e) => _options!.ResetPosition();

        private void SyncAlerts()
        {
            var alerts = _overlay!.Alerts;
            SyncHelpTimes();
            AlertBox.IsChecked = alerts.On;
            AlertOptions.Visibility = alerts.On ? Visibility.Visible : Visibility.Collapsed;
            TileAlarms.Visibility = alerts.On ? Visibility.Collapsed : Visibility.Visible;      // alert mode takes over, so only one of them is ever in use
            var alarms = _overlay.BoxesOnScreen().Where(id => Settings.AlertSettings.CanAlarm(id) && _overlay.ViewOf(id) == ReadingView.Tiles).ToList();
            AlarmCount.Text = !_overlay.ShowCustomTiles ? "This layout has no tiles: it is a bar or text"
                : $"On for {alarms.Count(alerts.AlarmOn)} of {alarms.Count} tiles. Click a reading to switch only its own";
            SharedTiming.Refresh();
            foreach (var button in new[] { AlertEverything, AlertTripped, AlertChosen })
                Choose(button, int.Parse((string)button.Tag) == (int)alerts.Show);
            foreach (var button in new[] { PlaceLeft, PlaceCenter, PlaceRight, PlaceOwn })
                Choose(button, int.Parse((string)button.Tag) == (int)alerts.Place);
            AlertPlaceRow.Visibility = alerts.Show == Settings.AlertShow.Everything ? Visibility.Collapsed : Visibility.Visible;   // the whole overlay has its own place
            PlaceNote.Visibility = alerts.Place == Settings.AlertPlace.Own ? Visibility.Visible : Visibility.Collapsed;
            SyncSpot();
            PeekSlider.Value = alerts.PeekSeconds;
            DelaySlider.Value = alerts.DelaySeconds;
            StaySlider.Value = alerts.StaySeconds;
            TimingReset.IsEnabled = (alerts.DelaySeconds, alerts.StaySeconds, alerts.PeekSeconds) != (Settings.AlertSettings.DefaultDelay, Settings.AlertSettings.DefaultStay, Settings.AlertSettings.DefaultPeek);
            TimingNow.Text = $"wait {Seconds.Text(alerts.DelaySeconds)}, keep {Seconds.Text(alerts.StaySeconds)}, hide again after {Seconds.Text(alerts.PeekSeconds)}";
            WatchList.Refresh();
            SyncAlsoShow();
            SyncAlertPicture();
        }

        /// <summary>Drawn only while it can be seen: a layout being dragged changes many times a second.</summary>
        private void SyncAlertPicture()
        {
            AlertPreviewPart.Visibility = _overlay!.Alerts.Show != Settings.AlertShow.Everything && WatchList.Ids.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (AlertPicture.IsVisible) AlertPicture.Refresh(_overlay, WatchList.Ids);
        }

        /// <summary>The readings that come with every warning, for "Plus chosen".</summary>
        private void SyncAlsoShow()
        {
            var ids = _overlay!.BoxesOnScreen();
            if (!AlsoShow.Children.OfType<CheckBox>().Select(c => (string)c.Tag).SequenceEqual(ids))
            {
                AlsoShow.Children.Clear();
                foreach (var id in ids)
                {
                    var chip = ReadingOptions.Chip("");
                    chip.Tag = id;
                    chip.Click += (_, __) => _overlay.SetExtra(id, chip.IsChecked == true);
                    AlsoShow.Children.Add(chip);
                }
            }
            foreach (CheckBox chip in AlsoShow.Children)
            {
                chip.Content = new BoxStyleEditor(_overlay, (string)chip.Tag).Title;
                chip.IsChecked = _overlay.Alerts.Extra?.Contains((string)chip.Tag) == true;
            }
            AlsoShowRow.Visibility = _overlay.Alerts.Show == Settings.AlertShow.TrippedAndChosen ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>The Help page names the times as they are set now.</summary>
        private void SyncHelpTimes()
        {
            var alerts = _overlay?.Alerts ?? new Settings.AlertSettings();
            PageHelp.SetTimes(new HelpTimes(_options?.CloseWaitSeconds ?? Settings.OverlaySettings.DefaultCloseWait, alerts.DelaySeconds, alerts.StaySeconds, alerts.PeekSeconds));
        }

        private void OnAlertMode(object sender, RoutedEventArgs e) => _overlay!.Alerts = _overlay.Alerts with { On = AlertBox.IsChecked == true };

        private void OnAllAlarms(object sender, RoutedEventArgs e) => _overlay!.Alerts = _overlay.Alerts.WithAllAlarms(sender == AlarmsOn);

        private void OnAlertShow(object sender, RoutedEventArgs e) =>
            _overlay!.Alerts = _overlay.Alerts with { Show = (Settings.AlertShow)int.Parse((string)((Button)sender).Tag) };

        private void OnAlertPlace(object sender, RoutedEventArgs e) =>
            _overlay!.Alerts = _overlay.Alerts with { Place = (Settings.AlertPlace)int.Parse((string)((Button)sender).Tag) };

        /// <summary>The marker to drag; on screen only while the Alerts page is open with "My spot" chosen.</summary>
        public AlertSpotWindow? SpotMarker { get; private set; }

        private void SyncSpot()
        {
            bool wanted = IsVisible && Page == SettingsPage.Alerts && _overlay is { Alerts: { On: true, Place: Settings.AlertPlace.Own } a } && a.Show != Settings.AlertShow.Everything;
            if (!wanted) { SpotMarker?.Close(); SpotMarker = null; return; }
            if (SpotMarker != null) return;
            var marker = SpotMarker = new AlertSpotWindow { Owner = this };   // stays in front of this window
            var area = PlacementMath.PickArea(new Rect(Left, Top, Width, Height), MainWindow.WorkAreasDip());
            var at = _overlay!.Alerts.OwnSpot ?? new Point(area.Left + (area.Width - marker.Width) / 2, area.Top + area.Height / 4);
            marker.Left = at.X; marker.Top = at.Y;
            marker.Moved += p =>
            {
                if (_overlay.Alerts.OwnSpot != p) _overlay.Alerts = _overlay.Alerts with { SpotX = p.X, SpotY = p.Y };
            };
            marker.Show();
            marker.Settle();   // the starting place counts until it is moved
        }

        private void OnTimingReset(object sender, RoutedEventArgs e)
        {
            if (_overlay != null)
                _overlay.Alerts = _overlay.Alerts with { DelaySeconds = Settings.AlertSettings.DefaultDelay, StaySeconds = Settings.AlertSettings.DefaultStay, PeekSeconds = Settings.AlertSettings.DefaultPeek };
        }

        private void OnPeek(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int seconds = (int)Math.Round(e.NewValue);
            if (IsInitialized && _overlay != null && seconds != _overlay.Alerts.PeekSeconds) _overlay.Alerts = _overlay.Alerts with { PeekSeconds = seconds };
        }

        private void OnAlertDelay(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int seconds = (int)Math.Round(e.NewValue);
            if (IsInitialized && _overlay != null && seconds != _overlay.Alerts.DelaySeconds) _overlay.Alerts = _overlay.Alerts with { DelaySeconds = seconds };
        }

        private void OnAlertStay(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int seconds = (int)Math.Round(e.NewValue);
            if (IsInitialized && _overlay != null && seconds != _overlay.Alerts.StaySeconds) _overlay.Alerts = _overlay.Alerts with { StaySeconds = seconds };
        }

        public static readonly Brush FailedColour = Frozen("#FFB4A8");

        /// <summary>The last line of the Game performance card: the way back out of the setup, or the way up to the setup card.</summary>
        private void AddFpsLine(StackPanel rows, Action? undoFpsSetup)
        {
            FpsLineText = new TextBlock { TextWrapping = TextWrapping.Wrap };
            FpsLineNote = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap };
            FpsLineButton = new Button { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            FpsLineButton.Click += (_, __) => { if (_overlay!.FpsStatus == SetupStatus.Ready) undoFpsSetup?.Invoke(); else PageScroll.ScrollToTop(); };
            DockPanel.SetDock(FpsLineButton, Dock.Right);
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(FpsLineText);
            words.Children.Add(FpsLineNote);
            var line = new DockPanel();
            line.Children.Add(FpsLineButton);
            line.Children.Add(words);
            FpsLine = new Border { Child = line, Style = (Style)FindResource("Line"), Margin = new Thickness(0, 4, 0, 0) };
            rows.Children.Add(FpsLine);
        }

        private void UpdateFpsSetup()
        {
            if (FpsLine == null || _overlay == null) return;
            var status = _overlay.FpsStatus;
            bool failed = _overlay.FpsChange == FpsChange.Failed;

            double before = FpsCard.IsVisible ? FpsCard.ActualHeight : 0, offset = PageScroll.VerticalOffset;
            FpsCard.Show(status, failed);
            if (offset > 0 && FpsCard.IsVisible != before > 0)   // the switch that was just clicked, further down, stays under the pointer
            {
                PageScroll.UpdateLayout();
                PageScroll.ScrollToVerticalOffset(offset + (FpsCard.IsVisible ? FpsCard.ActualHeight : 0) - before);
            }

            bool allowed = _overlay.FpsSetupRequested || _overlay.FpsInGroup;
            var (text, note, button) = status switch
            {
                SetupStatus.NeedsSetup or SetupStatus.NeedsSignOut => ("FPS is not set up yet", "The steps are at the top of this menu", "Go to setup"),
                SetupStatus.Ready when _overlay.FpsChange == FpsChange.Undone => ("FPS permission removed", "FPS stops working after you sign out of Windows", ""),
                SetupStatus.Ready when allowed && failed => ("FPS permission is on", "That didn't go through. Try again and choose Yes. Already undone? Sign out of Windows and back in.", "Try again"),
                SetupStatus.Ready when allowed => ("FPS permission is on", $"Your account is in {FpsSetup.GroupName()}. Other FPS tools may use this too.", "Undo FPS setup"),
                _ => ("", "", ""),
            };
            FpsLine.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            FpsLineText!.Text = text;
            FpsLineNote!.Text = note;
            FpsLineNote.Foreground = failed && status == SetupStatus.Ready ? FailedColour : (Brush)FindResource("Secondary");
            FpsLineButton!.Content = button;
            FpsLineButton.Visibility = button.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AddCard(ComponentGroup group)
        {
            var count = new TextBlock { Margin = new Thickness(8, 0, 0, 0), Opacity = 0.65, VerticalAlignment = VerticalAlignment.Center };
            var header = new DockPanel { Background = Brushes.Transparent, ToolTip = ComponentCatalog.GroupNote(group) };
            DockPanel.SetDock(count, Dock.Right);
            header.Children.Add(count);
            var source = new TextBlock { Text = ComponentCatalog.SourceLabel(group), FontSize = 10.5, FontWeight = FontWeights.SemiBold };
            if (source.Text.Length > 0)
            {
                var (back, front) = SourceColors(source.Text);
                source.Foreground = front;
                var pill = new Border { Child = source, Background = back, CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 1, 8, 2), VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(pill, Dock.Right);
                header.Children.Add(pill);
            }
            header.Children.Add(new TextBlock { Text = ComponentCatalog.GroupTitle(group), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var device = new TextBlock
            {
                Margin = new Thickness(8, 0, 8, 0), Opacity = 0.65, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap,
            };
            header.Children.Add(device);
            _labels[group] = (source, device);
            UpdateDeviceNames();
            var card = new Expander { Header = header, Content = new StackPanel(), Foreground = Foreground, Margin = new Thickness(0, 0, 0, 8) };
            _groups[group] = card;
            _counts[group] = (count, new List<string>());
            Host.Children.Add(card);
        }

        private static (Brush Back, Brush Front) SourceColors(string source) => source switch
        {
            "WireView Pro II" => (Frozen("#4A2F12"), Frozen("#FFB45E")),
            "NVIDIA driver" => (Frozen("#16401F"), Frozen("#7BE08F")),
            "AMD driver" => (Frozen("#4A1D1D"), Frozen("#FF9C8A")),
            "none" => (Frozen("#2C3B4A"), Frozen("#B6C3CF")),
            "card" => (Frozen("#4A1B22"), Frozen("#FF9AA5")),
            _ => (Frozen("#16324F"), Frozen("#7CC0FF")),
        };

        private static Brush Frozen(string color)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            return brush;
        }

        /// <summary>The GPU and CPU cards carry the names of those chips.</summary>
        private void UpdateDeviceNames()
        {
            if (_labels.TryGetValue(ComponentGroup.Gpu, out var gpu)) gpu.Device.Text = _overlay?.GpuName ?? "";
            if (_labels.TryGetValue(ComponentGroup.Cpu, out var cpu)) cpu.Device.Text = _overlay?.CpuName ?? "";
        }

        private UIElement MakeRow(ComponentInfo info)
        {
            var box = new SwitchBox { Style = (Style)FindResource("Switch"), Tag = info.Id };
            box.Checked += OnToggle; box.Unchecked += OnToggle;
            _boxes[info.Id] = box;
            if (_overlay == null) { box.Content = new TextBlock { Text = info.Title }; return box; }

            var row = new ReadingRow(_overlay, info, box, ComponentCatalog.CardOf(info) == ComponentGroup.WvpPower ? MakeNote(info.Id) : null);
            if (row.OpenButton != null) row.OpenButton.Click += (_, __) => OpenReading(row);
            _rows[info.Id] = row;
            return row;
        }

        private readonly Dictionary<string, ReadingRow> _rows = new Dictionary<string, ReadingRow>();

        public ReadingRow Reading(string id) => _rows[id];

        /// <summary>Opens a reading's options and closes the ones that were open; closes them when they are its own.</summary>
        private void OpenReading(ReadingRow row)
        {
            bool open = row.Options == null;
            foreach (var other in _rows.Values) other.Show(false);
            if (!open) return;
            row.Show(true);
            row.UpdateLayout();
            row.BringIntoView();
        }

        private void RefreshReadings() { foreach (var row in _rows.Values) row.Refresh(); }

        /// <summary>A small outlined label after a connector reading's name, saying where its value comes from.</summary>
        private UIElement MakeNote(string id)
        {
            var text = new TextBlock { FontSize = 11, Opacity = 0.75 };
            _notes[id] = text;
            return new Border
            {
                Child = text, BorderBrush = Frozen("#3C5266"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
                Padding = new Thickness(8, 0, 8, 1), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            };
        }

        private static void ShowSource(TextBlock label, string text, string colours)
        {
            label.Text = text;
            var (back, front) = SourceColors(colours);
            label.Foreground = front;
            if (label.Parent is Border pill) pill.Background = back;
        }

        /// <summary>The GPU card names the driver its readings come from, or Windows.</summary>
        private void UpdateGpuSource()
        {
            if (_overlay != null && _labels.TryGetValue(ComponentGroup.Gpu, out var card)) ShowSource(card.Source, _overlay.GpuSource, _overlay.GpuSource);
        }

        /// <summary>The model, without the name of its edition.</summary>
        private string WireViewLabel => _overlay!.WireViewModel?.StartsWith("WireView II") == true ? "WireView II" : ComponentCatalog.SourceLabel(ComponentGroup.WvpPower);

        /// <summary>The connector card says where the pins come from, and each of its rows where the value comes from.</summary>
        private void UpdateConnectorSources()
        {
            if (_overlay == null) return;
            if (_labels.TryGetValue(ComponentGroup.WvpPower, out var card))
            {
                if (_overlay.PinsFrom == PinsFrom.WireView) ShowSource(card.Source, WireViewLabel, "WireView Pro II");
                else if (_overlay.PinsFrom == PinsFrom.Card) ShowSource(card.Source, _overlay.PinCard!.Short, "card");
                else ShowSource(card.Source, _overlay.StatusText.Split(" (")[0], "none");      // without the lock message's long explanation
            }
            if (_labels.TryGetValue(ComponentGroup.WvpTemps, out var board))
            {
                if (_overlay.WireViewConnected) ShowSource(board.Source, WireViewLabel, "WireView Pro II");
                else ShowSource(board.Source, "No WireView", "none");
                BoardNote!.Text = !_overlay.WireViewConnected ? "These come only from a WireView connected over USB" : WireViewLabel == "WireView II" ? "A WireView II has no probes" : "";
                BoardNote.Visibility = BoardNote.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            foreach (var pair in _notes)
            {
                pair.Value.Text = ComponentCatalog.ConnectorNote(pair.Key, _overlay.PinsFrom != PinsFrom.None, _overlay.ToolName);
                ((Border)pair.Value.Parent).Visibility = pair.Value.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void OnOverlayChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(OverlayViewModel.FpsStatus) || e.PropertyName == nameof(OverlayViewModel.FpsSetupRequested)
                || e.PropertyName == nameof(OverlayViewModel.FpsChange)) UpdateFpsSetup();
            PinPanel.OnOverlayChanged(e);
            if (e.PropertyName == nameof(OverlayViewModel.PinsFrom) || e.PropertyName == nameof(OverlayViewModel.WireViewConnected) || e.PropertyName == nameof(OverlayViewModel.StatusText) || e.PropertyName == nameof(OverlayViewModel.HotSpotProvider)) UpdateConnectorSources();
            if (e.PropertyName == nameof(OverlayViewModel.GpuSource)) UpdateGpuSource();
            if (e.PropertyName == nameof(OverlayViewModel.GpuName) || e.PropertyName == nameof(OverlayViewModel.CpuName)) UpdateDeviceNames();
            if (e.PropertyName == nameof(OverlayViewModel.HotSpotProvider)) ShowGpuTool();
        }

        private void ShowGpuTool()
        {
            _syncing = true;
            HotSpotBox.SelectedIndex = (int)_overlay!.HotSpotProvider;
            _syncing = false;
        }

        private void OnGpuTool(object sender, SelectionChangedEventArgs e)
        {
            if (!_syncing && HotSpotBox.SelectedIndex >= 0) _chooseHotSpot?.Invoke((HotSpotProvider)HotSpotBox.SelectedIndex);
        }

        private void OnToggle(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            var box = (CheckBox)sender;
            _vm.SetEnabled((string)box.Tag, box.IsChecked == true);
        }

        private void OnEditedPiece(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CustomLayoutViewModel.EditedPiece)) Sync();
        }

        private void OnFormatsSame(object sender, RoutedEventArgs e) => _vm.OwnFormats = false;
        private void OnFormatsOwn(object sender, RoutedEventArgs e) => _vm.OwnFormats = true;

        /// <summary>The choice between one format and one for each overlay, which only makes sense with more than one.</summary>
        private void SyncFormats()
        {
            bool own = _vm.OwnFormats;
            FormatsPart.Visibility = _vm.PieceCount > 1 ? Visibility.Visible : Visibility.Collapsed;
            Choose(FormatsSame, !own);
            Choose(FormatsOwn, own);
            FormatsNote.Text = own ? "Each can be tiles, a bar or text" : _vm.PieceCount switch
            {
                2 => "Overlay 2 follows overlay 1's format",
                3 => "Overlays 2 and 3 follow overlay 1's format",
                _ => "Overlays 2, 3 and 4 follow overlay 1's format",
            };
            EditedLine.Visibility = own ? Visibility.Visible : Visibility.Collapsed;
            ShowAsTitle.Text = own ? $"Show overlay {_vm.EditedPiece + 1} as" : "Show as";
            BarGroupsTitle.Text = own ? $"Groups on the bar of overlay {_vm.EditedPiece + 1}" : "Groups on the bar";
            if (!own) return;
            while (EditedButtons.Children.Count > _vm.PieceCount) EditedButtons.Children.RemoveAt(EditedButtons.Children.Count - 1);
            while (EditedButtons.Children.Count < _vm.PieceCount)
            {
                int piece = EditedButtons.Children.Count;
                var button = new Button { Content = (piece + 1).ToString(), Width = 44 };
                System.Windows.Automation.AutomationProperties.SetName(button, $"Overlay {piece + 1}");
                button.Click += (_, __) => _vm.EditedPiece = piece;
                EditedButtons.Children.Add(button);
            }
            for (int i = 0; i < EditedButtons.Children.Count; i++) Choose((Button)EditedButtons.Children[i], i == _vm.EditedPiece);
        }

        private void Sync()
        {
            _syncing = true;
            foreach (var pair in _boxes) pair.Value.IsChecked = _vm.IsEnabled(pair.Key);
            RefreshReadings();   // a probe's name belongs to the layout
            foreach (var (count, ids) in _counts.Values) count.Text = $"{ids.FindAll(_vm.IsEnabled).Count} of {ids.Count}";
            LayoutBox.ItemsSource = _vm.LayoutNames;
            LayoutBox.SelectedIndex = _vm.ActiveIndex;
            bool preset = _vm.Preset != null;
            RenameButton.IsEnabled = !preset;
            RenameButton.ToolTip = preset ? "Presets keep their names. Duplicate this one to name your own." : null;
            DeleteButton.IsEnabled = !preset && _vm.LayoutNames.Count > 1;
            RestoreButton.Visibility = preset ? Visibility.Visible : Visibility.Collapsed;
            RestoreButton.IsEnabled = _vm.PresetChanged;
            foreach (var (button, shape) in new[] { (ShapeGrid, LayoutShape.Grid), (ShapeRow, LayoutShape.Row), (ShapeColumn, LayoutShape.Column), (ShapeFree, LayoutShape.Free) })
                Choose(button, _vm.Shape == shape && !(_vm.TextLine && _vm.IsEditedArranged));
            foreach (var (button, on) in new[] { (ShowTiles, !_vm.TextLine && !_vm.Bar), (ShowBar, _vm.Bar), (ShowText, _vm.TextLine) })
                button.Style = (Style)FindResource(on ? "PictureOn" : "Picture");
            SyncFormats();
            SyncOpacities();
            CompactBox.IsChecked = !_vm.Roomy;
            CompactText.Text = _vm.TextLine ? "Compact lines" : "Compact tiles";
            SnapBox.IsChecked = _vm.SnapToGrid;
            // only what works with the way the layout is shown
            static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            BarNote.Visibility = When(_vm.Bar);
            OwnArrangement.Visibility = When(!_vm.ShowsTiles && _vm.IsEditedArranged);
            BarGroupsPart.Visibility = When(_vm.Bar && _overlay != null);
            BarList.Refresh();
            ArrangeLine.Visibility = When(!_vm.Bar);
            ShapeFree.Visibility = When(!_vm.TextLine);
            FreeTools.Visibility = When(_vm.IsFree);
            int away = _vm.HiddenCount;
            PiecesCount.Text = _vm.PieceCount == 1 ? "1 overlay on screen" : away > 0 ? $"{_vm.PieceCount} overlays, {away} hidden" : $"{_vm.PieceCount} overlays on screen";
            SyncOverlayLines();
            bool several = _vm.PieceCount > 1, own = _vm.OwnFormats;
            string each = _vm.Bar ? "a bar" : "a text line";
            BarNoteTitle.Text = own ? "This overlay as a bar, in groups" : several ? "A bar for each overlay, in groups" : "Everything on a bar, in groups";
            PiecesNote.Text = !_vm.ShowsTiles ? own ? $"Overlay {_vm.EditedPiece + 1} is {each}. Pick Tiles to move its readings to another" : several ? $"Each is {each} of its own. Pick Tiles to move a reading to another" : "Pick Tiles to drag a reading into an overlay of its own"
                : _vm.CanSplit ? "Drag a tile far away to make a new overlay" : "You have all 4. A tile dragged away now joins the nearest one";
            CompactLine.Visibility = When(!_vm.Bar && !_vm.IsFree);
            ArrangeNote.Text = _vm.Shape switch
            {
                _ when _vm.TextLine && _vm.IsEditedArranged => "Pick one to replace your own",
                LayoutShape.Row => "All in one line",
                LayoutShape.Column => _vm.TextLine ? "In groups, in one stack" : "All in one stack",
                LayoutShape.Free => "Any place, any size",
                _ => _vm.TextLine ? several ? "One line, or a stack at the left or right side" : "In groups, like the bar" : "Wraps to new lines",
            };
            HintText.Text = _vm.Bar ? "How the overlay is arranged."
                : _vm.TextLine ? "How the overlay is arranged. Drag a group by its name: left or right of another, or above or below. Drag a reading to move it inside its group."
                : _vm.IsFree ? "Drag a tile anywhere: next to another, or far away for an overlay of its own. Drag its side or corner to resize it."
                : "Drag tiles on the overlay to reorder them. Their size button goes through Small, Medium and Large.";
            bool unsaved = _vm.HasUnsavedChanges;
            UnsavedText.Text = $"\u201C{_vm.ActiveName}\u201D has unsaved changes";
            UnsavedTools.Visibility = unsaved ? Visibility.Visible : Visibility.Collapsed;
            if (unsaved) HideSaved();
            _syncing = false;
        }

        private void OnLayoutSelected(object sender, SelectionChangedEventArgs e)
        {
            if (!_syncing && LayoutBox.SelectedIndex >= 0) SwitchLayout(LayoutBox.SelectedIndex);
        }

        /// <summary>Switches layout, asking about unsaved changes first. Also used by the tray menu.</summary>
        public void SwitchLayout(int index)
        {
            CommitNames();           // a name still being typed belongs to the layout that is being left
            EndRename(keep: true);
            var names = _vm.LayoutNames;
            if (index < 0 || index >= names.Count || index == _vm.ActiveIndex) return;
            string target = names[index];
            bool preset = index < _vm.PresetCount;
            if (!SaveOrDiscard(leaving: false))
            {
                Sync();      // the list goes back to the layout that stays
                return;
            }
            // Discarding can remove a new layout or undo a rename, so find the target again by name. Presets stay where they are, and may share a name with one.
            if (preset) { _vm.SwitchTo(index); return; }
            var now = _vm.LayoutNames;
            for (int i = _vm.PresetCount; i < now.Count; i++)
                if (now[i] == target) { _vm.SwitchTo(i); return; }
        }

        /// <summary>A question is on screen. The tray menu and the overlay still work then, so whatever would change what is being asked about has to wait.</summary>
        public bool Asking { get; private set; }

        private Action? _afterAnswer;

        /// <summary>Does something once the open question is answered and whatever asked it has finished.</summary>
        public void WhenAnswered(Action next) => _afterAnswer = next;

        private string _saveNote = "";

        /// <summary>Asks something for the overlay, which waits for the answer like a question of Settings itself.</summary>
        public bool AskAbout(QuestionWindow question) => Answer(() => Ask(question)) == true;

        private bool? Ask(QuestionWindow question)
        {
            question.Owner = this;
            question.ShowDialog();
            return question.Answer;
        }

        private T Answer<T>(Func<T> question)
        {
            SideMenu?.Close();   // nothing is changed there while the question is open
            Asking = true;
            try { return question(); }
            finally
            {
                Asking = false;
                if (_afterAnswer is { } next) { _afterAnswer = null; Dispatcher.BeginInvoke(next); }
            }
        }

        /// <summary>False when the user chose Cancel: nothing is saved or dropped, and whatever asked must not go on.</summary>
        /// <param name="leaving">Settings closes, or the whole app; otherwise another layout comes in place of this one.</param>
        private bool SaveOrDiscard(bool leaving)
        {
            if (!_vm.HasUnsavedChanges) return true;
            string name = $"\u201C{_vm.ActiveName}\u201D";
            string question = leaving ? "Do you want to save your layout?" : $"Save your changes to {name} first?";
            _saveNote = leaving ? $"{name} has unsaved changes. No throws them away. Cancel goes back, and nothing closes." : "No throws them away. Cancel stays on this layout.";
            bool? save = Answer(() =>
            {
                var answer = AskSave(question);
                if (answer == null) _afterAnswer = null;      // also not what was chosen while it was open, such as Quit
                return answer;
            });
            if (save == true) _vm.Save();
            else if (save == false) _vm.Discard();
            return save != null;
        }

        /// <summary>Takes every name and number still being typed. A name box only commits when it loses focus, which Enter and the title-bar close button do not cause.</summary>
        private void CommitNames()
        {
            foreach (var row in _rows.Values) row.Options?.Commit();
            WatchList.Commit();
            BarList.Commit();
            SideMenu?.Commit();
            if (System.Windows.Input.FocusManager.GetFocusedElement(this) is not TextBox box) return;
            if (box == NameBox) EndRename(keep: true);
            else if (box == OverlayNameBox) CommitOverlayName();
            else box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }

        private void OnNew(object sender, RoutedEventArgs e)
        {
            if (!SaveOrDiscard(leaving: false)) return;
            _vm.New();
        }

        /// <summary>The ready-made layouts as small screens: what is drawn is where their overlays go.</summary>
        private void AddStartButtons()
        {
            var parts = new (double X, double Y, int Across, int Down, double W, double H)[][]
            {
                new[] { (20.0, 14.0, 6, 1, 3.0, 16.0) },
                new[] { (12.0, 1.0, 4, 1, 9.0, 4.0) },
                new[] { (1.0, 9.0, 2, 4, 10.0, 5.0) },
                new[] { (48.0, 9.0, 2, 4, 10.0, 5.0) },
                new[] { (19.0, 1.0, 3, 1, 10.0, 6.0), (1.0, 11.0, 1, 3, 10.0, 6.0), (59.0, 11.0, 1, 3, 10.0, 6.0) },
            };
            string[] colours = { "#0FA0D8", "#7E4AC8", "#26A69A", "#EF6C00", "#2ECC71", "#5C9DED" };
            for (int i = 0; i < StartLayout.All.Count; i++)
            {
                var start = StartLayout.All[i];
                var screen = new Canvas { Width = 70, Height = 42 };
                int colour = 0;
                foreach (var (x, y, across, down, w, h) in parts[i])
                    for (int row = 0; row < down; row++)
                        for (int column = 0; column < across; column++)
                        {
                            var tile = new System.Windows.Shapes.Rectangle { Width = w, Height = h, RadiusX = 1, RadiusY = 1, Fill = FaultViewModel.Frozen(colours[colour++ % colours.Length]) };
                            Canvas.SetLeft(tile, x + column * (w + 1.5)); Canvas.SetTop(tile, y + row * (h + 1.5));
                            screen.Children.Add(tile);
                        }
                var picture = new StackPanel();
                picture.Children.Add(new Border { Width = 74, Height = 46, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), BorderBrush = FaultViewModel.Frozen("#3A4859"), Background = FaultViewModel.Frozen("#0B131B"), Child = screen });
                picture.Children.Add(new TextBlock { Text = start.Name, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0) });
                var button = new Button { Content = picture, Style = (Style)FindResource("Picture"), Padding = new Thickness(2, 7, 2, 7), Margin = new Thickness(3, 0, 3, 0) };
                System.Windows.Automation.AutomationProperties.SetName(button, start.Name);
                button.Click += (_, __) =>
                {
                    CommitNames();
                    if (!_vm.IsFreshStart && !SaveOrDiscard(leaving: false)) return;
                    _vm.StartWith(start);
                };
                StartButtons.Children.Add(button);
            }
        }

        private void OnDuplicate(object sender, RoutedEventArgs e)
        {
            if (!SaveOrDiscard(leaving: false)) return;
            _vm.Duplicate();
        }

        private void OnSave(object sender, RoutedEventArgs e) { CommitNames(); _vm.Save(); }

        private void OnDelete(object sender, RoutedEventArgs e)
        {
            if (Answer(() => AskDelete($"Delete the layout \u201C{_vm.ActiveName}\u201D?")))
                _vm.DeleteActive();
        }

        private void OnRestore(object sender, RoutedEventArgs e) => _vm.RestorePreset();

        /// <summary>The list becomes a box to type the new name in.</summary>
        private void OnRename(object sender, RoutedEventArgs e)
        {
            PickLine.Visibility = Visibility.Hidden;   // it keeps its room, so nothing below moves
            RenameLine.Visibility = Visibility.Visible;
            NameBox.Text = _vm.ActiveName;
            NameBox.SelectAll();
            NameBox.Focus();
        }

        private void EndRename(bool keep)
        {
            if (RenameLine.Visibility != Visibility.Visible) return;   // hiding the box takes its focus away, which comes back here
            RenameLine.Visibility = Visibility.Collapsed;
            PickLine.Visibility = Visibility.Visible;
            if (keep) _vm.Rename(NameBox.Text);
        }

        private void OnNameCommit(object sender, RoutedEventArgs e) => EndRename(keep: true);

        private void OnNameKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key is not (System.Windows.Input.Key.Enter or System.Windows.Input.Key.Escape)) return;
            EndRename(keep: e.Key == System.Windows.Input.Key.Enter);
            RenameButton.Focus();
            e.Handled = true;
        }

        private void OnShape(object sender, RoutedEventArgs e)
        {
            if (_vm.TextLine) _vm.ResetArrangement();
            _vm.Shape = Enum.Parse<LayoutShape>((string)((Button)sender).Tag);
        }

        private void OnResetArrangement(object sender, RoutedEventArgs e) => _vm.ResetArrangement();

        private void OnShowAs(object sender, RoutedEventArgs e)
        {
            _vm.ShowAs = Enum.Parse<ShowAs>((string)((Button)sender).Tag);
        }

        private void OnCompact(object sender, RoutedEventArgs e) => _vm.Roomy = CompactBox.IsChecked != true;

        private void OnSnap(object sender, RoutedEventArgs e) => _vm.SnapToGrid = SnapBox.IsChecked == true;

        private void OnStartFrom(object sender, RoutedEventArgs e) => _vm.StartFrom(Enum.Parse<FreeStart>((string)((Button)sender).Tag));

        private void OnPiecesHelp(object sender, RoutedEventArgs e)
        {
            ShowPage(SettingsPage.Help);
            PageHelp.Open(HelpGuide.Separate);
        }

        private void OnUndo(object sender, RoutedEventArgs e) => _vm.Reset();

        /// <summary>Settles unsaved changes, then locks an unlocked overlay if the user wants that: now, or by an earlier "Do not ask again".</summary>
        private void OnDone(object sender, RoutedEventArgs e)
        {
            CommitNames();
            if (!SaveOrDiscard(leaving: true)) return;
            bool locking = EditingStarted && _options is { Locked: false } && LockNow(_options);
            Close();
            if (locking) _options!.Locked = true;
        }

        private bool LockNow(IOverlayOptions options)
        {
            if (options.LockWhenDone != Settings.LockWhenDone.Ask) return options.LockWhenDone == Settings.LockWhenDone.Lock;
            var answer = Answer(AskLock);
            if (answer.DontAskAgain) options.LockWhenDone = answer.Lock ? Settings.LockWhenDone.Lock : Settings.LockWhenDone.LeaveUnlocked;
            return answer.Lock;
        }
    }
}
