using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The board on the Overlays page, and the column with the menu of the clicked overlay.</summary>
    public partial class LayoutEditorWindow
    {
        private const double ColumnWindow = 1100;
        private readonly HashSet<string> _columnOpen = new();      // what is folded open in the column, for coming back from a reading
        private bool _changingColumn;
        private string _columnLayout = "";

        /// <summary>The menu shown in the column; null while it is closed.</summary>
        public SideMenu? Column { get; private set; }

        /// <summary>Asks whether to remove one overlay, and does it.</summary>
        public Action<int>? RemoveOverlay { get; set; }

        /// <summary>Where one more overlay of a layout goes, given its size; without it, a step from the one it looks like.</summary>
        public Func<Size, Point>? MiddleSpot { get; set; }

        /// <summary>Asks Windows for the FPS permission.</summary>
        public Action? SetUpFps { get; set; }

        /// <summary>Confirms emptying the board; replaceable for tests.</summary>
        public Func<bool> AskReset { get; set; } = null!;

        /// <summary>Save and deploy was pressed; the layout is saved by now.</summary>
        public event Action? DeployWanted;

        /// <summary>+ Create was pressed, and unsaved changes are dealt with. Without a listener a new layout is made straight away.</summary>
        public event Action? CreateWanted;

        /// <summary>The screens of a first start, or of a new name, over the window; null otherwise.</summary>
        public FirstRunView? FirstRun { get; private set; }

        /// <summary>The first start: closing skips it, and asks only if something was built.</summary>
        public bool Welcoming { get; set; }

        /// <summary>The app is quitting in the first start, which comes again: nothing is asked.</summary>
        public bool Quitting { get; set; }

        internal void ShowFirstRun(FirstRunView view)
        {
            CloseFirstRun();
            Column?.Close();
            FirstRun = view;
            Body.Visibility = Visibility.Hidden;
            Root.Children.Add(view);
        }

        internal void CloseFirstRun()
        {
            if (FirstRun == null) return;
            Root.Children.Remove(FirstRun);
            FirstRun = null;
            Body.Visibility = Visibility.Visible;
        }

        private void AttachBoard()
        {
            AskReset = () =>
            {
                if (_options?.AskReset == false) return true;      // Undo still brings the board back
                var question = new QuestionWindow("Reset", "Everything on this board will be lost. Reset?", "", "Reset", no: null, danger: true);
                if (_options != null) question.OfferToRemember(() => _options.AskReset = false);
                return Answer(() => Ask(question)) == true;
            };
            Board.Attach(_vm, _overlay);
            Board.Opened += OpenSquare;
            _vm.PropertyChanged += OnLayoutLoaded;
            Closed += (_, __) =>
            {
                _vm.PropertyChanged -= OnLayoutLoaded;
                Column?.Close();
                Board.Stop();
            };
        }

        private void SyncBoard()
        {
            Board.Sync();
            bool preset = _vm.Preset != null, empty = Board.IsEmpty;
            ReadyCard.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            DeployButton.IsEnabled = !empty;
            ResetBoardButton.IsEnabled = !empty;
            var onBoard = Page == SettingsPage.Overlays ? Visibility.Visible : Visibility.Collapsed;
            DeployButton.Visibility = onBoard;
            ResetBoardButton.Visibility = preset ? Visibility.Collapsed : onBoard;
            var elsewhere = Page == SettingsPage.Overlays ? Visibility.Collapsed : Visibility.Visible;
            DoneButton.Visibility = SaveButton.Visibility = elsewhere;
        }

        private void OpenSquare(int square)
        {
            if (_overlay == null) return;
            CommitNames();
            if (square < (Board.IsEmpty ? 1 : _vm.PieceCount))
            {
                if (Column is OverlayPanel { IsNew: false } open && open.Piece == square) return;
                _columnOpen.Clear();
                if (Board.IsEmpty) OpenReadingsIn(_columnOpen);
                ShowOverlayColumn(square, null);
                return;
            }
            if (Column is OverlayPanel { IsNew: true }) return;
            if (!_vm.CanAddPiece) return;
            int like = _vm.PieceCount - 1;
            var from = _vm.PlaceOf(like) is { } place ? place : new LayoutPiece(OverlaySettings.Default.Left, OverlaySettings.Default.Top);
            var size = MainWindow.DesignOf(_vm, like).Size;
            double scale = from.Scale > 0 ? from.Scale : 1;
            var at = MiddleSpot?.Invoke(new Size(size.Width * scale, size.Height * scale)) ?? new Point(from.Left + 40, from.Top + 40);
            _columnOpen.Clear();
            OpenReadingsIn(_columnOpen);
            ShowOverlayColumn(_vm.PieceCount, new NewOverlay(like, new LayoutPiece(at.X, at.Y, Scale: from.Scale), Rect.Empty));
        }

        private static void OpenReadingsIn(ISet<string> open)
        {
            open.Add(OverlayPanel.ReadingsKey);
            open.Add(ComponentGroup.Performance.ToString());
        }

        private void ShowOverlayColumn(int piece, NewOverlay? made) => ShowColumn(() =>
        {
            _vm.ChosenReading = null;
            _vm.MarkedPiece = piece;
            return new OverlayPanel(_overlay!, piece, _options, remove: RemoveOverlay ?? _vm.RemovePiece, open: _columnOpen, openReading: ShowReadingColumn, setUpFps: SetUpFps, made: made);
        });

        private void ShowReadingColumn(string id) => ShowColumn(() =>
        {
            int piece = _vm.PieceOf(id);
            _vm.MarkedPiece = piece;
            _vm.ChosenReading = id;
            return new ReadingPanel(_overlay!, id, _options, gone =>
            {
                bool last = _vm.ReadingsOf(_vm.PieceOf(gone)).Count < 2;      // its overlay goes too, so there is no menu to go back to
                if (last) Column?.Close(); else ShowOverlayColumn(_vm.PieceOf(gone), null);
                _vm.SetEnabled(gone, false);
            }, () => ShowOverlayColumn(_vm.PieceOf(id), null));
        });

        private void ShowColumn(Func<SideMenu> make)
        {
            _changingColumn = true;
            SideMenu menu;
            try { Column?.Close(); menu = make(); }
            finally { _changingColumn = false; }
            Column = menu;
            _columnLayout = _vm.ActiveIndex + _vm.ActiveName;
            menu.Closed += (_, __) =>
            {
                if (Column != menu) return;
                Column = null;
                ColumnHost.Child = null;
                _vm.ChosenReading = null;
                _vm.MarkedPiece = null;
                if (!_changingColumn) WidenForColumn(false);
            };
            ColumnHost.Child = menu.Embed();
            WidenForColumn(true);
        }

        private void OnLayoutLoaded(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CustomLayoutViewModel.ActiveIndex) && _vm.ActiveIndex + _vm.ActiveName != _columnLayout) Column?.Close();
        }

        /// <summary>Makes room for the column: the window grows, and on a screen too narrow for both the page list steps aside.</summary>
        private void WidenForColumn(bool open)
        {
            ColumnHost.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            var areas = MainWindow.WorkAreasDip();
            if (areas.Count == 0) return;
            var area = PlacementMath.PickArea(new Rect(Left, Top, Width, Height), areas);
            SideList.Visibility = open && area.Width < ColumnWindow ? Visibility.Collapsed : Visibility.Visible;
            double wide = Math.Min(ColumnWindow, area.Width);
            MinWidth = open ? wide : Math.Min(800, area.Width);
            if (!open) return;
            if (Width < wide) Width = wide;
            if (IsVisible && WindowState == WindowState.Normal && Left + Width > area.Right) Left = Math.Max(area.Left, area.Right - Width);
        }

        private void OnCreate(object sender, RoutedEventArgs e)
        {
            CommitNames();
            if (!SaveOrDiscard(leaving: false)) return;
            if (CreateWanted != null) CreateWanted();
            else _vm.New();
        }

        private void OnResetBoard(object sender, RoutedEventArgs e)
        {
            CommitNames();
            if (!AskReset()) return;
            Column?.Close();
            for (int piece = _vm.PieceCount - 1; piece > 0; piece--) _vm.RemovePiece(piece);
            foreach (var id in _vm.AllTiles().Select(t => t.Id).ToList()) _vm.SetEnabled(id, false);
        }

        private void OnDeploy(object sender, RoutedEventArgs e)
        {
            CommitNames();
            Column?.Close();
            _vm.Save();
            DeployWanted?.Invoke();
            Close();
        }
    }
}
