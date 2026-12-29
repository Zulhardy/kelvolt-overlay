using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Wv2Overlay.Ui
{
    /// <summary>The four squares of the Overlays page, one for each overlay, with what the page puts under them.</summary>
    public sealed class BoardView : StackPanel
    {
        private readonly List<Button> _squares = new();
        private readonly BoardPicture?[] _pictures = new BoardPicture?[Settings.LayoutPieces.Max];
        private CustomLayoutViewModel? _layout;
        private OverlayViewModel? _overlay;

        public BoardView()
        {
            var grid = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 4, -4, 4) };
            for (int i = 0; i < Settings.LayoutPieces.Max; i++)
            {
                int square = i;
                var button = new Button { Height = 124, Margin = new Thickness(4), Padding = new Thickness(8), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
                button.Click += (_, __) => Open(square);
                _squares.Add(button);
                grid.Children.Add(button);
            }
            Children.Add(grid);
        }

        public IReadOnlyList<Button> Squares => _squares;

        /// <summary>A square was clicked, filled or not.</summary>
        public event Action<int>? Opened;

        public void Open(int square) => Opened?.Invoke(square);

        /// <summary>The picture in a square; null for an empty one.</summary>
        public BoardPicture? Picture(int square) => (_squares[square].Content as Grid)?.Children[0] as BoardPicture;

        /// <summary>Overlays with a reading on them; none on an empty board.</summary>
        private int Filled => _layout!.AllTiles().Count == 0 ? 0 : _layout.PieceCount;

        public bool IsEmpty => Filled == 0;

        internal void Attach(CustomLayoutViewModel layout, OverlayViewModel? overlay)
        {
            _layout = layout;
            _overlay = overlay;
            var style = (Style)FindResource("BoardSquare");
            foreach (var button in _squares) button.Style = style;
        }

        internal void Sync()
        {
            int filled = Filled;
            for (int i = 0; i < _squares.Count; i++)
            {
                var button = _squares[i];
                if (i >= filled)
                {
                    _pictures[i]?.Stop();
                    button.Content = Empty(i == 0 && filled == 0);
                    AutomationProperties.SetName(button, i == 0 && filled == 0 ? "Add reading" : "Add overlay");
                    continue;
                }
                var inside = new Grid();
                if (_overlay != null)
                {
                    var picture = _pictures[i] ??= new BoardPicture(_overlay);
                    (picture.Parent as Panel)?.Children.Remove(picture);
                    picture.Show(i);
                    picture.Opacity = _layout!.IsHidden(i) ? 0.4 : 1;
                    inside.Children.Add(picture);
                }
                var number = new TextBlock { Text = (i + 1).ToString(), FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
                number.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
                inside.Children.Add(number);
                button.Content = inside;
                AutomationProperties.SetName(button, _layout!.IsHidden(i) ? $"Overlay {i + 1}, hidden" : $"Overlay {i + 1}");
            }
        }

        private static StackPanel Empty(bool first)
        {
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            words.Children.Add(new TextBlock { Text = "+", FontSize = 38, HorizontalAlignment = HorizontalAlignment.Center }.Ink("Accent"));
            words.Children.Add(new TextBlock { Text = first ? "Add reading" : "Add one more", FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center });
            return words;
        }

        internal void Stop()
        {
            foreach (var picture in _pictures) picture?.Stop();
        }
    }
}
