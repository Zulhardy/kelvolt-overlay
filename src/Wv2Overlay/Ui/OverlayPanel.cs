using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The settings of one overlay, opened from the right-click menu: how see-through it is, what it is shown as, how it is arranged, and its place and size.</summary>
    public sealed class OverlayPanel : SideMenu
    {
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private readonly List<Button> _showAs = new(), _arrange = new();
        private readonly Border _arrangeLine;
        private readonly int _count;
        private bool _switched;      // a choice made here gave every overlay its own format

        private static readonly (string Name, ShowAs What)[] Looks = { ("Tiles", ShowAs.Tiles), ("Bar", ShowAs.Bar), ("Text line", ShowAs.Text) };
        private static readonly (string Name, LayoutShape Shape)[] Shapes = { ("Grid", LayoutShape.Grid), ("Column", LayoutShape.Column), ("Row", LayoutShape.Row), ("Freeform", LayoutShape.Free) };

        /// <param name="reset">Puts this overlay back at its starting place and size.</param>
        /// <param name="remove">Asks whether to remove this overlay, and does it.</param>
        public OverlayPanel(OverlayViewModel overlay, int piece, IOverlayOptions? options = null, Action<int>? reset = null, Action<int>? remove = null)
        {
            _layout = overlay.Custom;
            _options = options;
            _count = _layout.PieceCount;
            Piece = piece;
            BackgroundLine = new OpacityLine("Background opacity", OverlaySettings.MinOpacity, "this overlay", value =>
            {
                if (_count > 1) _layout.SetOwnOpacity(piece, value); else if (value is { } v && _options != null) _options.Opacity = v;
            }, () => overlay.OpenSetting(GlobalSetting.BackgroundOpacity));
            BackgroundLine.SetResourceReference(StyleProperty, "FirstLine");

            var looks = new List<(string, Action)>();
            foreach (var (name, what) in Looks) looks.Add((name, () => { if (_layout.FormatOf(piece).ShowAs == what) return; JustThis(); _layout.ShowAs = what; }));
            var shapes = new List<(string, Action)>();
            foreach (var (name, shape) in Shapes)
                shapes.Add((name, () =>
                {
                    if (_layout.FormatOf(piece).Shape == shape && !IsByHand) return;
                    JustThis();
                    if (_layout.TextLine) _layout.ResetArrangement();
                    _layout.Shape = shape;
                }));

            ShowAsNote = new SettingNote("this overlay", () => overlay.OpenSetting(GlobalSetting.OverlayFormats), "Layout menu");
            ArrangeNote = new SettingNote("this overlay", () => overlay.OpenSetting(GlobalSetting.OverlayFormats), "Layout menu");
            SameAgain = new Hyperlink(new Run("Make them all the same again")) { Foreground = FaultViewModel.Frozen("#5DADE2"), ToolTip = "Every overlay gets the format of overlay 1" };
            SameAgain.Click += (_, e) => { e.Handled = true; _layout.OwnFormats = false; };
            var said = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap };
            said.Inlines.Add(new Run("Each overlay now has its own format.") { FontWeight = FontWeights.SemiBold });
            said.Inlines.Add(new LineBreak());
            said.Inlines.Add(new Run($"Only overlay {piece + 1} changed. "));
            said.Inlines.Add(SameAgain);
            SwitchedNote = new Border
            {
                Child = said, Background = FaultViewModel.Frozen("#12303F"), BorderBrush = FaultViewModel.Frozen("#17A9E1"), BorderThickness = new Thickness(3, 0, 0, 0),
                CornerRadius = new CornerRadius(4), Margin = new Thickness(14, 0, 14, 12), Padding = new Thickness(12, 8, 12, 8), Visibility = Visibility.Collapsed,
            };

            ResetButton = new ResetButton { Words = "Reset", ToolTip = "Put it back at its starting place and size" };
            ResetButton.Click += (_, __) => reset?.Invoke(piece);
            var lines = new StackPanel();
            if (_options != null) lines.Children.Add(BackgroundLine);
            lines.Children.Add(Line("Show as", Choice(looks, _showAs), ShowAsNote));
            lines.Children.Add(_arrangeLine = Line("Arrange", Choice(shapes, _arrange), ArrangeNote));
            if (reset != null) lines.Children.Add(Line("Position and size", ResetButton));

            Border? number = null;
            if (_count > 1)
            {
                number = new Border
                {
                    Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 9, 0), Background = FaultViewModel.Frozen("#17A9E1"), VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock { Text = (piece + 1).ToString(), FontWeight = FontWeights.Bold, Foreground = FaultViewModel.Frozen("#0B131B"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                };
            }
            Heading = _count > 1 ? $"Overlay {piece + 1}" : "Overlay";
            RemoveButton = new Button { Content = "Remove", ToolTip = "Take it out of the layout, with its readings", Foreground = FaultViewModel.Frozen("#FF8A80") };
            RemoveButton.Click += (_, __) => remove?.Invoke(piece);
            HideButton = new Button { MinWidth = 64 };
            HideButton.Click += (_, __) => _layout.SetHidden(piece, !_layout.IsHidden(piece));
            var all = new StackPanel();
            all.Children.Add(Card(lines));
            all.Children.Add(SwitchedNote);
            Build(number, all, RemoveButton, HideButton);

            _layout.Changed += Refresh;
            if (_options != null) _options.Changed += Refresh;
            Closed += (_, __) => { _layout.Changed -= Refresh; if (_options != null) _options.Changed -= Refresh; };
            Refresh();
        }

        public int Piece { get; }
        public OpacityLine BackgroundLine { get; }
        public IReadOnlyList<Button> ShowAsButtons => _showAs;
        public IReadOnlyList<Button> ArrangeButtons => _arrange;
        public SettingNote ShowAsNote { get; }
        public SettingNote ArrangeNote { get; }

        /// <summary>Says that a choice made here gave every overlay its own format.</summary>
        public Border SwitchedNote { get; }
        public Hyperlink SameAgain { get; }
        public Button ResetButton { get; }
        public Button RemoveButton { get; }

        /// <summary>Hides this overlay, or shows it again.</summary>
        public Button HideButton { get; }

        private bool IsByHand => _layout.FormatOf(Piece).ShowAs == ShowAs.Text && _layout.IsArranged(Piece);

        /// <summary>What is chosen next is for this overlay alone, also when they all looked the same until now.</summary>
        private void JustThis()
        {
            if (_count > 1 && !_layout.OwnFormats) { _switched = true; _layout.OwnFormats = true; }
            _layout.EditedPiece = Piece;
        }

        private void Refresh()
        {
            if (IsClosing) return;
            if (_layout.PieceCount != _count) { Close(); return; }      // the numbers may mean other overlays now
            RemoveButton.Visibility = HideButton.Visibility = _layout.CanRemove(Piece) ? Visibility.Visible : Visibility.Collapsed;      // the last one on screen stays
            bool hidden = _layout.IsHidden(Piece);
            HideButton.Content = hidden ? "Show" : "Hide";
            HideButton.ToolTip = hidden ? "Put it back on the screen" : "Take it off the screen. It keeps its place, and the menu can show it again";
            var opacity = _layout.OwnOpacityOf(Piece);
            if (_options != null) BackgroundLine.Show(opacity ?? _options.Opacity, opacity != null, _count > 1);
            var format = _layout.FormatOf(Piece);
            for (int i = 0; i < Looks.Length; i++) Mark(_showAs[i], format.ShowAs == Looks[i].What);
            for (int i = 0; i < Shapes.Length; i++) Mark(_arrange[i], format.Shape == Shapes[i].Shape && !IsByHand);
            _arrange[^1].Visibility = format.IsFree ? Visibility.Visible : Visibility.Collapsed;      // for those who already use it; it starts in Settings
            _arrangeLine.Visibility = format.ShowAs == ShowAs.Bar ? Visibility.Collapsed : Visibility.Visible;
            bool own = _layout.OwnFormats;
            ShowAsNote.Show(own);
            ArrangeNote.Show(own);
            ShowAsNote.Visibility = ArrangeNote.Visibility = _count > 1 ? Visibility.Visible : Visibility.Collapsed;      // the only overlay has nothing to follow
            _switched &= own;
            SwitchedNote.Visibility = _switched ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
