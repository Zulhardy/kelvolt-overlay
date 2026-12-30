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

        /// <summary>A menu is about to open in the column.</summary>
        internal event Action? ColumnOpening;

        /// <summary>A menu opened in the column, or the one in it closed.</summary>
        internal event Action? ColumnChanged;

        /// <summary>The page with the column was left while a menu was in it: that menu's overlay, and its reading if it was about one.</summary>
        internal event Action<int, string?>? MenuLeft;

        /// <summary>Opens the menu of an overlay in the column; one past the last is a new overlay.</summary>
        internal void ShowMenu(int piece, bool readings)
        {
            OpenSquare(piece);
            if (readings) (Column as OverlayPanel)?.ShowReadings();
        }

        private void LeaveColumn()
        {
            if (Column is not { } menu) return;
            int? piece = _vm.MarkedPiece;
            string? reading = _vm.ChosenReading;
            bool isNew = menu is OverlayPanel { IsNew: true };
            menu.Commit();
            menu.Close();
            if (!isNew && piece is { } on) MenuLeft?.Invoke(on, reading);
        }

        /// <summary>Asks whether to remove one overlay, and does it.</summary>
        public Action<int>? RemoveOverlay { get; set; }

        /// <summary>Takes a reading off, with the same box with Undo as beside the overlay; without it, just takes it off.</summary>
        public Action<string>? RemoveReading { get; set; }

        /// <summary>Where one more overlay of a layout goes, given its size; without it, a step from the one it looks like.</summary>
        public Func<Size, Point>? MiddleSpot { get; set; }

        /// <summary>Asks Windows for the FPS permission.</summary>
        public Action? SetUpFps { get; set; }

        /// <summary>Confirms emptying the board; replaceable for tests.</summary>
        public Func<bool> AskReset { get; set; } = null!;

        /// <summary>Save and show was pressed; the layout is saved by now.</summary>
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

        /// <summary>What Reset takes away: the extra overlays on screen go too.</summary>
        internal string ResetWarning => _vm.PieceCount > 1
            ? "All readings are removed from this overlay, and the extra overlays are removed from the screen."
            : "All readings are removed from this overlay.";

        private void AttachBoard()
        {
            AskReset = () =>
            {
                if (_options?.AskReset == false) return true;      // Undo still brings the board back
                var question = new QuestionWindow("Reset", "Reset this overlay?", ResetWarning, "Reset", no: null, danger: true);
                if (_options != null) question.OfferToRemember(() => _options.AskReset = false);
                return Answer(() => Ask(question)) == true;
            };
            Board.Attach(_vm, _overlay);
            Board.Opened += OpenSquare;
            // the reading's menu in the column is out of its own window, which therefore never hears the key
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key != System.Windows.Input.Key.Delete || e.OriginalSource is System.Windows.Controls.TextBox || Column is not ReadingPanel reading) return;
                e.Handled = true;
                reading.RemoveFromLayout();
            };
            // not the preview: a name box and an open list use Esc themselves, and keep it
            KeyDown += (_, e) =>
            {
                if (e.Key != System.Windows.Input.Key.Escape || Column is not { } menu) return;
                e.Handled = true;
                menu.Close();
            };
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
            BoardTitle.Text = $"On screen in \u201C{_vm.ActiveName}\u201D";
            bool empty = Board.IsEmpty;
            DeployButton.IsEnabled = !empty;
            ResetBoardButton.IsEnabled = !empty;
            var onBoard = Page == SettingsPage.Overlays ? Visibility.Visible : Visibility.Collapsed;
            DeployButton.Visibility = onBoard;
            ResetBoardButton.Visibility = onBoard;
            var elsewhere = Page == SettingsPage.Overlays ? Visibility.Collapsed : Visibility.Visible;
            DoneButton.Visibility = elsewhere;      // Save stays on every page: it keeps without deploying
        }

        private void OpenSquare(int square)
        {
            if (_overlay == null) return;
            CommitNames();
            if (square < (Board.IsEmpty ? 1 : _vm.PieceCount))
            {
                if (Column is OverlayPanel { IsNew: false } open && open.Piece == square) return;
                _columnOpen.Remove(OverlayPanel.ReadingsKey);      // More and the open category stay as they were
                bool empty = Board.IsEmpty;
                if (empty) _columnOpen.Add(OverlayPanel.ReadingsKey);
                ShowOverlayColumn(square, null);
                if (empty) (Column as OverlayPanel)?.ShowReadings();
                return;
            }
            if (Column is OverlayPanel { IsNew: true }) return;
            if (!_vm.CanAddPiece) return;
            int like = _vm.PieceCount - 1;
            var from = _vm.PlaceOf(like) is { } place ? place : new LayoutPiece(OverlaySettings.Default.Left, OverlaySettings.Default.Top);
            var size = MainWindow.DesignOf(_vm, like).Size;
            double scale = from.Scale > 0 ? from.Scale : 1;
            var at = MiddleSpot?.Invoke(new Size(size.Width * scale, size.Height * scale)) ?? new Point(from.Left + 40, from.Top + 40);
            _columnOpen.Add(OverlayPanel.ReadingsKey);
            ShowOverlayColumn(_vm.PieceCount, new NewOverlay(like, new LayoutPiece(at.X, at.Y, Scale: from.Scale), Rect.Empty));
            (Column as OverlayPanel)?.ShowReadings();
        }

        private void ShowOverlayColumn(int piece, NewOverlay? made) => ShowColumn(() =>
        {
            _vm.ChosenReading = null;
            _vm.MarkedPiece = piece;
            return new OverlayPanel(_overlay!, piece, _options, remove: RemoveOverlay ?? _vm.RemovePiece, open: _columnOpen, openReading: ShowReadingColumn, setUpFps: SetUpFps, made: made);
        });

        internal void ShowReadingColumn(string id) => ShowColumn(() =>
        {
            int piece = _vm.PieceOf(id);
            _vm.MarkedPiece = piece;
            _vm.ChosenReading = id;
            return new ReadingPanel(_overlay!, id, _options, gone =>
            {
                bool last = _vm.ReadingsOf(_vm.PieceOf(gone)).Count < 2;      // its overlay goes too, so there is no menu to go back to
                if (last) Column?.Close(); else ShowOverlayColumn(_vm.PieceOf(gone), null);
                if (RemoveReading != null) RemoveReading(gone); else _vm.SetEnabled(gone, false);
            }, () => ShowOverlayColumn(_vm.PieceOf(id), null));
        });

        private void ShowColumn(Func<SideMenu> make)
        {
            _changingColumn = true;
            SideMenu menu;
            try { Column?.Close(); ColumnOpening?.Invoke(); menu = make(); }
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
                if (_changingColumn) return;
                WidenForColumn(false);
                ColumnChanged?.Invoke();
            };
            ColumnHost.Child = menu.Embed();
            WidenForColumn(true);
            ColumnChanged?.Invoke();
        }

        private void OnLayoutLoaded(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CustomLayoutViewModel.AtSide)) MarkAtSide();      // answered by the question beside an overlay
            if (e.PropertyName == nameof(CustomLayoutViewModel.ActiveIndex) && _vm.ActiveIndex + _vm.ActiveName != _columnLayout) Column?.Close();
            if (e.PropertyName == nameof(CustomLayoutViewModel.ActiveIndex)) CloseGames(focus: false);      // the list is about one overlay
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

        /// <summary>+ Create shows what an overlay can start from, and hides it again.</summary>
        private void OnCreate(object sender, RoutedEventArgs e)
        {
            CommitNames();
            ShowPicker(Picker.Visibility != Visibility.Visible);
        }

        internal void ShowPicker(bool on) => Picker.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

        private void CreateEmpty()
        {
            if (!SaveOrDiscard(leaving: false)) return;
            if (_options?.NameScreen == true && CreateWanted != null) CreateWanted();
            else NameInTheList(true);
        }

        /// <summary>A name was typed in the list, or left empty. Without a listener the layout is made straight away.</summary>
        public event Action<string>? CreateNamed;

        /// <summary>The top row of the list turns into the box for the new overlay's name, or back.</summary>
        private void NameInTheList(bool on)
        {
            NewNameLine.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            if (!on) return;
            NewNameBox.Text = "";
            Dispatcher.BeginInvoke(new Action(() => NewNameBox.Focus()), System.Windows.Threading.DispatcherPriority.Input);
        }

        private void OnNewNameKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key is not (System.Windows.Input.Key.Enter or System.Windows.Input.Key.Escape)) return;
            e.Handled = true;
            string name = NewNameBox.Text.Trim() is { Length: > 0 } typed ? typed : _vm.NextName();
            NameInTheList(false);
            if (e.Key == System.Windows.Input.Key.Escape) CreateButton.Focus();
            else if (CreateNamed != null) CreateNamed(name);
            else _vm.New(name);
        }

        /// <summary>A click elsewhere makes nothing: a new overlay takes the one on screen away until it is deployed.</summary>
        private void OnNewNameLeft(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e) => NameInTheList(false);

        private void OnResetBoard(object sender, RoutedEventArgs e)
        {
            CommitNames();
            if (!AskReset()) return;
            Column?.Close();
            for (int piece = _vm.PieceCount - 1; piece > 0; piece--) _vm.RemovePiece(piece);
            foreach (var id in _vm.AllTiles().Select(t => t.Id).ToList()) _vm.SetEnabled(id, false);
            ShowPicker(true);      // the ready-made ones, to start again from; the empty board keeps its name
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
