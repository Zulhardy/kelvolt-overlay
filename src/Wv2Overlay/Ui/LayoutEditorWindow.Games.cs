using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Games;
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

        /// <summary>The games the stores have a record of; set by the controller. The search may take a while.</summary>
        internal Func<Task<IReadOnlyList<InstalledGame>>> InstalledGames { get; set; } = () => Task.FromResult<IReadOnlyList<InstalledGame>>(Array.Empty<InstalledGame>());

        private readonly List<GameTie> _ticked = new(), _browsed = new();
        private readonly Stack<(GameTie Game, bool Ticked, bool Browsed, Action Back)> _hidden = new();
        private IReadOnlyList<InstalledGame> _found = Array.Empty<InstalledGame>();
        private bool _seeking;
        private int _search;      // a list closed or opened again is not filled by the search of the one before

        private void OnAddGames(object sender, RoutedEventArgs e)
        {
            CommitNames();
            EndRename(keep: true);
            ShowPicker(false);
            NameInTheList(false);
            _ticked.Clear();
            _ticked.AddRange(_vm.Library[_vm.ActiveIndex].Tied);
            _browsed.Clear();
            _hidden.Clear();
            _found = Array.Empty<InstalledGame>();
            _seeking = true;
            int search = ++_search;
            GamePickTitle.Text = $"Add games to \u201C{_vm.ActiveName}\u201D";
            ListCard.Visibility = Visibility.Collapsed;
            GamePicker.Visibility = Visibility.Visible;
            var seek = InstalledGames();
            void Take()
            {
                if (search != _search) return;
                _seeking = false;
                _found = seek.IsCompletedSuccessfully ? seek.Result : Array.Empty<InstalledGame>();
                FillGames();
            }
            if (seek.IsCompleted) Take();
            else
            {
                FillGames();
                seek.ContinueWith(_ => Dispatcher.BeginInvoke(Take), TaskScheduler.Default);
            }
            UpdateLayout();
            GamePicker.Focus();      // Esc works at once and Tab goes to the first game; no line looks chosen
        }

        private CheckBox[] PickTicks() => GamePickList.Children.OfType<DockPanel>().SelectMany(l => l.Children.OfType<CheckBox>()).ToArray();

        private void FillGames()
        {
            var rows = AddGamesList.Build(_found, RunningGames(), _browsed.Concat(_vm.KnownGames).ToArray(),
                g => _vm.IsRemoved(g) && !_browsed.Any(g.SameGame), _vm.Library, _vm.ActiveIndex);
            // the keyboard stays on the line it was on, although the lines are made anew
            int at = Array.FindIndex(GamePickList.Children.OfType<DockPanel>().ToArray(), l => l.IsKeyboardFocusWithin);
            string? on = at < 0 ? null : AutomationProperties.GetName(PickTicks()[at]);
            GamePickList.Children.Clear();
            foreach (var row in rows) GamePickList.Children.Add(PickLine(row));
            GameSearchNote.Text = _seeking ? "Looking for your games\u2026" : "No games found. Use Browse\u2026";
            GameSearchNote.Visibility = _seeking || rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            GameUndo.Content = _hidden.Count > 0 ? "Undo: bring back " + _hidden.Peek().Game.Title : null;
            GameUndo.Visibility = _hidden.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            CountTicked();
            if (at < 0) return;
            UpdateLayout();
            var ticks = PickTicks();
            ((UIElement?)ticks.FirstOrDefault(t => AutomationProperties.GetName(t) == on) ?? (UIElement?)ticks.ElementAtOrDefault(Math.Min(at, ticks.Length - 1)) ?? GamePicker).Focus();
        }

        private DockPanel PickLine(AddGameRow row)
        {
            var game = row.Game;
            var letter = new TextBlock { Text = System.Globalization.StringInfo.GetNextTextElement(game.Title), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var square = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 8, 0), Child = letter };
            square.SetResourceReference(Border.BackgroundProperty, "Hover");
            var detail = new TextBlock { Text = row.Detail, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis };
            detail.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = game.Title, TextTrimming = TextTrimming.CharacterEllipsis }, detail } };
            var tick = new CheckBox { IsChecked = _ticked.Any(game.SameGame), Content = new DockPanel { Children = { square, words } } };
            tick.SetResourceReference(StyleProperty, "Tick");
            AutomationProperties.SetName(tick, game.Title + ", " + row.Detail.Replace(" \u00B7 ", ", "));
            tick.Checked += (_, __) => { if (!_ticked.Any(game.SameGame)) _ticked.Add(game); CountTicked(); };
            tick.Unchecked += (_, __) => { _ticked.RemoveAll(game.SameGame); CountTicked(); };

            var line = new DockPanel();
            if (row.CanHide)
            {
                var cross = new Button { Content = "\u00D7", ToolTip = "Remove from this list" };
                cross.SetResourceReference(StyleProperty, "RowIcon");
                AutomationProperties.SetName(cross, $"Remove {game.Title} from this list");
                void Hide()
                {
                    bool ticked = _ticked.RemoveAll(game.SameGame) > 0;
                    bool browsed = _browsed.RemoveAll(game.SameGame) > 0;
                    _hidden.Push((game, ticked, browsed, _vm.ForgetGame(game)));
                    FillGames();
                }
                cross.Click += (_, __) => Hide();
                line.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Delete) { e.Handled = true; Hide(); } };
                DockPanel.SetDock(cross, Dock.Right);
                line.Children.Add(cross);
            }
            line.Children.Add(tick);
            return line;
        }

        private void CountTicked() => GameContinue.Content = _ticked.Count == 0 ? "Continue" : $"Continue ({_ticked.Count})";

        private void OnGameUndo(object sender, RoutedEventArgs e)
        {
            if (!_hidden.TryPop(out var last)) return;
            last.Back();
            if (last.Ticked) _ticked.Add(last.Game);
            if (last.Browsed) _browsed.Add(last.Game);
            FillGames();
        }

        /// <summary>Adds the picked program's file to the list, ticked.</summary>
        private void OnGameBrowse(object sender, RoutedEventArgs e)
        {
            if ((PickGameFile ?? PickProgram)() is not { } path) return;
            string exe = Path.GetFileNameWithoutExtension(path);
            if (exe.Equals("KelVolt", StringComparison.OrdinalIgnoreCase)) return;
            string? title = File.Exists(path) ? System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileDescription : null;
            var game = new GameTie(exe, string.IsNullOrWhiteSpace(title) ? exe : title, Path.GetDirectoryName(path));
            _browsed.Add(game);
            if (!_ticked.Any(game.SameGame)) _ticked.Add(game);
            FillGames();
        }

        private void OnGameContinue(object sender, RoutedEventArgs e)
        {
            _vm.SetGames(_ticked.Select(g => AddGamesList.Current(g, _found)).ToArray());
            CloseGames(focus: true);
        }

        private void OnGameCancel(object sender, RoutedEventArgs e) => CloseGames(focus: true);

        private void OnGamePickerKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Escape) return;
            e.Handled = true;
            CloseGames(focus: true);
        }

        private void CloseGames(bool focus)
        {
            if (GamePicker.Visibility != Visibility.Visible) return;
            _search++;
            GamePicker.Visibility = Visibility.Collapsed;
            ListCard.Visibility = Visibility.Visible;
            if (!focus) return;
            UpdateLayout();
            AddGamesButton.Focus();
        }

        private void OnEveryday(object sender, RoutedEventArgs e) => _vm.MakeEveryday();

        private void OnUseInGame(object sender, RoutedEventArgs e) => _vm.UseInGame();
    }
}
