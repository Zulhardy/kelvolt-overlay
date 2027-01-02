using System;
using System.Collections.Generic;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The menu of a tile or an overlay, beside the overlay, one at a time. It is about one overlay or reading; Settings is about all of them, and both can be open.</summary>
    public sealed class SideMenus
    {
        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private Rect _part, _beside;
        private readonly HashSet<string> _foldedOpen = new();      // in the menu of an overlay, for coming back to it from the menu of a reading
        private Point? _chosen;      // where the user put it; the next one for the same overlay goes there too, until none is open
        private int _about;           // the overlay the menu stands beside
        private bool _changing;

        public SideMenus(OverlayViewModel overlay, IOverlayOptions? options)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _options = options;
        }

        public SideMenu? Current { get; private set; }
        public ReadingPanel? Reading => Current as ReadingPanel;
        public OverlayPanel? Overlay => Current as OverlayPanel;

        /// <summary>Asks Windows for the FPS permission.</summary>
        public Action? SetUpFps { get; set; }

        /// <summary>Puts one overlay back at its starting place and size.</summary>
        public Action<int>? ResetOverlay { get; set; }

        /// <summary>Asks whether to remove one overlay, and does it.</summary>
        public Action<int>? RemoveOverlay { get; set; }

        /// <summary>Opens Settings, in place of the menu.</summary>
        public Action? OpenSettings { get; set; }

        /// <summary>Starts another overlay that looks like the one given.</summary>
        public Action<int>? AddOverlay { get; set; }

        /// <summary>Takes a reading off the layout, with a way back: the menu it was done in closes.</summary>
        public Action<string>? RemoveReading { get; set; }

        /// <summary>Keeps in mind where the only overlay is; see <see cref="UndoPoint"/>.</summary>
        public Func<(Func<bool> Moved, Action Back)?>? KeepPlace { get; set; }

        /// <summary>Where Settings is, which a menu does not cover where there is room.</summary>
        internal Func<Rect?>? KeepOff { get; set; }

        /// <summary>Moves Settings out of a menu's way.</summary>
        internal Action<Point>? MoveKeptOff { get; set; }

        /// <summary>Another one opened, or the last one closed.</summary>
        public event Action? Changed;

        /// <summary>The last one closed, and no other came in its place.</summary>
        public event Action? Ended;

        /// <summary>
        /// Opens a reading's options beside the overlay, in place of the ones that were open. Both places are in the overlay's own screen units. From the open menu of an
        /// overlay it comes with a way back to the menu of its own, and the tiles can still be dragged.
        /// </summary>
        public void ShowReading(string id, Rect reading, Rect overlay)
        {
            _part = reading;
            if (Reading?.Id == id) { Reading.Activate(); return; }
            GoTo(_layout.PieceOf(id));
            double down = Reading?.Scroll?.VerticalOffset ?? 0;      // comparing tiles, one stays at the same settings
            int? from = _layout.MarkedPiece != null ? _layout.PieceOf(id) : null;
            OpenReading(id, from, overlay);
            Reading?.Scroll?.ScrollToVerticalOffset(down);
        }

        /// <param name="from">The overlay whose menu it is opened from; null for none.</param>
        private void OpenReading(string id, int? from, Rect overlay) => Replace(() =>
        {
            _layout.MarkedPiece = from;
            _layout.ChosenReading = id;
            return from == null ? new ReadingPanel(_overlay, id, _options, Remove) : new ReadingPanel(_overlay, id, _options, RemoveAndBack, BackToOverlay);
        }, overlay, from == null ? null : PlaceOfCurrent);

        /// <summary>The name of a reading was clicked in the menu of its overlay: its own menu comes in the same place, with a way back.</summary>
        private void FromList(string id) => OpenReading(id, _layout.PieceOf(id), _beside);

        private void Remove(string id)
        {
            if (RemoveReading != null) RemoveReading(id); else _layout.SetEnabled(id, false);
        }

        private void RemoveAndBack(string id)
        {
            if (_layout.ReadingsOf(_layout.PieceOf(id)).Count < 2) { Remove(id); return; }      // its overlay goes too, so there is no menu to go back to
            BackToOverlay();
            Remove(id);      // with the same box as every other way of removing it
        }

        private void BackToOverlay() => OpenOverlay(_layout.MarkedPiece ?? 0, _beside, PlaceOfCurrent);

        /// <summary>Opens the menu of one overlay beside it.</summary>
        /// <param name="readings">With its list of readings open and in sight, and the FPS card when FPS needs setting up.</param>
        public void ShowOverlay(int piece, Rect overlay, bool readings = false)
        {
            _part = overlay;
            if (Overlay?.Piece == piece) Current!.Activate();
            else
            {
                GoTo(piece);
                _foldedOpen.Remove(OverlayPanel.ReadingsKey);      // More and the open category stay as they were
                if (readings) _foldedOpen.Add(OverlayPanel.ReadingsKey);      // before it looks for its place: it is higher then
                OpenOverlay(piece, overlay);
            }
            if (readings) Overlay!.ShowReadings();
        }

        /// <summary>Opens the menu of an overlay that comes with its first reading. Its box stands beside the one it looks like.</summary>
        public void ShowNew(NewOverlay made, Rect like)
        {
            if (Overlay?.IsNew == true) { Current!.Activate(); return; }
            _part = made.Box;
            GoTo(-1);      // no overlay yet
            _foldedOpen.Add(OverlayPanel.ReadingsKey);
            Replace(() =>
            {
                _layout.MarkedPiece = _layout.PieceCount;
                return new OverlayPanel(_overlay, _layout.PieceCount, _options, ResetOverlay, RemoveOverlay, _foldedOpen, FromList, SetUpFps, AddOverlay, made, OpenSettings);
            }, Rect.Union(like, made.Box));
            Overlay?.ShowReadings();
        }

        private void OpenOverlay(int piece, Rect overlay, Point? at = null) => Replace(() =>
        {
            _layout.MarkedPiece = piece;
            return new OverlayPanel(_overlay, piece, _options, ResetOverlay, RemoveOverlay, _foldedOpen, FromList, SetUpFps, AddOverlay, openSettings: OpenSettings);
        }, overlay, at);

        /// <summary>The menu is asked for at an overlay. At another one than before, the place the user gave it no longer counts.</summary>
        private void GoTo(int piece)
        {
            if (piece == _about) return;
            _about = piece;
            _chosen = null;
        }

        private Point? PlaceOfCurrent => Current is { } menu ? new Point(menu.Left, menu.Top) : null;

        /// <param name="at">Where it goes when that is not beside the overlay.</param>
        private void Replace(Func<SideMenu> make, Rect overlay, Point? at = null)
        {
            _beside = overlay;
            _changing = true;
            SideMenu menu;
            bool another = Current != null;
            try { Current?.Close(); menu = make(); }
            finally { _changing = false; }
            menu.UseUndo(new UndoPoint(_overlay, _options, KeepPlace?.Invoke()));
            Current = menu;
            string layout = _layout.ActiveIndex + _layout.ActiveName;
            void Switched(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(CustomLayoutViewModel.ActiveIndex) && _layout.ActiveIndex + _layout.ActiveName != layout) menu.Close();      // it is about the other layout
            }
            void Follow()
            {
                if (menu is ReadingPanel { Id: var id } && _layout.MarkedPiece != null && _layout.PieceOf(id) is >= 0 and var piece) _layout.MarkedPiece = piece;      // it went to another overlay
            }
            _layout.PropertyChanged += Switched;
            _layout.Changed += Follow;
            menu.Closed += (_, __) =>
            {
                _layout.PropertyChanged -= Switched;
                _layout.Changed -= Follow;
                if (Current != menu) return;
                Current = null;
                _layout.ChosenReading = null;
                _layout.MarkedPiece = null;
                if (_changing) return;
                _chosen = null;
                Changed?.Invoke();
                Ended?.Invoke();
            };
            menu.Moved += () => _chosen = new Point(menu.Left, menu.Top);
            menu.KeepOff = KeepOff;
            menu.MoveKeptOff = MoveKeptOff;
            menu.Open(overlay, _part, at ?? _chosen);
            menu.Arrive(!another ? 0 : menu is ReadingPanel ? 1 : -1);
            Changed?.Invoke();
        }

        /// <summary>The overlay changed size: options it now covers move aside, unless the user chose their place.</summary>
        public void KeepClear(Rect overlay)
        {
            if (_chosen == null && Current is { } menu && PlaceOf(menu).IntersectsWith(overlay)) menu.Place(overlay, _part);
        }

        public void Close() => Current?.Close();

        /// <summary>Undo in the menu starts over from how things are now.</summary>
        public void Rebase() => Current?.UseUndo(new UndoPoint(_overlay, _options, KeepPlace?.Invoke()));

        private static Rect PlaceOf(Window w) => new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight);
    }
}
