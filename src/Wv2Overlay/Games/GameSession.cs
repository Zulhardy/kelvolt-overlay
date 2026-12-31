using System;
using System.Collections.Generic;
using System.Linq;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Games
{
    /// <summary>
    /// Show: the layout to load, or null to leave it. Hide: the choice takes the overlay off the screen. Fresh: a show or pick by hand is over.
    /// Anew: a game started or closed, or the choice changed, so a hide by hand is over too.
    /// </summary>
    public sealed record GameStep(int? Show, bool Hide, bool Fresh, bool Anew = false);

    /// <summary>
    /// Says what should be on screen, from the tied games that are open and the program in front. It asks for something only when that changes,
    /// so what the user picks by hand stays.
    /// </summary>
    public sealed class GameSession
    {
        private const int GoneAfter = 2;      // a patcher or a graphics restart closes a game for a moment

        private readonly Dictionary<string, int> _open = new(StringComparer.OrdinalIgnoreCase);      // tied games that are open, and how often in a row one was missed
        private string? _last;       // the tied game that was in front last
        private string? _key;        // what a change of ends a choice by hand
        private string? _games;      // the same, without which program is in front
        private (int? Show, bool Hide) _want;
        private bool _picked, _tied;

        /// <summary>Some overlay was tied at the last step.</summary>
        public bool Tied => _tied;

        /// <summary>
        /// The overlay each game opens: the one set as its default, or the first tied to it. With that one turned off
        /// the game opens none; another does not take over until it is made the default.
        /// </summary>
        public static Dictionary<string, int> Openers(IReadOnlyList<NamedCustomLayout> layouts)
        {
            var games = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < layouts.Count; i++)
                foreach (var game in layouts[i].Tied)
                    if (game.Opens || !games.ContainsKey(game.Key)) games[game.Key] = i;
            foreach (var key in games.Keys.Where(k => layouts[games[k]].Off).ToList()) games.Remove(key);
            return games;
        }

        public GameStep? Step(IReadOnlyList<NamedCustomLayout> layouts, GameMode mode, IReadOnlySet<string> open, string? front)
        {
            var games = Openers(layouts);
            if (games.Count == 0)
            {
                if (!_tied) return null;
                (_tied, _picked, _key, _games, _last) = (false, false, null, null, null);
                _open.Clear();
                return new GameStep(null, false, true, true);
            }
            _tied = true;

            string? inFront = front != null && games.ContainsKey(front) && open.Contains(front) ? front : null;
            foreach (var exe in _open.Keys.Where(k => !games.ContainsKey(k)).ToList()) _open.Remove(exe);
            foreach (var exe in games.Keys)
            {
                if (open.Contains(exe)) _open[exe] = 0;
                else if (_open.TryGetValue(exe, out int missed) && (_open[exe] = missed + 1) >= GoneAfter) _open.Remove(exe);
            }
            if (inFront != null) _last = inFront;

            string? chosen = mode == GameMode.WhileInFront ? inFront
                : _last != null && _open.ContainsKey(_last) ? _last
                : games.Keys.FirstOrDefault(_open.ContainsKey);
            int everyday = -1;
            for (int i = 0; i < layouts.Count; i++)
                if (layouts[i].Everyday && !layouts[i].Off) { everyday = i; break; }
            var want = chosen != null ? (games[chosen], false)
                : mode == GameMode.Change ? (everyday < 0 ? null : everyday, false)
                : ((int?)null, true);

            string running = $"{mode} {string.Join("|", _open.Keys.Select(k => k.ToLowerInvariant()).OrderBy(k => k, StringComparer.Ordinal))}";
            string key = $"{running} {mode == GameMode.WhileInFront && inFront != null}";
            bool fresh = key != _key, anew = running != _games;
            _games = running;
            if (fresh) _picked = false;
            else if (_picked || want == _want) return null;
            (_key, _want) = (key, want);
            return new GameStep(want.Item1, want.Item2, fresh, anew);
        }

        /// <summary>The user chose an overlay by hand: it stays until a game starts or closes, or on the third choice comes to the front or leaves it.</summary>
        public void Picked() => _picked = true;

        /// <summary>The next step applies the rules again, as after the KelVolt window was open.</summary>
        public void Reset() => (_key, _games, _picked) = (null, null, false);
    }
}
