using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The menu of one overlay: how see-through it is, what it is shown as, how it is arranged, its place and size, and which readings are in it. While it is
    /// open the tiles of that overlay can be dragged and changed on the screen, or its bar and text arranged. Settings has what goes for all overlays.
    /// </summary>
    public sealed class OverlayPanel : SideMenu
    {
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private readonly List<Button> _showAs = new(), _arrange = new();
        private readonly Border _arrangeLine, _byHandLine, _groupsCard, _number;
        private readonly TextBlock _arrangeNote = Small();
        private readonly TextBlock _numberText = new TextBlock { FontWeight = FontWeights.Bold, Foreground = FaultViewModel.Frozen("#0B131B"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock _readingsNote = Small();
        private readonly OpenMark _readingsMark = new OpenMark();
        private readonly ISet<string> _open;
        private readonly OverlayViewModel _overlay;
        private IReadOnlyList<string> _held;      // its readings, to know it again when the numbers change
        private int _count;
        private readonly (int Piece, int Count) _opened;

        private static readonly (string Name, ShowAs What)[] Looks = { ("Tiles", ShowAs.Tiles), ("Bar", ShowAs.Bar), ("Text line", ShowAs.Text) };
        private static readonly (string Name, LayoutShape Shape)[] Shapes = { ("Grid", LayoutShape.Grid), ("Column", LayoutShape.Column), ("Row", LayoutShape.Row), ("Freeform", LayoutShape.Free) };

        /// <param name="reset">Puts this overlay back at its starting place and size.</param>
        /// <param name="remove">Asks whether to remove this overlay, and does it.</param>
        /// <param name="open">What is folded open in it. The caller keeps it, for coming back from the menu of a reading.</param>
        /// <param name="openReading">Opens the menu of a reading.</param>
        public OverlayPanel(OverlayViewModel overlay, int piece, IOverlayOptions? options = null, Action<int>? reset = null, Action<int>? remove = null, ISet<string>? open = null,
            Action<string>? openReading = null, Action? setUpFps = null)
        {
            _overlay = overlay;
            _open = open ?? new HashSet<string>();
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

            var looks = Choice(Looks.Select(l => (l.Name, (Action)(() => _layout.SetShowAs(Piece, l.What)))), _showAs);
            var shapes = Choice(Shapes.Select(s => (s.Name, (Action)(() =>
            {
                if (IsByHand) _layout.ResetArrangement(Piece);
                _layout.SetShape(Piece, s.Shape);
            }))), _arrange);

            ArrangementReset = new ResetButton { Words = "Reset arrangement", ToolTip = "The bar or text arranges itself again: across at the top or bottom of the screen, standing at a side" };
            ArrangementReset.Click += (_, __) => _layout.ResetArrangement(Piece);
            ResetButton = new ResetButton { Words = "Reset", ToolTip = "Put it back at its starting place and size" };
            ResetButton.Click += (_, __) => { reset?.Invoke(Piece); SyncUndo(); };

            var lines = new StackPanel();
            if (_options != null) lines.Children.Add(BackgroundLine);
            lines.Children.Add(Line("Show as", looks));
            lines.Children.Add(_arrangeLine = Line("Arrange", shapes, _arrangeNote));
            lines.Children.Add(_byHandLine = Line("Arranged by you", ArrangementReset, Small("It keeps this shape wherever you put it")));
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
            Groups.Attach(overlay);
            all.Children.Add(_groupsCard = Card(new StackPanel { Children = { new TextBlock { Text = "Groups on the bar", Margin = new Thickness(0, 7, 0, 0) }, Small("Drag one here, or on the bar by its name"), Groups } }));
            List = new ReadingsList(overlay, _open, id => openReading?.Invoke(id), setUpFps);
            all.Children.Add(Card(MakeReadings()));
            Build(_number, all);
            PutBesideName(RemoveButton, HideButton);
            List.Scroll = Scroll;

            _layout.Changed += Refresh;
            _overlay.StylesChanged += Refresh;
            _overlay.AlertSettingsChanged += Refresh;
            if (_options != null) _options.Changed += Refresh;
            Closed += (_, __) =>
            {
                _layout.MarkedGroup = null;
                _layout.Changed -= Refresh;
                _overlay.StylesChanged -= Refresh;
                _overlay.AlertSettingsChanged -= Refresh;
                List.Stop();
                if (_options != null) _options.Changed -= Refresh;
            };
            Refresh();
        }

        /// <summary>The line that folds open to every reading there is.</summary>
        private StackPanel MakeReadings()
        {
            DockPanel.SetDock(_readingsNote, Dock.Right);
            _readingsNote.VerticalAlignment = VerticalAlignment.Center;
            var line = new DockPanel { Children = { _readingsMark, _readingsNote, new TextBlock { Text = "Readings", VerticalAlignment = VerticalAlignment.Center } } };
            ReadingsButton = new Button { Content = line, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 5, 0, 5) };
            ReadingsButton.SetResourceReference(StyleProperty, "OpenLine");
            ReadingsButton.Click += (_, __) => { if (!_open.Remove(ReadingsKey)) _open.Add(ReadingsKey); Refresh(); };
            return new StackPanel { Children = { ReadingsButton, List } };
        }

        /// <summary>Stands for the list of readings among what is folded open.</summary>
        public const string ReadingsKey = "readings";

        /// <summary>The list of readings, open and in sight.</summary>
        public void ShowReadings()
        {
            _open.Add(ReadingsKey);
            Refresh();
            List.ShowTop();
        }

        public int Piece { get; private set; }
        public OpacityLine BackgroundLine { get; }
        public IReadOnlyList<Button> ShowAsButtons => _showAs;
        public IReadOnlyList<Button> ArrangeButtons => _arrange;
        public string ArrangeNote => _arrangeNote.Text;

        /// <summary>The groups of a bar, to put in order and switch on or off; there while this overlay is one.</summary>
        public BarGroupList Groups { get; } = new BarGroupList();
        public bool ShowsGroups => _groupsCard.Visibility == Visibility.Visible;

        public override void Commit() => Groups.Commit();

        /// <summary>For a bar or text the user arranged by hand.</summary>
        public Button ArrangementReset { get; }

        public Button ResetButton { get; }
        public Button RemoveButton { get; }

        /// <summary>Hides this overlay, or shows it again.</summary>
        public Button HideButton { get; }

        /// <summary>Opens and closes the list of readings.</summary>
        public Button ReadingsButton { get; private set; } = null!;
        public bool ShowsReadings => _readingsMark.IsOpen;
        public string ReadingsNote => _readingsNote.Text;
        public ReadingsList List { get; }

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
            _arrangeNote.Text = format.ShowAs == ShowAs.Text ? "Drag a group or reading to move it" : format.IsFree ? "Drag a tile, or its side or corner" : "Drag its tiles to move them";
            _groupsCard.Visibility = When(format.ShowAs == ShowAs.Bar);
            if (ShowsGroups) Groups.Refresh();

            _readingsNote.Text = $"{_held.Count} in this overlay";
            _readingsMark.IsOpen = _open.Contains(ReadingsKey);
            AutomationProperties.SetName(ReadingsButton, ShowsReadings ? "Readings, open" : "Readings, closed");
            List.Visibility = When(ShowsReadings);
            if (ShowsReadings) List.Refresh(Piece);
            SyncUndo();
        }
    }
}
