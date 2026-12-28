using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Which game each saved layout belongs to, which one is the everyday one, and what a game does.</summary>
    public sealed partial class CustomLayoutViewModel
    {
        private GameMode _withGames, _baselineWithGames;
        private string? _lastPlain;      // the last layout left that belongs to no game

        /// <summary>The saved layouts as they are now, the loaded one folded in.</summary>
        public IReadOnlyList<NamedCustomLayout> Library { get { Commit(); return _saved.ToArray(); } }

        public bool AnyGame => _saved.Any(l => l.Game != null);

        /// <summary>-1 while nothing is tied.</summary>
        public int EverydayIndex => _saved.FindIndex(l => l.Everyday);

        public GameMode WithGames
        {
            get => _withGames;
            set
            {
                if (_withGames == value) return;
                _withGames = value;
                Raise(nameof(WithGames));
                Touched();
            }
        }

        public GameMode SavedWithGames => HasUnsavedChanges ? _baselineWithGames : _withGames;

        /// <summary>Gives the loaded layout this game, which others may have too; null unties.</summary>
        public void Tie(GameTie? game)
        {
            game = ComponentCatalog.CleanGame(game);
            bool first = !AnyGame;
            var mine = _saved[_active];
            bool same = game != null && mine.Game?.SameGame(game) == true;
            if (game != null)
            {
                if (game.Folder == null && _saved.Select(l => l.Game).FirstOrDefault(g => g?.Folder != null && g.SameGame(game)) is { } known) game = game with { Folder = known.Folder };
                for (int i = 0; i < _saved.Count; i++)
                    if (i != _active && _saved[i].Game?.SameGame(game) == true) _saved[i] = _saved[i] with { Game = game };      // said alike
            }
            _saved[_active] = mine with { Game = game, Starts = same && mine.Starts };
            ComponentCatalog.MarkStarters(_saved);
            if (!AnyGame) Mark(-1);
            else if (first)
            {
                int before = _saved.FindIndex(l => l.Name == _lastPlain && l.Game == null);
                Mark(before >= 0 ? before : _active);
            }
            LibraryTouched();
        }

        /// <summary>The loaded overlay has a game that other overlays have too, and is not the one it opens.</summary>
        public bool CanUseInGame => _saved[_active] is { Game: { } game, Starts: false } && _saved.Count(l => l.Game?.SameGame(game) == true) > 1;

        public void UseInGame()
        {
            if (!CanUseInGame) return;
            var game = _saved[_active].Game!;
            for (int i = 0; i < _saved.Count; i++)
                if (_saved[i].Game?.SameGame(game) == true) _saved[i] = _saved[i] with { Starts = i == _active };
            LibraryTouched();
        }

        public void MakeEveryday()
        {
            if (!AnyGame || _saved[_active].Everyday) return;
            Mark(_active);
            LibraryTouched();
        }

        private void Mark(int index)
        {
            for (int i = 0; i < _saved.Count; i++)
                if (_saved[i].Everyday != (i == index)) _saved[i] = _saved[i] with { Everyday = i == index };
        }

        /// <summary>A first start: what is loaded has not been on screen, so it was not "used".</summary>
        internal bool NothingShownYet { get; set; }

        /// <summary>The loaded layout is about to make way for another.</summary>
        private void Leaving()
        {
            if (!NothingShownYet && _saved[_active].Game == null) _lastPlain = _saved[_active].Name;
        }
    }
}
