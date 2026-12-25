using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One piece of a layout in a window. The first window also shows a whole layout, as long as that is in one piece.</summary>
    public partial class MainWindow
    {
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(int), typeof(MainWindow), new PropertyMetadata(ComponentCatalog.Columns));
        public static readonly DependencyProperty CanvasProperty = DependencyProperty.Register(nameof(Canvas), typeof(Rect), typeof(MainWindow), new PropertyMetadata(new Rect(0, 0, 520, 102)));

        private readonly MainWindow? _first;      // null for the first window itself
        private readonly ObservableCollection<CustomItemViewModel> _own = new();
        private LayoutPiece? _shownPlace;         // where the layout last had this piece
        private bool _inPieces, _draggingBox;

        /// <summary>The window of another piece.</summary>
        internal MainWindow(MainWindow first, int piece) : this((OverlayViewModel)first.DataContext, first, piece) { }

        /// <summary>The number of the piece this window shows.</summary>
        public int Piece { get; }

        public PieceSet Pieces { get; }

        /// <summary>Grid columns its tiles are laid out on.</summary>
        public int Columns { get => (int)GetValue(ColumnsProperty); private set => SetValue(ColumnsProperty, value); }

        /// <summary>The part of the free area this window shows.</summary>
        public Rect Canvas { get => (Rect)GetValue(CanvasProperty); private set => SetValue(CanvasProperty, value); }

        private CustomLayoutViewModel Custom => ((OverlayViewModel)DataContext).Custom;

        private void ShowWhole()
        {
            Columns = Custom.Columns;
            Canvas = new Rect(Custom.CanvasSize);
        }

        internal void ShowPiece(double scale)
        {
            if (!_inPieces)
            {
                _inPieces = true;
                _beforeFit = null;
                _shownPlace = null;
                if (_first == null) ShowRow(false);   // the title bar is a window of its own now
                MinWidth = 40;                        // one small tile
                CustomItems.ItemsSource = _own;
            }
            TakeOwnTiles();
            if (_draggingBox || IsDragging) return;   // where it ends is only settled when it is let go
            var size = Custom.PieceSize(Piece);
            if (size.Width <= 0) size = new Size(ShapeLayout.DesignWidthUnits / 4, ShapeLayout.RoomyRow);
            _designWidth = size.Width;
            _designHeight = size.Height + ShapeLayout.HeaderAndPadding;
            _fullDesign = new Size(_designWidth, _designHeight);
            Columns = Custom.ColumnsOf(Piece);
            if (Custom.IsFree) Canvas = Custom.AreaOfPiece(Piece);

            var place = Custom.PlaceOf(Piece);
            bool moved = _shownPlace is not { } last || last.Left != place.Left || last.Top != place.Top;
            _shownPlace = place;
            var areas = WorkAreasDip();
            var to = moved ? new Rect(new Point(place.Left, place.Top), SizeAt(scale)) : PlacementMath.Resized(ShownBounds, SizeAt(scale), PlacementMath.PickArea(ShownBounds, areas));
            PutAt(PlacementMath.Clamp(to, areas, MinWidth, MinHeight), scale);
        }

        /// <summary>The whole layout goes into this window again, at the size and the place of the piece that is left.</summary>
        private void ShowWholeAgain()
        {
            Pieces.Leave();
            var place = Custom.PlaceOf(0);
            double scale = place.Scale > 0 ? place.Scale : Scale;
            _inPieces = false;
            ShowRow(!_headerWanted);
            if (!_headerHidden) place = place with { Top = place.Top - ShapeLayout.HiddenHeaderSaves * scale };      // the row goes on top, the tiles stay
            CustomItems.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Custom.Tiles"));
            _own.Clear();
            ShowWhole();
            _designWidth = Custom.DesignWidth; _designHeight = Custom.DesignHeight; _fullDesign = Custom.FullDesignSize;
            var area = PlacementMath.PickArea(new Rect(place.Left, place.Top, 1, 1), WorkAreasDip());
            if (Custom.FitsScreen && area.Width / _designWidth < scale) { _beforeFit = scale; scale = _fitted = area.Width / _designWidth; }
            PutAt(new Rect(new Point(place.Left, place.Top), new Size(scale * _designWidth, scale * _designHeight)), scale);
            MinWidth = WholeMinWidth;
            EnforceOnScreen();
        }

        /// <summary>Puts the top row in this window or takes it out; the window's size is for the caller.</summary>
        private void ShowRow(bool on)
        {
            _headerHidden = !on;
            HeaderContent.BeginAnimation(OpacityProperty, null);
            HeaderContent.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            Header.Height = on ? double.NaN : ShapeLayout.HiddenHeaderPad * Scale;
            MinHeight = on ? FullMinHeight : 14;
            ShowLostDot();
        }

        internal void ShowTitleAsWanted() { if (_inPieces) Pieces.ShowTitle(!_headerWanted); }

        private void TakeOwnTiles()
        {
            var tiles = Custom.TilesOf(Piece);
            foreach (var gone in _own.Except(tiles).ToList()) _own.Remove(gone);
            for (int i = 0; i < tiles.Count; i++)
            {
                int at = _own.IndexOf(tiles[i]);
                if (at < 0) _own.Insert(i, tiles[i]); else if (at != i) _own.Move(at, i);
            }
        }

        /// <summary>The size of the piece at a scale; stretched as far as the user made room in it.</summary>
        internal Size SizeAt(double scale, bool stretched = true)
        {
            var place = Custom.PlaceOf(Piece);
            bool stretch = stretched && !Custom.IsFree;
            return new Size(scale * _designWidth * (stretch ? place.StretchX : 1), scale * (_designHeight - ShapeLayout.HiddenHeaderSaves) * (stretch ? place.StretchY : 1));
        }

        /// <summary>Moves the window to where it is with the top row showing, whether or not that shows now.</summary>
        internal void PutAt(Rect shown, double scale)
        {
            if (!_inPieces && _headerHidden)
            {
                double saves = ShapeLayout.HiddenHeaderSaves * scale;
                bool onBottom = Math.Abs(shown.Bottom - PlacementMath.PickArea(shown, WorkAreasDip()).Bottom) < 2;
                shown = new Rect(shown.Left, shown.Top + (onBottom ? saves : 0), shown.Width, Math.Max(1, shown.Height - saves));
            }
            MoveTo(shown);
            Scale = scale;
        }

        /// <summary>Tells the layout where the piece is now; the window is there already.</summary>
        internal void SetPlace(LayoutPiece place)
        {
            if (_inPieces) _shownPlace = place;
            Custom.SetPlace(Piece, place);
        }

        /// <summary>The window was dragged to another place.</summary>
        public void EndMove()
        {
            if (Custom.PieceCount < 2) return;
            var at = ShownBounds;
            SetPlace(Custom.PlaceOf(Piece) with { Left = at.Left, Top = at.Top, Stands = PlacementMath.IsAtSide(at, PlacementMath.PickArea(at, WorkAreasDip())) });
        }

        internal Rect Bounds => new Rect(Left, Top, ActualWidth, ActualHeight);

        /// <summary>A tile is let go in this window, at a place among the other tiles here.</summary>
        internal void TakeIn(string id, int at)
        {
            if (_inPieces) { Custom.Join(id, Piece, at); return; }
            Custom.Move(Custom.Tiles.ToList().FindIndex(t => t.Id == id), at);
        }
    }
}
