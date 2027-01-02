using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Wv2Overlay.Hardware;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The pages in the settings window's sidebar.</summary>
    public enum SettingsPage { Overlays, Appearance, Alerts, Controls, Help, About }

    /// <summary>The settings window: the layouts, what goes for all overlays, Help and About. What belongs to one overlay or reading is in its own menu.</summary>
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
            SettingsPage page = SettingsPage.Overlays)
        {
            _options = options;
            _vm = vm;
            _overlay = overlay;
            AskSave = question =>
            {
                var window = new QuestionWindow("Save overlay", question, _saveNote, "Save", "Don\u2019t save");
                if (_mayRemember) window.OfferToRemember(() => { _options!.AskToSave = false; SyncOptions(); });
                return Ask(window);
            };
            AskDelete = question => Ask(new QuestionWindow("Delete overlay", question, "This action cannot be undone.", "Delete", no: null, danger: true)) == true;
            AskLock = () =>
            {
                var prompt = new LockPromptWindow { Owner = this };
                prompt.ShowDialog();
                return prompt.Answer;
            };
            InitializeComponent();
            (RenameButton.Content, DuplicateButton.Content, DeleteButton.Content) = (IconArt.Icon(IconArt.Pencil, 14), IconArt.Icon(IconArt.Copy, 14), IconArt.Icon(IconArt.Bin, 14));
            (EverydayButton.Content, StartsButton.Content, TurnOffButton.Content) = (IconArt.Icon(IconArt.Home, 14), IconArt.Icon(IconArt.Play, 14), IconArt.Icon(IconArt.Power, 14));
            MenuTheme.AttachWindow(this);
            Activated += (_, __) => { if (Page == SettingsPage.Controls) SyncStartup(); };      // back from Task Manager, say
            AddStartButtons();
            AttachBoard();
            Height = Math.Min(Height, SystemParameters.WorkArea.Height - 24);   // no taller than the screen allows
            MinHeight = Math.Min(600, Height);
            StateChanged += (_, __) => { if (WindowState != WindowState.Minimized) _shownAs = WindowState; else _inTaskbar = true; SyncSpot(); };
            _savedTimer.Tick += (_, __) => HideSaved();
            Closed += (_, __) => _savedTimer.Stop();
            _letGoTimer.Tick += (_, __) => PlayWhenLetGo();
            _beatTimer.Tick += (_, __) => StepBeat();
            Closed += (_, __) => { _letGoTimer.Stop(); StopBeat(); };
            PageHelp.PageWanted += ShowPage;
            PageHelp.OptionWanted += ShowOption;
            PageHelp.ReadingsWanted += () => ReadingsWanted?.Invoke();
            PageHelp.LessonWanted += lesson => LessonWanted?.Invoke(lesson);
            PageHelp.StarterWanted += () => StarterWanted?.Invoke();
            Sync();
            _vm.Changed += Sync;
            if (_overlay != null)
            {
                NavAlerts.Visibility = Visibility.Visible;
                WatchList.Attach(_overlay);
                Sources.Attach(_overlay);
                Closed += (_, __) => Sources.Stop();
                SharedTiming.Attach(_overlay);
                AlertPulse.Attach(_overlay);
                SyncAlerts();
                _overlay.AlertSettingsChanged += SyncAlerts;
                _overlay.GoingOffChanged += SyncGoingOff;
                _overlay.StylesChanged += SyncGoingOff;
                _overlay.StylesChanged += WatchList.Refresh;
                _overlay.StylesChanged += SyncAlertPicture;
                _overlay.AlertScreenChanged += WatchList.Refresh;
                _overlay.AlertScreenChanged += SyncAlertPicture;
                AlertPicture.Clicked += id =>
                {
                    WatchList.BringUp(id);
                    UpdateLayout();
                    WatchList.Picker?.BringIntoView();
                    UpdateLayout();      // scrolls now, or the next line would undo it
                    AlertPicture.BringIntoView();      // last, so the preview stays in sight
                };
                AlertPicture.IsVisibleChanged += (_, __) => SyncAlertPicture();
                _vm.Changed += SyncAlerts;   // ticking a box changes how many are watched
                IsVisibleChanged += (_, __) => SyncSpot();
                Closed += (_, __) => { _overlay.AlertSettingsChanged -= SyncAlerts; _overlay.GoingOffChanged -= SyncGoingOff; _overlay.StylesChanged -= SyncGoingOff; _vm.Changed -= SyncAlerts; _overlay.StylesChanged -= WatchList.Refresh; _overlay.StylesChanged -= SyncAlertPicture; _overlay.AlertScreenChanged -= WatchList.Refresh; _overlay.AlertScreenChanged -= SyncAlertPicture; };
            }
            if (_options != null)
            {
                NavAppearance.Visibility = NavControls.Visibility = LookButton.Visibility = Visibility.Visible;
                Hotkeys.Ask = (question, note) => AskAbout(new QuestionWindow("KelVolt shortcuts", question, note, "Try other keys", no: null));
                Hotkeys.Attach(_options);
                PageAbout.Attach(_options);
                Closed += (_, __) => Hotkeys.Stop();
                SyncOptions();
                _options.Changed += SyncOptions;
                Closed += (_, __) => _options.Changed -= SyncOptions;
            }
            Closing += (_, e) => { CommitNames(); if (!Quitting && !(Welcoming && _vm.AllTiles().Count == 0) && !SaveOrDiscard(leaving: true)) e.Cancel = true; };
            Closed += (_, __) => { _vm.Changed -= Sync; _vm.EndEdit(); };
            ShowUsage();
            ShowPage(page);
        }

        private WindowState _shownAs;           // normal or maximized, to go back to after being minimized

        private bool _inTaskbar;               // minimized with its own button: the shortcut leaves it there again

        /// <summary>The shortcut's way out: back to the taskbar if it came from there, and else out of sight, leaving the tray icon.</summary>
        public void PutAway()
        {
            bool toTray = !_inTaskbar;
            WindowState = WindowState.Minimized;      // first: everything that follows a minimized window follows this one
            if (!toTray) return;
            Hide();
            _inTaskbar = false;
        }

        /// <summary>Out of the way while a lesson is shown, which is not the user putting it in the taskbar.</summary>
        public void MinimizeForNow()
        {
            bool was = _inTaskbar;
            WindowState = WindowState.Minimized;
            _inTaskbar = was;
        }

        /// <summary>Brings the window to the front, out of the tray or the taskbar.</summary>
        public void BringUp()
        {
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = _shownAs;
            Activate();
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

        /// <summary>True once Layout was shown. The other pages leave the layout alone, so what needs Save waits for this, and then lasts until the window closes.</summary>
        public bool EditingStarted { get; private set; }

        private bool _overlayWanted;

        /// <summary>The first page other than Help and About was opened, after the window itself was: what is changed there should be seen on the overlay.</summary>
        public event Action? OverlayWanted;

        /// <summary>Help and About: nothing to change there.</summary>
        public static bool OnlyRead(SettingsPage page) => page is SettingsPage.Help or SettingsPage.About;

        /// <summary>The page that changes the layout itself.</summary>
        public static bool Edits(SettingsPage page) => page is SettingsPage.Overlays;

        private RadioButton NavFor(SettingsPage page) => page switch
        {
            SettingsPage.Appearance => NavAppearance,
            SettingsPage.Alerts => NavAlerts,
            SettingsPage.Controls => NavControls,
            SettingsPage.Help => NavHelp,
            SettingsPage.About => NavAbout,
            _ => NavOverlays,
        };

        public void ShowPage(SettingsPage page) => NavFor(page).IsChecked = true;   // OnNav does the rest

        private void OnNav(object sender, RoutedEventArgs e)
        {
            CommitNames();   // a name still being typed counts, as it does when the window closes
            var before = Page;
            foreach (var (page, body) in new (SettingsPage, FrameworkElement)[]
                { (SettingsPage.Overlays, PageOverlays), (SettingsPage.Appearance, PageAppearance),
                  (SettingsPage.Alerts, PageAlerts), (SettingsPage.Controls, PageControls), (SettingsPage.Help, PageHelp), (SettingsPage.About, PageAbout) })
            {
                bool shown = NavFor(page) == sender;
                body.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
                if (!shown) continue;
                Page = page;
                if (IsLoaded && page != before) Motion.RiseIn(body);
            }
            if (Page == SettingsPage.Controls) SyncStartup();
            PageScroll.ScrollToTop();
            SyncSpot();
            if (!OnlyRead(Page)) WantOverlay();
            if (Edits(Page))
            {
                StartEditing();
                SyncBoard();
                return;
            }
            LeaveColumn();
            SyncBoard();
        }

        private void WantOverlay()
        {
            if (_overlayWanted) return;
            _overlayWanted = true;
            OverlayWanted?.Invoke();
        }

        private void StartEditing()
        {
            if (EditingStarted) return;
            EditingStarted = true;
            _vm.BeginEdit();
        }

        /// <summary>A topic of the guide opens the readings of an overlay, in its menu.</summary>
        public event Action? ReadingsWanted;

        /// <summary>Show me was clicked in Help.</summary>
        public event Action<Lesson>? LessonWanted;
        public event Action? StarterWanted;

        /// <summary>The page a global setting is on.</summary>
        public static SettingsPage PageOf(GlobalSetting setting) => setting switch
        {
            GlobalSetting.AlarmTiming or GlobalSetting.Alarms => SettingsPage.Alerts,
            GlobalSetting.ReadingSources => SettingsPage.Controls,
            GlobalSetting.Compact => SettingsPage.Overlays,
            _ => SettingsPage.Appearance,
        };

        /// <summary>Goes to a global setting and lights it up for a moment.</summary>
        public void ShowSetting(GlobalSetting setting)
        {
            ShowPage(PageOf(setting));
            BringUp();
            if (setting == GlobalSetting.Alarms) return;      // all of the page
            UpdateLayout();
            FrameworkElement line = setting switch { GlobalSetting.BackgroundOpacity => PanelLine, GlobalSetting.TileOpacity => BoxLine, GlobalSetting.FadeTiles => FadeLine, GlobalSetting.ReadingSources => Sources, GlobalSetting.Compact => CompactLine, _ => SharedTiming };
            line.BringIntoView(new Rect(0, -60, line.ActualWidth, line.ActualHeight + 80));      // with the heading above it
            _light?.Remove();
            _light = SpotLight.On(line);
            Highlighted = line;
        }

        /// <summary>Goes to an option a "Show me" link of Help names, and lights it up. One that is not on its page just now gives way to what switches it on.</summary>
        public void ShowOption(SettingsPage page, string option)
        {
            ShowPage(page);
            BringUp();
            UpdateLayout();
            var line = OptionLines(option).FirstOrDefault(l => l.IsVisible && l.ActualHeight > 0);
            if (line == null) return;
            line.BringIntoView(new Rect(0, -60, line.ActualWidth, line.ActualHeight + 80));
            UpdateLayout();
            _light?.Remove();
            _light = SpotLight.On(line);
            Highlighted = line;
        }

        /// <summary>Where an option is, the closest first; the last is always on its page.</summary>
        private IEnumerable<FrameworkElement> OptionLines(string option)
        {
            static FrameworkElement Line(FrameworkElement control)
            {
                for (DependencyObject? at = control; at != null; at = LogicalTreeHelper.GetParent(at))
                    if (at is SettingLine line) return line;
                return control;
            }
            FrameworkElement[] found = option switch
            {
                "Your overlays" => new FrameworkElement[] { LayoutList },
                "Game" => new FrameworkElement[] { AddGamesButton, LayoutList },
                "Game overlay behaviour" => new FrameworkElement[] { GameChoice, AddGamesButton, LayoutList },
                "Show the name screen for a new overlay" => new FrameworkElement[] { TipName },
                "Tips and questions" => new[] { (FrameworkElement)TipMove.Parent },
                "Which cards work?" or "Download links" or "Undo FPS setup" => new FrameworkElement[] { Sources },
                "When I click Done" => new[] { Line(DoneAsks) },
                "At a side of the screen" => new[] { Line(AtSideAsk) },
                "Second click on X within" => new[] { Line(CloseWaitSlider) },
                "Hotkeys" => new FrameworkElement[] { Hotkeys },
                "The shortcut cycles through" => new FrameworkElement[] { Hotkeys.NextThrough, Hotkeys },
                "Start with Windows" => new FrameworkElement[] { Line(StartupBox), Hotkeys },
                "Tell me about updates when the app starts" => new[] { Line(PageAbout.TellBox), Line(PageAbout.CheckButton) },
                "On-screen alerts" => new[] { Line(AlertBox) },
                "Readings with an alarm" => new FrameworkElement[] { WatchList, Line(AlertBox) },
                "Timing" => new FrameworkElement[] { AlertTiming, Line(SharedTiming) },
                "All on" => new[] { Line(AlarmsOn) },
                "Going off now" => new FrameworkElement[] { GoingOffLine, Line(AlarmsOn) },
                "Repeat" => new FrameworkElement[] { RepeatPart, Line(SoundBox) },
                "Volume" => new FrameworkElement[] { VolumeLine, Line(SoundBox) },
                "Alarm sound" => new[] { Line(SoundBox) },
                "Graph motion" => new[] { Line(MotionBalanced) },
                _ => throw new ArgumentException("no option called " + option),
            };
            return found;
        }

        /// <summary>Puts the light of the last link out.</summary>
        internal void Forget()
        {
            _light?.Remove();
            (_light, Highlighted) = (null, null);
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
            foreach (var button in new[] { ColoursWindows, ColoursDark, ColoursLight })
                Choose(button, int.Parse((string)button.Tag) == (int)o.MenuColours);
            string other = MenuTheme.IsLight ? "Dark mode" : "Light mode";
            LookButton.Content = IconArt.Icon(MenuTheme.IsLight ? IconArt.Moon : IconArt.Sun, 18);
            LookButton.ToolTip = other;
            System.Windows.Automation.AutomationProperties.SetName(LookButton, other);
            foreach (var button in new[] { MotionSmooth, MotionBalanced, MotionOff })
                Choose(button, int.Parse((string)button.Tag) == (int)o.GraphMotion);
            foreach (var button in new[] { LookFlat, LookDepth, LookGlow })
                Choose(button, int.Parse((string)button.Tag) == (int)o.Look);
            foreach (var button in new[] { DoneAsks, DoneLocks, DoneLeaves })
                Choose(button, int.Parse((string)button.Tag) == (int)o.LockWhenDone);
            (TipMove.IsChecked, TipRemove.IsChecked, TipReset.IsChecked, TipCombine.IsChecked, TipName.IsChecked) = (o.TeachMove, o.AskRemove, o.AskReset, o.AskCombine, o.NameScreen);
            TipSave.IsChecked = o.AskToSave;
            TipRemoveReading.IsChecked = o.AskRemoveReading;
            MarkAtSide();
            SyncOpacities();
            Hotkeys.Sync();
            PageAbout.Sync();
            PageHelp.SetHotkeys(o.VisibleHotkey ?? "", o.LockHotkey ?? "", o.NextHotkey ?? "", PieceHotkeys.Range(o.PieceHotkey ?? ""), o.SettingsHotkey ?? "");
            SyncHelpTimes();
            _showingOptions = false;
        }

        private static string And(IReadOnlyList<string> words) => words.Count == 1 ? words[0] : string.Join(", ", words.Take(words.Count - 1)) + " and " + words[^1];

        /// <summary>The line under a global setting that overlays can have for themselves, and whether any does.</summary>
        private (string Words, bool Any) GlobalNote(Func<int, bool> own)
        {
            var which = Enumerable.Range(0, _vm.PieceCount).Where(own).Select(p => (p + 1).ToString()).ToList();
            return (which.Count switch
            {
                0 => "",
                1 => $"Overlay {which[0]} uses a custom opacity setting.",
                _ => $"Overlays {And(which)} use custom opacity settings.",
            }, which.Count > 0);
        }

        /// <summary>Which tiles and overlays do not follow the sliders on the Appearance page.</summary>
        private void SyncOpacities()
        {
            if (_options == null) return;
            var (words, any) = GlobalNote(p => _vm.OwnOpacityOf(p) != null);
            PanelReset.IsEnabled = any;
            PanelReset.Visibility = _vm.PieceCount > 1 ? Visibility.Visible : Visibility.Collapsed;
            PanelNote.Text = _vm.PieceCount > 1 ? words : "";
            PanelNote.Visibility = PanelNote.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

            var tiles = _vm.Tiles.Where(t => t.Opacity != null).ToList();
            BoxReset.IsEnabled = tiles.Count > 0;
            BoxNote.Text = tiles.Count switch { 0 => "", 1 => $"{_vm.TitleOf(tiles[0].Id)} uses a custom opacity setting.", _ => $"{tiles.Count} tiles use custom opacity settings." };
            BoxNote.Visibility = tiles.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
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

        private void OnAtSide(object sender, RoutedEventArgs e)
        {
            _vm.AtSide = Enum.Parse<Settings.SideColumn>((string)((Button)sender).Tag);
            MarkAtSide();
        }

        private void MarkAtSide()
        {
            foreach (var button in new[] { AtSideAsk, AtSideColumn, AtSideStay }) Choose(button, (string)button.Tag == _vm.AtSide.ToString());
        }

        private void OnLockWhenDone(object sender, RoutedEventArgs e)
        {
            _options!.LockWhenDone = (Settings.LockWhenDone)int.Parse((string)((Button)sender).Tag);
            SyncOptions();
        }

        private void OnTip(object sender, RoutedEventArgs e)
        {
            bool on = ((CheckBox)sender).IsChecked == true;
            if (sender == TipMove) _options!.TeachMove = on;
            else if (sender == TipRemove) _options!.AskRemove = on;
            else if (sender == TipRemoveReading) _options!.AskRemoveReading = on;
            else if (sender == TipCombine) _options!.AskCombine = on;
            else if (sender == TipName) _options!.NameScreen = on;
            else if (sender == TipSave) _options!.AskToSave = on;
            else _options!.AskReset = on;
        }

        private void OnColours(object sender, RoutedEventArgs e) => SetColours((Settings.MenuColours)int.Parse((string)((Button)sender).Tag));

        private void OnLookButton(object sender, RoutedEventArgs e) => SetColours(MenuTheme.IsLight ? Settings.MenuColours.Dark : Settings.MenuColours.Light);

        private void SetColours(Settings.MenuColours colours)
        {
            _options!.MenuColours = colours;
            SyncOptions();
        }

        private void OnMotion(object sender, RoutedEventArgs e)
        {
            _options!.GraphMotion = (Settings.GraphMotion)int.Parse((string)((Button)sender).Tag);
            SyncOptions();
        }

        private Settings.WindowsStartup? _startup;

        /// <summary>Windows' own list of what starts at sign-in; without it (in a test) there is no switch.</summary>
        public Settings.WindowsStartup? Startup
        {
            get => _startup;
            set { _startup = value; SyncStartup(); }
        }

        /// <summary>Read each time the page is shown: it can be turned off in Task Manager.</summary>
        private void SyncStartup()
        {
            StartupCard.Visibility = _startup == null ? Visibility.Collapsed : Visibility.Visible;
            if (_startup == null) return;
            var state = _startup.State;
            StartupBox.IsChecked = state == Settings.StartupState.On;
            StartupText.Text = state == Settings.StartupState.Blocked
                ? "Startup is disabled in Windows. Enable it here to restore automatic startup."
                : "KelVolt starts automatically when you sign in, without opening Settings.";
        }

        private void OnStartWithWindows(object sender, RoutedEventArgs e)
        {
            bool done = _startup!.Set(StartupBox.IsChecked == true);
            SyncStartup();      // shows what Windows has now, whatever was clicked
            if (!done) StartupText.Text = "Windows did not allow this change.";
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
            SyncGoingOff();
            AlertBox.IsChecked = alerts.On;
            AlertOptions.Visibility = alerts.On ? Visibility.Visible : Visibility.Collapsed;
            TileAlarms.Visibility = alerts.On ? Visibility.Collapsed : Visibility.Visible;      // alert mode takes over, so only one of them is ever in use
            var alarms = _overlay.BoxesOnScreen().Where(id => Settings.AlertSettings.CanAlarm(id)).ToList();
            AlarmCount.Text = $"On for {alarms.Count(alerts.AlarmOn)} of {alarms.Count} readings. Click a reading to switch only its own";
            SharedTiming.Refresh();
            AlertPulse.Refresh();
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
            var pulse = alerts.SharedAlarm;
            var usual = new Settings.AlarmTimes();
            TimingReset.IsEnabled = (pulse.Pulse, pulse.Rest) != (usual.Pulse, usual.Rest) || (alerts.DelaySeconds, alerts.StaySeconds, alerts.PeekSeconds) != (Settings.AlertSettings.DefaultDelay, Settings.AlertSettings.DefaultStay, Settings.AlertSettings.DefaultPeek);
            TimingNow.Text = $"wait {alerts.DelaySeconds}, pulsate {pulse.Pulse}, {(pulse.Rest == 0 ? "no rest" : pulse.Rest == Settings.AlarmTimes.Once ? "once" : "rest " + pulse.Rest)}, keep {alerts.StaySeconds}, hide after {alerts.PeekSeconds} seconds";
            WatchList.Refresh();
            SyncAlsoShow();
            SyncAlertPicture();
        }

        /// <summary>Names the readings that are past a limit now or just were, so nobody has to search for what sets off the sound. Each name opens its menu.</summary>
        private void SyncGoingOff()
        {
            var ids = _overlay!.GoingOff;
            GoingOffLine.Visibility = ids.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            GoingOffText.Inlines.Clear();
            foreach (var id in ids)
            {
                var reading = new BoxStyleEditor(_overlay, id);
                var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(reading.Title)) { ToolTip = "Open reading settings" };
                link.Click += (_, __) => _overlay.OpenReading(id);
                if (GoingOffText.Inlines.Count > 0) GoingOffText.Inlines.Add(new System.Windows.Documents.LineBreak());
                GoingOffText.Inlines.Add(link);
                GoingOffText.Inlines.Add(id == "checks" ? ": fault detected" : $" {(reading.HigherIsWorse ? "exceeded" : "dropped below")} {reading.LimitText(reading.Style.Warning.On ? Wv2Overlay.Display.BoxLevel.Warning : Wv2Overlay.Display.BoxLevel.Critical)} {reading.Unit}");
            }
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
            PageHelp.SetTimes(new HelpTimes(_options?.CloseWaitSeconds ?? Settings.OverlaySettings.DefaultCloseWait, alerts.DelaySeconds, alerts.StaySeconds, alerts.PeekSeconds, alerts.SharedAlarm.Wait));
        }

        private void OnAlertMode(object sender, RoutedEventArgs e) => _overlay!.Alerts = _overlay.Alerts with { On = AlertBox.IsChecked == true };

        private void OnSound(object sender, SelectionChangedEventArgs e)
        {
            var sound = (Settings.AlarmSound)SoundBox.SelectedIndex;
            if (!IsInitialized || _overlay == null || sound == _overlay.Alerts.Sound) return;
            _overlay.Alerts = _overlay.Alerts.WithSound(sound);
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
            Motion.Fold(RepeatBody, RepeatMark.IsOpen);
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
            bool wanted = IsVisible && WindowState != WindowState.Minimized && Page == SettingsPage.Alerts && _overlay is { Alerts: { On: true, Place: Settings.AlertPlace.Own } a } && a.Show != Settings.AlertShow.Everything;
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
                _overlay.Alerts = _overlay.Alerts with { DelaySeconds = Settings.AlertSettings.DefaultDelay, StaySeconds = Settings.AlertSettings.DefaultStay, PeekSeconds = Settings.AlertSettings.DefaultPeek,
                    Alarm = new Settings.AlarmTimes(_overlay.Alerts.SharedAlarm.Wait) };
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

        private void Sync()
        {
            _syncing = true;
            SyncList();
            GameChoice.Show(_vm);
            DeleteButton.IsEnabled = _vm.LayoutNames.Count > 1;
            SyncOpacities();
            CompactBox.IsChecked = !_vm.Roomy;
            var own = Enumerable.Range(0, _vm.PieceCount).Where(p => _vm.OwnRoomyOf(p) != null).Select(p => (p + 1).ToString()).ToList();
            CompactNote.Text = own.Count switch { 0 => "", 1 => $"Overlay {own[0]} uses a custom setting.", _ => $"Overlays {And(own)} use custom settings." };
            CompactNote.Visibility = own.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            CompactReset.IsEnabled = own.Count > 0;
            CompactReset.Visibility = _vm.PieceCount > 1 ? Visibility.Visible : Visibility.Collapsed;
            CompactText.Text = _vm.ShownByAll == ShowAs.Text ? "Use compact lines" : "Use compact tiles";
            // only what works with the way the overlays are shown
            CompactLine.Visibility = Enumerable.Range(0, _vm.PieceCount).Any(p => _vm.FormatOf(p) is { ShowAs: not ShowAs.Bar, IsFree: false }) ? Visibility.Visible : Visibility.Collapsed;
            SyncBoard();
            if (_options != null && !OverlayNameBox.IsKeyboardFocused) OverlayNameBox.Text = _options.OverlayName;      // it follows the layout
            bool unsaved = _vm.HasUnsavedChanges;
            UnsavedText.Text = $"\u201C{_vm.ActiveName}\u201D has unsaved changes";
            UnsavedTools.Visibility = unsaved ? Visibility.Visible : Visibility.Collapsed;
            if (unsaved) HideSaved();
            _syncing = false;
        }

        private List<string> _listed = new List<string>();
        private DockPanel? _line;      // the name and the actions in the row of the loaded layout; hidden while it is renamed

        /// <summary>One row for each layout. The rows are made again only when the names differ, so what has the keyboard or is being typed stays.</summary>
        private void SyncList()
        {
            var names = _vm.LayoutNames;
            if (names.Count != _listed.Count)
            {
                _listed = names.ToList();
                LayoutList.Items.Clear();
                foreach (var name in _listed)
                {
                    LayoutList.Items.Add(GameRow(name));
                }
            }
            else
                for (int i = 0; i < names.Count; i++)      // renamed: the tile stays, so a click already on its way to it still lands
                {
                    if (_listed[i] == names[i]) continue;
                    NameOf((ListBoxItem)LayoutList.Items[i]).Text = _listed[i] = names[i];
                }
            SyncGames();
            if (LayoutList.SelectedIndex != _vm.ActiveIndex) EndRename(keep: false);
            LayoutList.SelectedIndex = _vm.ActiveIndex;
            ShowLoadedRow();
        }

        private void OnLayoutSelected(object sender, SelectionChangedEventArgs e)
        {
            if (!_syncing && LayoutList.SelectedIndex >= 0) SwitchLayout(LayoutList.SelectedIndex);
        }

        /// <summary>Switches layout, asking about unsaved changes first. Also used by the tray menu.</summary>
        public void SwitchLayout(int index)
        {
            CommitNames();           // a name still being typed belongs to the layout that is being left
            EndRename(keep: true);
            var names = _vm.LayoutNames;
            if (index < 0 || index >= names.Count || index == _vm.ActiveIndex) return;
            string target = names[index];
            if (!SaveOrDiscard(leaving: false))
            {
                Sync();      // the list goes back to the layout that stays
                return;
            }
            // Discarding can remove a new layout or undo a rename, so find the target again.
            var now = _vm.Library;
            for (int i = 0; i < now.Count; i++)
                if (now[i].Name == target) { _vm.SwitchTo(i); return; }
        }

        /// <summary>A question is on screen. The tray menu and the overlay still work then, so whatever would change what is being asked about has to wait.</summary>
        public bool Asking { get; private set; }

        private Action? _afterAnswer;

        /// <summary>Does something once the open question is answered and whatever asked it has finished.</summary>
        public void WhenAnswered(Action next) => _afterAnswer = next;

        private string _saveNote = "";
        private bool _mayRemember;      // the save question offers "Do not ask again"

        /// <summary>Asks something for the overlay, which waits for the answer like a question of Settings itself.</summary>
        public bool AskAbout(QuestionWindow question) => Answer(() => Ask(question)) == true;

        /// <summary>A Windows box for a file, waited for like a question; null when it was cancelled.</summary>
        public string? PickFile(Microsoft.Win32.FileDialog dialog) => Answer(() => dialog.ShowDialog(this) == true ? dialog.FileName : null);

        private bool? Ask(QuestionWindow question)
        {
            question.Owner = this;
            question.ShowDialog();
            return question.Answer;
        }

        private T Answer<T>(Func<T> question)
        {
            if (WindowState == WindowState.Minimized) BringUp();      // a question nobody can see would look like a hang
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
            // closing is always asked about; changing overlays is not once "Do not ask again" was ticked
            if (!leaving && _options is { AskToSave: false }) { _vm.Save(); return true; }
            _mayRemember = !leaving && _options != null;
            string name = $"\u201C{_vm.ActiveName}\u201D";
            string question = $"Save changes to {name}?";
            _saveNote = leaving ? "Don\u2019t save discards your changes. Cancel goes back without closing." : "Don\u2019t save discards your changes. Cancel returns to the overlay without making changes.";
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
            Column?.Commit();
            if (System.Windows.Input.FocusManager.GetFocusedElement(this) is not TextBox box) return;
            if (box == NameBox) EndRename(keep: true);
            else if (box == OverlayNameBox) CommitOverlayName();
            else box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }

        /// <summary>A ready-made layout as a small screen, with its name: what is drawn is where its overlays go.</summary>
        internal static StackPanel StartPicture(int i)
        {
            var parts = new (double X, double Y, int Across, int Down, double W, double H)[][]
            {
                new[] { (20.0, 14.0, 6, 1, 3.0, 16.0) },
                new[] { (1.0, 9.0, 2, 4, 10.0, 5.0) },
                new[] { (48.0, 9.0, 2, 4, 10.0, 5.0) },
                new[] { (19.0, 1.0, 3, 1, 10.0, 6.0), (1.0, 11.0, 1, 3, 10.0, 6.0), (59.0, 11.0, 1, 3, 10.0, 6.0) },
            };
            string[] colours = { "#0FA0D8", "#7E4AC8", "#26A69A", "#EF6C00", "#2ECC71", "#5C9DED" };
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
            return Framed(screen, start.Name);
        }

        /// <summary>A small screen with a name under it.</summary>
        private static StackPanel Framed(System.Windows.Controls.Canvas screen, string name)
        {
            var picture = new StackPanel();
            picture.Children.Add(new Border { Width = 74, Height = 46, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), BorderBrush = Brushes.Transparent, Background = FaultViewModel.Frozen("#0B131B"), Child = screen });      // a sample of the overlay, dark as it is
            picture.Children.Add(new TextBlock { Text = name, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0) });
            return picture;
        }

        /// <summary>What + Create offers: an empty overlay, and the ready-made ones as small screens, which show where their overlays go.</summary>
        private void AddStartButtons()
        {
            void Add(string name, StackPanel picture, Action pick)
            {
                var button = new Button { Content = picture, Style = (Style)FindResource("Picture"), Width = 96, Padding = new Thickness(2, 7, 2, 7), Margin = new Thickness(3, 0, 3, 6) };
                System.Windows.Automation.AutomationProperties.SetName(button, name);
                button.Click += (_, __) =>
                {
                    ShowPicker(false);
                    CommitNames();
                    pick();
                };
                StartButtons.Children.Add(button);
            }
            Add("Empty", Framed(new Canvas { Width = 70, Height = 42 }, "Empty"), CreateEmpty);
            for (int i = 0; i < StartLayout.All.Count; i++)
            {
                var start = StartLayout.All[i];
                Add(start.Name, StartPicture(i), () =>
                {
                    bool empty = _vm.AllTiles().Count == 0;      // an empty board is filled, and keeps its name
                    if (!empty && !_vm.IsFreshStart && !SaveOrDiscard(leaving: false)) return;
                    _vm.StartWith(start, empty ? _vm.ActiveName : null);
                });
            }
        }

        private void OnDuplicate(object sender, RoutedEventArgs e)
        {
            if (!SaveOrDiscard(leaving: false)) return;
            _vm.Duplicate();
        }

        private void OnSave(object sender, RoutedEventArgs e) { CommitNames(); _vm.Save(); ShowSaved(); }

        private void OnDelete(object sender, RoutedEventArgs e)
        {
            if (Answer(() => AskDelete($"Delete \u201C{_vm.ActiveName}\u201D?")))
                _vm.DeleteActive();
        }

        /// <summary>The buttons make way for a box to type the new name in.</summary>
        private void OnRename(object sender, RoutedEventArgs e)
        {
            ListBar.Visibility = Visibility.Hidden;   // it keeps its room, so nothing below moves
            RenameLine.Visibility = Visibility.Visible;
            NameBox.Text = _vm.ActiveName;
            NameBox.SelectAll();
            NameBox.Focus();
        }

        private void EndRename(bool keep)
        {
            if (RenameLine.Visibility != Visibility.Visible) return;   // hiding the box takes its focus away, which comes back here
            RenameLine.Visibility = Visibility.Collapsed;
            ListBar.Visibility = Visibility.Visible;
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

        private void OnCompact(object sender, RoutedEventArgs e) => _vm.Roomy = CompactBox.IsChecked != true;
        private void OnCompactReset(object sender, RoutedEventArgs e) => _vm.ClearOwnRoomy();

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
