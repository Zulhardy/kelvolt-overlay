using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Threading;
using Wv2Overlay.Games;

namespace Wv2Overlay.Ui
{
    /// <summary>The overlay follows the game: once a second, while some overlay is tied, what should be on screen is asked and done.</summary>
    public sealed partial class OverlayController
    {
        private readonly GameSession _session = new GameSession();
        private readonly DispatcherTimer _gameTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private IRunningPrograms? _programs;
        private bool _gameHidden, _toldGameWait;

        /// <summary>Set by the app; null watches nothing.</summary>
        public IRunningPrograms? Programs
        {
            get => _programs;
            set
            {
                _programs = value;
                _gameTimer.Tick -= OnGameTick;
                _gameTimer.Tick += OnGameTick;
                WatchGames();
                StepGames();
            }
        }

        /// <summary>The note by the clock last shown about the overlay waiting for a game.</summary>
        internal string? GameNotice { get; set; }

        private void OnGameTick(object? sender, EventArgs e) => StepGames();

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

            var layouts = _vm.Custom.Library;
            var open = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var layout in layouts)
                if (layout.Game is { } game && _programs.IsRunning(game.Exe)) open.Add(game.Exe);
            var step = _session.Step(layouts, _vm.Custom.WithGames, open, _vm.Custom.AnyGame ? _programs.Front() : null);
            if (step == null) return;

            if (step.Fresh && (step.Hide || !_countdown.Active)) { _countdown.Stop(); _choice = Display.VisibleChoice.Auto; }      // a last look is left to run out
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

        /// <summary>What the rules are made of; it is compared to tell whether the window changed any of it.</summary>
        private string GameChoices() => $"{_vm.Custom.SavedWithGames} {_vm.Custom.ActiveIndex} {_vm.Custom.ActiveName} "
            + string.Join("|", _vm.Custom.Library.Select(l => $"{l.Game?.Exe}/{l.Everyday}"));

        /// <summary>The KelVolt window is gone: after a change the rules apply afresh, and the first time they hide the overlay the clock icon says why.</summary>
        private void GamesAfterEditor(bool changed)
        {
            if (changed) _session.Reset();      // only reading Help leaves a show or hide by hand as it is
            StepGames();
            if (!_gameHidden || _toldGameWait || _choice != Display.VisibleChoice.Auto) return;
            var layouts = _vm.Custom.Library;
            var game = layouts[_vm.Custom.ActiveIndex].Game ?? layouts.Select(l => l.Game).FirstOrDefault(g => g != null);
            if (game == null) return;
            GameNotice = $"Your overlay appears when you start {game.Title}.";
            _tray.ShowBalloonTip(5000, "KelVolt Overlay", GameNotice, ToolTipIcon.None);
            _toldGameWait = true;
            SaveNow();
        }

        /// <summary>The user chose this overlay by hand: it stays, and is seen.</summary>
        private void PickedByHand()
        {
            _session.Picked();
            if (_gameHidden) _choice = Display.VisibleChoice.Shown;
        }
    }
}
