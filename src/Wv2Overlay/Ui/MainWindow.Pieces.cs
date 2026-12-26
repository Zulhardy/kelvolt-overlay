using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    internal static class PieceSides
    {
        /// <summary>The same place, with the side of the screen it is at.</summary>
        public static LayoutPiece At(this LayoutPiece place, Rect shown, Rect area) =>
            place with { Stands = PlacementMath.IsAtSide(shown, area), Lies = PlacementMath.IsAtTopOrBottom(shown, area) };
    }

    /// <summary>One piece of a layout in a window. The first window also shows a whole layout, as long as that is in one piece.</summary>
    public partial class MainWindow
    {
        public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(int), typeof(MainWindow), new PropertyMetadata(ComponentCatalog.Columns));
        public static readonly DependencyProperty CanvasProperty = DependencyProperty.Register(nameof(Canvas), typeof(Rect), typeof(MainWindow), new PropertyMetadata(new Rect(0, 0, 520, 102)));

        public static readonly DependencyProperty IsFreeProperty = DependencyProperty.Register(nameof(IsFree), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));
        public static readonly DependencyProperty IsEditedProperty = DependencyProperty.Register(nameof(IsEdited), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

        public static readonly DependencyProperty TakesTilesProperty = DependencyProperty.Register(nameof(TakesTiles), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

        /// <summary>Its tiles can be dragged and have their buttons.</summary>
        public bool TakesTiles { get => (bool)GetValue(TakesTilesProperty); private set => SetValue(TakesTilesProperty, value); }

        /// <summary>Its tiles are placed freely.</summary>
        public bool IsFree { get => (bool)GetValue(IsFreeProperty); private set => SetValue(IsFreeProperty, value); }

        /// <summary>Its menu is open; outlined.</summary>
        public bool IsEdited { get => (bool)GetValue(IsEditedProperty); private set => SetValue(IsEditedProperty, value); }

        internal PieceFormat Format => Custom.FormatOf(Piece);
        internal bool ShowsTiles => Format.ShowAs == ShowAs.Tiles;

        /// <summary>Shows the tiles, the bar or the text, as the layout has it for this piece.</summary>
        internal void ShowFormat()
        {
            var format = Format;
            IsFree = format.IsFree;
            IsEdited = Custom.MarkedPiece == Piece;
            TakesTiles = ((OverlayViewModel)DataContext).Edits(Piece);
            static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            CustomItems.Visibility = When(format.ShowAs == ShowAs.Tiles);
            CustomBar.Visibility = When(format.ShowAs == ShowAs.Bar);
            CustomText.Visibility = When(format.ShowAs == ShowAs.Text);
            AddReading.Visibility = When(Custom.Tiles.Count == 0);
            GiveRoom();
        }

        /// <summary>The user hid this piece and nothing brings it up now. The first window stays there with nothing in it, as the others follow it.</summary>
        public bool IsAway { get; private set; }

        /// <summary>Hidden, but there to be seen faintly while the layout is edited.</summary>
        public bool IsFaint { get; private set; }

        /// <summary>It can be seen: the overlay is up, and this piece is not hidden.</summary>
        public bool IsShown => IsVisible && !IsAway;

        internal void Stand(bool away, bool faint)
        {
            (IsAway, IsFaint) = (away, faint);
            Whole.Visibility = away ? Visibility.Hidden : Visibility.Visible;
            Panel.Opacity = faint ? 0.4 : 1;
            HiddenMark.Visibility = faint ? Visibility.Visible : Visibility.Collapsed;
            ShowLostDot();
        }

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
            ShowStrip(null);      // a bar the user arranged can have more than one row
        }

        internal void ShowPiece(double scale)
        {
            var place = Custom.PlaceOf(Piece);      // before the top row goes, which it counts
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
            ShowFormat();
            ShowHug(IsFree);
            if (_dragEdge != ResizeEdge.None || _tileDrag != null) return;   // where it ends is only settled when it is let go
            var size = Custom.PieceSize(Piece);
            ShowStrip(Piece);
            if (!ShowsTiles) size = Custom.StripSize!(Piece);
            else if (IsFree)
            {
                Canvas = size.Width > 0 ? Custom.AreaOfPiece(Piece) : new Rect(FreeLayout.Empty);
                size = FreeLayout.Framed(Canvas.Size);
            }
            else size = size.Width > 0 ? new Size(size.Width, size.Height + ShapeLayout.HeaderAndPadding) : new Size(ShapeLayout.DesignWidthUnits / 4, ShapeLayout.RoomyRow + ShapeLayout.HeaderAndPadding);
            (_designWidth, _designHeight) = (size.Width, size.Height);
            _fullDesign = new Size(_designWidth, _designHeight);
            Columns = Custom.ColumnsOf(Piece);

            bool moved = _shownPlace is not { } last || (last.Left, last.Top, last.Scale, last.StretchX, last.StretchY) != (place.Left, place.Top, place.Scale, place.StretchX, place.StretchY);      // also when a change of size is undone
            _shownPlace = place;
            var areas = WorkAreasDip();
            if (moved) WaitFor(new Rect(new Point(place.Left, place.Top), SizeAt(scale)), scale);
            if (!ShowsTiles)      // a bar or text is never cut off: it shrinks to its screen
            {
                var area = PlacementMath.PickArea(moved ? new Rect(new Point(place.Left, place.Top), SizeAt(scale)) : ShownBounds, areas);
                scale = Math.Min(scale, Math.Min(area.Width / SizeAt(1).Width, area.Height / SizeAt(1).Height));
            }
            var to = moved ? new Rect(new Point(place.Left, place.Top), SizeAt(scale)) : PlacementMath.Resized(ShownBounds, SizeAt(scale), PlacementMath.PickArea(ShownBounds, areas));
            if (!ShowsTiles) to = PlacementMath.AgainstSide(to, moved ? to : ShownBounds, place, PlacementMath.PickArea(to, areas));
            PutAt(PlacementMath.Clamp(to, areas, MinWidth, MinHeight), scale);
            if (IsFree) DrawHug();
        }

        /// <summary>Where the only overlay is now; how to see whether that changed, and put it back. Null with several, whose places the layout has.</summary>
        internal (Func<bool> Moved, Action Back)? KeepPlace()
        {
            if (Custom.PieceCount > 1) return null;
            var at = WithoutRoom;
            var place = Custom.PlaceOf(0);
            bool inPieces = _inPieces;
            bool Moved()
            {
                if (Custom.PieceCount > 1 || inPieces != _inPieces) return true;
                var now = WithoutRoom;
                return Math.Abs(now.X - at.X) + Math.Abs(now.Y - at.Y) + Math.Abs(now.Width - at.Width) + Math.Abs(now.Height - at.Height) > 1;
            }
            return (Moved, () =>
            {
                StayHere();
                if (inPieces) Custom.SetPlace(0, place);
                else if (!_inPieces) { MoveTo(at); EnforceOnScreen(); }      // a monitor may have gone meanwhile
            });
        }

        /// <summary>Which readings the bar and the text show: those of a piece, or all of them.</summary>
        private void ShowStrip(int? piece)
        {
            CustomBar.Piece = CustomText.Piece = piece;
            CustomBar.SetBinding(HeightProperty, new Binding(nameof(Scale)) { Source = this, Converter = (IValueConverter)FindResource("Px"),
                ConverterParameter = (Format.ShowAs != ShowAs.Bar ? BarLayout.Height : Math.Max(BarLayout.Height, CustomBar.NaturalSize.Height)).ToString(System.Globalization.CultureInfo.InvariantCulture) });
        }

        // ---- The panel of Free, which follows the readings ----------------------------------------------

        private void ShowHug(bool on)
        {
            if (on == (Hug.Visibility == Visibility.Visible)) return;
            Hug.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            Hug.Fill = PanelBrush;
            Panel.Background = on ? null : PanelBrush;
            Panel.BorderThickness = new Thickness(on ? 0 : 1);
            CustomItems.SetBinding(MarginProperty, new Binding(nameof(Scale)) { Source = this, Converter = (IValueConverter)FindResource("Pad"), ConverterParameter = on ? "6,0,6,6" : "6,0" });
            Handles.Visibility = on ? Visibility.Collapsed : Visibility.Visible;      // a side has no room to give in Free
            HugHandles.Visibility = Hug.Visibility;
        }

        /// <summary>How much further the panel of Freeform reaches past its tiles while its menu is open, on every side: there it is the panel's to take hold of, and closer by the tile's.</summary>
        internal const double EditRoom = 12;

        private double _room;      // of that, what it has now

        /// <summary>The window as it is without that room, which is what the layout keeps.</summary>
        private Rect WithoutRoom => new Rect(Left + _room, Top + _room, Math.Max(0, Width - 2 * _room), Math.Max(0, Height - 2 * _room));
        private Rect WithRoomFor(Rect place) => Rect.Inflate(place, _room, _room);

        /// <summary>The window grows or shrinks around the tiles, which stay where they are; at the edge of the screen the room is past it.</summary>
        private void GiveRoom()
        {
            double wanted = _inPieces && IsFree && TakesTiles ? EditRoom : 0;
            if (wanted == _room) return;
            var place = WithoutRoom;
            _room = wanted;
            Panel.Padding = new Thickness(_room);
            Hug.Margin = new Thickness(-_room);      // drawn in the window's own places
            MoveTo(WithRoomFor(place));
            if (IsFree) DrawHug();
        }

        private string _hugged = "";

        private void DrawHug()
        {
            var boxes = Custom.TilesOf(Piece).Select(t => t.Box).DefaultIfEmpty(Canvas).Select(b => Rect.Offset(ToScreen(b), -Left, -Top)).ToList();
            string now = string.Join(";", boxes.Select(b => $"{b.X:0.#},{b.Y:0.#},{b.Right:0.#},{b.Bottom:0.#}")) + Scale;
            if (now == _hugged) return;
            _hugged = now;
            double pad = PanelPad;
            Hug.Data = PieceOutline.Build(boxes, pad - 0.5, 10);      // the line runs inside the window
            PlaceCorners(_room > 0 ? PieceOutline.Corners(boxes, pad, 24, FreeLayout.Pad) : PieceOutline.Corners(boxes, pad, 14));
        }

        /// <summary>From a tile to the edge of the panel of Free, on the screen.</summary>
        internal double PanelPad => FreeLayout.Pad * Scale + _room;

        private readonly System.Collections.Generic.List<PieceOutline.Corner> _corners = new();

        /// <summary>The same handles are used again, so the one in the hand stays while the piece grows.</summary>
        private void PlaceCorners(System.Collections.Generic.IReadOnlyList<PieceOutline.Corner> corners)
        {
            _corners.Clear();
            _corners.AddRange(corners);
            while (HugHandles.Children.Count > corners.Count) HugHandles.Children.RemoveAt(HugHandles.Children.Count - 1);
            while (HugHandles.Children.Count < corners.Count)
            {
                var made = new System.Windows.Shapes.Path { Fill = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };      // see Handles
                made.MouseLeftButtonDown += OnHandleDown;
                HugHandles.Children.Add(made);
            }
            for (int i = 0; i < corners.Count; i++)
            {
                var handle = (System.Windows.Shapes.Path)HugHandles.Children[i];
                var way = corners[i].Out;
                handle.Data = corners[i].Strip;
                handle.Tag = (way.Y < 0 ? "T" : "B") + (way.X < 0 ? "L" : "R");
                handle.Cursor = way.X * way.Y > 0 ? System.Windows.Input.Cursors.SizeNWSE : System.Windows.Input.Cursors.SizeNESW;
            }
        }

        /// <summary>From the corner of the piece that stays to the handle that was pressed; the whole piece for a handle of the window itself.</summary>
        private Size ArmOf(object handle, ResizeEdge edge)
        {
            int at = handle is UIElement element ? HugHandles.Children.IndexOf(element) : -1;
            if (at < 0) return WithoutRoom.Size;
            var corner = _corners[at].At;
            return new Size(Math.Max(1, ((edge & ResizeEdge.Left) != 0 ? Width - corner.X : corner.X) - _room), Math.Max(1, ((edge & ResizeEdge.Top) != 0 ? Height - corner.Y : corner.Y) - _room));
        }

        /// <summary>Where a place among the boxes of this piece is on the screen.</summary>
        internal Rect ToScreen(Rect box) => new Rect(
            Left + _room + (FreeLayout.Pad + (box.X - Canvas.X) * FreeLayout.DrawnX) * Scale, Top + _room + (FreeLayout.Pad + box.Y - Canvas.Y) * Scale, box.Width * FreeLayout.DrawnX * Scale, box.Height * Scale);

        internal Point FromScreen(Point at) => new Point(
            Canvas.X + ((at.X - Left - _room) / Scale - FreeLayout.Pad) / FreeLayout.DrawnX, Canvas.Y + (at.Y - Top - _room) / Scale - FreeLayout.Pad);

        /// <summary>The area its tiles have now, in the units of Free; null when it shows something else.</summary>
        internal Size? ShownArea => ActualWidth > 0 && ShowsTiles && !Format.IsFree ? FreeLayout.FromWhole(new Size(Width, Height), Scale, _headerHidden ? ShapeLayout.HiddenHeaderPad : 34) : null;

        /// <summary>The whole layout goes into this window again, at the size and the place of the piece that is left.</summary>
        private void ShowWholeAgain()
        {
            Pieces.Leave();
            ShowHug(false);
            ShowStrip(null);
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
            bool stretch = stretched && ShowsTiles && !Format.IsFree;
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
            MoveTo(WithRoomFor(shown));
            Scale = scale;
        }

        /// <summary>Tells the layout where the piece is now; the window is there already.</summary>
        /// <param name="byUser">False when it only had to fit there.</param>
        internal void SetPlace(LayoutPiece place, bool byUser = true)
        {
            if (_inPieces) _shownPlace = place;
            Custom.SetPlace(Piece, place, byUser);
        }

        /// <summary>The window was dragged to another place.</summary>
        public void EndMove()
        {
            if (!Custom.ShowsPieces) return;
            var at = ShownBounds;
            SetPlace((Custom.PlaceOf(Piece) with { Left = at.Left, Top = at.Top }).At(at, PlacementMath.PickArea(at, WorkAreasDip())));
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
