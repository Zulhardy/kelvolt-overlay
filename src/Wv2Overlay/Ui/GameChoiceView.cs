using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>"With your games": what a game puts on screen, chosen from a drop-down and shown as four small pictures. There only while some overlay is tied.</summary>
    public sealed class GameChoiceView : StackPanel
    {
        private static readonly (string Title, string Line)[] Choices =
        {
            ("Change overlay with the game", "Your game's overlay while the game is open. Your everyday one otherwise."),
            ("Show only while the game is open", "Nothing until you start the game. Stays when you Alt+Tab."),
            ("Show only while I am in the game", "Nothing unless the game is in front."),
        };

        private enum Scene { Desktop, Game, Window }

        private readonly TextBlock _line = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 8) };
        private readonly Grid _row = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        private CustomLayoutViewModel? _layouts;
        private string[] _pictures = Array.Empty<string>();
        private string _drawn = "";
        private bool _showing;

        internal ComboBox Choice { get; } = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left };

        /// <summary>What each picture shows: an overlay's name or "nothing"; for Desktop, Playing, Alt+Tab and Game closed.</summary>
        internal IReadOnlyList<string> Pictures => _pictures;

        /// <summary>Why "Make everyday" is greyed.</summary>
        internal Border Reason { get; }

        public GameChoiceView()
        {
            var title = new TextBlock { Text = "With your games" };
            title.SetResourceReference(StyleProperty, "CardTitle");
            var note = new TextBlock { Text = "One choice for all your games." };
            note.SetResourceReference(StyleProperty, "PageNote");
            _line.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            AutomationProperties.SetName(Choice, "With your games");
            foreach (var choice in Choices) Choice.Items.Add(new ComboBoxItem { Content = choice.Title });
            Choice.SelectionChanged += (_, __) => { if (!_showing && _layouts != null && Choice.SelectedIndex >= 0) _layouts.WithGames = (GameMode)Choice.SelectedIndex; };
            for (int i = 0; i < 4; i++) _row.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 126 });      // 120 and the gap
            Children.Add(title);
            Children.Add(note);
            Children.Add(Choice);
            Children.Add(_line);
            var why = new TextBlock { Text = "No everyday overlay with this choice. To use one, pick \u201CChange overlay with the game\u201D.", TextWrapping = TextWrapping.Wrap };
            Reason = new Border { Child = why, BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 4, 0, 4), Visibility = Visibility.Collapsed };
            Reason.SetResourceReference(Border.BackgroundProperty, "Chosen");
            Reason.SetResourceReference(Border.BorderBrushProperty, "Accent");
            Children.Add(Reason);
            Children.Add(_row);
        }

        public void Show(CustomLayoutViewModel layouts)
        {
            _layouts = layouts;
            var library = layouts.Library;
            var shown = library[layouts.ActiveIndex].Tied.Count > 0 ? library[layouts.ActiveIndex] : library.FirstOrDefault(l => l.Tied.Count > 0);
            var its = shown?.Tied[0];
            if (its is { Opens: false }) shown = library.FirstOrDefault(l => l.Tied.Any(g => g.Opens && g.SameGame(its))) ?? shown;      // the one the game would open
            Visibility = shown == null ? Visibility.Collapsed : Visibility.Visible;
            if (shown == null) return;

            var mode = layouts.WithGames;
            _showing = true;
            Choice.SelectedIndex = (int)mode;
            _showing = false;
            _line.Text = Choices[(int)mode].Line;
            Reason.Visibility = mode == GameMode.Change ? Visibility.Collapsed : Visibility.Visible;

            string game = shown.Name;
            string idle = mode == GameMode.Change && layouts.EverydayIndex >= 0 ? library[layouts.EverydayIndex].Name : "nothing";
            _pictures = new[] { idle, game, mode == GameMode.WhileInFront ? idle : game, idle };
            string playing = "Playing " + its!.Title;

            string key = string.Join("\n", _pictures) + "\n" + playing;
            if (key == _drawn) return;
            _drawn = key;
            _row.Children.Clear();
            Add(0, "Desktop", Scene.Desktop, _pictures[0], false);
            Add(1, playing, Scene.Game, _pictures[1], true);
            Add(2, "Alt+Tab", Scene.Window, _pictures[2], _pictures[2] == game);
            Add(3, "Game closed", Scene.Desktop, _pictures[3], false);
        }

        private void Add(int column, string caption, Scene scene, string overlay, bool ofGame)
        {
            var words = new TextBlock { Text = caption, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 3), ToolTip = caption };
            words.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");

            var screen = new Canvas { Width = 120, Height = 75, ClipToBounds = true, Background = Back(scene) };      // a sample screen, its own colours in light and dark
            if (scene == Scene.Window)
            {
                Put(screen, new Rectangle { Width = 92, Height = 45, RadiusX = 2, RadiusY = 2, Fill = FaultViewModel.Frozen("#E8E8E8") }, 18, 24);
                Put(screen, new Rectangle { Width = 92, Height = 7, Fill = FaultViewModel.Frozen("#B9B9B9") }, 18, 24);
            }
            var label = new TextBlock { Text = overlay, FontSize = 10.5, MaxWidth = 100, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(5, 1, 5, 2), Foreground = Brushes.White };
            if (overlay == "nothing")
            {
                label.Opacity = 0.7;
                var dashed = new Rectangle { Stroke = FaultViewModel.Frozen("#66FFFFFF"), StrokeDashArray = new DoubleCollection { 3, 2 }, RadiusX = 4, RadiusY = 4 };
                Put(screen, new Grid { Children = { dashed, label } }, 5, 5);
            }
            else
                Put(screen, new Border { Child = label, CornerRadius = new CornerRadius(4), Background = FaultViewModel.Frozen("#DD000000"), BorderThickness = new Thickness(1), BorderBrush = FaultViewModel.Frozen(ofGame ? "#FFC93C" : "#3A7FA8") }, 5, 5);

            var picture = new StackPanel { Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Bottom };
            picture.Children.Add(words);
            picture.Children.Add(new Viewbox { Child = new Border { CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1), BorderBrush = FaultViewModel.Frozen("#555555"), Child = screen } });
            AutomationProperties.SetName(screen, $"{caption}: {overlay}");
            Grid.SetColumn(picture, column);
            _row.Children.Add(picture);
        }

        private static void Put(Canvas on, UIElement what, double x, double y)
        {
            Canvas.SetLeft(what, x);
            Canvas.SetTop(what, y);
            on.Children.Add(what);
        }

        private static Brush Back(Scene scene) => scene == Scene.Game
            ? new RadialGradientBrush(new GradientStopCollection { new GradientStop((Color)ColorConverter.ConvertFromString("#7A5320"), 0), new GradientStop((Color)ColorConverter.ConvertFromString("#2D3B1C"), 0.55), new GradientStop((Color)ColorConverter.ConvertFromString("#10160C"), 1) })
                { Center = new Point(0.7, 0.75), GradientOrigin = new Point(0.7, 0.75), RadiusX = 0.9, RadiusY = 0.9 }
            : new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#2A4D6E"), (Color)ColorConverter.ConvertFromString("#1A2233"), 60);
    }
}
