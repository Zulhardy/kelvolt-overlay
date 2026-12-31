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

        public bool AnyGame => _saved.Any(l => l.Tied.Count > 0);

        private GameTie[] _known = Array.Empty<GameTie>();

        /// <summary>Every game chosen before, newest first. Choosing one is not undone with the other changes.</summary>
        public IReadOnlyList<GameTie> KnownGames
        {
            get => ComponentCatalog.RememberGames(_known.Concat(_saved.SelectMany(l => l.Tied))).Where(g => !IsRemoved(g)).ToArray();
            set => _known = ComponentCatalog.RememberGames(value.Concat(_known));
        }

        private GameTie[] _removed = Array.Empty<GameTie>();

        /// <summary>Programs taken out of the Game list, newest first. Choosing one by its file brings it back.</summary>
        public IReadOnlyList<GameTie> RemovedGames
        {
            get => _removed;
            set => _removed = ComponentCatalog.RememberGames(value, ComponentCatalog.MaxRemovedGames);
        }

        public bool IsRemoved(GameTie game) => _removed.Any(game.SameGame);

        /// <summary>Takes a program out of the Game list. An overlay that has it keeps it.</summary>
        public void ForgetGame(GameTie game)
        {
            _known = _known.Where(k => !k.SameGame(game)).ToArray();
            _removed = ComponentCatalog.RememberGames(new[] { game }.Concat(_removed), ComponentCatalog.MaxRemovedGames);
        }

        /// <summary>Puts a program that was taken out back in the list.</summary>
        public void RestoreGame(GameTie game)
        {
            _removed = _removed.Where(r => !r.SameGame(game)).ToArray();
            _known = ComponentCatalog.RememberGames(new[] { game }.Concat(_known));
        }

        /// <summary>-1 while nothing is tied.</summary>
        public int EverydayIndex => _saved.FindIndex(l => l.Everyday && !l.Off);

        public bool ActiveOff => _saved[_active].Off;

        /// <summary>One overlay is always on.</summary>
        public bool CanTurnOff => _saved.Where((l, i) => i != _active && !l.Off).Any();

        /// <summary>Turns the loaded overlay off, or on again.</summary>
        public void SetOff(bool off)
        {
            if (ActiveOff == off || off && !CanTurnOff) return;
            Commit();
            _saved[_active] = _saved[_active] with { Off = off };
            LibraryTouched();
        }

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

        /// <summary>Gives the loaded layout these games, which others may have too; an empty list unties.</summary>
        public void SetGames(IReadOnlyList<GameTie> games)
        {
            bool first = !AnyGame;
            var mine = _saved[_active];
            var list = new List<GameTie>();
            foreach (var chosen in games)
            {
                if (list.Count == ComponentCatalog.MaxTiedGames || ComponentCatalog.CleanGame(chosen) is not { } game) continue;
                _removed = _removed.Where(r => !r.SameGame(game)).ToArray();
                // a store's record is not written over by a choice that knows less
                if (game.Store == null && _saved.SelectMany(l => l.Tied).FirstOrDefault(g => g.Store != null && g.SameGame(game)) is { } stored) game = stored;
                else if (game.Folder == null && _saved.SelectMany(l => l.Tied).FirstOrDefault(g => g.Folder != null && g.SameGame(game)) is { } known) game = game with { Folder = known.Folder };
                if (list.Any(game.SameGame)) continue;
                for (int i = 0; i < _saved.Count; i++)
                    if (i != _active && _saved[i].TieFor(game) != null)      // said alike
                        _saved[i] = _saved[i] with { Games = _saved[i].Tied.Select(g => g.SameGame(game) ? game with { Opens = g.Opens } : g).ToArray() };
                list.Add(game with { Opens = mine.TieFor(game)?.Opens ?? false });
            }
            _known = ComponentCatalog.RememberGames(list.Concat(mine.Tied).Concat(_known));
            _saved[_active] = mine with { Games = list.Count == 0 ? null : list.ToArray() };
            ComponentCatalog.MarkStarters(_saved);
            if (!AnyGame) Mark(-1);
            else if (first)
            {
                int before = _saved.FindIndex(l => l.Name == _lastPlain && l.Tied.Count == 0);
                Mark(before >= 0 ? before : _active);
            }
            // an overlay nobody has named yet is called after its first game
            if (mine.Tied.Count == 0 && list.Count > 0 && IsUnnamed(mine.Name)) Rename(list[0].Title);
            LibraryTouched();
        }

        private static bool IsUnnamed(string name) => System.Text.RegularExpressions.Regex.IsMatch(name, @"^My overlay #\d+$");

        /// <summary>The loaded overlay has a game that another overlay opens with.</summary>
        public bool CanUseInGame => _saved[_active].Tied.Any(g => !g.Opens);

        public void UseInGame()
        {
            if (!CanUseInGame) return;
            var mine = _saved[_active].Tied;
            for (int i = 0; i < _saved.Count; i++)
                if (_saved[i].Tied.Any(g => mine.Any(g.SameGame)))
                    _saved[i] = _saved[i] with { Games = _saved[i].Tied.Select(g => mine.Any(g.SameGame) ? g with { Opens = i == _active } : g).ToArray() };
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
            if (!NothingShownYet && _saved[_active].Tied.Count == 0) _lastPlain = _saved[_active].Name;
        }
    }
}
