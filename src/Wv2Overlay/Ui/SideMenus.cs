using System;
using System.Windows;

namespace Wv2Overlay.Ui
{
    /// <summary>The menu of a tile or an overlay beside the overlay, one at a time. It works on its own, and beside Settings when that is open.</summary>
    public sealed class SideMenus
    {
        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly IOverlayOptions? _options;
        private Rect _part;
        private Point? _chosen;      // where the user put it; the one opened after it goes there too, until Settings closes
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

        /// <summary>Settings, while that is open.</summary>
        public Window? Settings { get; set; }

        /// <summary>Puts one overlay back at its starting place and size.</summary>
        public Action<int>? ResetOverlay { get; set; }

        /// <summary>Asks whether to remove one overlay, and does it.</summary>
        public Action<int>? RemoveOverlay { get; set; }

        /// <summary>Takes a reading off the layout, for a menu that is open without Settings: then there is no other way back.</summary>
        public Action<string>? RemoveReading { get; set; }

        /// <summary>Keeps in mind where the only overlay is; see <see cref="UndoPoint"/>.</summary>
        public Func<(Func<bool> Moved, Action Back)?>? KeepPlace { get; set; }

        /// <summary>The last one closed, and no other came in its place.</summary>
        public event Action? Ended;

        /// <summary>Opens a reading's options beside the overlay, in place of the ones that were open. Both places are in the overlay's own screen units.</summary>
        public void ShowReading(string id, Rect reading, Rect overlay)
        {
            _part = reading;
            if (Reading?.Id == id) { Reading.Activate(); return; }
            var tab = Reading?.Tab ?? TileTab.Look;      // comparing tiles, one stays on the same tab
            Replace(() =>
            {
                _layout.ChosenReading = id;
                var panel = new ReadingPanel(_overlay, id, _options, Remove);
                panel.Show(tab);
                return panel;
            }, overlay);
        }

        private void Remove(string id)
        {
            if (Settings == null && RemoveReading != null) RemoveReading(id); else _layout.SetEnabled(id, false);
        }

        /// <summary>Opens the settings of one overlay beside it.</summary>
        public void ShowOverlay(int piece, Rect overlay)
        {
            _part = overlay;
            if (Overlay?.Piece == piece) { Current!.Activate(); return; }
            Replace(() => new OverlayPanel(_overlay, piece, _options, ResetOverlay, RemoveOverlay), overlay);
        }

        private void Replace(Func<SideMenu> make, Rect overlay)
        {
            _changing = true;
            SideMenu menu;
            try { Current?.Close(); menu = make(); }
            finally { _changing = false; }
            menu.UseUndo(new UndoPoint(_overlay, _options, KeepPlace?.Invoke()));
            if (Settings is { IsVisible: true }) menu.Owner = Settings;
            Current = menu;
            _layout.MarkedPiece = (menu as OverlayPanel)?.Piece;
            string layout = _layout.ActiveIndex + _layout.ActiveName;
            void Switched(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(CustomLayoutViewModel.ActiveIndex) && _layout.ActiveIndex + _layout.ActiveName != layout) menu.Close();      // it is about the other layout
            }
            _layout.PropertyChanged += Switched;
            menu.Closed += (_, __) =>
            {
                _layout.PropertyChanged -= Switched;
                if (Current != menu) return;
                Current = null;
                _layout.ChosenReading = null;
                _layout.MarkedPiece = null;
                if (!_changing) Ended?.Invoke();
            };
            menu.Moved += () => _chosen = new Point(menu.Left, menu.Top);
            menu.Open(overlay, _part, SettingsPlace, _chosen);
        }

        private Rect SettingsPlace => Settings is { } s ? PlaceOf(s) : Rect.Empty;

        /// <summary>The overlay changed size: options it now covers move aside, unless the user chose their place.</summary>
        public void KeepClear(Rect overlay)
        {
            if (_chosen == null && Current is { } menu && PlaceOf(menu).IntersectsWith(overlay)) menu.Place(overlay, _part, SettingsPlace);
        }

        public void Close() => Current?.Close();

        /// <summary>Settings closes, and what is open beside it too.</summary>
        public void LeaveSettings()
        {
            Settings = null;
            _chosen = null;
            Close();
        }

        private static Rect PlaceOf(Window w) => new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight);
    }
}
