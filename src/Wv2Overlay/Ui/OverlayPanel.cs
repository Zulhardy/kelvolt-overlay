using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The menu of one overlay: how see-through it is, what it is shown as, how it is arranged, its place and size, and which readings are in it. With several
    /// overlays each of the first three follows the global setting until it is changed here, and a round arrow lets it follow again.
    /// </summary>
    public sealed class OverlayPanel : SideMenu
    {
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private readonly List<Button> _showAs = new(), _arrange = new();
        private readonly Border _arrangeLine, _allLine, _byHandLine, _number;
        private readonly TextBlock _numberText = new TextBlock { FontWeight = FontWeights.Bold, Foreground = FaultViewModel.Frozen("#0B131B"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _readingsNote = Small();
        private readonly OpenMark _readingsMark = new OpenMark();
        private readonly StackPanel _readingsList = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(OpenMark.Room, 0, 0, 8) };
        private readonly Dictionary<string, (CheckBox Box, TextBlock Elsewhere, TextBlock Name)> _ticks = new();
        private IReadOnlyList<string> _held;      // its readings, to know it again when the numbers change
        private int _count;
        private readonly (int Piece, int Count) _opened;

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
            _opened = (piece, _count);
            _held = _layout.ReadingsOf(piece);

            BackgroundLine = new OpacityLine("Background opacity", OverlaySettings.MinOpacity, "this overlay", value =>
            {
                if (_count > 1) _layout.SetOwnOpacity(Piece, value); else if (value is { } v && _options != null) _options.Opacity = v;
            }, () => overlay.OpenSetting(GlobalSetting.BackgroundOpacity));
            BackgroundLine.SetResourceReference(StyleProperty, "FirstLine");

            StackPanel Row(Button arrow, Border choice)
            {
                arrow.Margin = new Thickness(0, 0, 8, 0);
                return new StackPanel { Orientation = Orientation.Horizontal, Children = { arrow, choice } };
            }
            ShowAsNote = new SettingNote("this overlay", () => overlay.OpenSetting(GlobalSetting.ShowAs), "Layout menu");
            ShowAsReset = new ResetButton("Reset Show as", OpacityLine.Again);
            ShowAsReset.Click += (_, __) => _layout.SetShowAs(Piece, null);
            ArrangeNote = new SettingNote("this overlay", () => overlay.OpenSetting(GlobalSetting.Arrange), "Layout menu");
            ArrangeReset = new ResetButton("Reset Arrange", OpacityLine.Again);
            ArrangeReset.Click += (_, __) => _layout.SetShape(Piece, null);
            var looks = Choice(Looks.Select(l => (l.Name, (Action)(() => _layout.SetShowAs(Piece, l.What)))), _showAs);
            var shapes = Choice(Shapes.Select(s => (s.Name, (Action)(() =>
            {
                if (IsByHand) _layout.ResetArrangement(Piece);
                _layout.SetShape(Piece, s.Shape);
            }))), _arrange);
            foreach (var button in _showAs.Concat(_arrange)) button.Padding = new Thickness(8, 4, 8, 4);      // with the arrow, all of it still fits beside its name

            ArrangementReset = new ResetButton { Words = "Reset arrangement", ToolTip = "The bar or text arranges itself again: across at the top or bottom of the screen, standing at a side" };
            ArrangementReset.Click += (_, __) => _layout.ResetArrangement(Piece);
            UseForAllButton = new Button { Content = "Use for all", ToolTip = "The other overlays then look like this one" };
            AutomationProperties.SetName(UseForAllButton, "Use for all overlays");
            UseForAllButton.Click += (_, __) =>
            {
                if (_options != null && _layout.OwnOpacityOf(Piece) is { } own) _options.Opacity = own;
                _layout.UseForAll(Piece);
            };
            ResetButton = new ResetButton { Words = "Reset", ToolTip = "Put it back at its starting place and size" };
            ResetButton.Click += (_, __) => { reset?.Invoke(Piece); SyncUndo(); };

            var lines = new StackPanel();
            if (_options != null) lines.Children.Add(BackgroundLine);
            lines.Children.Add(Line("Show as", Row(ShowAsReset, looks), ShowAsNote));
            lines.Children.Add(_arrangeLine = Line("Arrange", Row(ArrangeReset, shapes), ArrangeNote));
            lines.Children.Add(_byHandLine = Line("Arranged by you", ArrangementReset, Small("It keeps this shape wherever you put it")));
            lines.Children.Add(_allLine = Line("Use for all overlays", UseForAllButton, Small("Makes these three the global setting")));
            if (reset != null) lines.Children.Add(Line("Position and size", ResetButton));

            RemoveButton = new Button { Content = "Remove", ToolTip = "Take it out of the layout, with its readings", Foreground = FaultViewModel.Frozen("#FF8A80") };
            RemoveButton.Click += (_, __) => remove?.Invoke(Piece);
            HideButton = new Button { MinWidth = 64 };
            HideButton.Click += (_, __) => _layout.SetHidden(Piece, !_layout.IsHidden(Piece));
            _number = new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 9, 0), Background = FaultViewModel.Frozen("#17A9E1"), VerticalAlignment = VerticalAlignment.Center, Child = _numberText,
            };
            var all = new StackPanel();
            all.Children.Add(Card(lines));
            all.Children.Add(Card(MakeReadings()));
            Build(_number, all, RemoveButton, HideButton);

            _layout.Changed += Refresh;
            if (_options != null) _options.Changed += Refresh;
            Closed += (_, __) => { _layout.Changed -= Refresh; if (_options != null) _options.Changed -= Refresh; };
            Refresh();
        }

        /// <summary>The line that folds open to every reading there is, in the categories of the Readings menu.</summary>
        private StackPanel MakeReadings()
        {
            var words = new StackPanel { Children = { new TextBlock { Text = "Readings" }, _readingsNote } };
            ReadingsButton = new Button { Content = new DockPanel { Children = { _readingsMark, words } }, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 5, 0, 5) };
            ReadingsButton.SetResourceReference(StyleProperty, "OpenLine");
            AutomationProperties.SetName(ReadingsButton, "Readings");
            ReadingsButton.Click += (_, __) => { ShowsReadings = !ShowsReadings; Refresh(); };
            foreach (var group in ComponentCatalog.Groups().SelectMany(g => g.Items).GroupBy(ComponentCatalog.CardOf))
            {
                var title = Small(ComponentCatalog.GroupTitle(group.Key));
                title.Margin = new Thickness(0, 4, 0, 4);
                _readingsList.Children.Add(title);
                var grid = new UniformGrid { Columns = 2 };
                foreach (var info in group)
                {
                    var name = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
                    var elsewhere = Small();
                    var box = new SwitchBox { Content = new StackPanel { Children = { name, elsewhere } } };
                    box.SetResourceReference(StyleProperty, "Tick");
                    ToolTipService.SetShowOnDisabled(box, true);
                    string id = info.Id;
                    box.Click += (_, __) => Tick(id, box.IsChecked == true);
                    _ticks[id] = (box, elsewhere, name);
                    grid.Children.Add(box);
                }
                _readingsList.Children.Add(grid);
            }
            return new StackPanel { Children = { ReadingsButton, _readingsList } };
        }

        /// <summary>One in another overlay comes over here as it is.</summary>
        private void Tick(string id, bool on)
        {
            if (!on) _layout.SetEnabled(id, false);
            else if (_layout.IsEnabled(id)) _layout.MoveTo(id, Piece);
            else _layout.SetEnabled(id, true, Piece);
            Refresh();
        }

        public int Piece { get; private set; }
        public OpacityLine BackgroundLine { get; }
        public IReadOnlyList<Button> ShowAsButtons => _showAs;
        public IReadOnlyList<Button> ArrangeButtons => _arrange;
        public SettingNote ShowAsNote { get; }
        public SettingNote ArrangeNote { get; }

        /// <summary>Let this overlay follow the global setting again; grey while it does.</summary>
        public Button ShowAsReset { get; }
        public Button ArrangeReset { get; }

        /// <summary>For a bar or text the user arranged by hand.</summary>
        public Button ArrangementReset { get; }

        /// <summary>What this overlay has becomes the global setting, for all of them.</summary>
        public Button UseForAllButton { get; }
        public Button ResetButton { get; }
        public Button RemoveButton { get; }

        /// <summary>Hides this overlay, or shows it again.</summary>
        public Button HideButton { get; }

        /// <summary>Opens and closes the list of readings.</summary>
        public Button ReadingsButton { get; private set; } = null!;
        public bool ShowsReadings { get => _readingsMark.IsOpen; private set => _readingsMark.IsOpen = value; }
        public string ReadingsNote => _readingsNote.Text;
        public CheckBox TickOf(string id) => _ticks[id].Box;

        /// <summary>The words under a reading that is in another overlay; empty for the others.</summary>
        public string ElsewhereOf(string id) => _ticks[id].Elsewhere.Text;

        /// <summary>Also when overlays came or went since: it is about the one it was opened for.</summary>
        protected override void Undone()
        {
            (Piece, _count) = _opened;
            if (_layout.MarkedPiece != null) _layout.MarkedPiece = Piece;
            Refresh();
        }

        private bool IsByHand => _layout.FormatOf(Piece).ShowAs == ShowAs.Text && _layout.IsArranged(Piece);

        /// <summary>Overlays came or went, so the numbers may mean others now: finds this one by its readings.</summary>
        private bool FindAgain()
        {
            if (_layout.PieceCount == _count) return true;
            var now = _held.Select(_layout.PieceOf).Where(p => p >= 0).GroupBy(p => p).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key == Piece).FirstOrDefault();
            if (now == null) return false;
            (Piece, _count) = (now.Key, _layout.PieceCount);
            if (_layout.MarkedPiece != null) _layout.MarkedPiece = Piece;
            return true;
        }

        private void Refresh()
        {
            if (IsClosing || IsUndoing) return;
            if (!FindAgain()) { Close(); return; }
            _held = _layout.ReadingsOf(Piece);
            static Visibility When(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
            bool several = _count > 1;
            Heading = several ? $"Overlay {Piece + 1}" : "Overlay";
            _numberText.Text = (Piece + 1).ToString();
            _number.Visibility = When(several);

            RemoveButton.Visibility = HideButton.Visibility = When(_layout.CanRemove(Piece));      // the last one on screen stays
            bool hidden = _layout.IsHidden(Piece);
            HideButton.Content = hidden ? "Show" : "Hide";
            HideButton.ToolTip = hidden ? "Put it back on the screen" : "Take it off the screen. It keeps its place, and the menu can show it again";

            var opacity = _layout.OwnOpacityOf(Piece);
            if (_options != null) BackgroundLine.Show(opacity ?? _options.Opacity, opacity != null, several);
            var format = _layout.FormatOf(Piece);
            for (int i = 0; i < Looks.Length; i++) Mark(_showAs[i], format.ShowAs == Looks[i].What);
            for (int i = 0; i < Shapes.Length; i++) Mark(_arrange[i], format.Shape == Shapes[i].Shape && !IsByHand);
            _arrange[^1].Visibility = When(format.ShowAs == ShowAs.Tiles);      // a bar and text cannot be placed freely
            _arrangeLine.Visibility = When(format.ShowAs != ShowAs.Bar);
            _byHandLine.Visibility = When(format.ShowAs != ShowAs.Tiles && _layout.IsArranged(Piece));
            bool ownLook = _layout.OwnShowAsOf(Piece) != null, ownShape = _layout.OwnShapeOf(Piece) != null;
            ShowAsNote.Show(ownLook);
            ArrangeNote.Show(ownShape);
            ShowAsReset.IsEnabled = ownLook;
            ArrangeReset.IsEnabled = ownShape;
            ShowAsNote.Visibility = ArrangeNote.Visibility = ShowAsReset.Visibility = ArrangeReset.Visibility = _allLine.Visibility = When(several);      // the only overlay has nothing to follow
            UseForAllButton.IsEnabled = Enumerable.Range(0, _count).Any(p => _layout.OwnShowAsOf(p) != null || _layout.OwnShapeOf(p) != null || _layout.OwnOpacityOf(p) != null);

            _readingsNote.Text = $"{_held.Count} in this overlay. {(ShowsReadings ? "Tick to add, untick to take out" : "Click to add or take out")}";
            _readingsList.Visibility = When(ShowsReadings);
            if (ShowsReadings)
                foreach (var (id, (box, elsewhere, name)) in _ticks)
                {
                    int at = _layout.PieceOf(id);
                    bool last = at == Piece && _held.Count == 1;
                    name.Text = _layout.TitleOf(id);
                    name.ToolTip = ComponentCatalog.Find(id)!.Tip;
                    elsewhere.Text = at >= 0 && at != Piece ? $"in overlay {at + 1}" : "";
                    elsewhere.Visibility = When(elsewhere.Text.Length > 0);
                    box.IsChecked = at == Piece;
                    box.IsEnabled = !last;
                    box.ToolTip = last ? several ? "The last reading here stays. Remove takes the whole overlay away" : "The last reading stays" : elsewhere.Text.Length > 0 ? "Tick to move it here" : null;
                    AutomationProperties.SetName(box, elsewhere.Text.Length > 0 ? $"{name.Text}, {elsewhere.Text}" : name.Text);
                }
            SyncUndo();
        }
    }
}
