using System;
using System.Collections.Generic;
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
        public static readonly DependencyProperty IsGridProperty = DependencyProperty.Register(nameof(IsGrid), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));
        public static readonly DependencyProperty IsEditedProperty = DependencyProperty.Register(nameof(IsEdited), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

        public static readonly DependencyProperty TakesTilesProperty = DependencyProperty.Register(nameof(TakesTiles), typeof(bool), typeof(MainWindow), new PropertyMetadata(false));

        /// <summary>Its tiles can be dragged and have their buttons.</summary>
        public bool TakesTiles { get => (bool)GetValue(TakesTilesProperty); private set => SetValue(TakesTilesProperty, value); }

        /// <summary>Its tiles are placed freely.</summary>
        public bool IsFree { get => (bool)GetValue(IsFreeProperty); private set => SetValue(IsFreeProperty, value); }

        /// <summary>Its tiles stand in a grid, where a corner steps through their sizes.</summary>
        public bool IsGrid { get => (bool)GetValue(IsGridProperty); private set => SetValue(IsGridProperty, value); }

        /// <summary>Its menu is open; outlined.</summary>
        public bool IsEdited { get => (bool)GetValue(IsEditedProperty); private set => SetValue(IsEditedProperty, value); }

        internal PieceFormat Format => Custom.FormatOf(Piece);
        internal bool ShowsTiles => Format.ShowAs == ShowAs.Tiles;

        /// <summary>Shows the tiles, the bar or the text, as the layout has it for this piece.</summary>
        internal void ShowFormat()
        {
            var format = Format;
            IsFree = format.IsFree;
            IsGrid = !format.IsFree && format.ShowAs == ShowAs.Tiles && Custom.IsGrid(Piece);
            IsEdited = Custom.MarkedPiece == Piece;
            TakesTiles = ((OverlayViewModel)DataContext).Edits(Piece);
            static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            CustomItems.Visibility = When(format.ShowAs == ShowAs.Tiles);
            CustomBar.Visibility = When(format.ShowAs == ShowAs.Bar);
            CustomText.Visibility = When(format.ShowAs == ShowAs.Text);
            AddReading.Visibility = When(Custom.Tiles.Count == 0);
            GiveRoom();
            Tighten();
        }

        /// <summary>The strip around a closed overlay of tiles that nothing is painted on. It may hang off the screen, so that what is seen sits flush.</summary>
        private Thickness Unseen
        {
            get
            {
                if (!ShowsTiles || !_headerHidden && !_inPieces) return default;      // a title bar in the window is painted up to the edge
                if (IsFree) return _inPieces ? new Thickness(4 * Scale) : default;
                return new Thickness(5 * Scale, 6 * Scale, 5 * Scale, 0);
            }
        }

        /// <summary>A saved corner may be in the unpainted strip, past the screen it belongs to: a screen is told by a point this far in.</summary>
        private const double InFromTheEdge = 12;

        /// <summary>The screens as this window may stand on them: the unpainted strip may be beyond their edges.</summary>
        internal IReadOnlyList<Rect> ScreenAreas()
        {
            var by = Unseen;
            return WorkAreasDip().Select(a => new Rect(a.X - by.Left, a.Y - by.Top, a.Width + by.Left + by.Right, a.Height + by.Top + by.Bottom)).ToList();
        }

        /// <summary>What is painted of a box of this window: all of it while the menu is open.</summary>
        internal Rect Painted(Rect box) => _room > 0 ? box : WhenClosed(box);

        /// <summary>What is painted of it once the menu is closed.</summary>
        internal Rect WhenClosed(Rect box)
        {
            var by = Unseen;
            return new Rect(box.X + by.Left, box.Y + by.Top, Math.Max(0, box.Width - by.Left - by.Right), Math.Max(0, box.Height - by.Top - by.Bottom));
        }

        /// <summary>A closed overlay's dark panel stands as close around the tiles at the sides and on top as it does below them: it is drawn smaller, and nothing in it moves. Freeform does the same in its outline.</summary>
        private void Tighten()
        {
            double by = !TakesTiles && ShowsTiles && !IsFree ? Scale : 0;
            var margin = new Thickness(5 * by, 6 * by, 5 * by, 0);
            if (Panel.Margin == margin) return;
            Panel.Margin = margin;
            ((FrameworkElement)Panel.Child).Margin = new Thickness(-margin.Left, -margin.Top, -margin.Right, 0);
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

        /// <summary>Del was pressed on one of the overlay's windows; set on the first one.</summary>
        public Action? DeletePressed { get; set; }

        protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == System.Windows.Input.Key.Delete && e.OriginalSource is not System.Windows.Controls.TextBox) (_first ?? this).DeletePressed?.Invoke();
        }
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

        /// <summary>The design size of one overlay, its top row included; in Freeform also the part of the free area it covers.</summary>
        internal static (Size Size, Rect Canvas) DesignOf(CustomLayoutViewModel custom, int piece)
        {
            var format = custom.FormatOf(piece);
            var size = custom.PieceSize(piece);
            var canvas = new Rect(FreeLayout.Empty);
            if (format.ShowAs != ShowAs.Tiles) size = custom.StripSize!(piece);
            else if (format.IsFree)
            {
                if (size.Width > 0) canvas = custom.AreaOfPiece(piece);
                size = FreeLayout.Framed(canvas.Size);
            }
            else size = size.Width <= 0 ? new Size(ShapeLayout.DesignWidthUnits / 4, ShapeLayout.RoomyRow + ShapeLayout.HeaderAndPadding)
                : format.Shape == LayoutShape.Grid ? ShapeLayout.GridSize(custom.ColumnsOf(piece), custom.RowsOf(piece), format.Roomy) : new Size(size.Width, size.Height + ShapeLayout.HeaderAndPadding);
            return (size, canvas);
        }

        internal void ShowPiece(double scale)
        {
            var place = Custom.PlaceOf(Piece);      // before the top row goes, which it counts
            if (!_inPieces)
            {
                _inPieces = true;
                _beforeFit = null;
                _shownPlace = null;
                MinWidth = 40;                        // one small tile
                CustomItems.ItemsSource = _own;
            }
            TakeOwnTiles();
            ShowFormat();
            ShowHug(IsFree);
            if (_dragEdge != ResizeEdge.None || _tileDrag != null || _atRest != null) return;   // where it ends is only settled when it is let go
            var (size, canvas) = DesignOf(Custom, Piece);
            ShowStrip(Piece);
            if (ShowsTiles && IsFree) Canvas = canvas;
            (_designWidth, _designHeight) = (size.Width, size.Height);
            _fullDesign = new Size(_designWidth, _designHeight);
            Columns = Custom.ColumnsOf(Piece);

            bool moved = _shownPlace is not { } last || (last.Left, last.Top, last.Scale, last.StretchX, last.StretchY) != (place.Left, place.Top, place.Scale, place.StretchX, place.StretchY);      // also when a change of size is undone
            _shownPlace = place;
            var areas = ScreenAreas();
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
                else if (!_inPieces) { MoveTo(WithRoomFor(at)); EnforceOnScreen(); }      // a monitor may have gone meanwhile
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

        /// <summary>How much further the panel of Freeform, of a Grid, of a bar and of a text line reaches past what it shows while its menu is open, on every side: there it is the panel's to take hold of, and closer by the tile's.</summary>
        internal const double EditRoom = 12;

        private double _room;      // of that, what it has now

        /// <summary>The window as it is without that room, which is what the layout keeps.</summary>
        private Rect WithoutRoom => new Rect(Left + _room, Top + _room, Math.Max(0, Width - 2 * _room), Math.Max(0, Height - 2 * _room));
        private Rect WithRoomFor(Rect place) => Rect.Inflate(place, _room, _room);

        /// <summary>The window grows or shrinks around the tiles, which stay where they are; at the edge of the screen the room is past it.</summary>
        private void GiveRoom()
        {
            double wanted = TakesTiles && (!ShowsTiles || IsGrid || _inPieces && IsFree) ? EditRoom : 0;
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
            var boxes = Custom.TilesOf(Piece).Select(BoxOf).DefaultIfEmpty(Canvas).Select(b => Rect.Offset(ToScreen(b), -Left, -Top)).ToList();
            string now = string.Join(";", boxes.Select(b => $"{b.X:0.#},{b.Y:0.#},{b.Right:0.#},{b.Bottom:0.#}")) + Scale + "," + _room;
            if (now == _hugged) return;
            _hugged = now;
            double pad = PanelPad;
            Hug.Data = PieceOutline.Build(boxes, pad - 0.5 - (_room > 0 ? 0 : 4 * Scale), 10);      // the line runs inside the window; closed, it stands closer
            PlaceCorners(_room > 0 ? PieceOutline.Corners(boxes, pad, 24, FreeLayout.Pad) : PieceOutline.Corners(boxes, pad, 14));
        }

        private IReadOnlyDictionary<string, Rect>? _madeWay;      // the places the tiles have while one is held over them
        private (Rect Window, Rect Canvas)? _atRest;             // and what the window goes back to

        private Rect BoxOf(CustomItemViewModel tile) => _madeWay != null && _madeWay.TryGetValue(tile.Id, out var place) ? place : tile.Box;

        /// <summary>Shows the tiles at other places while one is held over them, and with null where they are. The layout itself stays as it is, and so does every tile on the screen that has no other place.</summary>
        internal void ShowMadeWay(IReadOnlyDictionary<string, Rect>? places)
        {
            if (places == null ? _atRest == null : !_inPieces || !IsFree || _own.Count == 0 || _madeWay != null && places.All(p => _madeWay.TryGetValue(p.Key, out var now) && now == p.Value)) return;
            var rest = _atRest ??= (new Rect(Left, Top, Width, Height), Canvas);
            double scale = Scale;
            _madeWay = places;
            foreach (var tile in _own)
                if (CustomItems.ItemContainerGenerator.ContainerFromItem(tile) is { } shown)
                    if (places == null) shown.ClearValue(FreePanel.BoxProperty); else FreePanel.SetBox(shown, BoxOf(tile));
            var area = places == null ? rest.Canvas : _own.Select(BoxOf).Aggregate(Rect.Union);
            var size = FreeLayout.Framed(area.Size);
            (_designWidth, _designHeight) = (size.Width, size.Height);
            Canvas = area;
            var inside = new Size(size.Width * scale + 2 * _room, (size.Height - ShapeLayout.HiddenHeaderSaves) * scale + 2 * _room);
            var to = places == null ? rest.Window : new Rect(rest.Window.TopLeft + new Vector((area.X - rest.Canvas.X) * FreeLayout.DrawnX * scale, (area.Y - rest.Canvas.Y) * scale), inside);
            _enforcing = true;      // it may stick out of the screen until the tile is let go
            try { (Left, Top, Width, Height) = (to.X, to.Y, to.Width, to.Height); }
            finally { _enforcing = false; }
            Scale = scale;
            if (places == null) _atRest = null;
            DrawHug();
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
        internal Size? ShownArea => ActualWidth > 0 && ShowsTiles && !Format.IsFree ? FreeLayout.FromWhole(new Size(Width, Height), Scale, HeaderHeight(Scale) / Scale) : null;

        /// <summary>The whole layout goes into this window again, at the size and the place of the piece that is left.</summary>
        private void ShowWholeAgain()
        {
            Pieces.Leave();
            ShowHug(false);
            ShowStrip(null);
            var place = Custom.PlaceOf(0);
            double scale = place.Scale > 0 ? place.Scale : Scale;
            _inPieces = false;
            CustomItems.SetBinding(ItemsControl.ItemsSourceProperty, new Binding("Custom.Tiles"));
            _own.Clear();
            ShowWhole();
            _designWidth = Custom.DesignWidth; _designHeight = Custom.DesignHeight; _fullDesign = Custom.FullDesignSize;
            var area = PlacementMath.PickArea(new Rect(place.Left + InFromTheEdge, place.Top + InFromTheEdge, 1, 1), ScreenAreas());
            if (Custom.FitsScreen && area.Width / _designWidth < scale) { _beforeFit = scale; scale = _fitted = area.Width / _designWidth; }
            PutAt(new Rect(new Point(place.Left, place.Top), new Size(scale * _designWidth, ShapeLayout.WholeHeight(scale, _designHeight))), scale);
            MinWidth = WholeMinWidth;
            EnforceOnScreen();
        }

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
                double saves = ShapeLayout.RowSaves(scale);
                bool onBottom = Math.Abs(shown.Bottom - PlacementMath.PickArea(shown, ScreenAreas()).Bottom) < 2;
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
        public void EndMove() { if (PutDown()) Pieces.AskForColumn(this, Pointer()); }

        private bool _stood;      // at the left or right side when the drag began, or after the last one

        /// <summary>The same without the question. Returns whether to ask it: tiles beside each other came to the left or right side of the screen, and stay so until the user says yes.</summary>
        private bool PutDown()
        {
            var at = ShownBounds;
            var areas = ScreenAreas();
            (Rect, bool) SideOf(Rect r) { var area = PlacementMath.PickArea(r, areas); return (area, r.Left - area.Left < area.Right - r.Right); }
            bool stands = PlacementMath.IsAtSide(at, SideOf(at).Item1);
            if (!Custom.ShowsPieces)
            {
                bool along = _stood && stands;
                _stood = stands;
                return SideMoved(stands, along);
            }
            var was = Custom.PlaceOf(Piece);
            if (Custom.HasPlace(Piece) && Math.Abs(at.Left - was.Left) < 1 && Math.Abs(at.Top - was.Top) < 1) return false;      // only clicked
            Pieces.FirstMoved ??= this;
            var place = (was with { Left = at.Left, Top = at.Top, StaysGrid = false }).At(at, SideOf(at).Item1);
            bool same = was.Stands && place.Stands && SideOf(at) == SideOf(new Rect(was.Left, was.Top, at.Width, at.Height));      // moved along the side
            if (!Custom.StacksByPlace(Piece))
            {
                SetPlace(place);
                return SideMoved(place.Stands, same);
            }
            bool turns = place.Stands && !same && Custom.AsksForColumn(Piece);
            bool asks = turns && Custom.AtSide == SideColumn.Ask;
            SetPlace(place with { StaysGrid = asks || turns && Custom.AtSide == SideColumn.Stay || same && was.StaysGrid });
            return asks;
        }

        /// <summary>A Row, a Freeform or a Grid on its own changes its arrangement at a side, and back away from it.</summary>
        private bool SideMoved(bool stands, bool along)
        {
            if (!stands) { Custom.SwitchBack(Piece); return false; }
            if (along || !Custom.AsksForColumn(Piece)) return false;
            if (Custom.AtSide == SideColumn.Column) Pieces.MakeColumn(this);
            return Custom.AtSide == SideColumn.Ask;
        }

        internal Rect Bounds => new Rect(Left, Top, ActualWidth, ActualHeight);

        /// <summary>What a menu beside this overlay stays clear of: its title bar, and a Grid whose first row is not full yet gets wider with each reading switched on there, and the switch must stay under the pointer.</summary>
        internal Rect PlaceForMenu => Rect.Union(PlaceWhenFull, HeaderWindow.PlaceFor(this));

        private Rect PlaceWhenFull
        {
            get
            {
                var tiles = Custom.TilesOf(Piece);
                int columns = Custom.ColumnsOf(Piece);
                if (!ShowsTiles || IsFree || !Custom.IsGrid(Piece) || columns >= SpanLayout.Columns || tiles.Any(t => t.Cell != null)) return Bounds;
                return PlacementMath.Resized(Bounds, new Size(Bounds.Width * SpanLayout.Columns / columns, Bounds.Height), PlacementMath.PickArea(Bounds, ScreenAreas()));
            }
        }

        private SpanPanel? GridPanel => _own.Count == 0 && _inPieces ? null
            : CustomItems.ItemContainerGenerator.ContainerFromIndex(0) is { } first ? VisualTreeHelper.GetParent(first) as SpanPanel : null;

        private Rect GridOnScreen(SpanPanel panel) =>
            Rect.Offset(panel.TransformToVisual((Visual)Content).TransformBounds(new Rect(panel.RenderSize)), Left, Top);

        /// <summary>A place on the screen in the columns and rows of the Grid here; null when there is none.</summary>
        internal Point? CellAt(Point at)
        {
            if (GridPanel is not { Rows: > 0 } panel || GridOnScreen(panel) is not { Width: > 0, Height: > 0 } area) return null;
            return new Point((at.X - area.X) / area.Width * panel.Columns, (at.Y - area.Y) / area.Height * panel.Rows);
        }

        /// <summary>Where a cell is on the screen, which can be below or beside the window: that grows when the tile is let go.</summary>
        internal Rect CellOnScreen(GridCell cell, int span)
        {
            if (GridPanel is not { Rows: > 0 } panel) return Bounds;
            var area = GridOnScreen(panel);
            double w = area.Width / panel.Columns, h = area.Height / panel.Rows;
            return new Rect(area.X + cell.Column * w, area.Y + cell.Row * h, span * w, h);
        }

        internal Rect VisiblePanel => WithoutRoom;
        internal Brush PanelFill => PanelBrush;

        /// <summary>The panel as it would be with the tiles of the Grid at these places, on the screen.</summary>
        internal Rect PanelOnScreen(IReadOnlyList<(int Row, int Column, int Span)> places)
        {
            var now = WithoutRoom;
            if (GridPanel is not { Rows: > 0 } panel || places.Count == 0) return now;
            var tile = CellOnScreen(default, 1);
            var (closed, from) = SpanLayout.CloseUp(places);
            return new Rect(now.X + from.Column * tile.Width, now.Y + from.Row * tile.Height,
                Math.Max(1, now.Width + (SpanLayout.Width(closed) - panel.Columns) * tile.Width), Math.Max(1, now.Height + (closed.Max(t => t.Row) + 1 - panel.Rows) * tile.Height));
        }

        /// <summary>Whether the Grid has room on its screen with its tiles at these places. One that is larger than the screen already gets no larger.</summary>
        internal bool HasRoomFor(IReadOnlyList<(int Row, int Column, int Span)> places)
        {
            Rect now = WithoutRoom, to = PanelOnScreen(places), area = PlacementMath.PickArea(now, ScreenAreas());
            static bool Fits(double from, double until, double least, double most, double now, double wide) => from >= least - 1.5 && until <= most + 1.5 || now > most - least - 1.5 && wide <= now + 1.5;
            return Fits(to.Left, to.Right, area.Left, area.Right, now.Width, to.Width) && Fits(to.Top, to.Bottom, area.Top, area.Bottom, now.Height, to.Height);
        }

        /// <summary>A Grid as it was before a tile was let go, for <see cref="HoldTiles"/>.</summary>
        internal readonly record struct GridBefore(Rect Shown, Size Usual, Size Cell, int Columns, int Rows, bool CountsRow);

        internal GridBefore? BeforeDrop() => ShowsTiles && !IsFree && GridPanel is { Rows: > 0 } panel
            ? new GridBefore(ShownBounds, UsualSize, CellOnScreen(default, 1).Size, panel.Columns, panel.Rows, !_inPieces) : null;

        /// <summary>The window with its top row, as large as its tiles ask for and not stretched.</summary>
        private Size UsualSize => new Size(_designWidth * Scale, _inPieces ? (_designHeight - ShapeLayout.HiddenHeaderSaves) * Scale : ShapeLayout.WholeHeight(Scale, _designHeight));

        /// <summary>After a tile was let go: the window goes around its tiles, which stay where they are on the screen. One at a side of the screen stays there.</summary>
        /// <param name="from">The row and column of before that come first now.</param>
        internal void HoldTiles(GridCell from, GridBefore was)
        {
            double scale = Scale;
            if (was.CountsRow == _inPieces)      // the size of the only overlay counts a row above it, that of one of several does not
            {
                double row = ShapeLayout.RowSaves(scale) * (_inPieces ? 1 : -1);
                was = was with { Shown = new Rect(was.Shown.X, was.Shown.Y, was.Shown.Width, Math.Max(1, was.Shown.Height - row)), Usual = new Size(was.Usual.Width, was.Usual.Height - row) };
            }
            var usual = UsualSize;
            // stretched by the user, new columns and rows are as large as those there were
            static double Size(double shown, double usualThen, double usualNow, double more) => Math.Abs(shown / usualThen - 1) < 0.02 ? usualNow : Math.Max(1, shown + more);
            var size = new Size(Size(was.Shown.Width, was.Usual.Width, usual.Width, (Custom.ColumnsOf(Piece) - was.Columns) * was.Cell.Width),
                Size(was.Shown.Height, was.Usual.Height, usual.Height, (Custom.RowsOf(Piece) - was.Rows) * was.Cell.Height));
            var areas = ScreenAreas();
            var area = PlacementMath.PickArea(was.Shown, areas);
            bool At(double a, double b) => Math.Abs(a - b) < 2;
            var side = PlacementMath.Resized(was.Shown, size, area);
            double x = At(was.Shown.Left, area.Left) || At(was.Shown.Right, area.Right) ? side.X : was.Shown.X + from.Column * was.Cell.Width;
            double y = At(was.Shown.Top, area.Top) || At(was.Shown.Bottom, area.Bottom) ? side.Y : was.Shown.Y + from.Row * was.Cell.Height;
            var to = PlacementMath.Clamp(new Rect(new Point(x, y), size), areas, MinWidth, MinHeight);
            PutAt(to, scale);
            if (_inPieces) SetPlace(Custom.PlaceOf(Piece) with { Left = to.Left, Top = to.Top, Scale = scale, StretchX = size.Width / usual.Width, StretchY = size.Height / usual.Height });
            else KeepHome();
        }

        /// <summary>Shows the tiles of the Grid in other cells while one is held over them, as far as those are in the window, and with null where they are.</summary>
        internal void ShowCells(IReadOnlyDictionary<string, GridCell>? cells)
        {
            if (GridPanel is not { } panel) return;
            var shown = (_inPieces ? _own : Custom.Tiles).Select((t, i) => (Tile: t, Box: CustomItems.ItemContainerGenerator.ContainerFromIndex(i))).Where(t => t.Box != null).ToList();
            if (cells != null && shown.Any(t => !cells.TryGetValue(t.Tile.Id, out var c) || c.Row < 0 || c.Row >= panel.Rows || c.Column < 0 || c.Column + t.Tile.Span > panel.Columns)) cells = null;
            if (cells != null) panel.LeastRows = panel.Rows; else panel.ClearValue(SpanPanel.LeastRowsProperty);
            foreach (var (tile, box) in shown)
                if (cells != null) SpanPanel.SetCell(box, cells[tile.Id]); else box.ClearValue(SpanPanel.CellProperty);
        }

        /// <summary>A tile is let go in this window, at a place among the other tiles here.</summary>
        internal void TakeIn(string id, int at)
        {
            if (_inPieces) { Custom.Join(id, Piece, at); return; }
            Custom.Move(Custom.Tiles.ToList().FindIndex(t => t.Id == id), at);
        }
    }
}
