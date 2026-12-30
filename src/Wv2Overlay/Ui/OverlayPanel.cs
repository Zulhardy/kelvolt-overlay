using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>An overlay about to be made: which one it looks like, where it goes, and the box that stands there until it has a reading.</summary>
    public sealed record NewOverlay(int Like, LayoutPiece Place, Rect Box);

    /// <summary>
    /// The menu of one overlay: how see-through it is, what it is shown as, how it is arranged, its place and size (some under More), and which readings are in it. While it is
    /// open the tiles of that overlay can be dragged and changed on the screen, or its bar and text arranged. Settings has what goes for all overlays.
    /// </summary>
    public sealed class OverlayPanel : SideMenu
    {
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private readonly List<Button> _showAs = new(), _arrange = new();
        private readonly Border _arrangeLine, _byHandLine, _groupsCard, _looksCard, _number;
        private readonly TextBlock _arrangeNote = Small();
        private readonly TextBlock _numberText = new TextBlock { FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }.Ink("OnAccent");
        private readonly TextBlock _readingsNote = Small();
        private readonly OpenMark _readingsMark = new OpenMark();
        private readonly TextBlock _readingsName = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        private readonly ISet<string> _open;
        private readonly OverlayViewModel _overlay;
        private IReadOnlyList<string> _held;      // its readings, to know it again when the numbers change
        private int _count;
        private readonly (int Piece, int Count) _opened;
        private readonly NewOverlay? _new;
        private readonly Action<int>? _addOverlay;
        private bool _starting;

        private static readonly (string Name, ShowAs What)[] Looks = { ("Tiles", ShowAs.Tiles), ("Bar", ShowAs.Bar), ("Text line", ShowAs.Text) };
        internal static readonly (string Name, LayoutShape Shape)[] Shapes = { ("Grid", LayoutShape.Grid), ("Column", LayoutShape.Column), ("Row", LayoutShape.Row), ("Freeform", LayoutShape.Free) };

        /// <param name="reset">Puts this overlay back at its starting place and size.</param>
        /// <param name="remove">Asks whether to remove this overlay, and does it.</param>
        /// <param name="open">What is folded open in it. The caller keeps it, for coming back from the menu of a reading.</param>
        /// <param name="openReading">Opens the menu of a reading.</param>
        /// <param name="addOverlay">Opens the menu of another overlay that looks like this one.</param>
        /// <param name="made">For an overlay that is not there yet: it comes with its first reading.</param>
        public OverlayPanel(OverlayViewModel overlay, int piece, IOverlayOptions? options = null, Action<int>? reset = null, Action<int>? remove = null, ISet<string>? open = null,
            Action<string>? openReading = null, Action? setUpFps = null, Action<int>? addOverlay = null, NewOverlay? made = null, Action? openSettings = null)
        {
            _overlay = overlay;
            _open = open ?? new HashSet<string>();
            _layout = overlay.Custom;
            _options = options;
            _count = _layout.PieceCount;
            Piece = piece;
            _opened = (piece, _count);
            _new = made;
            _addOverlay = addOverlay;
            IsNew = made != null;
            _held = _layout.ReadingsOf(piece);

            BackgroundLine = new OpacityLine("Background opacity", OverlaySettings.MinOpacity, value =>
            {
                if (_count > 1) _layout.SetOwnOpacity(Piece, value); else if (value is { } v && _options != null) _options.Opacity = v;
            }, () => overlay.OpenSetting(GlobalSetting.BackgroundOpacity));

            TileLine = new OpacityLine("All tiles opacity", OverlaySettings.MinBoxOpacity, value =>
            {
                // the only overlay has the global setting, and its tiles all follow that
                if (_count > 1) _layout.SetPieceTileOpacity(Piece, value);
                else { _layout.SetPieceTileOpacity(Piece, null); if (value is { } v && _options != null) _options.BoxOpacity = v; }
            }, () => overlay.OpenSetting(GlobalSetting.TileOpacity), warning: "Also changes tiles set individually");

            var looks = Choice(Looks.Select(l => (l.Name, (Action)(() => _layout.SetShowAs(Piece, l.What)))), _showAs);
            CompactBox = new SwitchBox { VerticalAlignment = VerticalAlignment.Center };
            CompactBox.SetResourceReference(FrameworkElement.StyleProperty, "Switch");
            CompactBox.Click += (_, __) => _layout.SetRoomy(Piece, CompactBox.IsChecked != true);
            CompactReset = new ResetButton("Reset Compact tiles", OpacityLine.Again) { Margin = new Thickness(0, 0, 10, 0) };
            CompactReset.Click += (_, __) => _layout.SetRoomy(Piece, null);
            CompactNote = new SettingNote(() => overlay.OpenSetting(GlobalSetting.Compact), "Overlays menu");
            var compactTools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { CompactReset, CompactBox } };
            var compactWords = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _compactName, CompactNote } };
            DockPanel.SetDock(compactTools, Dock.Right);
            _compactLine = new SettingLine { Icon = IconArt.Size, Child = new DockPanel { Children = { compactTools, compactWords } } };

            var shapes = Choice(Shapes.Select(s => (s.Name, (Action)(() =>
            {
                if (IsByHand) _layout.ResetArrangement(Piece);
                _layout.SetShape(Piece, s.Shape);
            }))), _arrange);

            ArrangementReset = new ResetButton { Words = "Reset arrangement", ToolTip = "The bar or text arranges itself again: across at the top or bottom of the screen, standing at a side" };
            ArrangementReset.Click += (_, __) => _layout.ResetArrangement(Piece);
            ResetButton = new ResetButton { Words = "Reset", ToolTip = "Put it back at its starting place and size" };
            ResetButton.Click += (_, __) => { reset?.Invoke(Piece); SyncUndo(); };

            // what is changed most days is in sight; the rest is under More
            var lines = new StackPanel();
            lines.Children.Add(Line("Show as", looks, icon: IconArt.Bars));
            lines.Children.Add(_arrangeLine = Line("Arrangement", shapes, _arrangeNote, IconArt.Layout));
            if (_options != null) lines.Children.Add(BackgroundLine);
            var more = new StackPanel();
            if (_options != null) more.Children.Add(TileLine);
            more.Children.Add(_compactLine);
            more.Children.Add(_byHandLine = Line("Arranged by you", ArrangementReset, Small("It keeps this shape wherever you put it"), IconArt.Layout));
            if (reset != null) more.Children.Add(Line("Position and size", ResetButton, icon: IconArt.Size));
            lines.Children.Add(MakeMore(more));

            RemoveButton = new Button { Content = "Remove", ToolTip = "Removes it, with its readings" }.Ink("Danger");
            RemoveButton.Click += (_, __) => remove?.Invoke(Piece);
            NewButton = new Button { Content = "New overlay" };
            ToolTipService.SetShowOnDisabled(NewButton, true);
            NewButton.Click += (_, __) => addOverlay?.Invoke(Piece);
            HideButton = new Button { MinWidth = 64 };
            HideButton.Click += (_, __) => _layout.SetHidden(Piece, !_layout.IsHidden(Piece));
            _number = new Border
            {
                Width = 22, Height = 22, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center, Child = _numberText,
            };
            _number.SetResourceReference(Border.BackgroundProperty, "Accent");
            var all = new StackPanel();
            all.Children.Add(_looksCard = Card(lines));
            Groups.Attach(overlay);
            all.Children.Add(_groupsCard = Card(new SettingLine { Icon = IconArt.List, Child = new StackPanel { Children = { new TextBlock { Text = "Groups on the bar" }, Small("Drag one here, or on the bar by its name"), Groups } } }));
            List = new ReadingsList(overlay, _open, id => openReading?.Invoke(id), setUpFps);
            var readings = Card(new SettingLine { Child = MakeReadings() });
            all.Children.Insert(0, readings);      // what the menu is opened for most comes first
            SettingsButton = new Button { Content = "\u2699  Settings", ToolTip = "Opens Settings, which is for all overlays", Visibility = openSettings == null ? Visibility.Collapsed : Visibility.Visible };
            AutomationProperties.SetName(SettingsButton, "Settings");
            SettingsButton.Click += (_, __) => openSettings?.Invoke();
            Build(_number, all, SettingsButton);
            PutBesideName(NewButton, RemoveButton, HideButton);
            if (addOverlay == null) NewButton.Visibility = Visibility.Collapsed;
            List.Scroll = Scroll;

            _layout.Changed += Refresh;
            _overlay.StylesChanged += Refresh;
            _overlay.AlertSettingsChanged += Refresh;
            if (_options != null) _options.Changed += Refresh;
            Closed += (_, __) =>
            {
                Box?.Close();
                Box = null;
                _layout.MarkedGroup = null;
                _layout.Changed -= Refresh;
                _overlay.StylesChanged -= Refresh;
                _overlay.AlertSettingsChanged -= Refresh;
                List.Stop();
                if (_options != null) _options.Changed -= Refresh;
            };
            Refresh();
        }

        /// <summary>The line that opens every reading there is, on a page of its own with the way back on top.</summary>
        private StackPanel MakeReadings()
        {
            DockPanel.SetDock(_readingsNote, Dock.Right);
            _readingsNote.VerticalAlignment = VerticalAlignment.Center;
            var line = new DockPanel { Children = { _readingsMark, _readingsNote, _readingsName } };
            ReadingsButton = new Button { Content = line, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            ReadingsButton.SetResourceReference(StyleProperty, "OpenLine");
            ReadingsButton.Click += (_, __) => { if (!_open.Remove(ReadingsKey)) _open.Add(ReadingsKey); Refresh(); };
            return new StackPanel { Children = { ReadingsButton, List } };
        }

        /// <summary>The line that folds out what is changed seldom.</summary>
        private SettingLine MakeMore(StackPanel more)
        {
            _moreName.Text = "More";
            var words = new StackPanel { Children = { _moreName, _moreNote } };
            MoreButton = new Button { Content = new DockPanel { Children = { _moreMark, words } }, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            MoreButton.SetResourceReference(StyleProperty, "OpenLine");
            MoreButton.Click += (_, __) => { if (!_open.Remove(MoreKey)) _open.Add(MoreKey); Refresh(); };
            _more = more;
            return new SettingLine { Child = new StackPanel { Children = { MoreButton, more } } };
        }

        /// <summary>Stands for More among what is folded open.</summary>
        public const string MoreKey = "more";

        private readonly OpenMark _moreMark = new OpenMark();
        private readonly TextBlock _moreName = new TextBlock(), _moreNote = Small();
        private StackPanel _more = null!;
        public Button MoreButton { get; private set; } = null!;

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
        public OpacityLine TileLine { get; }
        public SwitchBox CompactBox { get; }
        public Button CompactReset { get; }
        public SettingNote CompactNote { get; }
        private readonly SettingLine _compactLine;
        private readonly TextBlock _compactName = new TextBlock { TextWrapping = TextWrapping.Wrap };
        public IReadOnlyList<Button> ShowAsButtons => _showAs;
        public IReadOnlyList<Button> ArrangeButtons => _arrange;
        public string ArrangeNote => _lesson.Visibility == Visibility.Visible ? _lessonText.Text : _arrangeNote.Text;

        /// <summary>Beside the board: the words about moving tiles, with a picture of the button to click.</summary>
        public FrameworkElement ButtonPicture => _buttonPicture.Child is FrameworkElement picture ? picture : _buttonPicture;
        private readonly TextBlock _lessonText = Small();
        private readonly Border _buttonPicture = new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        private readonly DockPanel _lesson = new DockPanel { Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };

        /// <summary>The groups of a bar, to put in order and switch on or off; there while this overlay is one.</summary>
        public BarGroupList Groups { get; } = new BarGroupList();
        public bool ShowsGroups => _groupsCard.Visibility == Visibility.Visible;

        protected override Point Spot(Rect overlay, Rect part)
        {
            var areas = MainWindow.WorkAreasDip();
            if (areas.Count == 0) return base.Spot(overlay, part);
            var area = PlacementMath.PickArea(overlay, areas);
            UpdateLayout();      // as high as it now is
            var (menu, low, settings) = PlacementMath.MenuSpot(overlay, new Size(ActualWidth, ActualHeight), area, KeepOff?.Invoke());
            MaxHeight = low ? menu.Bottom - area.Top : area.Bottom - menu.Top;      // unfolding scrolls, rather than cover the overlay
            Foot = low ? menu.Bottom : null;
            if (settings is { } aside) MoveKeptOff?.Invoke(aside);
            return menu.TopLeft;
        }

        public override void Commit() => Groups.Commit();

        /// <summary>The picture on the board cannot be dragged: said in the KelVolt window, with the reason.</summary>
        private const string MoveOnTheOverlay = "To move tiles, click Save and show, then open the overlay's settings. This stops accidental moves while you play.";

        protected override void OnEmbedded() => ShowLesson();

        /// <summary>Under the whole line, where the words have room.</summary>
        private void ShowLesson()
        {
            if (_lesson.Parent == null)
            {
                _lessonText.Text = MoveOnTheOverlay;
                _lessonText.VerticalAlignment = VerticalAlignment.Center;
                DockPanel.SetDock(_buttonPicture, Dock.Left);
                _lesson.Children.Add(_buttonPicture);
                _lesson.Children.Add(_lessonText);
                var line = _arrangeLine.Child;
                _arrangeLine.Child = null;
                _arrangeLine.Child = new StackPanel { Children = { line, _lesson } };
            }
            _lesson.Visibility = Visibility.Visible;
            _arrangeNote.Visibility = Visibility.Collapsed;
            _buttonPicture.Child = NumberTab.Picture(Piece + 1, _count > 1);
        }

        /// <summary>For a bar or text the user arranged by hand.</summary>
        public Button ArrangementReset { get; }

        public Button ResetButton { get; }
        public Button RemoveButton { get; }

        /// <summary>Opens Settings in place of this menu, as the gear in the title bar does.</summary>
        public Button SettingsButton { get; }

        /// <summary>Makes another overlay; grey when there are as many as there can be.</summary>
        public Button NewButton { get; }

        /// <summary>The overlay is not there yet: it has no reading.</summary>
        public bool IsNew { get; private set; }

        /// <summary>Stands where the new overlay goes, until that is there.</summary>
        public NewOverlayBox? Box { get; private set; }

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
            IsNew = _new != null;
            if (_layout.MarkedPiece != null) _layout.MarkedPiece = Piece;
            Refresh();
        }

        private bool IsByHand => _layout.FormatOf(Piece).ShowAs == ShowAs.Text && _layout.IsArranged(Piece);

        /// <summary>The first reading was switched on: now there is an overlay.</summary>
        private void Start(string id)
        {
            _starting = true;
            int made;
            try { made = _layout.StartPiece(id, _new!.Place, _new.Like); }
            finally { _starting = false; }
            if (made >= 0)
            {
                IsNew = false;
                (Piece, _count) = (made, _layout.PieceCount);
                _layout.MarkedPiece = _layout.ActivePiece = _layout.NewPiece = made;
            }
            Refresh();
        }

        private void ShowBox()
        {
            if (!IsNew) { Box?.Close(); Box = null; }
            else if (Box == null && !_new!.Box.IsEmpty) { Box = new NewOverlayBox(_new.Box); Box.Show(); ClickThrough.Set(Box, true); }
        }

        /// <summary>Overlays came or went, so the numbers may mean others now: finds this one by its readings.</summary>
        private bool FindAgain()
        {
            if (_layout.PieceCount == _count) return true;
            if (IsNew)
            {
                if (!_layout.CanAddPiece) return false;
                Piece = _count = _layout.PieceCount;
                if (_layout.MarkedPiece != null) _layout.MarkedPiece = Piece;
                return true;
            }
            var now = _held.Select(_layout.PieceOf).Where(p => p >= 0).GroupBy(p => p).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key == Piece).FirstOrDefault();
            if (now == null) return false;
            (Piece, _count) = (now.Key, _layout.PieceCount);
            if (_layout.MarkedPiece != null) _layout.MarkedPiece = Piece;
            return true;
        }

        private void Refresh()
        {
            if (IsClosing || IsUndoing || _starting) return;
            if (!FindAgain()) { Close(); return; }
            _held = _layout.ReadingsOf(Piece);
            static Visibility When(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
            bool several = _count > 1;
            Heading = IsNew ? "New overlay" : several ? $"Overlay {Piece + 1}" : "Overlay";
            _numberText.Text = (Piece + 1).ToString();
            _number.Visibility = When(several && !IsNew);
            bool page = !IsNew && _open.Contains(ReadingsKey);      // the list has the menu to itself
            _looksCard.Visibility = When(!IsNew && !page);      // a new one looks like the one it was asked for at
            NewButton.IsEnabled = _layout.CanAddPiece;
            NewButton.ToolTip = _layout.CanSplit ? "Make another overlay and choose its readings" : "Up to four overlays";
            if (IsNew) NewButton.Visibility = Visibility.Collapsed; else if (_new != null && _addOverlay != null) NewButton.Visibility = Visibility.Visible;
            List.StartWith = IsNew ? Start : null;
            ShowBox();

            RemoveButton.Visibility = HideButton.Visibility = When(_layout.CanRemove(Piece));      // the last one on screen stays
            bool hidden = _layout.IsHidden(Piece);
            HideButton.Content = hidden ? "Show" : "Hide";
            HideButton.ToolTip = hidden ? "Put it back on the screen" : "Take it off the screen. It keeps its place, and the menu can show it again";

            var opacity = _layout.OwnOpacityOf(Piece);
            if (_options != null) BackgroundLine.Show(opacity ?? _options.Opacity, opacity != null, several);
            var format = _layout.FormatOf(Piece);
            var tiles = _layout.Tiles.Where(t => t.Piece == Piece).Select(t => t.Opacity).ToList();
            var same = tiles.Distinct().Count() == 1 ? tiles[0] : null;
            if (_options != null) TileLine.Show(same ?? _options.BoxOpacity, tiles.Any(o => o != null), several);
            TileLine.Visibility = When(format.ShowAs == ShowAs.Tiles && !IsNew);
            for (int i = 0; i < Looks.Length; i++) Mark(_showAs[i], format.ShowAs == Looks[i].What);
            for (int i = 0; i < Shapes.Length; i++) Mark(_arrange[i], format.Shape == Shapes[i].Shape && !IsByHand);
            _arrange[^1].Visibility = When(format.ShowAs == ShowAs.Tiles);      // a bar and text cannot be placed freely
            _arrangeLine.Visibility = When(format.ShowAs != ShowAs.Bar);
            _compactName.Text = format.ShowAs == ShowAs.Text ? "Use compact lines" : "Use compact tiles";
            AutomationProperties.SetName(CompactBox, _compactName.Text);
            CompactBox.IsChecked = !format.Roomy;
            bool ownRoomy = _layout.OwnRoomyOf(Piece) != null;
            CompactNote.Show(ownRoomy);
            CompactReset.IsEnabled = ownRoomy;
            CompactReset.Visibility = CompactNote.Visibility = When(several);
            _compactLine.Visibility = When(format.ShowAs != ShowAs.Bar && !format.IsFree);      // neither has a height to choose
            _byHandLine.Visibility = When(format.ShowAs != ShowAs.Tiles && _layout.IsArranged(Piece));
            var folded = new[] { format.ShowAs == ShowAs.Tiles ? "Tile opacity" : null, _compactLine.Visibility == Visibility.Visible ? _compactName.Text : null, "position" }.Where(t => t != null);
            string note = string.Join(", ", folded).ToLowerInvariant();
            _moreNote.Text = char.ToUpperInvariant(note[0]) + note[1..];
            _moreMark.IsOpen = _open.Contains(MoreKey);
            AutomationProperties.SetName(MoreButton, _moreMark.IsOpen ? "More, open" : "More, closed");
            Motion.Fold(_more, _moreMark.IsOpen);
            if (IsEmbedded) ShowLesson();
            // only Freeform says more than the choice does: its tiles can also be resized
            _arrangeNote.Text = format.ShowAs != ShowAs.Text && format.IsFree ? "Drag a tile, or its side or corner" : "";
            _arrangeNote.Visibility = When(_arrangeNote.Text.Length > 0 && _lesson.Visibility != Visibility.Visible);
            _groupsCard.Visibility = When(format.ShowAs == ShowAs.Bar && !IsNew && !page);
            if (ShowsGroups) Groups.Refresh();

            _readingsNote.Text = IsNew ? "Switch on what you want in it" : $"{_held.Count} in this overlay";
            _readingsMark.IsOpen = _open.Contains(ReadingsKey);
            _readingsMark.Visibility = When(!page);
            _readingsName.Text = page ? "\u2039  Back" : "Readings";
            AutomationProperties.SetName(ReadingsButton, page ? "Back from Readings" : ShowsReadings ? "Readings, open" : "Readings, closed");
            Motion.Fold(List, ShowsReadings);
            if (ShowsReadings) List.Refresh(Piece);
            SyncUndo();
        }
    }
}
