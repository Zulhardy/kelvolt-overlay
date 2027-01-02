using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using Wv2Overlay.Display;
using Wv2Overlay.Hardware;
using Wv2Overlay.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Glue between the window, its settings file and the tray icon/menu.</summary>
    public sealed partial class OverlayController : IDisposable, IOverlayOptions
    {
        private readonly MainWindow _window;
        private readonly OverlayViewModel _vm;
        private readonly SettingsStore _store;
        private readonly NotifyIcon _tray;
        private readonly OverlayMenu _menu;
        private readonly DispatcherTimer _saveTimer;
        private double _opacity, _tileOpacity;
        private bool _fadeContent;
        private readonly FpsMonitor? _fps;
        private bool _fpsSetupRequested;

        /// <summary>True when choosing a saved layout will ask about unsaved changes.</summary>
        public static bool SwitchPrompts(int index, int active, bool unsaved) => unsaved && index != active;

        /// <summary>Raised when the user picks another Hot Spot source.</summary>
        private bool _locked;
        private bool? _hideHeader;       // null until the user chooses
        private double _wakeSeconds;
        private bool HidesHeader => _hideHeader ?? true;
        private bool _passing;           // clicks go through because the top row is hidden
        private LockWhenDone _lockWhenDone;
        private bool _teachMove, _askRemove, _askReset;
        private readonly HotkeyManager _hotkeys = new HotkeyManager();
        private readonly Dictionary<int, string> _taken = new Dictionary<int, string>();      // by id: keys another program holds
        private string[] _toldTaken;
        private bool _tellTaken;
        private string _visibleHotkey, _lockHotkey, _nextHotkey, _pieceHotkey, _settingsHotkey;
        private bool _nextCyclesAll;
        private const int VisibleHotkeyId = 1, LockHotkeyId = 2, NextHotkeyId = 3, SettingsHotkeyId = 4, PieceHotkeyId = 5;      // and the three after it
        private const int ActionHotkeyId = PieceHotkeyId + LayoutPieces.Max;      // and one for each HotkeyAction
        private readonly Dictionary<HotkeyAction, string> _actionHotkeys = new Dictionary<HotkeyAction, string>();

        /// <summary>The overlay's window where and as large as it was saved.</summary>
        public static MainWindow CreateWindow(OverlayViewModel vm, FpsMonitor fps, OverlaySettings settings)
        {
            // Known before the window is measured: a bar shows a button instead of its FPS readings until they are set up.
            fps.Enabled = vm.WantsFps;
            vm.FpsStatus = FpsSetup.Describe(fps.State, settings.FpsSetupRequested, FpsSetup.TokenHasGroup());

            // A saved height that is far taller than the saved layout needs means the layout was lost
            // (e.g. the file was rewritten by an older build): fall back to that layout's own height.
            var full = vm.Custom.FullDesignSize;
            var saved = new Rect(settings.Left, settings.Top, settings.Width, settings.Height);
            if (!settings.TightGrid && vm.Custom.Shape == LayoutShape.Grid && vm.Custom.ShowAs == ShowAs.Tiles) saved = MainWindow.AroundTiles(saved, full, vm.Custom.FullRowCount, vm.Custom.Roomy);
            double height = MainWindow.SensibleHeight(saved.Height, saved.Width, full.Width, full.Height);
            var window = new MainWindow(vm);
            window.StartAt(new Rect(saved.Left, saved.Top, saved.Width, height));
            return window;
        }

        public OverlayController(MainWindow window, OverlayViewModel vm, SettingsStore store, OverlaySettings initial, FpsMonitor? fps = null, WindowsColours? windowsColours = null)
        {
            _window = window; _vm = vm; _store = store;
            _menuColours = initial.MenuColours;
            _windowsColours = windowsColours;
            if (_windowsColours != null) _windowsColours.Changed += OnWindowsColours;
            UseMenuColours();
            _fps = fps;
            _fpsSetupRequested = initial.FpsSetupRequested;
            _opacity = initial.Opacity;
            _tileOpacity = initial.TileOpacity;
            _fadeContent = initial.FadeBoxContent;
            _locked = initial.Locked;
            _lockWhenDone = initial.LockWhenDone;
            (_teachMove, _askRemove, _askReset) = (initial.TeachMove, initial.AskRemove, initial.AskReset);
            _nameScreen = initial.NameScreen;
            _askToSave = initial.AskToSave;
            _vm.IsLocked = _locked;
            _vm.FlowingGraphs = initial.FlowingGraphs;
            _vm.GraphGrid = initial.GraphGrid;
            _vm.Look = initial.Look;
            _hideHeader = initial.HideHeader;
            _wakeSeconds = initial.WakeDelay;
            _tellAboutUpdates = initial.TellAboutUpdates;
            _nextCyclesAll = initial.NextCyclesAll;

            _visibleHotkey = initial.EffectiveVisibleHotkey;
            _lockHotkey = initial.EffectiveLockHotkey;
            _nextHotkey = initial.EffectiveNextHotkey;
            _pieceHotkey = initial.EffectivePieceHotkey;
            _settingsHotkey = initial.EffectiveSettingsHotkey;
            _toldTaken = initial.ToldTakenHotkeys ?? Array.Empty<string>();
            foreach (var action in Enum.GetValues<HotkeyAction>()) _actionHotkeys[action] = initial.HotkeyOf(action);
            _fade = new WindowFade(_window);
            _strip = new AlertStripWindow(_vm);
            _stripFade = new WindowFade(_strip);
            _menu = new OverlayMenu(MenuState, new MenuActions(
                SetCustom: SetCustomLayout,
                ToggleVisible: ToggleVisible,
                ToggleLock: () => SetLocked(!_locked),
                ToggleAlerts: ToggleAlerts,
                Settings: OpenEditor,
                ResetPlacement: ResetPosition,
                Help: () => OpenSettings(SettingsPage.Help),
                Quit: Quit,
                ReadingSettings: OpenReadingSettings,
                OverlaySettings: OpenOverlaySettings,
                ShowAs: ShowLayoutAs,
                Combine: Combine,
                HideOverlay: HideOverlay,
                RemoveOverlay: RemoveOverlay,
                Readings: OpenReadings,
                NewOverlay: piece => AddOverlay(piece ?? _vm.Custom.NewPiece),
                SettingsPage: page => { OpenSettings(page); if (_question == null) _editor?.ShowPage(page); },
                ArrangeTiles: ArrangeTiles,
                CreateOverlay: () => { OpenEditor(); if (_question == null) _editor?.ShowPicker(true); },
                CanMoveOut: id => _vm.Custom.CanSplit && _vm.Custom.Tiles.FirstOrDefault(t => t.Id == id) is { } tile && _vm.Custom.TilesOf(tile.Piece).Count > 1,
                MoveOut: MoveOut, ToggleOff: ToggleOff));

            _menus = new SideMenus(_vm, this) { ResetOverlay = ResetOverlay, RemoveOverlay = RemoveOverlay, AddOverlay = AddOverlay, OpenSettings = SettingsFromMenu, KeepPlace = _window.KeepPlace, SetUpFps = SetUpFps,
                RemoveReading = id => { _window.Pieces.RemoveReading(id, _window.Pointer()); SaveNow(); } };
            _menus.KeepOff = () => _editor is { IsVisible: true } settings && settings.WindowState != System.Windows.WindowState.Minimized
                ? settings.WindowState == System.Windows.WindowState.Maximized ? null : PlaceOf(settings) : (System.Windows.Rect?)null;
            _menus.MoveKeptOff = spot => { _editor!.Left = spot.X; _editor.Top = spot.Y; };
            // the tile whose menu is open, beside the overlay or in Settings
            _window.DeletePressed = () => (_menus.Reading ?? (MenusInSettings ? _editor!.Column as ReadingPanel : null))?.RemoveFromLayout();
            _menus.Changed += FollowMenu;
            _menus.Ended += () => { if (!SettingsHolds) LetGo(); };
            _window.Pieces.SettingsOpen = () => _editor is { IsVisible: true } settings && settings.WindowState != System.Windows.WindowState.Minimized;
            _window.Pieces.MenuWanted += MenuFromOverlay;      // the button on the overlay
            _window.Pieces.RemoveWanted += RemoveOverlay;
            _window.AddReadingRequested += () => ShowOverlayMenu(_vm.Custom.NewPiece, readings: true);
            _vm.ReadingWanted += OpenReadingSettings;
            _vm.Custom.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CustomLayoutViewModel.ActiveIndex)) EndWait(); };
            _vm.SettingWanted += setting =>
            {
                if (_editor == null) OpenSettings(LayoutEditorWindow.PageOf(setting));      // one that is open stays where the user put it
                _editor?.BringUp();
                _editor?.ShowSetting(setting);
            };

            _tray = new NotifyIcon { Icon = MakeIcon(), Text = "KelVolt Overlay", Visible = true };
            _tray.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) _menu.ShowFromTray(Cursor.Position); };
            _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) TrayClick(); };
            _tray.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) TrayDoubleClick(); };

            _window.SetPanelOpacity(_opacity);
            _window.SetTileOpacity(_tileOpacity);
            _window.SetFadeBoxContent(_fadeContent);
            _window.CloseWait = TimeSpan.FromSeconds(initial.CloseWaitSeconds);
            _vm.PinSource = initial.PinSource;
            _vm.Custom.AtSide = initial.AtSide;
            _vm.Custom.AskCombine = initial.AskCombine;
            _vm.Custom.AskRemoveReading = initial.AskRemoveReading;
            _vm.Custom.Reordered += () => { if (_undeployed != null) _undeployed = _vm.Custom.ActiveIndex; };      // the new one only changed its row
            _vm.Custom.WithGames = initial.WithGames;
            _vm.Custom.KnownGames = initial.KnownGames ?? Array.Empty<GameTie>();
            _vm.Custom.RemovedGames = initial.HiddenGames ?? Array.Empty<GameTie>();
            _toldGameWait = initial.ToldGameWait;
            _vm.Custom.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(CustomLayoutViewModel.AtSide) or nameof(CustomLayoutViewModel.AskCombine) or nameof(CustomLayoutViewModel.AskRemoveReading)) { SaveNow(); OptionsChanged?.Invoke(); } };      // an open Settings shows it at once
            _firstRunPending = initial.FirstRunPending;
            _vm.Custom.NothingShownYet = _firstRunPending;
            _startedWith = _vm.Custom.ActiveIndex;
            _vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(OverlayViewModel.PinSource)) SaveNow(); };
            ApplyClickThrough();
            _menu.Opened += () => _window.Pieces.SetMenuOpen(true);
            _menu.Closed += () => _window.Pieces.SetMenuOpen(false);
            _window.MenuRequested += id => _menu.ShowAt(Cursor.Position, id == null ? null : (id, _vm.Custom.TitleOf(id)), _vm.Custom.ShowsPieces ? _vm.Custom.ActivePiece : 0);

            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _saveTimer.Tick += (_, __) => { _saveTimer.Stop(); SaveNow(); };
            _glideTimer.Tick += (_, __) => _vm.Glide();
            SetGraphMotion(initial.GraphMotion);
            _fadeTimer.Tick += (_, __) => { if (!_vm.StepFade()) _fadeTimer.Stop(); };
            _vm.EasesFade = System.Windows.SystemParameters.ClientAreaAnimation;
            _vm.FadeStarted += _fadeTimer.Start;
            _alarmTimer.Tick += (_, __) => { if (!_vm.StepAlarms()) _alarmTimer.Stop(); };
            _vm.AlarmStarted += _alarmTimer.Start;
            _soundTimer.Tick += (_, __) => { if (!_vm.StepSound()) _soundTimer.Stop(); };
            _vm.ChimeWanted += PlayChime;
            _window.PlaceChanged += ScheduleSave;
            _window.PlaceChanged += TellAlertScreen;
            _vm.Custom.Changed += ScheduleSave;   // a drag changes the layout at every step
            _vm.Custom.Changed += WatchGames;
            _vm.StylesChanged += ScheduleSave;   // colours and limits are saved shortly after the last change
            if (_fps != null)
            {
                _vm.FpsSetupRequested = _fpsSetupRequested;
                _vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(OverlayViewModel.WantsFps)) UpdateFps(restart: false); };
                _fps.StateChanged += RefreshFpsStatus;
                UpdateFps(restart: false);
            }

            _window.LockToggleRequested += () => SetLocked(!_locked);
            _window.AlertToggleRequested += ToggleAlerts;
            _window.EditRequested += SettingsFromTitleBar;
            _window.ReadingClicked += OpenReading;
            _window.PlaceChanged += () => { if (_menus.Current != null) _menus.KeepClear(Clear(WindowPlace)); };
            _window.SetUpFpsRequested += OpenReadings;
            _window.Closed += (_, __) => _ended = true;
            _window.CloseRequested += Quit;
            _window.HideRequested += () => { if (!SaysHeld()) Choose(AlertVisibility.Toggle(true, _vm.AlertActive, _vm.AlertShowing)); };
            _eye.Clicked += ShowFromCorner;
            _alertMark.Clicked += ShowFromCorner;
            _countdown.Changed += () => _vm.HideIn = _countdown.Left;
            _countdown.Ended += () => Choose(VisibleChoice.Auto);   // back to waiting; an alert that came meanwhile stays up
            _alertsWereOn = _vm.Alerts.On;
            if (_vm.AlertActive)      // a look at the overlay before it starts waiting, as after Settings
            {
                _choice = VisibleChoice.Shown;
                _countdown.StartLater(_vm.Alerts.PeekSeconds);
            }
            _vm.AlertSettingsChanged += OnAlertSettings;
            _vm.AlertStateChanged += ApplyVisibility;
            _window.Dispatcher.BeginInvoke(new Action(ApplyVisibility), DispatcherPriority.Loaded);   // after the window is first shown
            _hoverTimer.Tick += (_, __) => HoverTick(_pointerClock.Elapsed, new System.Windows.Point(Cursor.Position.X, Cursor.Position.Y),
                Control.MouseButtons != MouseButtons.None, PointerShowing());
            _hoverTimer.Start();

            _hotkeys.Pressed += id =>
            {
                if (id == VisibleHotkeyId) ShowOrHideByKey();
                else if (id == LockHotkeyId) LockByKey();
                else if (id == NextHotkeyId) NextOverlay();
                else if (id == SettingsHotkeyId) ToggleSettings();
                else if (id >= ActionHotkeyId) Do((HotkeyAction)(id - ActionHotkeyId));
                else PieceByKey(id - PieceHotkeyId);
            };
            RegisterHotkeys(_visibleHotkey, _lockHotkey);   // a combination another program already owns is simply left inactive
        }

        private bool RegisterOne(int id, string text, string? other)
        {
            _hotkeys.Unregister(id);
            _taken.Remove(id);
            if (string.IsNullOrEmpty(text)) return true;                                   // disabled
            if (!HotkeyGesture.TryParse(text, out var g)) return false;
            if (other != null && HotkeyGesture.TryParse(other, out var o) && o == g) return false;   // both on the same keys
            if (_hotkeys.Register(id, g)) return true;
            if (g.IsValid && !_hotkeys.Holds(g)) _taken[id] = g.ToString();
            return false;
        }

        private (bool VisibleOk, bool LockOk) RegisterHotkeys(string visible, string lockKey)
        {
            UnregisterHotkeys();      // none of them stands in another's way; of two on the same keys the first here gets them
            bool v = RegisterOne(VisibleHotkeyId, visible, null);
            bool l = RegisterOne(LockHotkeyId, lockKey, visible);
            RegisterNext();
            RegisterOne(SettingsHotkeyId, _settingsHotkey, null);
            RegisterPieces();
            foreach (var (action, keys) in _actionHotkeys) RegisterOne(ActionHotkeyId + (int)action, keys, null);
            return (v, l);
        }

        private bool RegisterPieces()
        {
            bool all = true;
            for (int p = 0; p < LayoutPieces.Max; p++) all &= RegisterOne(PieceHotkeyId + p, PieceHotkeys.Of(_pieceHotkey, p), null);
            return all;
        }

        private void UnregisterHotkeys()
        {
            for (int id = VisibleHotkeyId; id < ActionHotkeyId + _actionHotkeys.Count; id++) _hotkeys.Unregister(id);
        }

        private bool RegisterNext()
        {
            _taken.Remove(NextHotkeyId);
            bool taken = HotkeyGesture.TryParse(_nextHotkey, out var next) && HotkeyGesture.TryParse(_visibleHotkey, out var show) && next == show;
            return !taken && RegisterOne(NextHotkeyId, _nextHotkey, _lockHotkey);
        }

        /// <summary>
        /// All-or-nothing: if a new combination cannot be registered the previous ones stay in force. One that is not new may fail: another program had
        /// it already, and that must not stand in the way of changing the other.
        /// </summary>
        private (bool VisibleOk, bool LockOk) TryApplyHotkeys(string visible, string lockKey)
        {
            var result = RegisterHotkeys(visible, lockKey);
            bool same = HotkeyGesture.TryParse(visible, out var v) && HotkeyGesture.TryParse(lockKey, out var l) && v == l;
            result = (result.VisibleOk || visible == _visibleHotkey, result.LockOk || (lockKey == _lockHotkey && !same));
            if (result.VisibleOk && result.LockOk)
            {
                _visibleHotkey = visible; _lockHotkey = lockKey;
                SaveNow();
                OptionsChanged?.Invoke();
            }
            else RegisterHotkeys(_visibleHotkey, _lockHotkey);
            return result;
        }

        // ---- hide to an eye, and a clickable lock icon even while click-through --------------------------

        private readonly HiddenEyeWindow _eye = new HiddenEyeWindow();
        private readonly HiddenEyeWindow _alertMark = HiddenEyeWindow.ForAlert();
        private readonly DispatcherTimer _hoverTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        private bool _hoverInteractive;

        private VisibleChoice _choice = VisibleChoice.Auto;
        private readonly WindowFade _fade;
        private readonly AlertStripWindow _strip;
        private readonly WindowFade _stripFade;
        private readonly SideMenus _menus;
        private bool _alertsWereOn, _announceWaiting, _ended;

        /// <summary>Ends the app; open settings close first and ask about unsaved changes.</summary>
        private void Quit()
        {
            if (_question is { } question)      // Settings is closed, so nothing else waits for it
            {
                question.Close();
                _window.Dispatcher.BeginInvoke(new Action(Quit));
                return;
            }
            if (WaitsForAnswer()) { _editor!.WhenAnswered(Quit); return; }
            _quitting = true;   // a welcome that is not over comes again at the next start
            if (_firstRunPending && _editor != null) _editor.Quitting = true;      // nothing to ask: it all starts again
            if (_editor is { IsVisible: false, Quitting: false } put && _vm.Custom.HasUnsavedChanges) put.BringUp();      // the question needs its window
            _editor?.Close();   // asks about unsaved changes first; the windows it shows again must still be there
            if (_editor != null) { _quitting = false; return; }      // Cancel
            _menus.Close();
            _vm.Custom.EndEdit();
            System.Windows.Application.Current.Shutdown();
        }

        private readonly Sound.ChimePlayer _chimes = new Sound.ChimePlayer();

        /// <summary>Runs only while an alert is heard.</summary>
        private readonly DispatcherTimer _soundTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };

        private void PlayChime(Sound.Chime chime)
        {
            const double gap = 0.05;      // Windows needs a moment to start the next one
            var alerts = _vm.Alerts;
            double longest = chime switch { Sound.Chime.Warning => alerts.WarningRepeat - gap, Sound.Chime.Critical => alerts.CriticalRepeat - gap, _ => double.PositiveInfinity };
            _chimes.Play(alerts.Sound, chime, alerts.SoundVolume, longest);
            _soundTimer.Start();
        }

        private void ToggleAlerts()
        {
            _vm.Alerts = _vm.Alerts with { On = !_vm.Alerts.On };
            // Settings keeps the overlay up, so alerts just switched on seem to do nothing until it closes
            if (_editor != null && _vm.KeepShown && _vm.AlertActive) SayBesideTitle("Alerts are on. The overlay hides after you close Settings");
            else StopSaying();
        }

        private readonly HideCountdown _countdown = new HideCountdown();

        public AlertStripWindow AlertStrip => _strip;
        public HiddenEyeWindow AlertMark => _alertMark;
        public HiddenEyeWindow HiddenEye => _eye;
        public HideCountdown Countdown => _countdown;

        /// <summary>A click on the corner button. In alert mode it is a short look: the overlay hides again after the countdown in its bell, which waits while the pointer is on the overlay.</summary>
        public void ShowFromCorner()
        {
            Choose(VisibleChoice.Shown);
            if (_vm.AlertActive) _countdown.Start(_vm.Alerts.PeekSeconds);
        }

        private void Choose(VisibleChoice choice)
        {
            _menus.Close();      // it holds the overlay on screen
            _countdown.Stop();
            _choice = choice;
            ApplyVisibility();
        }

        private void OnAlertSettings()
        {
            if (_vm.Alerts.On != _alertsWereOn)
            {
                _countdown.Stop();
                _alertsWereOn = _announceWaiting = _vm.Alerts.On;
                _choice = VisibleChoice.Auto;   // switching alert mode starts afresh
                // On the bell, its key or the menu: a last look first, as after Settings. The alert state changed just before this and may
                // already have begun to fade the overlay out, so one that is still fading counts as on the screen.
                if (_vm.AlertActive && (_window.IsVisible || _strip.IsVisible) && !_vm.KeepShown)
                {
                    _choice = VisibleChoice.Shown;
                    _countdown.StartLater(_vm.Alerts.PeekSeconds);
                }
            }
            TellAlertScreen();
            ScheduleSave();
            ApplyVisibility();
        }

        /// <summary>Shows or hides the overlay as the user's last choice and alert mode ask. Hidden by the user leaves the eye; waiting for an alert leaves nothing.</summary>
        private void ApplyVisibility()
        {
            if (_ended) return;   // Windows is closing the app (signing out, say): a closed window cannot be shown again
            if (Withheld)
            {
                _strip.Hide(); _eye.Hide(); _alertMark.Hide();
                _fade.Hide(fade: false);
                return;
            }
            bool show = AlertVisibility.Wanted(_choice, _vm.AlertActive, _vm.AlertShowing, _vm.IsEditing || _vm.KeepShown, _gameHidden);
            _tray.Text = _vm.AlertActive ? "KelVolt Overlay \u2013 on-screen alerts" : "KelVolt Overlay";
            if (show && _choice == VisibleChoice.Auto && _vm.AlertBoxesOnly)   // the alert's boxes at their own place, without the overlay
            {
                _eye.Hide();
                ShowBell();   // still there to bring up the whole overlay
                _fade.Hide(fade: true);
                _strip.Place(_window.Pieces.Lead.Scale, LeadPlace,
                    new System.Windows.Rect(_alertMark.Left, _alertMark.Top, _alertMark.Width, _alertMark.Height), MainWindow.WorkAreasDip());
                _stripFade.Show(fade: true);
                return;
            }
            _stripFade.Hide(fade: _choice != VisibleChoice.Hidden);   // putting it away by hand is immediate
            if (show)
            {
                _eye.Hide();
                _alertMark.Hide();
                _fade.Show(fade: _vm.AlertShowing && !_vm.IsEditing && !_vm.KeepShown && _choice == VisibleChoice.Auto);
                return;
            }
            _fade.Hide(fade: _choice == VisibleChoice.Auto && _vm.AlertActive);   // hiding by hand is immediate
            var mark = AlertVisibility.Mark(overlayVisible: false, _choice, _vm.AlertActive, _gameHidden);
            if (mark != CornerMark.Eye) _eye.Hide();
            if (mark != CornerMark.Alert) _alertMark.Hide();
            if (mark == CornerMark.None) return;
            if (mark == CornerMark.Alert)
            {
                ShowBell();
                if (_announceWaiting)
                {
                    _announceWaiting = false;
                    _tray.ShowBalloonTip(5000, "KelVolt Overlay", "On-screen alerts: the overlay is hidden until a reading with its alarm on needs attention."
                        + $" The bell in the corner shows it for {_vm.Alerts.PeekSeconds} seconds"
                        + (string.IsNullOrEmpty(_visibleHotkey) ? "." : $"; {_visibleHotkey} keeps it up."), ToolTipIcon.None);
                }
                return;
            }
            ShowInCorner(_eye);
        }

        /// <summary>Nothing of the overlay is on the screen, whatever asks for it: it is being made and not deployed yet.</summary>
        public bool Withheld { get; private set; }

        internal void Withhold() { Withheld = true; _countdown.Stop(); ApplyVisibility(); }

        internal void Release()
        {
            if (!Withheld) return;
            Withheld = false;
            _choice = VisibleChoice.Shown;
            ApplyVisibility();
        }

        private bool _firstRunPending;
        private int _startedWith;

        /// <summary>An overlay was deployed, or the welcome skipped: the next start shows no first run.</summary>
        internal void EndFirstRun()
        {
            _firstRunPending = false;
            if (_tellTaken) TellSoon();
            _vm.Custom.NothingShownYet = false;
            SaveNow();
        }

        /// <summary>For the preview of the alerts in Settings, which shows them at their real size.</summary>
        private void TellAlertScreen()
        {
            if (_window.Pieces.Lead is not { } lead) return;
            _vm.AlertScreen = (lead.Scale, AlertStripWindow.AreaFor(_vm.Alerts, LeadPlace, MainWindow.WorkAreasDip()).Size);
        }

        private void ShowBell()
        {
            _alertMark.SetPeek(_vm.Alerts.PeekSeconds);
            ShowInCorner(_alertMark);
        }

        /// <summary>Where the overlay is; with several, the first one that is not hidden by itself.</summary>
        private System.Windows.Rect LeadPlace => _window.Pieces.Lead is var lead ? new System.Windows.Rect(lead.Left, lead.Top, lead.Width, lead.Height) : default;

        private void ShowInCorner(HiddenEyeWindow button)
        {
            var spot = PlacementMath.CornerSpot(LeadPlace, MainWindow.WorkAreasDip());
            button.Left = spot.X; button.Top = spot.Y;
            button.Show();
        }

        /// <summary>Click-through follows the lock, except while editing, when the tiles must take clicks; while locked it is briefly switched off whenever the pointer is over a header icon.</summary>
        private void ApplyClickThrough()
        {
            _hoverInteractive = false;
            _window.Pieces.SetClickThrough(_passing || (_locked && !_vm.IsEditing));
        }

        private readonly System.Diagnostics.Stopwatch _pointerClock = System.Diagnostics.Stopwatch.StartNew();
        private readonly HeaderReveal _reveal = new HeaderReveal();
        private SparkWindow? _sparks;

        /// <summary>The sparks around the pointer while they are on the screen, for tests.</summary>
        internal SparkWindow? Sparks => _sparks is { IsVisible: true } ? _sparks : null;

        private void ShowWait(System.Windows.Point pt)
        {
            if (_reveal.Progress > 0)
                (_sparks ??= new SparkWindow()).Follow(PresentationSource.FromVisual(_window)?.CompositionTarget.TransformFromDevice.Transform(pt) ?? pt, _reveal.Progress, _reveal.Wake);
            else if (_reveal.Shown) _sparks?.Finish();
            else _sparks?.Drop();
        }
        /// <summary>Device pixels a resting hand may wander without the wait starting again.</summary>
        private const double StillWithin = 10;
        private static readonly TimeSpan FadeInGrace = TimeSpan.FromMilliseconds(150);
        private System.Windows.Point? _restingAt;
        private TimeSpan _shownAt;

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct CursorInfo { public int Size, Flags; public IntPtr Cursor; public int X, Y; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CursorInfo info);

        /// <summary>False when a game has hidden the pointer; wherever it was left is then not someone pointing.</summary>
        private static bool PointerShowing()
        {
            var info = new CursorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<CursorInfo>() };
            return !GetCursorInfo(ref info) || (info.Flags & 1) != 0;
        }

        /// <summary>Follows the pointer: wakes or hides the top row, and lets a locked overlay take clicks over its buttons only.</summary>
        public void HoverTick(TimeSpan now, System.Windows.Point pt, bool buttonDown = false, bool pointerShowing = true)
        {
            FollowPointer(now, pt, buttonDown, pointerShowing);
            // the wrench comes with the title bar, and waits a moment for a pointer on its way there
            bool titled = _window.IsVisible && (!HidesHeader || _reveal.Shown);
            if (pointerShowing && _window.Pieces.IsUnder(pt)) _lastUnder = now;
            _window.Pieces.PointedAt = titled && _lastUnder is { } last && now >= last && now - last < TabLinger;
        }

        private static readonly TimeSpan TabLinger = TimeSpan.FromMilliseconds(700);
        private TimeSpan? _lastUnder;

        private void FollowPointer(TimeSpan now, System.Windows.Point pt, bool buttonDown, bool pointerShowing)
        {
            if (!_window.IsVisible)
            {
                if (!_reveal.Shown) _reveal.Reset();      // a wait cut short does not carry over to the next time the overlay is up
                _sparks?.Drop();
                return;
            }
            if (pointerShowing && !buttonDown) _window.Pieces.PointAt(pt);
            if (_countdown.Active) _countdown.Follow(pointerShowing && _window.Pieces.IsUnder(pt), now);   // a pointer a game has hidden is not on the overlay
            if (HidesHeader)
            {
                _reveal.Wake = TimeSpan.FromSeconds(_wakeSeconds);
                bool held = _vm.IsEditing || _window.Pieces.IsDragging || _menu.IsOpen;
                bool keep = held || _countdown.Active || KeepsTitle(now);   // the countdown is in the top row
                bool was = _reveal.Shown;
                bool resting = _window.Pieces.IsUnder(pt);
                if (!was && !keep)
                {
                    // waking takes a pointer that can be seen, resting, with nothing pressed: anything else is someone playing
                    if (!resting || buttonDown || !pointerShowing) { _restingAt = null; resting = false; }
                    else if (_restingAt is { } at && (pt - at).Length > StillWithin) { _restingAt = pt; resting = false; }
                    else _restingAt ??= pt;
                }
                _reveal.Tick(now, resting, keep);
                if (!was && _reveal.Shown) _shownAt = now;
                _window.Pieces.SetWake(_reveal.Progress);
                ShowWait(pt);
                _window.HeaderHidden = !_reveal.Shown;
                if (!_reveal.Shown)
                {
                    if (was || !_passing) { _passing = true; _hoverInteractive = false; _window.Pieces.SetClickThrough(true); }   // nothing is caught until the row is back
                    TakeClicks(pointerShowing && _window.Pieces.IsOnButton(pt));      // but a button in plain sight must work
                    return;
                }
                if (_passing && !held && now - _shownAt < FadeInGrace) return;   // nothing is clicked while it is still appearing
            }
            else
            {
                _reveal.Reset();
                _window.Pieces.SetWake(0);
                _sparks?.Drop();
                _window.HeaderHidden = false;
            }
            if (_passing) { _passing = false; ApplyClickThrough(); }
            if (!_locked || _vm.IsEditing) return;
            bool over = false;
            foreach (var r in _window.HotspotsOnScreen()) if (r.Contains(pt)) { over = true; break; }
            TakeClicks(over);
        }

        /// <summary>Lets an overlay that passes clicks through take them, while the pointer is over a button.</summary>
        private void TakeClicks(bool over)
        {
            if (over == _hoverInteractive) return;
            _hoverInteractive = over;
            _window.Pieces.SetClickThrough(!over);
        }

        public OverlaySettings Snapshot() { var lib = _vm.Custom.ToLibrary(); var bounds = _window.SavedBounds; return new OverlaySettings(
            bounds.X, bounds.Y, bounds.Width, bounds.Height, _opacity, _locked, _vm.Decimals, _vm.ShowPcName, OverlayLayout.Custom, null, lib.Layouts, lib.Active, _visibleHotkey, _lockHotkey, _nextHotkey, _tileOpacity, _fadeContent, _fpsSetupRequested,
            _vm.StyleOverrides.Count == 0 ? null : new System.Collections.Generic.Dictionary<string, BoxStyle>(_vm.StyleOverrides),
            _vm.OverlayName,
            _vm.Alerts == new AlertSettings() ? null : _vm.Alerts,
            (int)_window.CloseWait.TotalSeconds,
            LockWhenDone: _lockWhenDone, TeachMove: _teachMove, AskRemove: _askRemove, AskReset: _askReset, GraphMotion: _graphMotion, GpuRamGB: _vm.GpuRamGB, FlowingGraphs: _vm.FlowingGraphs, GraphGrid: _vm.GraphGrid, Look: _vm.Look,
            HideHeader: _hideHeader, WakeDelay: _wakeSeconds, TellAboutUpdates: _tellAboutUpdates, NextCyclesAll: _nextCyclesAll,
            GroupColours: _vm.GroupColours.Count == 0 ? null : new System.Collections.Generic.Dictionary<string, string>(_vm.GroupColours),
            PinSource: _vm.PinSource, AtSide: _vm.Custom.AtSide, AskCombine: _vm.Custom.AskCombine, AskRemoveReading: _vm.Custom.AskRemoveReading, NameScreen: _nameScreen, AskToSave: _askToSave, TightGrid: true, MenuColours: _menuColours, FirstRunPending: _firstRunPending,
            WithGames: _vm.Custom.SavedWithGames, ToldGameWait: _toldGameWait, PresetsGone: true, KnownGames: _vm.Custom.KnownGames is { Count: > 0 } games ? games.ToArray() : null,
            HiddenGames: _vm.Custom.RemovedGames is { Count: > 0 } removed ? removed.ToArray() : null,
            PieceHotkey: _pieceHotkey, SettingsHotkey: _settingsHotkey, ActionHotkeys: ChangedActionHotkeys(),
                ToldTakenHotkeys: _toldTaken.Length > 0 ? _toldTaken : null); }

        /// <summary>Only those that differ from the default, so that the others follow a default that changes.</summary>
        private Dictionary<string, string>? ChangedActionHotkeys()
        {
            var changed = _actionHotkeys.Where(h => h.Value != OverlaySettings.DefaultHotkey(h.Key)).ToDictionary(h => h.Key.ToString(), h => h.Value);
            return changed.Count > 0 ? changed : null;
        }

        public void SaveNow()
        {
            try
            {
                var now = Snapshot();
                _store.Save(now);
                if (_editor == null) return;
                string choices = Choices(now);
                if (choices != _savedChoices) _editor.ShowSaved();
                _savedChoices = choices;
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException) { /* settings are best-effort */ }
        }

        private LayoutEditorWindow? _editor;
        private string _savedChoices = "";

        /// <summary>Everything the user can set, to tell a change from a save that writes the same again. The overlay's place is left out: it moves by itself while editing.</summary>
        private static string Choices(OverlaySettings s) => System.Text.Json.JsonSerializer.Serialize(s with { Left = 0, Top = 0, Width = 0, Height = 0 });

        /// <summary>Set by the app; null leaves the switch out of Settings.</summary>
        public WindowsStartup? Startup { get; set; }

        private void OpenEditor() => OpenSettings(SettingsPage.Overlays);

        /// <summary>The screens, for telling whether Settings is on the same one as an overlay.</summary>
        internal Func<IReadOnlyList<System.Windows.Rect>> Screens = MainWindow.WorkAreasDip;

        /// <summary>Settings is open, not minimized, and free to take a menu: no lesson, no question and nothing being made.</summary>
        private bool SettingsTakesMenus => _lesson == null && !Withheld && _question == null && _editor is { IsVisible: true } editor && editor.WindowState != System.Windows.WindowState.Minimized;

        /// <summary>Settings is open on another screen than that overlay. Its menu then stays beside it.</summary>
        private bool SettingsElsewhere(int piece)
        {
            if (_editor is not { IsVisible: true } editor || editor.WindowState == System.Windows.WindowState.Minimized) return false;
            var windows = _window.Pieces.Windows;
            var screens = Screens();
            return PlacementMath.PickArea(PlaceOfEditor(editor), screens) != PlacementMath.PickArea(windows[Math.Clamp(piece, 0, windows.Count - 1)].Bounds, screens);
        }

        /// <summary>The settings button beside an overlay: with Settings on the same screen the menu opens in there, whatever page it was on.</summary>
        private void MenuFromOverlay(int piece)
        {
            if (SettingsTakesMenus && !SettingsElsewhere(piece)) _editor!.ShowPage(SettingsPage.Overlays);
            ShowOverlayMenu(piece, readings: false);
        }

        /// <summary>The gear on the title bar: the same as the overlay's button for an open Settings. Otherwise it opens Settings, which takes an open menu in.</summary>
        private void SettingsFromTitleBar()
        {
            var windows = _window.Pieces.Windows;
            int piece = 0;
            for (int i = 0; i < windows.Count; i++) if (windows[i] == _window.Pieces.Pointed) piece = i;
            if (SettingsTakesMenus) { MenuFromOverlay(piece); return; }
            OpenEditor();
            if (!SettingsElsewhere(piece)) MoveMenuIn();
        }

        /// <summary>"Settings" in an overlay's menu asks for Settings by name: it comes up where it is, and the menu moves into it.</summary>
        private void SettingsFromMenu()
        {
            OpenEditor();
            MoveMenuIn();
        }

        /// <summary>The menu beside an overlay, of the overlay or of one reading, goes into Settings.</summary>
        private void MoveMenuIn()
        {
            if (!SettingsTakesMenus || _menus.Current is not { } menu) return;
            var reading = _menus.Reading?.Id;      // the menu of a reading marks no overlay
            if ((reading != null ? _vm.Custom.PieceOf(reading) : _vm.Custom.MarkedPiece) is not int piece || piece < 0 || piece >= _vm.Custom.PieceCount) return;
            var editor = _editor!;
            menu.Commit();      // a name still being typed counts
            _menus.Close();
            editor.ShowPage(SettingsPage.Overlays);
            editor.BringUp();
            if (reading != null) editor.ShowReadingColumn(reading); else editor.ShowMenu(piece, false);
        }

        /// <summary>The Settings hotkey: opens the window or brings it forward, and minimizes it when it is already in front.</summary>
        public void ToggleSettings(bool? inFront = null)
        {
            if (_editor == null) { OpenEditor(); _editor?.Activate(); }
            else if (_editor.WindowState != System.Windows.WindowState.Minimized && (inFront ?? _editor.IsActive) && !_editor.Asking) _editor.PutAway();
            else _editor.BringUp();
        }

        /// <summary>
        /// Opens the settings window on a page. A menu beside the overlay stays open; on the Overlays page it moves into the window, which has a place for it.
        /// Help and About leave the overlay as it is, the others keep it in sight. A window that is already open keeps its page when asked for Layout,
        /// which is what the gear and the menu do.
        /// </summary>
        private void OpenSettings(SettingsPage page)
        {
            _endFirstStart?.Invoke();
            if (_question != null) { _question.Activate(); return; }
            if (_editor != null)
            {
                if (page != SettingsPage.Overlays || LayoutEditorWindow.OnlyRead(_editor.Page)) _editor.ShowPage(page);
                _editor.BringUp();
                return;      // where the user has it
            }
            if (!LayoutEditorWindow.OnlyRead(page)) KeepForSettings();
            ForgetFailedFps();
            _savedChoices = Choices(Snapshot());
            TellAlertScreen();
            var editor = _editor = new LayoutEditorWindow(_vm.Custom, _vm, this, page);
            var crashes = new CrashLog(CrashLog.Beside(_store.FilePath));
            editor.PageAbout.ShowTransfer(crashes.HasEntries);
            editor.PageAbout.CrashExportWanted += () => ExportCrashLog(crashes);
            editor.PageAbout.ExportWanted += ExportSettings;
            editor.PageAbout.ImportWanted += () => ImportSettings(confirm: true);
            editor.OverlayWanted += KeepForSettings;
            editor.ColumnOpening += () => _menus.Close();      // one menu at a time, wherever it is
            editor.ColumnChanged += FollowMenu;
            editor.MenuLeft += (piece, reading) =>
            {
                if (reading == null) { OpenOverlaySettings(piece); return; }
                _vm.Custom.MarkedPiece = piece;      // as it was in Settings: with a way back, and the overlay's readings can still be clicked
                OpenReadingSettings(reading);
            };
            editor.Activated += (_, __) => SettingsTaken();
            editor.Deactivated += (_, __) => SettingsLeft();
            editor.RemoveOverlay = RemoveOverlay;
            editor.RemoveReading = id => _window.Pieces.RemoveReading(id, _window.Pointer());      // not saved here: it waits for Save, as the rest of the layout
            editor.Startup = Startup;
            editor.SetUpFps = SetUpFps;
            editor.RunningGames = () => _programs?.WithWindows() ?? Array.Empty<Settings.GameTie>();
            editor.InstalledGames = () => System.Threading.Tasks.Task.Run(() => Installed?.Invoke() ?? Array.Empty<Games.InstalledGame>());
            editor.MiddleSpot = size => Middle(PlaceOfEditor(editor), size);
            string games = GameChoices();
            bool deploy = false;
            editor.DeployWanted += () => deploy = true;
            editor.CreateWanted += () => AskName(editor);
            editor.CreateNamed += CreateOverlay;
            editor.StateChanged += (_, __) =>      // minimized, it is as if it were closed: the overlay is not held on screen, unless a menu holds it
            {
                if (editor.WindowState == System.Windows.WindowState.Minimized)
                {
                    _settingsKept = false;
                    if (_menus.Current == null) LetGo();
                }
                else
                {
                    _minimizedForLesson = false;
                    if (!LayoutEditorWindow.OnlyRead(editor.Page)) KeepForSettings();
                }
            };
            editor.ReadingsWanted += OpenReadings;
            editor.LessonWanted += lesson => editor.Dispatcher.BeginInvoke(() => StartLesson(lesson, fromHelp: true));      // once the click is over
            editor.StarterWanted += () => editor.Dispatcher.BeginInvoke(ShowStarter);
            editor.Sources.UndoFpsSetup = UndoFpsSetup;
            _editor.Closed += (_, __) =>
            {
                _deployNear = PlaceOfEditor(editor);
                _editor = null;
                (_settingsKept, _minimizedForLesson, _seenBySettings) = (false, false, null);
                _menus.Rebase();      // what was thrown away on the way out is not the menu's to put back
                if (deploy || Undeployed) _menus.Close();      // it is about what is on the screen until now
                if (_menus.Current == null) LetGo();
                if (deploy || Undeployed) Deploy();      // closing and saving deploys a new overlay too; discarded, there is none left
                else if (_firstRunPending && !_quitting && !_ended) Skip();
                if (!_ended)
                {
                    LeaveOff();
                }
                if (!_quitting && !_ended) GamesAfterEditor(deploy || games != GameChoices());
            };
            PlaceEditor();
            _editor.Show();
        }

        private bool _settingsKept, _minimizedForLesson;
        private UndoPoint? _seenBySettings;

        /// <summary>The overlay is held on screen for Settings, so closing a menu does not let it go.</summary>
        private bool SettingsHolds => _editor != null && _settingsKept;

        private void KeepForSettings()
        {
            _settingsKept = true;
            KeepShown();
        }

        /// <summary>The overlays page of Settings is on screen, which has a place of its own for the menu of an overlay. A lesson needs it beside the overlay.</summary>
        private bool MenusInSettings => _lesson == null && !Withheld && _editor is { IsVisible: true, Page: SettingsPage.Overlays } editor && editor.WindowState != System.Windows.WindowState.Minimized;

        /// <summary>Settings was picked up.</summary>
        internal void SettingsTaken() => _seenBySettings = _menus.Current == null ? null : new UndoPoint(_vm, this);

        /// <summary>Settings was put down: Undo in a menu puts back what is done in the menu from here on, not what was changed in Settings.</summary>
        internal void SettingsLeft() { if (_seenBySettings?.Changed == true) _menus.Rebase(); _seenBySettings = null; }

        // ---- A new overlay, made off the screen and deployed onto it -------------------------------------------

        private int? _undeployed;            // the layout that is being made, while it is not deployed
        private System.Windows.Rect _deployNear;
        private DragHint? _hint;
        private System.Windows.Threading.DispatcherTimer? _hintTimer;

        /// <summary>There is a new overlay that is not on the screen yet.</summary>
        internal bool Undeployed => _undeployed != null;

        /// <summary>The line saying that the overlay can be dragged; null when it is not on screen.</summary>
        internal string? DeployHint => _hint is { IsVisible: true } ? _hint.Words : null;

        /// <summary>How long that line stays when nothing is moved.</summary>
        internal TimeSpan HintTime { get; set; } = TimeSpan.FromSeconds(20);

        // ---- A first start -----------------------------------------------------------------------------------

        private bool _quitting;

        /// <summary>Opens the welcome in the KelVolt window. Nothing of the overlay is on screen until it is deployed or skipped.</summary>
        public void BeginFirstRun()
        {
            Withhold();
            _window.ResetSize();      // what is made here starts at its own size, not the small one the window opened with
            OpenSettings(SettingsPage.Overlays);
            var editor = _editor!;
            editor.Welcoming = true;
            var view = new FirstRunView();
            view.Named += name => { CreateOverlay(name); editor.CloseFirstRun(); };
            view.LoadWanted += () => { editor.CloseFirstRun(); editor.ShowPicker(true); };
            view.ImportWanted += () => ImportSettings(confirm: false);      // nothing to lose yet
            view.Skipped += editor.Close;      // closing the window does the same
            editor.ShowFirstRun(view);
        }

        // ---- All settings as one file ------------------------------------------------------------------------

        /// <summary>Settings from a file are to replace these once the app has shut down, and it is to start again.</summary>
        public event Action<OverlaySettings>? ImportChosen;

        internal Func<string?>? PickExport { get; set; }
        internal Func<string?>? PickImport { get; set; }

        private void ExportSettings()
        {
            var editor = _editor!;
            string? path = PickExport != null ? PickExport() : editor.PickFile(new Microsoft.Win32.SaveFileDialog
                { Title = "Export settings", Filter = SettingsTransfer.FileFilter, FileName = SettingsTransfer.FileName(DateTime.Now) });
            if (path == null) return;
            try
            {
                SettingsTransfer.Export(Snapshot(), path);
                editor.PageAbout.ShowExported(null);
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException) { editor.PageAbout.ShowExported(ex.Message); }
        }

        private void ExportCrashLog(CrashLog crashes)
        {
            var editor = _editor!;
            string? path = PickExport != null ? PickExport() : editor.PickFile(new Microsoft.Win32.SaveFileDialog
                { Title = "Export crash log", Filter = "Text files (*.txt)|*.txt", FileName = CrashLog.FileName(DateTime.Now) });
            if (path == null) return;
            try
            {
                crashes.Export(path);
                editor.PageAbout.ShowCrashExported(null);
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException) { editor.PageAbout.ShowCrashExported(ex.Message); }
        }

        private void ImportSettings(bool confirm)
        {
            var editor = _editor!;
            string? path = PickImport != null ? PickImport() : editor.PickFile(new Microsoft.Win32.OpenFileDialog
                { Title = "Import settings", Filter = SettingsTransfer.FileFilter });
            if (path == null) return;
            _menus.Close();
            var imported = SettingsTransfer.Read(path);
            if (imported == null)
            {
                var refused = new QuestionWindow("Import settings", "This file can't be used",
                    "It is not a KelVolt settings file, or it comes from a newer version. Nothing was changed.", "OK", no: null);
                refused.CancelButton.Visibility = System.Windows.Visibility.Collapsed;
                editor.AskAbout(refused);
                return;
            }
            if (confirm && !editor.AskAbout(new QuestionWindow("Import settings", "Import settings and restart?",
                    "Your current overlays and settings will be replaced with those in the selected file. A backup of your existing settings will be saved before KelVolt restarts.", "Import and restart", no: null))) return;
            ImportChosen?.Invoke(imported);
            editor.Quitting = true;      // what is unsaved is replaced too
            editor.Dispatcher.BeginInvoke(new Action(Quit));
        }

        /// <summary>The name screen by itself, for + Create.</summary>
        private void AskName(LayoutEditorWindow editor)
        {
            var view = new FirstRunView(nameOnly: true);
            view.Named += _ =>
            {
                if (view.NoMoreBox.IsChecked == true) ((IOverlayOptions)this).NameScreen = false;
                CreateOverlay(view.NameBox.Text.Trim() is { Length: > 0 } typed ? typed : _vm.Custom.NextName());
                editor.CloseFirstRun();
            };
            view.Cancelled += editor.CloseFirstRun;
            editor.ShowFirstRun(view);
        }

        /// <summary>The popup about shortcuts that do nothing, while it is on screen.</summary>
        public QuestionWindow? TakenNotice { get; private set; }

        /// <summary>Says which shortcuts another program holds: now, or once the welcome is over.</summary>
        public void TellTakenHotkeys()
        {
            _tellTaken = true;
            if (!_firstRunPending) TellSoon();
        }

        private void TellSoon() => _window.Dispatcher.BeginInvoke(new Action(TellTaken), DispatcherPriority.ApplicationIdle);

        /// <summary>Once for each key combination; the Hotkeys card goes on marking them.</summary>
        private void TellTaken()
        {
            _tellTaken = false;
            var rows = HotkeysCard.TakenRows(this).ToList();
            var keys = rows.Select(r => r.Keys).ToArray();
            if (_quitting || _ended || !keys.Except(_toldTaken).Any()) return;
            _toldTaken = keys;
            SaveNow();
            bool one = rows.Count == 1;
            var notice = TakenNotice = new QuestionWindow("KelVolt shortcuts", one ? "1 shortcut won't work" : $"{rows.Count} shortcuts won't work",
                $"Another program already uses {(one ? "its" : "their")} keys.\n\n" + string.Join("\n", rows.Select(r => $"{r.Name}: {r.Keys}")),
                one ? "Change it" : "Change them", no: null, cancel: "Later") { ShowActivated = false, WindowStartupLocation = System.Windows.WindowStartupLocation.CenterScreen };
            notice.Closed += (_, __) =>
            {
                TakenNotice = null;
                if (notice.Answer == true) OpenSettings(SettingsPage.Controls);
            };
            notice.Show();
        }

        /// <summary>No overlay of one's own: the ready-made one comes, as it always did, and a WireView found in time takes over.</summary>
        private void Skip()
        {
            Release();
            EndFirstRun();
            bool untouched = _vm.Custom.ActiveIndex == _startedWith;      // not one that was picked with Load
            if (!untouched) return;
            ResetPosition();      // the size of the ready-made one
            _vm.Custom.FirstLayout(StartLayout.Left);      // and at its side of the screen
            WatchFirstStart(TimeSpan.FromSeconds(8));
            KeepTitleBar(TimeSpan.FromSeconds(8));      // and two more, as after pointing at it
        }

        private void TrayClick()
        {
            if (Withheld && _editor != null) _editor.BringUp();
            else
            {
                _beforeClick = _choice;
                ToggleVisible();
            }
        }

        private VisibleChoice _beforeClick;

        /// <summary>Opens Settings. The first click of the two has already hidden or shown the overlay, so that is put back.</summary>
        private void TrayDoubleClick()
        {
            if (Withheld && _editor != null) return;      // the first click brought the window up
            Choose(_beforeClick);
            OpenEditor();
        }

        /// <summary>Starts an empty overlay of this name, which stays off the screen until it is deployed. Asking about unsaved changes is the caller's.</summary>
        internal void CreateOverlay(string name)
        {
            _menus.Close();
            Withhold();
            _undeployed = null;
            _vm.Custom.New(name);
            _undeployed = _vm.Custom.ActiveIndex;
        }

        /// <summary>Another layout came in place of the new one: there is nothing to wait for.</summary>
        private void EndWait()
        {
            if (_undeployed == null || _vm.Custom.ActiveIndex == _undeployed) return;
            _undeployed = null;
            if (!_firstRunPending) Release();
        }

        private System.Windows.Rect PlaceOfEditor(System.Windows.Window editor) => new System.Windows.Rect(editor.Left, editor.Top, editor.ActualWidth, editor.ActualHeight);

        private static System.Windows.Rect ScreenNear(System.Windows.Rect of) =>
            of.IsEmpty || of.Width <= 0 ? System.Windows.SystemParameters.WorkArea : PlacementMath.PickArea(of, MainWindow.WorkAreasDip());

        private static System.Windows.Point Middle(System.Windows.Rect near, System.Windows.Size size) => PlacementMath.DeploySpots(new[] { size }, ScreenNear(near))[0];

        /// <summary>Puts the overlay on the screen, unlocked. One that was never there goes to the middle, several two by two.</summary>
        public void Deploy()
        {
            bool fresh = (Undeployed || _firstRunPending) && !_vm.Custom.PlacedByStart;
            bool made = Undeployed || _firstRunPending, welcome = _firstRunPending;
            _undeployed = null;
            Release();
            _choice = VisibleChoice.Shown;
            ApplyVisibility();
            _window.UpdateLayout();
            if (fresh) Arrange();
            SetLocked(false);
            if (welcome) _vm.Custom.DropUnused(StartLayout.Left.Name);      // the one that stood in until now
            EndFirstRun();
            _window.UpdateLayout();
            if (made && _teachMove) SayDrag();      // only a new layout needs showing how
            else { _hintTimer?.Stop(); _hint?.Say(null, default); }
            if (welcome) OfferLessons();
        }

        private void Arrange()
        {
            var custom = _vm.Custom;
            var area = ScreenNear(_deployNear);
            if (!custom.ShowsPieces)
            {
                var spot = PlacementMath.DeploySpots(new[] { _window.Bounds.Size }, area)[0];
                _window.Left = spot.X; _window.Top = spot.Y;
                _window.KeepHome(begin: true);
                return;
            }
            var windows = _window.Pieces.Windows.OrderBy(w => w.Piece).ToList();
            var spots = PlacementMath.DeploySpots(windows.Select(w => w.ShownBounds.Size).ToList(), area);
            for (int i = 0; i < windows.Count; i++)
            {
                var place = custom.PlaceOf(windows[i].Piece) ?? new LayoutPiece(0, 0);
                custom.SetPlace(windows[i].Piece, place with { Left = spots[i].X, Top = spots[i].Y, Scale = place.Scale > 0 ? place.Scale : windows[i].Scale });
            }
        }

        /// <summary>A line by the overlay until it is moved, or for a few seconds.</summary>
        private void SayDrag()
        {
            var shown = _window.Pieces.Windows.Where(w => w.IsShown).Select(w => w.ShownBounds).ToList();
            if (shown.Count == 0) shown.Add(_window.ShownBounds);
            var around = shown.Aggregate(System.Windows.Rect.Union);
            _hint?.Close();
            _hint = new DragHint(new MoveLesson());      // a new one plays from its start
            _hint.Say("", around);
            _hintTimer?.Stop();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var timer = _hintTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            string Where() => string.Join(";", _window.Pieces.Windows.Where(w => w.IsShown).Select(w => $"{w.Left:0},{w.Top:0}"));
            var at = Where();
            timer.Tick += (_, __) =>
            {
                if (clock.Elapsed < HintTime && Where() == at) return;
                timer.Stop();
                _hint?.Say(null, default);
            };
            timer.Start();
        }

        /// <summary>Settings or the menu of a tile or an overlay closed, and nothing holds the overlay on screen.</summary>
        private void LetGo()
        {
            if (!_vm.KeepShown) return;   // only Help or About was read
            if (_lessonHolds) { SaveNow(); return; }      // a lesson keeps the overlay in sight until its card is closed
            if (_vm.Alerts.On) _choice = VisibleChoice.Shown;   // first, so the overlay does not start to fade in between
            _vm.KeepShown = false;
            if (_vm.AlertActive) _countdown.StartLater(_vm.Alerts.PeekSeconds);   // back to waiting after a last look
            else _choice = AlertVisibility.AfterEditor(_choice, _vm.Alerts.On);
            ApplyClickThrough();
            ApplyVisibility();
            SaveNow();
        }

        private System.Windows.Rect WindowPlace => (_vm.Custom.ChosenReading is { } id ? _window.Pieces.WindowOf(id) ?? _window.Pieces.Lead
            : _vm.Custom.MarkedPiece is { } piece && piece < _window.Pieces.Windows.Count ? _window.Pieces.Windows[piece] : _window.Pieces.Lead).PlaceForMenu;

        /// <summary>The menu open beside the overlay, for tests.</summary>
        public SideMenus Menus => _menus;

        /// <summary>A reading was clicked on the screen while the menu of an overlay is open: its own menu opens.</summary>
        /// <summary>A plain click on a reading opens its menu while the menu of its overlay is open, or while Settings is on the Overlays page.</summary>
        private void OpenReading(string id) { if (_vm.Edits(_vm.Custom.PieceOf(id)) || MenusInSettings) OpenReadingSettings(id); }

        /// <summary>The menu of a reading, beside the overlay.</summary>
        private void OpenReadingSettings(string id) => OpenMenu(_vm.Custom.PieceOf(id), () =>
        {
            if (_window.Pieces.WindowOf(id) is not { } on || on.AreaOf(id) is not { } area) return;
            area.Offset(on.Left, on.Top);
            _menus.ShowReading(id, area, Clear(on.PlaceForMenu));
        }, editor => editor.ShowReadingColumn(id));

        /// <summary>The menu of one overlay: how it looks, what is in it and where it is.</summary>
        private void OpenOverlaySettings(int piece) => ShowOverlayMenu(piece, readings: false);

        private void ShowOverlayMenu(int piece, bool readings) => OpenMenu(piece, () =>
        {
            piece = Math.Min(piece, _window.Pieces.Windows.Count - 1);
            if (_menus.Current == null) ForgetFailedFps();
            _menus.ShowOverlay(piece, Clear(_window.Pieces.Windows[piece].PlaceForMenu), readings);
        }, editor => editor.ShowMenu(Math.Min(piece, _vm.Custom.PieceCount - 1), readings));

        /// <summary>The menu of an overlay that comes with the first reading switched on there. Until then a box stands in its place, beside the overlay it was asked for at.</summary>
        private void AddOverlay(int like) => OpenMenu(like, () =>
        {
            if (!_vm.Custom.CanAddPiece) return;
            if (_menus.Current == null) ForgetFailedFps();
            var windows = _window.Pieces.Windows;
            var from = windows[Math.Min(like, windows.Count - 1)];
            var size = new System.Windows.Size(NewOverlayBox.WideAs, NewOverlayBox.HighAs);
            var at = PlacementMath.NewSpot(PlaceOf(from), size, windows.Where(w => w.IsShown).Select(PlaceOf).ToList(), MainWindow.WorkAreasDip());
            _menus.ShowNew(new NewOverlay(from.Piece, new LayoutPiece(at.X, at.Y, Scale: from.Scale), new System.Windows.Rect(at, size)), PlaceOf(from));
        }, editor => editor.ShowMenu(_vm.Custom.PieceCount, readings: true));

        /// <summary>A tile leaves its overlay for one of its own, beside it.</summary>
        internal void MoveOut(string id)
        {
            if (WaitsForAnswer() || _vm.Custom.Tiles.FirstOrDefault(t => t.Id == id) is not { } tile) return;
            _menus.Close();
            var windows = _window.Pieces.Windows;
            var from = windows[Math.Min(tile.Piece, windows.Count - 1)];
            var size = new System.Windows.Size(NewOverlayBox.WideAs, NewOverlayBox.HighAs);
            var at = PlacementMath.NewSpot(PlaceOf(from), size, windows.Where(w => w.IsShown).Select(PlaceOf).ToList(), MainWindow.WorkAreasDip());
            if (_vm.Custom.Split(id, new LayoutPiece(at.X, at.Y, Scale: from.Scale)) >= 0) SaveNow();
        }

        /// <summary>That the FPS permission was refused is old news once a menu or Settings opens again.</summary>
        private void ForgetFailedFps() { if (_vm.FpsChange == FpsChange.Failed) _vm.FpsChange = FpsChange.None; }

        /// <summary>The menu of the overlay a new reading goes to, with its readings open.</summary>
        private void OpenReadings() => ShowOverlayMenu(_vm.Custom.NewPiece, readings: true);

        /// <summary>Opens a menu beside the overlay, with Settings left open; while that shows the overlays, in Settings, wherever it was asked for.</summary>
        private void OpenMenu(int piece, Action show, Action<LayoutEditorWindow> inSettings)
        {
            _endFirstStart?.Invoke();
            if (Withheld && _editor != null) { _editor.BringUp(); return; }      // what is being made has no menu beside it yet
            if (WaitsForAnswer()) return;
            if (MenusInSettings && !SettingsElsewhere(piece))
            {
                _menus.Close();
                _editor!.BringUp();
                inSettings(_editor);
                return;
            }
            _editor?.Column?.Close();
            KeepShown();
            _window.UpdateLayout();      // editing can bring back tiles that were left out
            show();
            if (_menus.Current == null) { if (!SettingsHolds) LetGo(); }
        }

        private void ResetOverlay(int piece)
        {
            if (_vm.Custom.PieceCount < 2) { ResetPosition(); return; }
            _window.Pieces.ResetOne(piece, new System.Windows.Point(OverlaySettings.Default.Left, OverlaySettings.Default.Top));
            PlaceEditor(onlyIfCovering: true);
            SaveNow();
        }

        /// <summary>Shows all of the overlay, waiting for an alert, hidden or not, until Settings closes.</summary>
        private void KeepShown()
        {
            _countdown.Stop();
            _vm.KeepShown = true;
            ApplyVisibility();
        }

        /// <summary>The tiles of an overlay can be changed as long as its menu is open, also while that is locked.</summary>
        private void FollowMenu()
        {
            _vm.IsEditing = _vm.Custom.MarkedPiece != null;
            ApplyClickThrough();
        }

        /// <summary>Puts the editor where all of it can be seen, whatever shape or size the overlay has; asking for it again also brings a lost editor back.</summary>
        /// <param name="onlyIfCovering">Something in it was clicked: it only moves when the overlay came to stand under it, and then need not look for the pointer.</param>
        private void PlaceEditor(bool onlyIfCovering = false)
        {
            if (_editor == null || _editor.WindowState != System.Windows.WindowState.Normal) return;      // a maximized window stays put
            _window.UpdateLayout();      // editing can bring back tiles that were left out
            var overlay = _window.Pieces.Bounds.ToList();
            if (!onlyIfCovering && _menus.Current is { IsVisible: true } menu) overlay.Add(PlaceOf(menu));
            var size = _editor.IsLoaded ? new System.Windows.Size(_editor.ActualWidth, _editor.ActualHeight) : new System.Windows.Size(_editor.Width, _editor.Height);
            if (onlyIfCovering && !overlay.Any(new System.Windows.Rect(new System.Windows.Point(_editor.Left, _editor.Top), size).IntersectsWith)) return;
            var spot = PlacementMath.EditorSpot(overlay, size, MainWindow.WorkAreasDip(), onlyIfCovering ? null : _window.Pointer());
            _editor.Left = spot.X; _editor.Top = spot.Y;
        }

        private void ScheduleSave() { _saveTimer.Stop(); _saveTimer.Start(); }

        /// <summary>The overlay or an alert's boxes are up and not on their way out.</summary>
        private bool OnScreen => (_window.IsVisible && !_fade.Leaving) || (_strip.IsVisible && !_stripFade.Leaving);

        /// <summary>What the show/hide hotkey and a click on the tray icon do.</summary>
        public void ToggleVisible()
        {
            if (OnScreen && SaysHeld()) return;
            Choose(AlertVisibility.Toggle(OnScreen, _vm.AlertActive, _vm.AlertShowing));
        }

        private DragHint? _heldHint;
        private System.Windows.Threading.DispatcherTimer? _heldTimer;

        internal string? HeldHint => _heldHint is { IsVisible: true } ? _heldHint.Words : null;

        /// <summary>Settings or a lesson keeps the overlay on screen (a menu does not: it closes): asked to hide it, this says what to close, rather than do nothing.</summary>
        private bool SaysHeld()
        {
            if (!_vm.KeepShown || _editor == null && !_lessonHolds) return false;
            string close = _editor != null ? "Settings" : "the lesson";
            SayBesideTitle($"Close {close} first, then the overlay can be hidden");
            return true;
        }

        /// <summary>A line by the title bar for three seconds.</summary>
        private void SayBesideTitle(string words)
        {
            var beside = _window.Pieces.Title is { IsVisible: true } title ? new System.Windows.Rect(title.Left, title.Top, title.ActualWidth, title.ActualHeight) : _window.VisiblePanel;
            _heldHint ??= new DragHint();
            _heldHint.Say(words, beside);
            _heldTimer?.Stop();
            _heldTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _heldTimer.Tick += (_, __) => StopSaying();
            _heldTimer.Start();
        }

        private void StopSaying()
        {
            _heldTimer?.Stop();
            _heldHint?.Say(null, default);
        }

        private void SetLocked(bool locked)
        {
            _locked = locked;
            _vm.IsLocked = locked;
            ApplyClickThrough();
            SaveNow();
            OptionsChanged?.Invoke();
        }

        /// <summary>Listens for frame events only while an FPS box is on the screen; restart tries again after the permission changed.</summary>
        private void UpdateFps(bool restart)
        {
            if (_fps == null) return;
            if (restart) _fps.Enabled = false;
            _fps.Enabled = _vm.WantsFps;
            RefreshFpsStatus();
        }

        private void RefreshFpsStatus()
        {
            if (_fps != null) _vm.FpsStatus = FpsSetup.Describe(_fps.State, _fpsSetupRequested, FpsSetup.TokenHasGroup());
        }

        private bool _fpsBusy;

        /// <summary>Asks Windows to change the group; false when that was declined or failed. Tests put a stand-in here.</summary>
        public Func<string, bool> ChangeFpsPermission { get; set; } = FpsSetup.RunElevated;

        /// <summary>One Windows permission prompt, then the group change; the prompt must not freeze the overlay while it waits.</summary>
        private async void SetUpFps() => await ChangeFpsGroup(FpsSetup.AddArguments, requested: true);

        private async void UndoFpsSetup() => await ChangeFpsGroup(FpsSetup.RemoveArguments, requested: false);

        private async System.Threading.Tasks.Task ChangeFpsGroup(Func<string, string, string> arguments, bool requested)
        {
            if (_fpsBusy) return;
            _fpsBusy = true;
            try
            {
                string args = arguments(FpsSetup.GroupName(), FpsSetup.CurrentUser());
                bool done = await System.Threading.Tasks.Task.Run(() => ChangeFpsPermission(args));
                if (!done) { _vm.FpsChange = FpsChange.Failed; return; }   // prompt declined or the command failed: nothing changed
                _vm.FpsChange = requested ? FpsChange.None : FpsChange.Undone;
                _fpsSetupRequested = requested;
                _vm.FpsSetupRequested = requested;
                SaveNow();
                UpdateFps(restart: true);
            }
            finally { _fpsBusy = false; }
        }

        // ---- the settings the layout editor offers as well as the menu ------------------------------------

        private event Action? OptionsChanged;
        event Action? IOverlayOptions.Changed { add => OptionsChanged += value; remove => OptionsChanged -= value; }

        double IOverlayOptions.Opacity { get => _opacity; set => SetOpacity(value); }
        double IOverlayOptions.BoxOpacity { get => _tileOpacity; set => SetTileOpacity(value); }
        bool IOverlayOptions.FadeBoxContent { get => _fadeContent; set => SetFadeContent(value); }
        int IOverlayOptions.Decimals { get => _vm.Decimals; set => SetDecimals(value); }
        bool IOverlayOptions.ShowPcName { get => _vm.ShowPcName; set => SetShowPcName(value); }
        string IOverlayOptions.OverlayName
        {
            get => _vm.HeaderName ?? "";
            set
            {
                _vm.OverlayName = value;
                if (_vm.OverlayName != null && !_vm.ShowPcName) _vm.ShowPcName = true;   // naming it means wanting to see the name
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        int IOverlayOptions.CloseWaitSeconds
        {
            get => (int)_window.CloseWait.TotalSeconds;
            set
            {
                _window.CloseWait = TimeSpan.FromSeconds(value);
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        bool IOverlayOptions.Locked { get => _locked; set => SetLocked(value); }
        LockWhenDone IOverlayOptions.LockWhenDone
        {
            get => _lockWhenDone;
            set
            {
                _lockWhenDone = value;
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        bool IOverlayOptions.TeachMove { get => _teachMove; set => Keep(ref _teachMove, value); }
        bool IOverlayOptions.AskRemove { get => _askRemove; set => Keep(ref _askRemove, value); }
        bool IOverlayOptions.AskReset { get => _askReset; set => Keep(ref _askReset, value); }
        private bool _nameScreen;
        private bool _askToSave;
        bool IOverlayOptions.NameScreen { get => _nameScreen; set => Keep(ref _nameScreen, value); }
        bool IOverlayOptions.AskToSave { get => _askToSave; set => Keep(ref _askToSave, value); }
        bool IOverlayOptions.AskCombine
        {
            get => _vm.Custom.AskCombine;
            set { _vm.Custom.AskCombine = value; OptionsChanged?.Invoke(); }
        }
        bool IOverlayOptions.AskRemoveReading
        {
            get => _vm.Custom.AskRemoveReading;
            set { _vm.Custom.AskRemoveReading = value; OptionsChanged?.Invoke(); }
        }

        private void Keep(ref bool field, bool value)
        {
            field = value;
            ScheduleSave();
            OptionsChanged?.Invoke();
        }
        bool IOverlayOptions.TellAboutUpdates
        {
            get => _tellAboutUpdates;
            set
            {
                _tellAboutUpdates = value;
                if (!value) CloseNotice();
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        private MenuColours _menuColours;
        private readonly WindowsColours? _windowsColours;      // null, as in most tests, counts as dark

        private void UseMenuColours() => MenuTheme.Use(_menuColours == MenuColours.Light || _menuColours == MenuColours.SameAsWindows && _windowsColours is { IsLight: true });

        private void OnWindowsColours()
        {
            UseMenuColours();
            OptionsChanged?.Invoke();
        }

        MenuColours IOverlayOptions.MenuColours
        {
            get => _menuColours;
            set
            {
                _menuColours = value;
                UseMenuColours();
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        GraphMotion IOverlayOptions.GraphMotion
        {
            get => _graphMotion;
            set
            {
                SetGraphMotion(value);
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        bool IOverlayOptions.FlowingGraphs
        {
            get => _vm.FlowingGraphs;
            set
            {
                _vm.FlowingGraphs = value;
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        bool IOverlayOptions.GraphGrid
        {
            get => _vm.GraphGrid;
            set
            {
                _vm.GraphGrid = value;
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        BoxLook IOverlayOptions.Look
        {
            get => _vm.Look;
            set
            {
                _vm.Look = value;
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        bool IOverlayOptions.HideHeader
        {
            get => HidesHeader;
            set
            {
                _hideHeader = value;
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        double IOverlayOptions.WakeSeconds
        {
            get => _wakeSeconds;
            set
            {
                _wakeSeconds = OverlaySettings.ClampWake(value);
                ScheduleSave();
                OptionsChanged?.Invoke();
            }
        }
        string IOverlayOptions.VisibleHotkey => _visibleHotkey;
        string IOverlayOptions.LockHotkey => _lockHotkey;
        string IOverlayOptions.NextHotkey => _nextHotkey;

        bool IOverlayOptions.NextCyclesAll
        {
            get => _nextCyclesAll;
            set { _nextCyclesAll = value; SaveNow(); }
        }

        bool IOverlayOptions.SetNextHotkey(string next)
        {
            var old = _nextHotkey;
            _nextHotkey = next;
            if (!RegisterNext() && !string.IsNullOrEmpty(next)) { _nextHotkey = old; RegisterNext(); return false; }
            SaveNow();
            OptionsChanged?.Invoke();
            return true;
        }
        (bool VisibleOk, bool LockOk) IOverlayOptions.SetHotkeys(string visible, string lockKey) => TryApplyHotkeys(visible, lockKey);

        ISet<string> IOverlayOptions.TakenHotkeys => new HashSet<string>(_taken.Values);
        string IOverlayOptions.PieceHotkey => _pieceHotkey;
        string IOverlayOptions.SettingsHotkey => _settingsHotkey;

        bool IOverlayOptions.SetPieceHotkey(string first)
        {
            var old = _pieceHotkey;
            _pieceHotkey = first;
            if (!RegisterPieces() && first.Length > 0) { _pieceHotkey = old; RegisterPieces(); return false; }
            SaveNow();
            OptionsChanged?.Invoke();
            return true;
        }

        bool IOverlayOptions.SetSettingsHotkey(string keys)
        {
            var old = _settingsHotkey;
            _settingsHotkey = keys;
            if (!RegisterOne(SettingsHotkeyId, keys, null) && keys.Length > 0) { _settingsHotkey = old; RegisterOne(SettingsHotkeyId, old, null); return false; }
            SaveNow();
            OptionsChanged?.Invoke();
            return true;
        }

        string IOverlayOptions.Hotkey(HotkeyAction action) => _actionHotkeys[action];

        bool IOverlayOptions.SetHotkey(HotkeyAction action, string keys)
        {
            int id = ActionHotkeyId + (int)action;
            var old = _actionHotkeys[action];
            _actionHotkeys[action] = keys;
            if (!RegisterOne(id, keys, null) && keys.Length > 0) { _actionHotkeys[action] = old; RegisterOne(id, old, null); return false; }
            SaveNow();
            OptionsChanged?.Invoke();
            return true;
        }

        bool IOverlayOptions.HotkeysPaused
        {
            set
            {
                if (!value) { RegisterHotkeys(_visibleHotkey, _lockHotkey); return; }
                UnregisterHotkeys();
            }
        }

        private void SetDecimals(int decimals)
        {
            _vm.Decimals = decimals;
            ScheduleSave();
            OptionsChanged?.Invoke();
        }

        private void SetShowPcName(bool show)
        {
            _vm.ShowPcName = show;
            ScheduleSave();
            OptionsChanged?.Invoke();
        }

        private void SetFadeContent(bool on)
        {
            _fadeContent = on;
            _window.SetFadeBoxContent(on);
            ScheduleSave();
            OptionsChanged?.Invoke();
        }

        private void SetTileOpacity(double value)
        {
            _tileOpacity = value;
            _window.SetTileOpacity(value);
            ScheduleSave();
            OptionsChanged?.Invoke();
        }

        private void SetOpacity(double value)
        {
            _opacity = value;
            _window.SetPanelOpacity(value);
            ScheduleSave();
            OptionsChanged?.Invoke();
        }

        /// <summary>Puts the overlay back at its starting place and size.</summary>
        public void ResetPosition()
        {
            _reveal.Reset();
            _window.HeaderHidden = false;
            var d = OverlaySettings.Default;
            _window.Left = d.Left; _window.Top = d.Top;
            _window.ResetSize();
            if (_vm.Custom.ShowsPieces) _window.Pieces.Reset(new System.Windows.Point(d.Left, d.Top));
            _window.KeepHome();
            PlaceEditor(onlyIfCovering: true);
            SaveNow();
        }

        private MenuState MenuState() => new MenuState(OnScreen, _locked, _vm.Custom.LayoutNames, _vm.Custom.ActiveIndex,
            _visibleHotkey, _lockHotkey, _vm.StatusText, _vm.StatusOk, _vm.Alerts.On, _vm.Custom.ShownByAll, _vm.Custom.ShowsPieces && _vm.Custom.PieceCount > 1,
            _vm.Custom.PieceCount < 2 ? null : Enumerable.Range(0, _vm.Custom.PieceCount).Select(p => new OverlayState(_vm.Custom.IsHidden(p), _vm.Custom.CanHide(p), _vm.Custom.FormatOf(p).ShowAs, _vm.Custom.FormatOf(p).Shape)).ToList(),
            HeldBySettings: _editor != null && _vm.KeepShown, CanAdd: _vm.Custom.CanAddPiece, Shape: _vm.Custom.ShapeOfAll, StatusShown: _vm.StatusShown,
            PieceHotkey: _pieceHotkey, SettingsHotkey: _settingsHotkey, AlertsHotkey: _actionHotkeys[HotkeyAction.Alerts],
            Off: _vm.Custom.ActiveOff, CanTurnOff: _vm.Custom.CanTurnOff, OffList: _vm.Custom.Library.Select(l => l.Off).ToList());

        /// <summary>Settings is asking something: brings the question forward. It has to be answered before the layout may change or the app may end.</summary>
        private bool WaitsForAnswer()
        {
            if (_question != null) { _question.Activate(); return true; }
            if (_editor is not { Asking: true }) return false;
            _editor.BringUp();
            return true;
        }

        private TimeSpan? _keepTitleFor, _keepTitleUntil;

        /// <summary>Holds the title bar up for a while, so that someone new sees there is one; after that it hides as usual.</summary>
        public void KeepTitleBar(TimeSpan time) => _keepTitleFor = time;

        private bool KeepsTitle(TimeSpan now)
        {
            if (_keepTitleFor is { } time) (_keepTitleUntil, _keepTitleFor) = (now + time, null);
            return now < _keepTitleUntil;
        }

        private Action? _endFirstStart;

        /// <summary>
        /// The first start shows a ready-made overlay. If a WireView is found within <paramref name="wait"/>, the pins take over, once, unless the user has already
        /// picked a layout or opened Settings. It never switches by itself again.
        /// </summary>
        public void WatchFirstStart(TimeSpan wait)
        {
            void Take()
            {
                _vm.Custom.FirstLayout(StartLayout.Pins);
                _window.ResetSize();
            }
            if (_vm.WireViewConnected) { Take(); return; }      // connected before anyone was watching
            var timer = new DispatcherTimer { Interval = wait };
            void Look(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(OverlayViewModel.WireViewConnected) && _vm.WireViewConnected) Take();
            }
            _endFirstStart = () => { timer.Stop(); _vm.PropertyChanged -= Look; _endFirstStart = null; };
            timer.Tick += (_, __) => _endFirstStart?.Invoke();
            _vm.PropertyChanged += Look;
            timer.Start();
        }

        private bool _tellAboutUpdates;
        private Action? _endUpdateWait;

        /// <summary>The question about a newer version, while it is on screen.</summary>
        public UpdateNoticeWindow? Notice { get; private set; }

        /// <summary>Once, a little after the start: asks whether there is a newer version, and shows the question if there is. Everything else, no
        /// connection included, stays silent.</summary>
        public void WatchForUpdate(TimeSpan wait, Func<string, System.Threading.Tasks.Task<Updates.UpdateStatus>> check, Action<string> open)
        {
            var timer = new DispatcherTimer { Interval = wait };
            bool wanted = true;
            _endUpdateWait = () => { timer.Stop(); wanted = false; };
            timer.Tick += async (_, __) =>
            {
                timer.Stop();
                if (!_tellAboutUpdates) return;
                Updates.UpdateStatus status;
                try { status = await check(AboutInfo.Version); }
                catch (Exception) { return; }   // nobody asked for this check, so whatever goes wrong must neither show nor end the app
                // turned off, or the app quit, while the answer was on its way
                if (!wanted || !_tellAboutUpdates || status is not { State: Updates.UpdateState.Available, Version: { } version, Url: { } url }) return;
                var notice = new UpdateNoticeWindow(version);
                notice.Answered += answer =>
                {
                    CloseNotice();
                    if (answer == UpdateAnswer.Yes) open(url);
                    if (answer == UpdateAnswer.Never) ((IOverlayOptions)this).TellAboutUpdates = false;
                };
                Notice = notice;
                notice.Show();
            };
            timer.Start();
        }

        private void CloseNotice()
        {
            Notice?.Close();
            Notice = null;
        }

        /// <summary>Tiles in this arrangement, for one overlay or for all of them, also when it was a bar or text.</summary>
        private void ArrangeTiles(LayoutShape shape, int? piece) => ChangeLayout(() =>
        {
            var layout = _vm.Custom;
            if (piece is { } one) { layout.SetShowAs(one, ShowAs.Tiles); layout.SetShape(one, shape); }
            else { layout.ShowAllAs(ShowAs.Tiles); layout.ArrangeAll(shape); }
        });

        /// <summary>From the menu: the overlay it was opened on, or all of them from the tray icon. With Settings open it is one more change to save there.</summary>
        public void ShowLayoutAs(ShowAs what, int? piece = null) => ChangeLayout(() =>
        {
            if (piece is { } one) _vm.Custom.SetShowAs(one, what); else _vm.Custom.ShowAllAs(what);
        });

        public void Combine() => ChangeLayout(() => _window.Pieces.CombineAll(_window.Pointer()));

        /// <summary>Hides one of several overlays, or shows it again. Shown from the menu while everything is hidden, it brings the others along.</summary>
        public void HideOverlay(int piece, bool hide)
        {
            ChangeLayout(() => _vm.Custom.SetHidden(piece, hide));
            if (!hide && !OnScreen) Choose(VisibleChoice.Shown);
        }

        /// <summary>What an overlay's number key does: hides it, or brings it back. With everything hidden it brings it all back.</summary>
        public void TogglePiece(int piece)
        {
            if (_lesson != null || Withheld || piece >= _vm.Custom.PieceCount) return;
            if (!OnScreen) HideOverlay(piece, false);
            else if (_vm.Custom.IsHidden(piece)) HideOverlay(piece, false);
            else if (_vm.Custom.CanHide(piece)) HideOverlay(piece, true);
            else SayBesideTitle("One overlay always stays on screen" + (_visibleHotkey.Length > 0 ? $". {_visibleHotkey} hides everything" : ""));
            if (_menu.IsOpen) _menu.Refresh();
        }

        private QuestionWindow? _question;      // on screen while Settings is closed

        /// <summary>Asks first, as the readings of that overlay leave the layout.</summary>
        public void RemoveOverlay(int piece)
        {
            _endFirstStart?.Invoke();
            if (WaitsForAnswer() || !_vm.Custom.CanRemove(piece)) return;
            if (!_askRemove)      // the box with Undo that follows is the way back
            {
                ChangeLayout(() => _window.Pieces.Remove(piece, _window.Pointer()));
                return;
            }
            var question = RemoveQuestion(piece + 1, _vm.Custom.ReadingsOf(piece).Select(_vm.Custom.TitleOf).ToList());
            question.OfferToRemember(() => ((IOverlayOptions)this).AskRemove = false);
            // beside the overlay it is about, also when Settings is somewhere else
            question.WindowStartupLocation = System.Windows.WindowStartupLocation.Manual;
            question.Left = question.Top = -32000;      // its height is only known once it is there
            question.Loaded += (_, __) =>
            {
                var about = _window.Pieces.Windows[piece].Bounds;
                var clear = _window.Pieces.Bounds.Where(b => b != about).Prepend(about).ToList();
                if (_menus.Current is { } beside) clear.Add(new System.Windows.Rect(beside.Left, beside.Top, beside.ActualWidth, beside.ActualHeight));
                var spot = PlacementMath.EditorSpot(clear, new System.Windows.Size(question.ActualWidth, question.ActualHeight), MainWindow.WorkAreasDip(), _window.Pointer());
                question.Left = spot.X; question.Top = spot.Y;
            };
            bool yes;
            if (_editor != null) yes = _editor.AskAbout(question);
            else
            {
                if (_menus.Current is { } menu) question.Owner = menu;      // which waits, and closes when its overlay goes
                _question = question;
                try { question.ShowDialog(); }
                finally { _question = null; }
                yes = question.Answer == true;
            }
            if (yes) ChangeLayout(() => _window.Pieces.Remove(piece, _window.Pointer()));
        }

        private static QuestionWindow RemoveQuestion(int number, IReadOnlyList<string> readings)
        {
            string names = readings.Count < 2 ? string.Concat(readings) : string.Join(", ", readings.Take(readings.Count - 1)) + " and " + readings[^1];
            string leave = readings.Count == 1 ? $"{names} leaves this overlay." : $"{names} leave this overlay.";
            return new QuestionWindow("Remove overlay", $"Remove Overlay {number}?", leave, "Remove", no: null, danger: true);
        }

        private void ChangeLayout(Action change)
        {
            _endFirstStart?.Invoke();
            if (WaitsForAnswer()) return;
            change();
            SaveNow();
        }

        private void SetCustomLayout(int index)
        {
            _endFirstStart?.Invoke();
            if (WaitsForAnswer()) return;
            if (_editor != null)
            {
                if (SwitchPrompts(index, _vm.Custom.ActiveIndex, _vm.Custom.HasUnsavedChanges)) _menu.Close();   // the save prompt must not sit under the menu
                _editor.SwitchLayout(index);
            }
            else
            {
                if (index != _vm.Custom.ActiveIndex) _menus.Close();      // first, so that a name still being typed there counts
                _vm.Custom.SwitchTo(index);
                if (_vm.Custom.ActiveOff) { _vm.Custom.SetOff(false); SaveNow(); }      // picked, so it is wanted
                PickedByHand();
                ApplyVisibility();
            }
            SaveNow();
        }

        private static Icon MakeIcon()
        {
            var info = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/KelVolt;component/Assets/app.ico"));
            using var stream = info.Stream;
            return new Icon(stream, SystemInformation.SmallIconSize);
        }

        private readonly DispatcherTimer _glideTimer = new DispatcherTimer(DispatcherPriority.Render);
        private GraphMotion _graphMotion;

        /// <summary>Runs only while a tile turns solid or see-through again, about 0.4 seconds.</summary>
        /// <summary>Slower than the fade: an alarm can go on for long, and every step draws its tile again.</summary>
        private readonly DispatcherTimer _alarmTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(50) };
        private readonly DispatcherTimer _fadeTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(30) };

        /// <summary>
        /// Sets how often the graph lines move. A timer, because following the display's frames makes WPF work at the screen's full rate (240 times a second on
        /// a 240 Hz screen) however few of them are used. Windows timers tick every 15.6 ms, so these give about 32 and 16 moves a second. Each move makes
        /// Windows paint that part of the see-through window again, which is most of the overlay's processor use; more moves cost more and hardly show.
        /// </summary>
        private void SetGraphMotion(GraphMotion motion)
        {
            _graphMotion = motion;
            _glideTimer.Stop();
            if (motion == GraphMotion.Off) return;   // the lines still move on with every new reading
            _glideTimer.Interval = TimeSpan.FromMilliseconds(motion == GraphMotion.Smooth ? 30 : 60);
            _glideTimer.Start();
        }

        public void Dispose()
        {
            if (_windowsColours != null) { _windowsColours.Changed -= OnWindowsColours; _windowsColours.Dispose(); }
            EndLessons();
            _menus.Close();
            _hintTimer?.Stop();
            _gameTimer.Stop();
            _noteTimer.Stop();
            _hint?.Close();
            _heldTimer?.Stop();
            _heldHint?.Close();
            _endFirstStart?.Invoke();
            _endUpdateWait?.Invoke();
            CloseNotice();
            _saveTimer.Stop();
            _glideTimer.Stop();
            _vm.EasesFade = false;
            _vm.FadeStarted -= _fadeTimer.Start;
            _fadeTimer.Stop();
            _vm.AlarmStarted -= _alarmTimer.Start;
            _vm.ChimeWanted -= PlayChime;
            _soundTimer.Stop();
            _chimes.Stop();
            _alarmTimer.Stop();
            SaveNow();
            _hoverTimer.Stop();
            _countdown.Stop();
            _switchTimer.Stop();
            _switchHint?.Close();
            _hotkeys.Dispose();
            _eye.Close();
            _alertMark.Close();
            _strip.Close();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
        }
    }
}
