using System;
using System.Collections.Generic;
using System.Windows;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The menu of a tile or an overlay, or the Readings menu, beside the overlay, one at a time. It is about one overlay or reading; Settings is about all of them, and the two are never open together.</summary>
    public sealed class SideMenus
    {
        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private Rect _part, _beside;
        private readonly HashSet<string> _foldedOpen = new();      // in the Readings menu, for coming back to it from the menu of a reading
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

        public ReadingsPanel? Readings => Current as ReadingsPanel;

        /// <summary>What the Readings menu changes outside the layout.</summary>
        public Action<HotSpotProvider>? ChooseHotSpot { get; set; }
        public Action? SetUpFps { get; set; }
        public Action? UndoFpsSetup { get; set; }

        /// <summary>Puts one overlay back at its starting place and size.</summary>
        public Action<int>? ResetOverlay { get; set; }

        /// <summary>Asks whether to remove one overlay, and does it.</summary>
        public Action<int>? RemoveOverlay { get; set; }

        /// <summary>Takes a reading off the layout, with a way back: the menu it was done in closes.</summary>
        public Action<string>? RemoveReading { get; set; }

        /// <summary>Keeps in mind where the only overlay is; see <see cref="UndoPoint"/>.</summary>
        public Func<(Func<bool> Moved, Action Back)?>? KeepPlace { get; set; }

        /// <summary>Another one opened, or the last one closed.</summary>
        public event Action? Changed;

        /// <summary>The last one closed, and no other came in its place.</summary>
        public event Action? Ended;

        /// <summary>
        /// Opens a reading's options beside the overlay, in place of the ones that were open. Both places are in the overlay's own screen units. From the open menu of its
        /// overlay it comes in the same place, with a way back, and the tiles there can still be dragged.
        /// </summary>
        public void ShowReading(string id, Rect reading, Rect overlay)
        {
            _part = reading;
            if (Reading?.Id == id) { Reading.Activate(); return; }
            GoTo(_layout.PieceOf(id));
            var tab = Reading?.Tab ?? TileTab.Look;      // comparing tiles, one stays on the same tab
            int? from = _layout.MarkedPiece is { } marked && marked == _layout.PieceOf(id) ? marked : null;
            Replace(() =>
            {
                _layout.MarkedPiece = from;
                _layout.ChosenReading = id;
                var panel = from == null ? new ReadingPanel(_overlay, id, _options, Remove) : new ReadingPanel(_overlay, id, _options, RemoveAndBack, BackToOverlay, "this overlay's menu");
                panel.Show(tab);
                return panel;
            }, overlay, from == null ? null : PlaceOfCurrent);
        }

        private void Remove(string id)
        {
            if (RemoveReading != null) RemoveReading(id); else _layout.SetEnabled(id, false);
        }

        private void RemoveAndBack(string id)
        {
            if (_layout.ReadingsOf(_layout.PieceOf(id)).Count < 2) { Remove(id); return; }      // its overlay goes too, so there is no menu to go back to
            BackToOverlay();
            _layout.SetEnabled(id, false);
        }

        private void BackToOverlay() => OpenOverlay(_layout.MarkedPiece ?? 0, _beside, PlaceOfCurrent);

        /// <summary>Opens the settings of one overlay beside it.</summary>
        public void ShowOverlay(int piece, Rect overlay)
        {
            _part = overlay;
            if (Overlay?.Piece == piece) { Current!.Activate(); return; }
            GoTo(piece);
            OpenOverlay(piece, overlay);
        }

        private void OpenOverlay(int piece, Rect overlay, Point? at = null) => Replace(() =>
        {
            _layout.MarkedPiece = piece;
            return new OverlayPanel(_overlay, piece, _options, ResetOverlay, RemoveOverlay);
        }, overlay, at);

        /// <summary>Opens the Readings menu beside an overlay.</summary>
        /// <param name="setUpFps">To set up FPS: the card with its steps is in sight.</param>
        public void ShowReadings(Rect overlay, bool setUpFps = false)
        {
            _part = overlay;
            bool other = GoTo(_layout.NewPiece);
            if (Readings is { } open)
            {
                if (other) { _beside = overlay; open.Place(overlay, _part); }
                open.Activate();
                if (setUpFps) open.ShowFpsSetup();
                return;
            }
            _foldedOpen.Clear();
            OpenReadings(overlay);
        }

        private void OpenReadings(Rect overlay, Point? at = null) =>
            Replace(() => new ReadingsPanel(_overlay, _foldedOpen, FromReadings, ChooseHotSpot, SetUpFps, UndoFpsSetup), overlay, at);

        /// <summary>The menu is asked for at an overlay. At another one than before, the place the user gave it no longer counts.</summary>
        private bool GoTo(int piece)
        {
            if (piece == _about) return false;
            _about = piece;
            _chosen = null;
            return true;
        }

        /// <summary>The name of a reading was clicked in the Readings menu: its own menu comes in the same place, with a way back.</summary>
        private void FromReadings(string id) => Replace(() =>
        {
            _layout.ChosenReading = id;
            return new ReadingPanel(_overlay, id, _options, gone => { BackToReadings(); _layout.SetEnabled(gone, false); }, BackToReadings);
        }, _beside, PlaceOfCurrent);

        private void BackToReadings() => OpenReadings(_beside, PlaceOfCurrent);

        private Point? PlaceOfCurrent => Current is { } menu ? new Point(menu.Left, menu.Top) : null;

        /// <param name="at">Where it goes when that is not beside the overlay.</param>
        private void Replace(Func<SideMenu> make, Rect overlay, Point? at = null)
        {
            _beside = overlay;
            _changing = true;
            SideMenu menu;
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
            menu.Open(overlay, _part, at ?? _chosen);
            Changed?.Invoke();
        }

        /// <summary>The overlay changed size: options it now covers move aside, unless the user chose their place.</summary>
        public void KeepClear(Rect overlay)
        {
            if (_chosen == null && Current is { } menu && PlaceOf(menu).IntersectsWith(overlay)) menu.Place(overlay, _part);
        }

        public void Close() => Current?.Close();

        private static Rect PlaceOf(Window w) => new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight);
    }
}
