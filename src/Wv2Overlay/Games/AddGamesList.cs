using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Games
{
    /// <summary>One line of the Add games list. Ticked: the overlay has the game. CanHide: a program no store knows, which may be taken out of the list.</summary>
    public sealed record AddGameRow(GameTie Game, string Detail, bool Ticked, bool Running, bool CanHide);

    /// <summary>The games to choose from: this overlay's, the installed ones, what is running and what was chosen before, each once.</summary>
    public static class AddGamesList
    {
        public static IReadOnlyList<AddGameRow> Build(IReadOnlyList<InstalledGame> installed, IReadOnlyList<GameTie> running,
            IReadOnlyList<GameTie> known, Func<GameTie, bool> hidden, IReadOnlyList<NamedCustomLayout> library, int loaded)
        {
            var mine = library[loaded].Tied;
            var games = new List<GameTie>();
            void Add(GameTie? game)
            {
                if (ComponentCatalog.CleanGame(game) is not { } clean) return;
                clean = Current(clean, installed);
                if (!games.Any(clean.SameGame)) games.Add(clean);      // the first one said is kept
            }
            foreach (var game in mine) Add(game);
            foreach (var game in installed) Add(Tie(game));
            foreach (var game in running.Concat(known).Concat(library.SelectMany(l => l.Tied))) Add(game);

            return games.Select(game =>
            {
                bool ticked = mine.Any(game.SameGame), open = running.Any(r => game.Runs(r.Exe, r.Folder));      // a launcher is not the game
                var store = game.Store;
                var others = library.Where((l, i) => i != loaded && l.TieFor(game) != null).Select(l => l.Name).ToList();
                var detail = new List<string> { store ?? game.Exe + ".exe" };
                if (open) detail.Add("Open now");
                if (others.Count > 0) detail.Add("also on " + string.Join(", ", others));
                return new AddGameRow(game, string.Join(" \u00B7 ", detail), ticked, open, store == null && !ticked);
            })
            .Where(row => row.Ticked || row.Game.Store != null || !hidden(row.Game))      // a store's game is never hidden
            .OrderByDescending(row => row.Ticked).ThenByDescending(row => row.Running).ThenBy(row => row.Game.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

                /// <summary>The tie with what the stores say of that game now: a tie made by file name, or before a move, takes it on.</summary>
        public static GameTie Current(GameTie game, IReadOnlyList<InstalledGame> installed)
        {
            if (installed.FirstOrDefault(i => game.SameGame(Tie(i))) is not { } now) return game;
            return game with { Exe = game.Exe.Length > 0 && !GameTie.IsHelper(game.Exe) ? game.Exe : Tie(now).Exe, Store = now.Store, StoreId = now.StoreId, Folder = now.Folder };
        }

        /// <summary>A store's record as a tie. A launcher's name is not kept: it is not the game.</summary>
        private static GameTie Tie(InstalledGame game) =>
            new(game.Exe is { } exe && !GameTie.IsHelper(exe) ? exe : "", game.Title, game.Folder, Store: game.Store, StoreId: game.StoreId);
    }
}
