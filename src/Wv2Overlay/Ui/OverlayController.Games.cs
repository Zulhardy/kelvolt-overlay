using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Threading;
using Wv2Overlay.Games;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The overlay follows the game: once a second, while some overlay is tied, what should be on screen is asked and done.</summary>
    public sealed partial class OverlayController
    {
        private readonly GameSession _session = new GameSession();
        private readonly DispatcherTimer _gameTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private IRunningPrograms? _programs;
        private bool _gameHidden, _toldGameWait;
        private readonly DispatcherTimer _noteTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };

        /// <summary>Set by the app; null watches nothing.</summary>
        public IRunningPrograms? Programs
        {
            get => _programs;
            set
            {
                _programs = value;
                _gameTimer.Tick -= OnGameTick;
                _gameTimer.Tick += OnGameTick;
                _noteTimer.Tick -= OnNoteTick;
                _noteTimer.Tick += OnNoteTick;
                _noteTimer.IsEnabled = value != null;
                WatchGames();
                StepGames();
            }
        }

        /// <summary>The games the stores have a record of; asked only when a store game's folder is not where it was. Null finds none.</summary>
        public Func<IReadOnlyList<InstalledGame>>? Installed { get; set; }
        private volatile IReadOnlyList<InstalledGame>? _installed;
        private volatile bool _searching;
        private long _soughtAt;

        internal TimeSpan SearchAgain { get; set; } = TimeSpan.FromMinutes(1);

        /// <summary>The note by the clock last shown about the overlay waiting for a game.</summary>
        internal string? GameNotice { get; set; }

        private void OnGameTick(object? sender, EventArgs e) => StepGames();

        private void OnNoteTick(object? sender, EventArgs e) => NoteProgram();

        /// <summary>A game seen on screen stays in the Add games list after it quits, so one no store knows can still be ticked.</summary>
        internal void NoteProgram()
        {
            if (_programs == null || _ended || _programs.FullScreen() is not { } game || _vm.Custom.IsRemoved(game)) return;
            if (_vm.Custom.KnownGames.FirstOrDefault() is { } last && last.SameGame(game) && last.Title == game.Title) return;
            _vm.Custom.KnownGames = new[] { game };
            SaveNow();
        }

        /// <summary>The clock runs only while there is something to watch for.</summary>
        private void WatchGames()
        {
            bool wanted = _programs != null && _vm.Custom.AnyGame;
            if (wanted == _gameTimer.IsEnabled) return;
            _gameTimer.IsEnabled = wanted;
            if (!wanted) StepGames();      // the last tie is gone: what the choice hid comes back
        }

        internal void StepGames()
        {
            // nothing changes under an open window, menu or question: it is asked again afterwards
            if (_programs == null || _ended || _editor != null || _question != null || Withheld || _menu.IsOpen || _menus.Current != null) return;
            if (_window.IsDragging || _window.Pieces.IsDragging || _window.Pieces.Question != null || _window.Pieces.Undo != null || _lesson != null) return;
            if (!_vm.Custom.AnyGame && !_session.Tied) return;

            var layouts = Watched();
            var open = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var layout in layouts)
                foreach (var game in layout.Tied)
                    if (_programs.IsRunning(game)) open.Add(game.Key);
            var step = _session.Step(layouts, _vm.Custom.WithGames, open, _vm.Custom.AnyGame ? InFront(layouts) : null);
            if (step == null) return;

            bool kept = _choice == Display.VisibleChoice.Hidden && !step.Anew;      // hidden by hand stays hidden through Alt+Tab
            if (step.Fresh && !kept && (step.Hide || !_countdown.Active)) { _countdown.Stop(); _choice = Display.VisibleChoice.Auto; }      // a last look is left to run out
            _gameHidden = step.Hide;
            if (step.Show is int index && index != _vm.Custom.ActiveIndex)
            {
                _endFirstStart?.Invoke();
                _window.KeepHome(begin: true);      // so it comes back to where it was
                _vm.Custom.SwitchTo(index);
                SaveNow();
            }
            if (_gameHidden) { _hintTimer?.Stop(); _hint?.Say(null, default); }
            ApplyVisibility();
        }

        /// <summary>
        /// The saved layouts as their games are watched for. A folder that is gone says nothing, so a game that moved, updated into a new folder or came
        /// from another PC goes by its file name. Not where that name is tied in several folders: those are different games.
        /// </summary>
        private IReadOnlyList<NamedCustomLayout> Watched()
        {
            var layouts = _vm.Custom.Library;
            var several = layouts.SelectMany(l => l.Tied).Where(g => g.Folder != null).GroupBy(g => g.Exe, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Select(t => t.Folder!).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            GameTie Found(GameTie game)
            {
                if (game.Store != null) return game.Folder is { } at && _programs?.FolderGone(at) != true ? game : game with { Folder = Sought(game)?.Folder };
                return game.Folder is { } folder && !several.Contains(game.Exe) && _programs?.FolderGone(folder) == true ? game with { Folder = null } : game;
            }
            return layouts.Select(l => l.Games == null ? l : l with { Games = l.Games.Select(Found).ToArray() }).ToArray();
        }

        /// <summary>
        /// Where the stores say the game is now; null until they have been asked, off the window's thread.
        /// While a game is still missing they are asked again from time to time: it may be on its way to another drive.
        /// </summary>
        private InstalledGame? Sought(GameTie game)
        {
            var hit = _installed?.FirstOrDefault(g => string.Equals(g.Store, game.Store, StringComparison.OrdinalIgnoreCase) && string.Equals(g.StoreId, game.StoreId, StringComparison.OrdinalIgnoreCase));
            if (hit != null && _programs?.FolderGone(hit.Folder) != true) return hit;
            if (!_searching && Installed is { } find && (_soughtAt == 0 || Environment.TickCount64 - _soughtAt >= SearchAgain.TotalMilliseconds))
            {
                _searching = true;
                System.Threading.Tasks.Task.Run(() =>
                {
                    try { _installed = find(); }
                    finally
                    {
                        _soughtAt = Environment.TickCount64;
                        _searching = false;
                    }
                });
            }
            return null;
        }

        /// <summary>The key of the tied game whose program is in front.</summary>
        private string? InFront(IReadOnlyList<NamedCustomLayout> layouts)
        {
            if (_programs!.Front() is not { } exe) return null;
            var folder = _programs.FrontFolder();
            return layouts.SelectMany(l => l.Tied).FirstOrDefault(g => g.Runs(exe, folder))?.Key;
        }

        /// <summary>What the rules are made of; it is compared to tell whether the window changed any of it.</summary>
        private string GameChoices() => $"{_vm.Custom.SavedWithGames} {_vm.Custom.ActiveIndex} {_vm.Custom.ActiveName} "
            + string.Join("|", _vm.Custom.Library.Select(l => $"{string.Join(',', l.Tied.Select(g => g.Key + (g.Opens ? "!" : "")))}/{l.Everyday}/{l.Off}"));

        /// <summary>The KelVolt window is gone: after a change the rules apply afresh, and the first time they hide the overlay the clock icon says why.</summary>
        private void GamesAfterEditor(bool changed)
        {
            if (changed) _session.Reset();      // only reading Help leaves a show or hide by hand as it is
            StepGames();
            if (!_gameHidden || _toldGameWait || _choice != Display.VisibleChoice.Auto) return;
            var layouts = _vm.Custom.Library;
            var game = layouts[_vm.Custom.ActiveIndex].Tied.FirstOrDefault() ?? layouts.Where(l => !l.Off).SelectMany(l => l.Tied).FirstOrDefault();
            if (game == null) return;
            GameNotice = $"Your overlay appears when you start {game.Title}.";
            _tray.ShowBalloonTip(5000, "KelVolt Overlay", GameNotice, ToolTipIcon.None);
            _toldGameWait = true;
            SaveNow();
        }

        /// <summary>Turns the overlay on screen off, or on again. In Settings it waits for Save, as the rest there.</summary>
        public void ToggleOff()
        {
            _endFirstStart?.Invoke();
            if (_lesson != null || Withheld || WaitsForAnswer()) return;
            _vm.Custom.SetOff(!_vm.Custom.ActiveOff);
            if (_editor != null) return;
            SaveNow();
            _session.Reset();
            LeaveOff();
            WatchGames();
            StepGames();
        }

        /// <summary>An overlay that is off does not stay on screen: a running game's comes up, else the desktop one, else one with no game.</summary>
        private void LeaveOff()
        {
            if (!_vm.Custom.ActiveOff) return;
            var layouts = Watched();
            var on = Enumerable.Range(0, layouts.Count).Where(i => !layouts[i].Off).ToList();
            var opens = GameSession.Openers(layouts);
            var running = on.Where(i => layouts[i].Tied.Any(g => opens.TryGetValue(g.Key, out int its) && its == i && _programs?.IsRunning(g) == true));
            int next = running.Concat(on.Where(i => layouts[i].Everyday)).Concat(on.Where(i => layouts[i].Tied.Count == 0)).Concat(on).First();
            _window.KeepHome(begin: true);
            _vm.Custom.SwitchTo(next);
            SaveNow();
        }

        /// <summary>The name last shown by the overlay after the hotkey.</summary>
        internal string? SwitchNote { get; private set; }
        private DragHint? _switchHint;
        private readonly DispatcherTimer _switchTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };

        /// <summary>
        /// The next overlay: of the running game's own, or with none running of those with no game. A game with one overlay steps
        /// between it and those with no game. Or, if chosen so, of all of them.
        /// </summary>
        internal void NextOverlay()
        {
            if (_question != null || Withheld) return;
            var layouts = Watched();
            var pool = Enumerable.Range(0, layouts.Count).Where(i => !layouts[i].Off).ToList();
            if (!_nextCyclesAll)
            {
                var games = new List<int>();
                if (_programs != null && _vm.Custom.AnyGame)
                {
                    bool Runs(GameTie g) => _programs.IsRunning(g);
                    var key = InFront(layouts) ?? layouts.SelectMany(l => l.Tied).FirstOrDefault(Runs)?.Key;
                    games = pool.Where(i => layouts[i].Tied.Any(g => g.Key == key)).ToList();
                }
                var fit = games.Count > 1 ? games : pool.Where(i => layouts[i].Tied.Count == 0 || games.Contains(i)).ToList();      // none of them is off
                if (fit.Count > 0) pool = fit;
            }
            int current = _vm.Custom.ActiveIndex;
            int next = pool.Where(i => i > current).DefaultIfEmpty(pool[0]).First();
            SetCustomLayout(next);
            Announce($"{_vm.Custom.ActiveName} \u00B7 {pool.IndexOf(next) + 1} of {pool.Count}");
        }

        /// <summary>Says what a shortcut did, beside one overlay, or where it was when it is not on screen.</summary>
        /// <param name="piece">The overlay it is about; without one, the one last pointed at. Never all of them taken together: spread
        /// over the screen, their middle is nowhere near any of them.</param>
        private void Announce(string words, int? piece = null)
        {
            SwitchNote = words;
            var about = (piece is { } one ? _window.Pieces.Windows.FirstOrDefault(w => w.Piece == one) : null) ?? _window.Pieces.Pointed;
            _switchHint ??= new DragHint();
            _switchHint.Say(SwitchNote, about.ShownBounds);
            _switchTimer.Stop();
            _switchTimer.Tick -= OnSwitchTimer;
            _switchTimer.Tick += OnSwitchTimer;
            _switchTimer.Start();
        }

        private void OnSwitchTimer(object? sender, EventArgs e)
        {
            _switchTimer.Stop();
            _switchHint?.Say(null, default);
        }

        /// <summary>The user chose this overlay by hand: it stays, and is seen.</summary>
        private void PickedByHand()
        {
            _session.Picked();
            if (_gameHidden) _choice = Display.VisibleChoice.Shown;
        }
    }
}
