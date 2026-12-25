using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    public partial class MainWindow : Window
    {
        public const double DesignWidth = 520;
        internal const double MinScale = 0.5;
        private const double WholeMinWidth = 180;

        public static readonly DependencyProperty ScaleProperty =
            DependencyProperty.Register(nameof(Scale), typeof(double), typeof(MainWindow), new PropertyMetadata(1.0));

        private ResizeEdge _dragEdge = ResizeEdge.None;
        private Rect _dragStartRect;
        private Point _dragStartMouse;
        private bool _enforcing;
        private double _designHeight = 150;
        private double _designWidth = DesignWidth;
        private Size _fullDesign;      // the same layout with nothing left out

        public MainWindow(OverlayViewModel viewModel) : this(viewModel, null, 0) { }

        private MainWindow(OverlayViewModel viewModel, MainWindow? first, int piece)
        {
            DataContext = viewModel;
            OnScreen = PlaceOnScreen;
            _first = first;
            Piece = piece;
            Pieces = first?.Pieces ?? new PieceSet(this, viewModel.Custom);
            InitializeComponent();
            Connect(HeaderContent);
            CustomBar.SetUpFpsClicked += () => SetUpFpsRequested?.Invoke();
            SizeChanged += (_, __) => { UpdateScale(); WatchScreens(); EnforceOnScreen(); };
            LocationChanged += (_, __) => { WatchScreens(); EnforceOnScreen(); };
            StateChanged += (_, __) => { if (WindowState != WindowState.Normal) WindowState = WindowState.Normal; };
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            Closed += (_, __) => SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            LocationChanged += (_, __) => (_first ?? this).PlaceChanged?.Invoke();
            SizeChanged += (_, __) => (_first ?? this).PlaceChanged?.Invoke();
            if (first != null)
            {
                _headerHidden = _headerWanted = true;      // the top row is on the first piece
                HeaderContent.Visibility = Visibility.Collapsed;
                MinHeight = 14;
                PanelBrush.Opacity = first.PanelBrush.Opacity;
                MenuRequested += id => first.MenuRequested?.Invoke(id);
                ReadingClicked += id => first.ReadingClicked?.Invoke(id);
                SetUpFpsRequested += () => first.SetUpFpsRequested?.Invoke();
                AddReadingRequested += () => first.AddReadingRequested?.Invoke();
                return;
            }
            viewModel.Custom.OverlayPlace = () => new LayoutPiece(double.IsNaN(Left) ? 0 : Left, (double.IsNaN(Top) ? 0 : Top) + (_headerHidden ? 0 : ShapeLayout.HiddenHeaderSaves * Scale), Scale: Scale);      // a piece starts below the top row, so its tiles stay
            viewModel.Custom.ShownArea = piece => Pieces.Windows is var all && piece < all.Count ? all[piece].ShownArea : null;
            ShowLayout(resize: false);
            viewModel.Custom.Changed += () => { Pieces.ShowOpacity(); ShowLayout(resize: true); };
            viewModel.Custom.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(CustomLayoutViewModel.MarkedPiece) or nameof(CustomLayoutViewModel.ChosenReading)) { foreach (var w in Pieces.Windows) w.ShowFormat(); Pieces.Follow(); } };
            viewModel.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(OverlayViewModel.IsEditing) or nameof(OverlayViewModel.KeepShown)) Pieces.Follow(); };
            viewModel.AlertStateChanged += () => { if (viewModel.Custom.HiddenCount > 0) Pieces.Follow(); };
            viewModel.Custom.Started += (start, piece) => Pieces.Windows[Math.Min(piece, Pieces.Windows.Count - 1)].GoToShapeSpot(start);
            viewModel.Custom.OverlayHome = () => new LayoutPiece(ShownBounds.Left, ShownBounds.Top, Scale: Scale);
            viewModel.Custom.StartPlaced += PlaceStart;
            viewModel.Custom.StartUndone += home => { if (!_inPieces) PutWhole(new Point(home.Left, home.Top), home.Scale); };
            IsVisibleChanged += (_, __) => viewModel.IsOverlayVisible = IsVisible;
            viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(OverlayViewModel.StatusOk)) foreach (var w in Pieces.Windows) w.ShowLostDot(); };
            UpdateScale();
        }

        /// <summary>The saved height, unless it is far taller than the layout needs at that width: then the layout's own height.</summary>
        public static double SensibleHeight(double saved, double width, double designWidth, double designHeight)
        {
            double expected = designHeight * width / designWidth;
            return saved > expected * 1.5 ? expected : saved;
        }

        private double? _beforeFit;     // the scale a bar or a row of text had to give up to fit the screen, while nobody has resized it
        private double _fitted;

        private LayoutPiece? _shownHome;

        private void ShowLayout(bool resize)
        {
            ShowFormat();
            if (Custom.ShowsPieces) { _shownHome = null; Pieces.Show(); return; }
            if (_inPieces) ShowWholeAgain(); else ShowInOne(resize);
            // a layout with a place of its own was picked; at the start the window is there already
            if (Custom.Home is { } home && home != _shownHome && ActualWidth > 0) PutWhole(new Point(home.Left, home.Top), home.Scale > 0 ? home.Scale : Scale, home.StretchX, home.StretchY);
            _shownHome = Custom.Home;
        }

        /// <summary>The user put or sized the window: a layout with a place of its own remembers that.</summary>
        public void KeepHome(bool begin = false)
        {
            if (_inPieces || Custom.ShowsPieces || (Custom.Home == null && !begin)) return;
            var at = ShownBounds;
            _shownHome = new LayoutPiece(at.Left, at.Top, StretchX: at.Width / (Scale * _designWidth), StretchY: at.Height / (Scale * _designHeight), Scale: Scale);
            Custom.SetHome(_shownHome);
        }

        private void ShowInOne(bool resize)
        {
            ShowWhole();
            double keepScale = Scale; // switching layouts must not change the text size, only the height
            var vm = (OverlayViewModel)DataContext;
            double designWidth = vm.Custom.DesignWidth;      // a Row is wider and a Column narrower than the 12-column grid
            double moreWidth = designWidth - _designWidth, moreHeight = vm.Custom.DesignHeight - _designHeight;
            bool widthChanged = Math.Abs(moreWidth) > 0.5;
            _designWidth = designWidth;
            double designHeight = vm.Custom.DesignHeight;
            // changing the opacity of a box must not undo a window the user resized out of proportion
            if (!widthChanged && Math.Abs(designHeight - _designHeight) < 0.5) resize = false;
            _designHeight = designHeight;
            var full = vm.Custom.FullDesignSize;
            bool sameLayout = Math.Abs(full.Width - _fullDesign.Width) < 0.5 && Math.Abs(full.Height - _fullDesign.Height) < 0.5;
            _fullDesign = full;
            if (resize && ActualWidth > 0 && sameLayout && !vm.Custom.FitsScreen)
            {
                // only what is left out changed: the window gives or takes just that room, and stays as the user stretched it
                MoveTo(WithRoom(new Rect(Left, Top, Width, Height), moreWidth * keepScale, moreHeight * keepScale));
                Scale = keepScale;
                EnforceOnScreen();
            }
            else if (resize && ActualWidth > 0)
            {
                // a bar or a row of text is never cut off: it shrinks to the screen it is on, and the size from before comes back afterwards
                if (_beforeFit is { } before && Math.Abs(keepScale - _fitted) < 0.01) keepScale = before;
                _beforeFit = null;
                if (vm.Custom.FitsScreen)
                {
                    double most = PlacementMath.PickArea(new Rect(Left, Top, Width, Height), WorkAreasDip()).Width / designWidth;
                    if (most < keepScale) { _beforeFit = keepScale; keepScale = _fitted = most; }
                }
                Height = keepScale * ShownDesignHeight;
                if (widthChanged) Width = keepScale * _designWidth;
                Scale = keepScale; // SizeChanged recomputes the same value once the new height is laid out
            }
            else UpdateScale();
        }

        /// <summary>The layout at its own size, or as large as fits the screen it is on.</summary>
        public void ResetSize()
        {
            StayHere();
            if (_inPieces) return;      // every piece has its own; see PieceSet.Reset
            double scale = Math.Min(1, PlacementMath.PickArea(new Rect(Left, Top, Width, Height), WorkAreasDip()).Width / _designWidth);
            Width = scale * _designWidth;
            Height = scale * ShownDesignHeight;
        }

        /// <summary>Puts a starting shape in its corner or on its edge of the current screen, shrunk in proportion if it is too big for it.</summary>
        private void GoToShapeSpot(FreeStart start)
        {
            if (!Format.IsFree) return;
            var area = PlacementMath.PickArea(new Rect(Left, Top, Width, Height), WorkAreasDip());
            double scale = Math.Min(Scale, Math.Min(area.Width / SizeAt(1).Width, area.Height / SizeAt(1).Height));
            var spot = PlacementMath.ShapeSpot(start, SizeAt(scale), area);
            Custom.SetPlace(Piece, new LayoutPiece(spot.X, spot.Y, Scale: scale));
        }

        /// <summary>A ready-made layout goes to its side of the screen the overlay was on, as large as the overlay was if that fits.</summary>
        private void PlaceStart(StartLayout start, LayoutPiece home)
        {
            var area = PlacementMath.PickArea(new Rect(home.Left, home.Top, 1, 1), WorkAreasDip());
            if (!_inPieces)
            {
                double scale = Math.Min(home.Scale, Math.Min(area.Width / _designWidth, area.Height / _designHeight));
                PutWhole(PlacementMath.StartPlace(start.Spots[0], new Size(scale * _designWidth, scale * _designHeight), area) ?? new Point(home.Left, home.Top), scale);
                KeepHome(begin: true);
                return;
            }
            foreach (var w in Pieces.Windows)
            {
                double scale = Math.Min(home.Scale, Math.Min(area.Width / w.SizeAt(1).Width, area.Height / w.SizeAt(1).Height));
                var spot = PlacementMath.StartPlace(start.Spots[w.Piece], w.SizeAt(scale), area) ?? new Point(home.Left, home.Top);
                w.StayHere();
                Custom.SetPlace(w.Piece, Custom.PlaceOf(w.Piece) with { Left = spot.X, Top = spot.Y, Scale = scale });
            }
        }

        private void PutWhole(Point at, double scale, double stretchX = 1, double stretchY = 1)
        {
            _beforeFit = null;
            var to = new Rect(at, new Size(scale * _designWidth * stretchX, scale * _designHeight * stretchY));
            WaitFor(to, scale);
            PutAt(to, scale);
            EnforceOnScreen();
        }

        private void MoveTo(Rect to)
        {
            _enforcing = true;   // the four values are set one at a time
            try { Apply(to); }
            finally { _enforcing = false; }
        }

        /// <summary>That much more (or less) room; a window on the right or bottom edge of the screen stays on it.</summary>
        private static Rect WithRoom(Rect window, double width, double height)
        {
            var area = PlacementMath.PickArea(window, WorkAreasDip());
            bool onRight = Math.Abs(window.Right - area.Right) < 2, onBottom = Math.Abs(window.Bottom - area.Bottom) < 2;
            return new Rect(window.Left - (onRight ? width : 0), window.Top - (onBottom ? height : 0),
                Math.Max(1, window.Width + width), Math.Max(1, window.Height + height));
        }

        /// <summary>Opens the window where it was saved, without the room for what is left out at the moment.</summary>
        public void StartAt(Rect saved)
        {
            double? old = Custom.FitOldWindow(saved.Size);
            var full = Custom.FullDesignSize;
            double scale = Math.Max(MinScale, old ?? Math.Min(saved.Width / full.Width, saved.Height / full.Height));
            if (Format.IsFree && Custom.PieceCount == 1 && _inPieces)
            {
                var corner = old == null ? Custom.LeftOut(0) : (Vector)Custom.AreaOfPiece(0).TopLeft;      // an old one had room around its tiles
                Custom.SetPlace(0, new LayoutPiece(saved.Left + corner.X * FreeLayout.DrawnX * scale, saved.Top + (ShapeLayout.HiddenHeaderSaves + corner.Y) * scale, Scale: scale));
                return;
            }
            if (_inPieces) { Pieces.Show(scale); return; }
            var start = WithRoom(saved, (_designWidth - _fullDesign.Width) * scale, (_designHeight - _fullDesign.Height) * scale);
            Left = start.Left; Top = start.Top; Width = start.Width; Height = start.Height;
            WaitFor(start, scale);
        }

        /// <summary>What gets saved: the window with the top row showing and with room for everything the layout has.
        /// With several pieces it is what the layout would be in one, so an older version of the app opens it at a sensible size.</summary>
        public Rect SavedBounds => _inPieces && Custom.PieceCount == 1
            ? new Rect(new Point(SavedAt.Left - Custom.LeftOut(0).X * FreeLayout.DrawnX * Scale, SavedAt.Top - (Custom.LeftOut(0).Y + ShapeLayout.HiddenHeaderSaves) * Scale), new Size(Custom.FullDesignSize.Width * Scale, Custom.FullDesignSize.Height * Scale))
            : _inPieces ? new Rect(ShownBounds.TopLeft, new Size(Custom.FullDesignSize.Width * Scale, Custom.FullDesignSize.Height * Scale)) : WithRoom(SavedAt, (_fullDesign.Width - _designWidth) * Scale, (_fullDesign.Height - _designHeight) * Scale);

        /// <summary>Its own monitor while that is off, so it opens there next time.</summary>
        private Rect SavedAt => WaitsForMonitor ? new Rect(_home!.At.TopLeft, ShownBounds.Size) : ShownBounds;

        /// <summary>Text and tile sizes scale with the smaller of width/height versus the layout's own size.</summary>
        public double Scale
        {
            get => (double)GetValue(ScaleProperty);
            private set => SetValue(ScaleProperty, value);
        }

        /// <summary>The setting for every overlay without an opacity of its own.</summary>
        public void SetPanelOpacity(double opacity) { Pieces.PanelOpacity = opacity; Pieces.ShowOpacity(); Pieces.PlaceTitle(); }

        /// <summary>Opacity of the box backgrounds only; the board behind them and the text are unaffected.</summary>
        public void SetTileOpacity(double opacity) => ((OverlayViewModel)DataContext).TileOpacity = opacity;
        public void SetFadeBoxContent(bool on) => ((OverlayViewModel)DataContext).FadeBoxContent = on;
        public double TileOpacity => ((OverlayViewModel)DataContext).TileOpacity;

        /// <summary>Raised when the user right-clicks the overlay; the controller shows the shared menu.</summary>
        public event Action<string?>? MenuRequested;
        /// <summary>A window of the overlay moved or changed size.</summary>
        public event Action? PlaceChanged;
        public event Action? LockToggleRequested;
        public event Action? HideRequested;
        public event Action? AlertToggleRequested;
        public event Action? EditRequested;
        public event Action? CloseRequested;
        public event Action? SetUpFpsRequested;

        /// <summary>"Add a reading" was clicked, on an overlay with nothing on it.</summary>
        public event Action? AddReadingRequested;

        private void OnAddReading(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            Dispatcher.BeginInvoke(() => AddReadingRequested?.Invoke());      // once the press has been let go of
        }

        /// <summary>How long the close button waits for its second click before it goes back to blue.</summary>
        public TimeSpan CloseWait { get; set; } = TimeSpan.FromSeconds(Settings.OverlaySettings.DefaultCloseWait);

        /// <summary>Lets the buttons of a title row work on the overlay.</summary>
        internal void Connect(TitleRow row)
        {
            row.CloseWait = () => CloseWait;
            row.CloseRequested += () => CloseRequested?.Invoke();
            row.EditRequested += () => EditRequested?.Invoke();
            row.AlertToggleRequested += () => AlertToggleRequested?.Invoke();
            row.HideRequested += () => HideRequested?.Invoke();
            row.LockToggleRequested += () => LockToggleRequested?.Invoke();
        }

        internal void OpenMenu()
        {
            Custom.ActivePiece = Pieces.Pointed.Piece;      // the one the title bar stands beside
            MenuRequested?.Invoke(null);
        }

        // ---- The fading top row ------------------------------------------------------------------

        private bool _headerHidden;
        private const double FullMinHeight = 60;
        private static readonly TimeSpan HeaderFade = TimeSpan.FromMilliseconds(150);

        private double ShownDesignHeight => _designHeight - (_headerHidden ? ShapeLayout.HiddenHeaderSaves : 0);

        /// <summary>A drag or resize is under way, so the top row must not go.</summary>
        public bool IsDragging => _dragEdge != ResizeEdge.None || _tileDrag != null || _draggingBox;

        public double HeaderPixels => Header.ActualHeight;

        /// <summary>The window in device pixels, as the pointer is reported.</summary>
        public Rect OnScreenPixels() =>
            PresentationSource.FromVisual(this) == null ? Rect.Empty : new Rect(PointToScreen(new Point(0, 0)), PointToScreen(new Point(ActualWidth, ActualHeight)));

        /// <summary>How far the pointer is into the wake delay, 0 to 1: the line along the bottom edge.</summary>
        public double WakeProgress
        {
            get => _wakeProgress;
            set { _wakeProgress = value; WakeLine.Width = Math.Max(0, (ActualWidth - 20) * value); }
        }
        private double _wakeProgress;

        /// <summary>
        /// Where the window is with the top row showing. The row goes on top and the readings move down;
        /// with no room below it the window grows upward instead.
        /// </summary>
        public Rect ShownBounds
        {
            get
            {
                if (!_headerHidden || _first != null || _inPieces) return new Rect(Left, Top, Width, Height);
                double height = Height + ShapeLayout.HiddenHeaderSaves * Scale;
                var area = PlacementMath.PickArea(new Rect(Left, Top, Width, Height), WorkAreasDip());
                return new Rect(Left, Math.Max(area.Top, Math.Min(Top, area.Bottom - height)), Width, height);
            }
        }

        public bool HeaderHidden
        {
            get => _headerHidden;
            set
            {
                if (_inPieces) { _headerWanted = value; Pieces.ShowTitle(!value); return; }      // a window of its own there
                if (value == _headerHidden) return;
                double scale = Scale, saves = ShapeLayout.HiddenHeaderSaves * scale;
                var shown = ShownBounds;
                var area = PlacementMath.PickArea(shown, WorkAreasDip());
                double bottom = shown.Top + Math.Max(shown.Height, FullMinHeight);
                bool onBottom = Math.Abs(bottom - area.Bottom) < 2;   // an overlay on the bottom edge stays on it
                _headerHidden = value;
                _enforcing = true;       // the height and the place are set one at a time
                try
                {
                    HeaderContent.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
                    Header.Height = value ? ShapeLayout.HiddenHeaderPad * scale : double.NaN;
                    if (value)
                    {
                        MinHeight = 14;
                        Height = shown.Height - saves;
                        if (onBottom) Top = bottom - Height;
                    }
                    else
                    {
                        Top = shown.Top;
                        Height = shown.Height;
                        MinHeight = FullMinHeight;
                    }
                    Scale = scale;
                }
                finally { _enforcing = false; }
                EnforceOnScreen();       // with the row it can be taller than the screen, or reach past its edge
                ShowLostDot();
            }
        }

        /// <summary>Hides or brings back the row with a short fade; the window changes height after it has faded out, and before it fades in.</summary>
        public void SetHeaderHidden(bool hidden)
        {
            if (hidden == _headerWanted) return;
            if (_inPieces) { HeaderHidden = hidden; return; }
            _headerWanted = hidden;
            HeaderContent.BeginAnimation(OpacityProperty, null);
            if (!hidden)
            {
                HeaderHidden = false;
                HeaderContent.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, HeaderFade));
                return;
            }
            var fade = new System.Windows.Media.Animation.DoubleAnimation(1, 0, HeaderFade);
            fade.Completed += (_, __) => FinishHiding();
            HeaderContent.BeginAnimation(OpacityProperty, fade);
        }
        private bool _headerWanted;

        /// <summary>Does the rest of a hide now, without waiting for the fade.</summary>
        public void FinishHiding()
        {
            if (!_headerWanted || _inPieces) return;
            HeaderHidden = true;
            HeaderContent.BeginAnimation(OpacityProperty, null);
        }

        internal void ShowLostDot() =>
            LostDot.Visibility = (_inPieces ? !Pieces.TitleShown : _headerHidden) && Pieces.Lead == this && !((OverlayViewModel)DataContext).StatusOk ? Visibility.Visible : Visibility.Collapsed;

        /// <summary>Screen rectangles (device pixels, slightly padded) of the header icons; used to make a locked overlay clickable only there.</summary>
        public IReadOnlyList<Rect> HotspotsOnScreen()
        {
            var list = new List<Rect>();
            if (PresentationSource.FromVisual(this)?.CompositionTarget == null) return list;
            foreach (var w in Pieces.Windows) list.AddRange(w.ButtonsInSight());
            if (!_inPieces) list.AddRange(HeaderContent.ButtonsOnScreen()); else if (Pieces.TitleShown) list.AddRange(Pieces.Title!.Row.ButtonsOnScreen());
            return list;
        }

        /// <summary>The buttons that are part of the overlay itself, in device pixels: they work while it is locked and while the title bar is hidden.</summary>
        internal IEnumerable<Rect> ButtonsInSight()
        {
            if (SetUpFpsOnScreen() is { } fps) yield return fps;
            if (AddReading.IsVisible && PresentationSource.FromVisual(AddReading) != null)
                yield return new Rect(AddReading.PointToScreen(new Point()), AddReading.PointToScreen(new Point(AddReading.ActualWidth, AddReading.ActualHeight)));
        }

        /// <summary>The bar's "Set up FPS" button in device pixels; null when it is not there.</summary>
        public Rect? SetUpFpsOnScreen() => CustomBar.IsVisible && PresentationSource.FromVisual(CustomBar) != null && CustomBar.SetUpFpsArea is { } area
            ? new Rect(CustomBar.PointToScreen(area.TopLeft), CustomBar.PointToScreen(area.BottomRight)) : null;

        private void OnPanelRightUp(object sender, MouseButtonEventArgs e)
        {
            if (_inPieces) Custom.ActivePiece = Piece;      // the menu is about this one
            MenuRequested?.Invoke(ReadingAt(e));
        }

        /// <summary>Below this design width the header has no room for the app icon or the status in words; the status dot stays.</summary>
        private const double NarrowHeader = 240;

        private void UpdateScale()
        {
            Scale = Math.Max(MinScale, Math.Min(ActualWidth / _designWidth, ActualHeight / ShownDesignHeight));
            if (_headerHidden) Header.Height = ShapeLayout.HiddenHeaderPad * Scale;
            bool tight = ActualWidth < _designWidth * Scale - 1;                       // the text has stopped shrinking (MinScale)
            if (_inPieces && IsFree) DrawHug();
            HeaderContent.Fit(ActualWidth - 2, _designWidth < NarrowHeader, tight);   // less the panel's border
        }

        // ---- Keeping the window on a monitor -------------------------------------------------

        private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
            Dispatcher.BeginInvoke(new Action(ScreensChanged));

        /// <summary>A monitor was plugged in, switched off, or has another resolution or taskbar.</summary>
        public void ScreensChanged() { _monitors = Monitors(); (_holdUntil, _putBacks) = (Environment.TickCount64 + HoldMs, 0); WatchScreens(); EnforceOnScreen(); }

        private (int, System.Drawing.Rectangle)? _monitors;

        /// <summary>Asked from Windows each time, while the list of work areas is only read again once the change was announced.</summary>
        private static (int, System.Drawing.Rectangle) Monitors() => (System.Windows.Forms.SystemInformation.MonitorCount, System.Windows.Forms.SystemInformation.VirtualScreen);

        private IReadOnlyList<Rect>? _screens;      // as they were last time
        private Spot? _settled, _home;      // where the window is, and where it belongs while its monitor is not there

        /// <param name="Design">The size of its layout then, which can change before it goes back.</param>
        private sealed record Spot(Rect At, double Scale, Size Design)
        {
            public bool IsOn(Rect screen) => screen.Contains(new Point(At.X + At.Width / 2, At.Y + At.Height / 2));
        }

        private const long HoldMs = 5000;
        private long _holdUntil;      // see HoldPlace
        private int _putBacks;

        /// <summary>
        /// Windows arranges the windows again shortly after a monitor came or went, and can take this one off the monitor it was just put on. For a few
        /// seconds a move that was not made here is undone.
        /// </summary>
        /// <returns>Whether Windows moved it.</returns>
        private bool HoldPlace()
        {
            if (Environment.TickCount64 >= _holdUntil || _enforcing || _dragEdge != ResizeEdge.None || _putBacks >= 10) return false;
            if (_settled is not { } spot || (ShownBounds.TopLeft - spot.At.TopLeft).Length <= 1) return false;
            _putBacks++;
            Dispatcher.BeginInvoke(() =>      // Windows is still busy moving it
            {
                if (Environment.TickCount64 < _holdUntil + 1000 && _settled is { } place) PutAt(new Rect(place.At.TopLeft, ShownBounds.Size), Scale);
            });
            return true;
        }

        private Spot SpotAt(Rect at, double scale) => new Spot(at, scale, new Size(_designWidth, _designHeight));

        /// <summary>It was put on a monitor that is off now, maybe before the app was started; it goes there once that is on.</summary>
        internal bool WaitsForMonitor => _home is { } home && !WorkAreasDip().Any(home.IsOn);

        /// <summary>A new place for the window. When no monitor shows that, it is kept for later.</summary>
        private void WaitFor(Rect at, double scale)
        {
            var spot = SpotAt(at, scale);
            _home = WorkAreasDip().Any(spot.IsOn) ? null : spot;
        }

        /// <summary>
        /// When its monitor goes (some do when they are switched off) the window comes to one that is left. It goes back once the monitor is there again,
        /// unless the user moved it meanwhile. Windows may move it before or after it tells, so the place from before is always kept.
        /// </summary>
        private void WatchScreens()
        {
            if (ActualWidth <= 0 || double.IsNaN(Left) || double.IsNaN(Top)) return;
            if ((_monitors ??= Monitors()) != Monitors()) return;      // Windows moved the window and will tell why in a moment
            var now = WorkAreasDip();
            if (_screens != null && !_screens.SequenceEqual(now))
            {
                _home ??= _settled;
                _screens = now;
                if (_home is { } home && now.Any(home.IsOn))
                {
                    if (_inPieces)
                    {
                        SetPlace(Custom.PlaceOf(Piece) with { Left = home.At.Left, Top = home.At.Top }, byUser: false);
                        _shownPlace = null;
                        double own = Custom.PlaceOf(Piece).Scale;
                        ShowPiece(own > 0 ? own : home.Scale);
                    }
                    else
                    {
                        var size = new Size(Math.Max(1, home.At.Width + (_designWidth - home.Design.Width) * home.Scale), Math.Max(1, home.At.Height + (_designHeight - home.Design.Height) * home.Scale));
                        var to = new Rect(home.At.TopLeft, size);
                        if (to != ShownBounds || home.Scale != Scale) PutAt(to, home.Scale);
                    }
                    _home = now.Any(a => Rect.Inflate(a, 1, 1).Contains(home.At)) ? null : home;      // on a smaller screen it is still not as it was
                }
            }
            else if (HoldPlace()) return;
            _screens = now;
            _settled = SpotAt(ShownBounds, Scale);
        }

        /// <summary>The user put the window where it is now.</summary>
        public void StayHere()
        {
            _home = null;
            _holdUntil = long.MinValue / 2;
            if (ActualWidth > 0) _settled = SpotAt(ShownBounds, Scale);
        }

        /// <summary>Pulls the window fully back inside a monitor's working area (never maximized, never off-screen).</summary>
        public void EnforceOnScreen()
        {
            if (_enforcing) return;
            _enforcing = true;
            try
            {
                var areas = WorkAreasDip();
                var current = new Rect(Left, Top, Width, Height);
                var fixedRect = PlacementMath.Clamp(current, areas, MinWidth, MinHeight);
                Apply(fixedRect);
            }
            finally { _enforcing = false; }
        }

        private void Apply(Rect r)
        {
            if (!(Math.Abs(r.Left - Left) <= 0.5)) Left = r.Left;      // also when it has no place yet: that is not a number
            if (!(Math.Abs(r.Top - Top) <= 0.5)) Top = r.Top;
            if (!(Math.Abs(r.Width - Width) <= 0.5)) Width = r.Width;
            if (!(Math.Abs(r.Height - Height) <= 0.5)) Height = r.Height;
        }

        /// <summary>For tests: other monitors than the PC has, for the windows of this thread.</summary>
        [ThreadStatic] public static IReadOnlyList<Rect>? PretendScreens;

        /// <summary>Monitor working areas (taskbar excluded) in WPF DIPs.</summary>
        public static IReadOnlyList<Rect> WorkAreasDip()
        {
            if (PretendScreens is { } pretend) return pretend;
            double scale = SystemScale();
            return System.Windows.Forms.Screen.AllScreens
                .Select(s => new Rect(s.WorkingArea.X / scale, s.WorkingArea.Y / scale, s.WorkingArea.Width / scale, s.WorkingArea.Height / scale))
                .ToList();
        }

        internal static double SystemScale()
        {
            using var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero);
            return g.DpiX / 96.0;
        }

        private static Point MouseDip()
        {
            var p = System.Windows.Forms.Control.MousePosition; // device pixels
            double scale = SystemScale();
            return new Point(p.X / scale, p.Y / scale);
        }

        // ---- Our own move/resize (Windows' native drag would snap to full screen) --------------

        private void OnPanelMouseDown(object sender, MouseButtonEventArgs e)
        {
            // While editing, a press on a Custom tile starts a tile drag (OnItemMouseMove), not a window drag.
            if (((OverlayViewModel)DataContext).IsEditing && FindItem(e.OriginalSource as DependencyObject) != null) return;
            BeginDrag(ResizeEdge.Move, (UIElement)sender, e);
        }

        private static System.Windows.Controls.ContentPresenter? FindContainer(DependencyObject? d)
        {
            while (d != null)
            {
                if (d is System.Windows.Controls.ContentPresenter cp && cp.DataContext is CustomItemViewModel) return cp;
                d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return null;
        }

        private static CustomItemViewModel? FindItem(DependencyObject? d)
        {
            while (d != null)
            {
                if (d is FrameworkElement fe && fe.DataContext is CustomItemViewModel item && d is System.Windows.Controls.ContentPresenter) return item;
                d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return null;
        }

        private void OnSizeClick(object sender, RoutedEventArgs e)
        {
            if (((System.Windows.Controls.Button)sender).DataContext is CustomItemViewModel item)
                ((OverlayViewModel)DataContext).Custom.CycleSize(item.Id);
            e.Handled = true;
        }

        private void OnOpacityClick(object sender, RoutedEventArgs e)
        {
            if (((System.Windows.Controls.Button)sender).DataContext is CustomItemViewModel item)
                ((OverlayViewModel)DataContext).Custom.CycleOpacity(item.Id);
            e.Handled = true;
        }

        private void OnStyleClick(object sender, RoutedEventArgs e)
        {
            var button = (System.Windows.Controls.Button)sender;
            if (button.DataContext is CustomItemViewModel item)
                ((OverlayViewModel)DataContext).Custom.ToggleStyle(item.Id, int.Parse((string)button.Tag));
            e.Handled = true;
        }

        private void OnSwapClick(object sender, RoutedEventArgs e)
        {
            if (((System.Windows.Controls.Button)sender).DataContext is CustomItemViewModel item)
                ((OverlayViewModel)DataContext).Custom.SwapSides(item.Id);
            e.Handled = true;
        }

        private void OnRemoveClick(object sender, RoutedEventArgs e)
        {
            if (((System.Windows.Controls.Button)sender).DataContext is CustomItemViewModel item)
                ((OverlayViewModel)DataContext).Custom.SetEnabled(item.Id, false);
            e.Handled = true;
        }

        private Point _pressPoint;

        // ---- A click on a reading, in every style -------------------------------------------------------

        /// <summary>A reading was clicked: pressed and let go without a drag.</summary>
        public event Action<string>? ReadingClicked;

        private string? _pressedReading;
        private Point _pressedAt;

        /// <summary>A mouse event's place on the screen: a window being dragged goes along with the pointer, so its own coordinates would not show the drag.
        /// Replaceable for tests, where the real pointer is somewhere else.</summary>
        public Func<MouseEventArgs, Point> OnScreen { get; set; }

        private Point PlaceOnScreen(MouseEventArgs e)
        {
            var px = PointToScreen(e.GetPosition(this));
            double scale = SystemScale();
            return new Point(px.X / scale, px.Y / scale);
        }

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonDown(e);
            _pressedAt = OnScreen(e);
            _pressedReading = ReadingAt(e);
            if (_inPieces) Custom.ActivePiece = Custom.NewPiece = Piece;      // where a new reading goes
        }

        protected override void OnPreviewMouseMove(MouseEventArgs e)
        {
            base.OnPreviewMouseMove(e);
            if (_pressedReading != null && IsDragGesture(_pressedAt, OnScreen(e))) _pressedReading = null;      // also when it comes back
        }

        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnPreviewMouseLeftButtonUp(e);
            if (_pressedReading is not { } id) return;
            _pressedReading = null;
            if (!IsDragGesture(_pressedAt, OnScreen(e))) Dispatcher.BeginInvoke(() => ReadingClicked?.Invoke(id));      // once the press has been let go of
        }

        /// <summary>The reading under the pointer; null for a button, a grip, the header and empty space.</summary>
        private string? ReadingAt(MouseEventArgs e)
        {
            var on = e.OriginalSource as DependencyObject;
            if (IsInsideButton(on) || on is System.Windows.Shapes.Shape { Tag: string }) return null;      // the grips are shapes with a name
            return Format.ShowAs switch
            {
                ShowAs.Bar => CustomBar.ReadingAt(e.GetPosition(CustomBar)),
                ShowAs.Text => CustomText.ReadingAt(e.GetPosition(CustomText)),
                _ => FindItem(on)?.Id,
            };
        }

        /// <summary>Where a reading is in this window; null when it is not shown.</summary>
        public Rect? AreaOf(string id)
        {
            FrameworkElement? of = null;
            Rect? area = null;
            if (Format.ShowAs == ShowAs.Bar) { of = CustomBar; area = CustomBar.AreaOf(id); }
            else if (Format.ShowAs == ShowAs.Text) { of = CustomText; area = CustomText.AreaOf(id); }
            else if (Custom.Tiles.FirstOrDefault(t => t.Id == id) is { } item
                && CustomItems.ItemContainerGenerator.ContainerFromItem(item) is FrameworkElement tile) { of = tile; area = new Rect(0, 0, tile.ActualWidth, tile.ActualHeight); }
            return area is { } a ? of!.TransformToVisual(this).TransformBounds(a) : null;
        }

        private void OnItemMouseDown(object sender, MouseButtonEventArgs e)
        {
            _pressPoint = e.GetPosition(this);
            var edge = ((OverlayViewModel)DataContext).IsEditing && IsFree ? (e.OriginalSource as FrameworkElement)?.Tag switch
            {
                "BoxR" => ResizeEdge.Right, "BoxB" => ResizeEdge.Bottom, "BoxBR" => ResizeEdge.Right | ResizeEdge.Bottom, _ => ResizeEdge.None,
            } : ResizeEdge.None;
            _mayTake = edge == ResizeEdge.None;
            if (!_mayTake) BeginBoxResize((FrameworkElement)sender, edge, e);
        }

        /// <summary>Free: a grip on the right, the bottom or the corner of a tile was pressed.</summary>
        private void BeginBoxResize(FrameworkElement source, ResizeEdge edge, MouseButtonEventArgs e)
        {
            if (source.DataContext is not CustomItemViewModel item) return;
            var start = item.Box;
            var from = OnScreen(e);
            var area = PlacementMath.PickArea(Bounds, WorkAreasDip());
            var most = new Size((area.Width / Scale - 2 * FreeLayout.Pad) / FreeLayout.DrawnX, area.Height / Scale - 2 * FreeLayout.Pad);
            _draggingBox = true;

            void Drag(object s, MouseEventArgs args)
            {
                var by = OnScreen(args) - from;
                if (by.Length > 0) Custom.ResizeBox(item.Id, start, edge, new Vector(by.X / Scale / FreeLayout.DrawnX, by.Y / Scale), most);
            }
            void Up(object s, MouseButtonEventArgs args) { source.ReleaseMouseCapture(); Done(); }      // Windows may not have given the capture
            void Lost(object s, MouseEventArgs args) => Done();
            void Done()
            {
                source.MouseMove -= Drag; source.MouseLeftButtonUp -= Up; source.LostMouseCapture -= Lost;
                Custom.EndResize();
                _draggingBox = false;
            }

            source.CaptureMouse();
            source.MouseMove += Drag;
            source.MouseLeftButtonUp += Up;
            source.LostMouseCapture += Lost;
            e.Handled = true;
        }

        /// <summary>A press only becomes a tile drag after the pointer has moved past the system drag threshold.</summary>
        public static bool IsDragGesture(Point pressed, Point now) =>
            Math.Abs(now.X - pressed.X) >= SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(now.Y - pressed.Y) >= SystemParameters.MinimumVerticalDragDistance;

        private static bool IsInsideButton(DependencyObject? d)
        {
            while (d != null) { if (d is System.Windows.Controls.Primitives.ButtonBase) return true; d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d); }
            return false;
        }

        private TileDrag? _tileDrag;
        private bool _mayTake;      // one press takes a tile once: after Esc the button is still down

        private void OnItemMouseMove(object sender, MouseEventArgs e)
        {
            var vm = (OverlayViewModel)DataContext;
            if (_tileDrag != null || !_mayTake || !vm.IsEditing || e.LeftButton != MouseButtonState.Pressed || IsInsideButton(e.OriginalSource as DependencyObject)
                || !IsDragGesture(_pressPoint, e.GetPosition(this)) || FindItem((DependencyObject)sender) is not { } item) return;
            var source = (FrameworkElement)sender;
            _mayTake = false;
            Escape();                // an earlier press does not count
            CaptureMouse();          // the window, so letting go counts wherever that is
            // held where it was pressed, not where the pointer is by now
            var drag = _tileDrag = new TileDrag(this, source, item.Id, _pressedAt);
            drag.Move(OnScreen(e));

            // asked for all the time, as a mouse held still says nothing
            var watch = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(30) };
            void Watch(object? s, EventArgs args) => Escaped();
            bool Escaped()
            {
                if (_tileDrag != drag || !Escape()) return false;
                Done();
                drag.Cancel();
                return true;
            }
            void Move(object s, MouseEventArgs args) { if (!Escaped()) drag.Move(OnScreen(args)); }
            void Up(object s, MouseButtonEventArgs args)
            {
                args.Handled = true;
                if (Escaped()) return;
                Done();
                drag.Move(OnScreen(args));
                drag.Drop();
            }
            void Lost(object s, MouseEventArgs args) { Done(); drag.Cancel(); }
            void Done()
            {
                PreviewMouseMove -= Move; PreviewMouseLeftButtonUp -= Up; LostMouseCapture -= Lost;
                watch.Stop();
                _tileDrag = null;
                ReleaseMouseCapture();
            }
            PreviewMouseMove += Move;
            PreviewMouseLeftButtonUp += Up;
            LostMouseCapture += Lost;
            watch.Tick += Watch;
            watch.Start();
            e.Handled = true;
        }

        /// <summary>Takes a tile in hand, as a press and a move of the mouse on it do; null when it is not in this window.</summary>
        public TileDrag? TakeTile(string id, Point onScreen) =>
            Custom.Tiles.FirstOrDefault(t => t.Id == id) is { } item && CustomItems.ItemContainerGenerator.ContainerFromItem(item) is FrameworkElement tile ? new TileDrag(this, tile, id, onScreen) : null;

        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);

        /// <summary>Since the last time this was asked. The overlay has no keyboard focus, so it hears of no key by itself.</summary>
        internal static bool EscapeWasPressed() => GetAsyncKeyState(0x1B) != 0;

        /// <summary>Whether Esc was pressed; tests put their own in.</summary>
        public Func<bool> Escape { get; set; } = EscapeWasPressed;

        /// <summary>Bounds (relative to the window content) of every Custom tile except the dragged one, in list order.</summary>
        internal List<Rect> OtherTileBounds(string movedId, out int movedIndex)
        {
            var root = (FrameworkElement)Content;
            var tiles = _inPieces ? _own : Custom.Tiles;
            var bounds = new List<Rect>();
            movedIndex = -1;
            for (int i = 0; i < tiles.Count; i++)
            {
                if (tiles[i].Id == movedId) { movedIndex = i; continue; }
                if (CustomItems.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement c)
                    bounds.Add(c.TransformToVisual(root).TransformBounds(new Rect(0, 0, c.ActualWidth, c.ActualHeight)));
            }
            return bounds;
        }

        private void OnHandleDown(object sender, MouseButtonEventArgs e)
        {
            var edge = ((FrameworkElement)sender).Tag switch
            {
                "L" => ResizeEdge.Left, "R" => ResizeEdge.Right, "T" => ResizeEdge.Top, "B" => ResizeEdge.Bottom,
                "TL" => ResizeEdge.Top | ResizeEdge.Left, "TR" => ResizeEdge.Top | ResizeEdge.Right,
                "BL" => ResizeEdge.Bottom | ResizeEdge.Left, "BR" => ResizeEdge.Bottom | ResizeEdge.Right,
                _ => ResizeEdge.None,
            };
            if (edge != ResizeEdge.None) BeginDrag(edge, (UIElement)sender, e);
        }

        /// <summary>The title bar beside this piece was pressed: the piece moves along.</summary>
        internal void BeginMove(UIElement source, MouseButtonEventArgs e, HeaderWindow title)
        {
            _title = title;
            Custom.ActivePiece = Custom.NewPiece = Piece;
            _hold = Pointer() - new Point(title.Left, title.Top);
            BeginDrag(ResizeEdge.Move, source, e);
        }

        private HeaderWindow? _title;      // the bar this piece is being moved by, and where in it the pointer holds it
        private Vector _hold;
        internal bool IsMovedByTitle => _title != null;

        /// <summary>The bar had to go to another place beside the piece: the pointer goes along, and the drag goes on from there.</summary>
        private void HoldTitle()
        {
            var to = new Point(_title!.Left, _title.Top) + _hold;
            if ((to - Pointer()).Length < 2) return;
            MovePointer(to);
            _dragStartRect = new Rect(Left, Top, Width, Height);
            _dragStartMouse = to;
        }

        /// <summary>Where the pointer is on the screen; tests put their own in.</summary>
        public Func<Point> Pointer { get; set; } = MouseDip;

        /// <summary>Puts the pointer somewhere on the screen; tests put their own in.</summary>
        public Action<Point> MovePointer { get; set; } = MoveMouse;

        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
        private static void MoveMouse(Point to)
        {
            double scale = SystemScale();
            SetCursorPos((int)Math.Round(to.X * scale), (int)Math.Round(to.Y * scale));
        }

        /// <summary>The layout before the last drag of this window.</summary>
        internal Settings.CustomLayoutSettings? BeforeDrag { get; private set; }

        private void BeginDrag(ResizeEdge edge, UIElement source, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || e.ButtonState != MouseButtonState.Pressed) return;
            Pieces.Question?.Close();
            StayHere();
            BeforeDrag = Custom.ToSettings();
            _dragEdge = edge;
            _dragStartRect = new Rect(Left, Top, Width, Height);
            _dragStartMouse = Pointer();
            if (_inPieces) Pieces.StartSizing(this, ArmOf(source, edge));
            source.CaptureMouse();
            source.MouseMove += OnDragMove;
            source.LostMouseCapture += OnDragEnd;
            source.MouseLeftButtonUp += OnDragUp;
            e.Handled = true;
        }

        private void OnDragMove(object sender, MouseEventArgs e)
        {
            if (_dragEdge == ResizeEdge.None) return;
            var now = Pointer();
            var delta = new Vector(now.X - _dragStartMouse.X, now.Y - _dragStartMouse.Y);
            if (delta.Length == 0) return;
            var areas = WorkAreasDip();
            var rect = PlacementMath.Resize(_dragStartRect, _dragEdge, delta, MinWidth, MinHeight);

            if (_dragEdge == ResizeEdge.Move)
            {
                rect = PlacementMath.Clamp(rect, areas, MinWidth, MinHeight);
            }
            else if (areas.Count > 0)
            {
                // Resizing never pushes an edge past the monitor: cut it off at the working area.
                var cut = Rect.Intersect(rect, PlacementMath.PickArea(_dragStartRect, areas));
                if (!cut.IsEmpty && cut.Width >= MinWidth && cut.Height >= MinHeight) rect = cut;
            }
            if (_inPieces && _dragEdge != ResizeEdge.Move)
            {
                Pieces.SizeTo(this, _dragEdge, rect);
                return;
            }
            bool below = _title?.IsBelow == true;
            Apply(rect);
            if (_title != null && _title.IsBelow != below) HoldTitle();
            if (_dragEdge == ResizeEdge.Move) Pieces.ShowMeeting(this, Pointer());
        }

        private void EndTitleMove()
        {
            var title = _title!;
            _title = null;
            EndMove();
            Pieces.PlaceTitle();                 // back within the sides of the screen
            if (!title.IsVisible) return;        // the overlay was hidden meanwhile
            _title = title;
            HoldTitle();
            _title = null;
        }

        private void OnDragUp(object sender, MouseButtonEventArgs e)
        {
            ((UIElement)sender).ReleaseMouseCapture();
            if (_dragEdge != ResizeEdge.None) OnDragEnd(sender, e);      // Windows had not given the capture
        }

        private void OnDragEnd(object sender, MouseEventArgs e)
        {
            var source = (UIElement)sender;
            source.MouseMove -= OnDragMove;
            source.LostMouseCapture -= OnDragEnd;
            source.MouseLeftButtonUp -= OnDragUp;
            bool moved = _dragEdge == ResizeEdge.Move;
            _dragEdge = ResizeEdge.None;
            var onto = moved ? Pieces.EndMeeting(this, Pointer()) : null;
            if (_title != null) EndTitleMove();
            else if (moved) EndMove();
            else if (_inPieces) Pieces.EndSizing(this);
            KeepHome();
            if (onto != null) Pieces.AskToCombine(this, onto, Pointer());
        }
    }
}
