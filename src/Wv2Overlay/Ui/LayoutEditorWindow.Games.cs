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
    /// <summary>The games on the Overlays page: a mark on each row, and the two buttons of the loaded one.</summary>
    public sealed partial class LayoutEditorWindow
    {
        /// <summary>The programs with a window right now; set by the controller.</summary>
        internal Func<IReadOnlyList<GameTie>> RunningGames { get; set; } = () => Array.Empty<GameTie>();

        /// <summary>Asks for a program's file; null when it was cancelled.</summary>
        internal Func<string?> PickGameFile { get; set; } = null!;

        private string? PickProgram() => PickFile(new Microsoft.Win32.OpenFileDialog { Title = "Choose your game", Filter = "Programs (*.exe)|*.exe" });

        private static ListBoxItem GameRow(string name)
        {
            var title = new TextBlock { Text = name, TextTrimming = TextTrimming.CharacterEllipsis };
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), MaxWidth = 240, HorizontalAlignment = HorizontalAlignment.Left };
            DockPanel.SetDock(words, Dock.Left);
            words.Children.Add(title);
            words.Children.Add(new WrapPanel { Children = { Chip("WarningBack", "Warning"), Chip("Chosen", "Accent") } });      // under the name: beside it there is no room
            return new ListBoxItem { Content = new Grid { Children = { new DockPanel { Children = { words } } } } };
        }

        private static Border Chip(string back, string ink)
        {
            var words = new TextBlock { FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
            words.SetResourceReference(TextBlock.ForegroundProperty, ink);
            var chip = new Border { Tag = "chip", Child = words, CornerRadius = new CornerRadius(3), Padding = new Thickness(5, 0, 5, 1), Margin = new Thickness(0, 2, 4, 0), Visibility = Visibility.Collapsed };
            chip.SetResourceReference(Border.BackgroundProperty, back);
            chip.SetResourceReference(Border.BorderBrushProperty, ink);
            chip.BorderThickness = new Thickness(1);
            return chip;
        }

        private static StackPanel WordsOf(ListBoxItem row) => ((DockPanel)((Grid)row.Content).Children[0]).Children.OfType<StackPanel>().Single(p => p.Orientation == Orientation.Vertical);
        private static TextBlock NameOf(ListBoxItem row) => (TextBlock)WordsOf(row).Children[0];

        /// <summary>The marks of every row and the two buttons; the rows themselves stay.</summary>
        private void SyncGames()
        {
            var library = _vm.Library;
            bool everydayCounts = _vm.AnyGame && _vm.WithGames == GameMode.Change;
            for (int i = 0; i < library.Count; i++)
            {
                var row = (ListBoxItem)LayoutList.Items[i];
                var chips = (WrapPanel)WordsOf(row).Children[1];
                var game = library[i].Game;
                bool everyday = everydayCounts && library[i].Everyday;
                Show((Border)chips.Children[0], game?.Title);
                Show((Border)chips.Children[1], everyday ? "Everyday" : null);
                WordsOf(row).MinWidth = game != null || everyday ? 140 : 0;      // the buttons wrap before a game's name is cut off
                AutomationProperties.SetName(row, library[i].Name + (game == null ? "" : ", " + game.Title) + (everyday ? ", Everyday" : ""));
            }
            EverydayButton.Visibility = everydayCounts && !library[_vm.ActiveIndex].Everyday ? Visibility.Visible : Visibility.Collapsed;

            static void Show(Border chip, string? words)
            {
                ((TextBlock)chip.Child).Text = words ?? "";
                chip.Visibility = words == null ? Visibility.Collapsed : Visibility.Visible;
            }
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
            void Rule()
            {
                var rule = new Separator();
                rule.SetResourceReference(StyleProperty, "MenuSeparator");
                menu.Items.Add(rule);
            }
            Add("start", "Start your game, then choose it here", null);
            foreach (var game in RunningGames()) Add("running", game.Title, () => _vm.Tie(game));
            Rule();
            Add("browse", "Browse for the game\u2026", BrowseForGame);
            Add("none", "No game", () => _vm.Tie(null));
            return menu;
        }

        private void BrowseForGame()
        {
            if ((PickGameFile ?? PickProgram)() is not { } path) return;
            string exe = Path.GetFileNameWithoutExtension(path);
            if (exe.Equals("KelVolt", StringComparison.OrdinalIgnoreCase)) return;
            string? title = File.Exists(path) ? System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileDescription : null;
            _vm.Tie(new GameTie(exe, string.IsNullOrWhiteSpace(title) ? exe : title));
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
    }
}
