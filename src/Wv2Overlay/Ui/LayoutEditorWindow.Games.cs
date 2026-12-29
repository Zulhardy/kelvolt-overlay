using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The games on the Overlays page: marks on each tile, and the two buttons for the loaded one.</summary>
    public sealed partial class LayoutEditorWindow
    {
        /// <summary>The programs with a window right now; set by the controller.</summary>
        internal Func<IReadOnlyList<GameTie>> RunningGames { get; set; } = () => Array.Empty<GameTie>();

        /// <summary>Asks for a program's file; null when it was cancelled.</summary>
        internal Func<string?> PickGameFile { get; set; } = null!;

        private string? PickProgram() => PickFile(new Microsoft.Win32.OpenFileDialog { Title = "Choose your game", Filter = "Programs (*.exe)|*.exe" });

        private ListBoxItem GameRow(string name)
        {
            var title = new TextBlock { Text = name, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            var home = IconArt.Icon(IconArt.Home, 13);
            (home.Tag, home.ToolTip, home.Margin, home.Visibility) = ("everyday", "Everyday", new Thickness(4, 0, 0, 0), Visibility.Collapsed);
            home.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Accent");
            DockPanel.SetDock(home, Dock.Right);
            var first = new DockPanel { Children = { home, title } };      // the name and its mark
            var game = Chip("WarningBack", "Warning");
            game.HorizontalAlignment = HorizontalAlignment.Left;
            game.Margin = new Thickness(0, 2, 0, 0);
            var words = new StackPanel { Tag = "words", Children = { first, game }, VerticalAlignment = VerticalAlignment.Center };
            var row = new ListBoxItem();
            row.Content = new Grid { Background = System.Windows.Media.Brushes.Transparent, Children = { words } };
            Draggable(row);
            return row;
        }

        internal static Border Chip(string back, string ink)
        {
            var words = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap };      // the exe name is never cut off
            words.SetResourceReference(TextBlock.ForegroundProperty, ink);
            var chip = new Border { Tag = "chip", Child = words, CornerRadius = new CornerRadius(3), Padding = new Thickness(5, 0, 5, 1), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
            chip.SetResourceReference(Border.BackgroundProperty, back);
            chip.SetResourceReference(Border.BorderBrushProperty, ink);
            chip.BorderThickness = new Thickness(1);
            return chip;
        }

        /// <summary>Yellow for what the game opens; grey for another overlay of the same game.</summary>
        internal static void Paint(Border label, bool opens)
        {
            string ink = opens ? "Warning" : "Secondary";
            label.SetResourceReference(Border.BorderBrushProperty, ink);
            ((TextBlock)label.Child).SetResourceReference(TextBlock.ForegroundProperty, ink);
            if (opens) label.SetResourceReference(Border.BackgroundProperty, "WarningBack");
            else label.Background = System.Windows.Media.Brushes.Transparent;
        }

        private static StackPanel WordsOf(ListBoxItem row) => (StackPanel)((Grid)row.Content).Children[0];
        private static TextBlock NameOf(ListBoxItem row) => (TextBlock)((DockPanel)WordsOf(row).Children[0]).Children[1];

        /// <summary>The marks of every tile and the two buttons; the tiles themselves stay.</summary>
        private void SyncGames()
        {
            var library = _vm.Library;
            bool everydayCounts = _vm.AnyGame && _vm.WithGames == GameMode.Change;
            for (int i = 0; i < library.Count; i++)
            {
                var row = (ListBoxItem)LayoutList.Items[i];
                bool everyday = everydayCounts && library[i].Everyday;
                var label = (Border)WordsOf(row).Children[1];
                var (words, opens, starred) = GameLabel(library[i], library);
                Show(label, words);
                Paint(label, opens);
                ((DockPanel)WordsOf(row).Children[0]).Children[0].Visibility = everyday ? Visibility.Visible : Visibility.Collapsed;
                AutomationProperties.SetName(row, library[i].Name + string.Concat(library[i].Tied.Select(g => ", " + Named(g))) + (starred ? ", starts with the game" : "") + (everyday ? ", Everyday" : ""));
            }
            // With a "Show only" choice there is no everyday overlay: the button stays, greyed, and the choice below says why.
            EverydayButton.Visibility = _vm.AnyGame && !(everydayCounts && library[_vm.ActiveIndex].Everyday) ? Visibility.Visible : Visibility.Collapsed;
            EverydayButton.IsEnabled = everydayCounts;
            StartsButton.Visibility = _vm.CanUseInGame ? Visibility.Visible : Visibility.Collapsed;

            static void Show(Border chip, string? words)
            {
                ((TextBlock)chip.Child).Text = words ?? "";
                chip.Visibility = words == null ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        /// <summary>
        /// What a tile says of its games: the one it opens, or the first, and how many more. Opens: it opens one of them. Starred: and another overlay has one too.
        /// </summary>
        private static (string? Words, bool Opens, bool Starred) GameLabel(NamedCustomLayout layout, IReadOnlyList<NamedCustomLayout> library)
        {
            if (layout.Tied.Count == 0) return (null, false, false);
            var shown = layout.Tied.FirstOrDefault(g => g.Opens) ?? layout.Tied[0];
            bool opens = layout.Tied.Any(g => g.Opens);
            bool starred = opens && layout.Tied.Any(g => library.Count(l => l.TieFor(g) != null) > 1);
            return ((starred ? "\u25B6 " : "") + Under(layout.Name, shown) + (layout.Tied.Count > 1 ? " +" + (layout.Tied.Count - 1) : ""), opens, starred);
        }

        /// <summary>A game and its launcher often have the same title; the program's file tells them apart.</summary>
        private static string Named(GameTie game) => game.Exe.Length == 0 ? game.Title : $"{game.Title} ({game.Exe}.exe)";

        /// <summary>Under an overlay's name the game's name is not repeated: "Cyberpunk" says "Cyberpunk 2077" already.</summary>
        private static string Under(string name, GameTie game)
        {
            string[] Words(string text) => System.Text.RegularExpressions.Regex.Split(text.ToUpperInvariant(), @"[^\p{L}\p{Nd}]+").Where(w => w.Length > 0).ToArray();
            string[] a = Words(name), b = Words(game.Title);
            int shared = Math.Min(a.Length, b.Length);
            return game.Exe.Length > 0 && shared > 0 && a.Take(shared).SequenceEqual(b.Take(shared)) ? $"{game.Exe}.exe" : Named(game);      // whole words from the start, either way round
        }

        internal ContextMenu GameMenu()
        {
            var menu = new ContextMenu();
            MenuTheme.Attach(menu);      // it belongs to no window
            menu.SetResourceReference(StyleProperty, "LineMenu");
            void Add(string key, string words, Action? action)
            {
                var line = new MenuLine(key, words) { StaysOpenOnClick = false, IsEnabled = action != null };
                if (action != null) line.Click += (_, __) => action();
                menu.Items.Add(line);
            }
            var removed = new Stack<(MenuLine Line, int At, GameTie Game, Action Back)>();
            MenuLine? undo = null;
            Separator? end = null;      // under the programs
            void OfferUndo()
            {
                if (undo != null) menu.Items.Remove(undo);
                undo = null;
                if (removed.Count == 0) return;
                undo = new MenuLine("undo", "Undo: bring back " + removed.Peek().Game.Title);      // the list stays open
                undo.Click += (_, __) =>
                {
                    var (line, at, _, back) = removed.Pop();
                    back();
                    menu.Items.Remove(undo);
                    menu.Items.Insert(at, line);
                    OfferUndo();
                };
                menu.Items.Insert(menu.Items.IndexOf(end), undo);
            }
            void AddGame(string key, GameTie game)
            {
                var line = new MenuLine(key, Named(game)) { StaysOpenOnClick = false, Removable = true };
                line.Click += (_, __) => _vm.SetGames(new[] { game });
                line.Removed += () =>
                {
                    int at = menu.Items.IndexOf(line);
                    var back = _vm.ForgetGame(game);
                    menu.Items.Remove(line);
                    removed.Push((line, at, game, back));
                    OfferUndo();
                };
                menu.Items.Add(line);
            }
            Separator Rule()
            {
                var rule = new Separator();
                rule.SetResourceReference(StyleProperty, "MenuSeparator");
                menu.Items.Add(rule);
                return rule;
            }
            Add("start", "Start your game, then choose it here", null);
            var running = RunningGames().Where(g => !_vm.IsRemoved(g)).ToList();
            foreach (var game in running) AddGame("running", game);
            foreach (var game in _vm.KnownGames.Where(k => !running.Any(k.SameGame))) AddGame("known", game);
            end = Rule();
            Add("browse", "Browse for the game\u2026", BrowseForGame);
            Add("none", "No game", () => _vm.SetGames(Array.Empty<GameTie>()));
            return menu;
        }

        private void BrowseForGame()
        {
            if ((PickGameFile ?? PickProgram)() is not { } path) return;
            string exe = Path.GetFileNameWithoutExtension(path);
            if (exe.Equals("KelVolt", StringComparison.OrdinalIgnoreCase)) return;
            string? title = File.Exists(path) ? System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileDescription : null;
            _vm.SetGames(new[] { new GameTie(exe, string.IsNullOrWhiteSpace(title) ? exe : title, Path.GetDirectoryName(path)) });
        }

        private void OnGame(object sender, RoutedEventArgs e)
        {
            CommitNames();
            EndRename(keep: true);
            var menu = GameMenu();
            menu.PlacementTarget = GameButton;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void OnEveryday(object sender, RoutedEventArgs e) => _vm.MakeEveryday();

        private void OnUseInGame(object sender, RoutedEventArgs e) => _vm.UseInGame();
    }
}
