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
    public enum SettingsPage { Layout, Appearance, Alerts, Controls, Help, About }

    /// <summary>The settings window: the layout being edited, the overlay's own options, Help and About.</summary>
    public partial class LayoutEditorWindow : Window
    {
        private readonly CustomLayoutViewModel _vm;
        private bool _syncing;
        private readonly OverlayViewModel? _overlay;


        /// <summary>Asked before unsaved changes would be lost: true saves them, false drops them, null stops what was about to happen.</summary>
        public Func<string, bool?> AskSave { get; set; }

        /// <summary>Confirms deleting a layout; replaceable for tests.</summary>
        public Func<string, bool> AskDelete { get; set; }

        /// <summary>Yes/No question asked by Done: lock the overlay, and do the same from now on?</summary>
        public Func<LockAnswer> AskLock { get; set; }

        public LayoutEditorWindow(CustomLayoutViewModel vm, OverlayViewModel? overlay = null, IOverlayOptions? options = null,
            SettingsPage page = SettingsPage.Layout, SideMenus? menus = null)
        {
            if (overlay != null) (Menus = menus ?? new SideMenus(overlay, options)).Settings = this;
            _options = options;
            _vm = vm;
            _overlay = overlay;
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
            _letGoTimer.Tick += (_, __) => PlayWhenLetGo();
            _beatTimer.Tick += (_, __) => StepBeat();
            Closed += (_, __) => { _letGoTimer.Stop(); StopBeat(); };
            PageHelp.PageWanted += ShowPage;
            PageHelp.ReadingsWanted += () => ReadingsWanted?.Invoke();
            if (_overlay != null) BarList.Attach(_overlay);
            Sync();
            _vm.Changed += Sync;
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
            Closing += (_, e) => { CommitNames(); Menus?.Close(); if (!SaveOrDiscard(leaving: true)) e.Cancel = true; };
            Closed += (_, __) => { _vm.Changed -= Sync; Menus?.LeaveSettings(); _vm.EndEdit(); _vm.MarkedGroup = null; };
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

        /// <summary>True once Layout was shown or a menu beside the overlay opened. The other pages leave the layout and the lock alone, so editing waits for this, and then lasts
        /// until the window closes.</summary>
        public bool EditingStarted { get; private set; }

        /// <summary>The first page that edits the layout was opened, after the window itself was.</summary>
        public event Action? EditingBegan;

        private bool _overlayWanted;

        /// <summary>The first page other than Help and About was opened, after the window itself was: what is changed there should be seen on the overlay.</summary>
        public event Action? OverlayWanted;

        /// <summary>Help and About: nothing to change there.</summary>
        public static bool OnlyRead(SettingsPage page) => page is SettingsPage.Help or SettingsPage.About;

        /// <summary>The page that changes the layout itself.</summary>
        public static bool Edits(SettingsPage page) => page is SettingsPage.Layout;

        private RadioButton NavFor(SettingsPage page) => page switch
        {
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
                { (SettingsPage.Layout, PageLayout), (SettingsPage.Appearance, PageAppearance),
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

        /// <summary>The menus beside the overlay, which also work without this window; null when there is no overlay.</summary>
        public SideMenus? Menus { get; }

        /// <summary>The menu of a tile or an overlay that is open beside the overlay; null for none.</summary>
        public SideMenu? SideMenu => Menus?.Current;
        public ReadingPanel? Panel => Menus?.Reading;
        public OverlayPanel? OverlayPanel => Menus?.Overlay;

        public void ShowReading(string id, Rect reading, Rect overlay) => Menus!.ShowReading(id, reading, overlay);
        public void ShowOverlay(int piece, Rect overlay) => Menus!.ShowOverlay(piece, overlay);
        public void KeepPanelClear(Rect overlay) => Menus!.KeepClear(overlay);

        /// <summary>The wrench of an overlay in the list was clicked.</summary>
        public event Action<int>? OverlayMenuWanted;

        /// <summary>Readings was clicked in the sidebar: that menu opens beside the overlay, and the page stays.</summary>
        public event Action? ReadingsWanted;

        private void OnReadings(object sender, RoutedEventArgs e) => ReadingsWanted?.Invoke();

        /// <summary>The page a global setting is on.</summary>
        public static SettingsPage PageOf(GlobalSetting setting) => setting switch
        {
            GlobalSetting.AlarmTiming => SettingsPage.Alerts,
            GlobalSetting.ShowAs or GlobalSetting.Arrange => SettingsPage.Layout,
            _ => SettingsPage.Appearance,
        };

        /// <summary>Goes to a global setting and lights it up for a moment.</summary>
        public void ShowSetting(GlobalSetting setting)
        {
            ShowPage(PageOf(setting));
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            UpdateLayout();
            FrameworkElement line = setting switch { GlobalSetting.BackgroundOpacity => PanelLine, GlobalSetting.TileOpacity => BoxLine, GlobalSetting.FadeTiles => FadeLine, GlobalSetting.ShowAs => ShowAsPart, GlobalSetting.Arrange => ArrangeLine.IsVisible ? ArrangeLine : ShowAsPart, _ => SharedTiming };
            line.BringIntoView(new Rect(0, -60, line.ActualWidth, line.ActualHeight + 80));      // with the heading above it
            _light?.Remove();
            _light = SpotLight.On(line);
            Highlighted = line;
        }

        private SpotLight? _light;

        /// <summary>The line a link went to last.</summary>
        public FrameworkElement? Highlighted { get; private set; }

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
                _overlayLines.Add(new OverlayLine(piece + 1, (Style)FindResource("Switch"), on => _vm.SetHidden(piece, !on), () => OverlayMenuWanted?.Invoke(piece)));
                PiecesList.Children.Add(_overlayLines[^1]);
            }
            for (int p = 0; p < count; p++)
                _overlayLines[p].Show(!_vm.IsHidden(p), _vm.CanRemove(p), string.Join(", ", _vm.ReadingsOf(p).Select(_vm.TitleOf)), OwnWords(p));
        }

        /// <summary>What an overlay has for itself: "Own Show as and opacity"; empty when it follows the global settings.</summary>
        private string OwnWords(int piece)
        {
            var own = new List<string>();
            if (_vm.OwnShowAsOf(piece) != null) own.Add("Show as");
            if (_vm.OwnShapeOf(piece) != null) own.Add("Arrange");
            if (_vm.OwnOpacityOf(piece) != null) own.Add("opacity");
            return own.Count == 0 ? "" : "Own " + And(own);
        }

        private static string And(IReadOnlyList<string> words) => words.Count == 1 ? words[0] : string.Join(", ", words.Take(words.Count - 1)) + " and " + words[^1];

        /// <summary>The line under a global setting that overlays can have for themselves, and whether any does.</summary>
        private (string Words, bool Any) GlobalNote(Func<int, bool> own)
        {
            var which = Enumerable.Range(0, _vm.PieceCount).Where(own).Select(p => (p + 1).ToString()).ToList();
            return (which.Count switch
            {
                0 => "Global, for every overlay",
                1 => $"Global. Overlay {which[0]} has its own",
                _ => $"Global. Overlays {And(which)} have their own",
            }, which.Count > 0);
        }

        /// <summary>Which tiles and overlays do not follow the sliders on the Appearance page.</summary>
        private void SyncOpacities()
        {
            if (_options == null) return;
            var (words, any) = GlobalNote(p => _vm.OwnOpacityOf(p) != null);
            PanelReset.IsEnabled = any;
            PanelReset.Visibility = _vm.PieceCount > 1 ? Visibility.Visible : Visibility.Collapsed;
            PanelNote.Text = _vm.PieceCount > 1 ? words : "Global, for every layout";

            var tiles = _vm.Tiles.Where(t => t.Opacity != null).ToList();
            BoxReset.IsEnabled = tiles.Count > 0;
            BoxNote.Text = tiles.Count switch { 0 => "Global, for every tile", 1 => $"Global. {_vm.TitleOf(tiles[0].Id)} has its own", _ => $"Global. {tiles.Count} tiles have their own" };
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
            var alarms = _overlay.BoxesOnScreen().Where(id => Settings.AlertSettings.CanAlarm(id)).ToList();
            AlarmCount.Text = $"On for {alarms.Count(alerts.AlarmOn)} of {alarms.Count} readings. Click a reading to switch only its own";
            SharedTiming.Refresh();
            SoundBox.SelectedIndex = (int)alerts.Sound;
            bool sounds = alerts.Sound != Settings.AlarmSound.Off;
            SoundPlay.IsEnabled = sounds;
            VolumeLine.Visibility = RepeatPart.Visibility = sounds ? Visibility.Visible : Visibility.Collapsed;
            VolumeSlider.Value = alerts.SoundVolume;
            WarningRepeatSlider.Value = alerts.WarningRepeat;
            CriticalRepeatSlider.Value = alerts.CriticalRepeat;
            RepeatTimeline.Repeats = (alerts.WarningRepeat, alerts.CriticalRepeat);
            RepeatNow.Text = $"Warning every {Seconds.Text(alerts.WarningRepeat)}, Critical every {Seconds.Text(alerts.CriticalRepeat)}";
            System.Windows.Automation.AutomationProperties.SetName(RepeatOpen, "Repeat: " + RepeatNow.Text);
            RepeatReset.IsEnabled = (alerts.WarningRepeat, alerts.CriticalRepeat) != (Settings.AlertSettings.DefaultRepeat, Settings.AlertSettings.DefaultRepeat);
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

        private void OnSound(object sender, SelectionChangedEventArgs e)
        {
            var sound = (Settings.AlarmSound)SoundBox.SelectedIndex;
            if (!IsInitialized || _overlay == null || sound == _overlay.Alerts.Sound) return;
            _overlay.Alerts = _overlay.Alerts with { Sound = sound };
            PlayBoth();
        }

        private void OnSoundPlay(object sender, RoutedEventArgs e) => PlayBoth();

        private void PlayBoth()
        {
            StopBeat();
            _overlay!.PreviewSound();
        }

        /// <summary>Waits for the slider to be let go, so dragging it does not start the sound at every step.</summary>
        private readonly System.Windows.Threading.DispatcherTimer _letGoTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private Slider? _moved;

        private void PlayAfter(Slider moved)
        {
            StopBeat();
            _moved = moved;
            _letGoTimer.Stop();
            _letGoTimer.Start();
        }

        private void OnVolume(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int volume = (int)Math.Round(e.NewValue);
            if (!IsInitialized || _overlay == null || volume == _overlay.Alerts.SoundVolume) return;
            _overlay.Alerts = _overlay.Alerts with { SoundVolume = volume };
            PlayAfter(VolumeSlider);
        }

        private void OnRepeat(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            int seconds = (int)Math.Round(e.NewValue);
            if (!IsInitialized || _overlay == null) return;
            var alerts = sender == CriticalRepeatSlider ? _overlay.Alerts with { CriticalRepeat = seconds } : _overlay.Alerts with { WarningRepeat = seconds };
            if (alerts == _overlay.Alerts) return;
            _overlay.Alerts = alerts;
            PlayAfter((Slider)sender);
        }

        private void OnRepeatOpen(object sender, RoutedEventArgs e)
        {
            RepeatMark.IsOpen = RepeatBody.Visibility != Visibility.Visible;
            RepeatBody.Visibility = RepeatMark.IsOpen ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OnRepeatReset(object sender, RoutedEventArgs e) =>
            _overlay!.Alerts = _overlay.Alerts with { WarningRepeat = Settings.AlertSettings.DefaultRepeat, CriticalRepeat = Settings.AlertSettings.DefaultRepeat };

        private void PlayWhenLetGo()
        {
            if (_moved!.IsMouseCaptureWithin) return;      // still held
            _letGoTimer.Stop();
            if (_moved == VolumeSlider) PlayBoth();
            else StartBeat(_moved == CriticalRepeatSlider ? Sound.Chime.Critical : Sound.Chime.Warning);
        }

        private readonly System.Windows.Threading.DispatcherTimer _beatTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        private readonly System.Diagnostics.Stopwatch _beatClock = new System.Diagnostics.Stopwatch();
        private bool _secondBeat;

        /// <summary>The line in the timeline goes on for this long after the second sound, in seconds.</summary>
        private const double BeatEnd = 1;

        /// <summary>Plays a level twice, so its repeat can be heard, and shows where that is in the timeline.</summary>
        private void StartBeat(Sound.Chime level)
        {
            if (_overlay!.Alerts.Sound == Settings.AlarmSound.Off) return;
            _secondBeat = false;
            RepeatTimeline.At = (level, 0);
            _beatClock.Restart();
            _beatTimer.Start();
            _overlay.Preview(level, TimeSpan.FromSeconds(RepeatOf(level) + BeatEnd));
        }

        private int RepeatOf(Sound.Chime level) => level == Sound.Chime.Critical ? _overlay!.Alerts.CriticalRepeat : _overlay!.Alerts.WarningRepeat;

        private void StepBeat()
        {
            if (RepeatTimeline.At is not { } at || !RepeatTimeline.IsVisible) { StopBeat(); return; }      // folded, or another page
            double seconds = _beatClock.Elapsed.TotalSeconds;
            if (!_secondBeat && seconds >= RepeatOf(at.Level))
            {
                _secondBeat = true;
                _overlay!.Preview(at.Level, TimeSpan.FromSeconds(BeatEnd));
            }
            if (seconds >= RepeatOf(at.Level) + BeatEnd) StopBeat();
            else RepeatTimeline.At = (at.Level, seconds);
        }

        private void StopBeat()
        {
            _beatTimer.Stop();
            RepeatTimeline.At = null;
        }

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

        private void OnShowAsReset(object sender, RoutedEventArgs e) => _vm.ClearOwnShowAs();
        private void OnArrangeReset(object sender, RoutedEventArgs e) => _vm.ClearOwnShapes();

        private void Sync()
        {
            _syncing = true;
            LayoutBox.ItemsSource = _vm.LayoutNames;
            LayoutBox.SelectedIndex = _vm.ActiveIndex;
            bool preset = _vm.Preset != null;
            RenameButton.IsEnabled = !preset;
            RenameButton.ToolTip = preset ? "Presets keep their names. Duplicate this one to name your own." : null;
            DeleteButton.IsEnabled = !preset && _vm.LayoutNames.Count > 1;
            RestoreButton.Visibility = preset ? Visibility.Visible : Visibility.Collapsed;
            RestoreButton.IsEnabled = _vm.PresetChanged;
            foreach (var (button, shape) in new[] { (ShapeGrid, LayoutShape.Grid), (ShapeRow, LayoutShape.Row), (ShapeColumn, LayoutShape.Column), (ShapeFree, LayoutShape.Free) })
                Choose(button, _vm.Shape == shape && !(_vm.TextLine && _vm.IsAnyArranged));
            foreach (var (button, on) in new[] { (ShowTiles, !_vm.TextLine && !_vm.Bar), (ShowBar, _vm.Bar), (ShowText, _vm.TextLine) })
                button.Style = (Style)FindResource(on ? "PictureOn" : "Picture");
            SyncOpacities();
            CompactBox.IsChecked = !_vm.Roomy;
            CompactText.Text = _vm.TextLine ? "Compact lines" : "Compact tiles";
            SnapBox.IsChecked = _vm.SnapToGrid;
            // only what works with the way the layout is shown
            static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            BarNote.Visibility = When(_vm.Bar);
            OwnArrangement.Visibility = When(_vm.IsAnyArranged);
            BarGroupsPart.Visibility = When(_vm.AnyShows(ShowAs.Bar) && _overlay != null);
            BarGroupsTitle.Text = _vm.BarPiece is { } bar && _vm.Bars().Count == 1 ? $"Groups on the bar of overlay {bar + 1}" : "Groups on the bar";
            BarList.Refresh();
            ArrangeLine.Visibility = When(!_vm.Bar);
            ShapeFree.Visibility = When(!_vm.TextLine);
            FreeTools.Visibility = When(_vm.AnyFree);
            int away = _vm.HiddenCount;
            PiecesCount.Text = _vm.PieceCount == 1 ? "1 overlay on screen" : away > 0 ? $"{_vm.PieceCount} overlays, {away} hidden" : $"{_vm.PieceCount} overlays on screen";
            SyncOverlayLines();
            bool several = _vm.PieceCount > 1;
            var (shown, ownLook) = GlobalNote(p => _vm.OwnShowAsOf(p) != null);
            var (arranged, ownShape) = GlobalNote(p => _vm.OwnShapeOf(p) != null);
            ShowAsLine.Visibility = ArrangeReset.Visibility = When(several);
            ShowAsNote.Text = shown;
            ShowAsReset.IsEnabled = ownLook;
            ArrangeReset.IsEnabled = ownShape;
            string each = _vm.Bar ? "a bar" : "a text line";
            BarNoteTitle.Text = several ? "A bar for each overlay, in groups" : "Everything on a bar, in groups";
            PiecesNote.Text = !_vm.AnyShows(ShowAs.Tiles) ? several ? $"Each is {each} of its own. Pick Tiles to move a reading to another" : "Pick Tiles to drag a reading into an overlay of its own"
                : _vm.CanSplit ? "Drag a tile far away to make a new overlay" : "You have all 4. A tile dragged away now joins the nearest one";
            CompactLine.Visibility = When(!_vm.Bar && !_vm.IsFree);
            ArrangeNote.Text = _vm.Shape switch
            {
                _ when _vm.TextLine && _vm.IsAnyArranged => "Pick one to replace your own",
                _ when several => arranged,
                LayoutShape.Row => "All in one line",
                LayoutShape.Column => _vm.TextLine ? "In groups, in one stack" : "All in one stack",
                LayoutShape.Free => "Any place, any size",
                _ => _vm.TextLine ? "In groups, like the bar" : "Wraps to new lines",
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
            Menus?.Close();   // nothing is changed there while the question is open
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
