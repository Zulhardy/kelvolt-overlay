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
        private const double MinScale = 0.5;

        public static readonly DependencyProperty ScaleProperty =
            DependencyProperty.Register(nameof(Scale), typeof(double), typeof(MainWindow), new PropertyMetadata(1.0));

        private ResizeEdge _dragEdge = ResizeEdge.None;
        private Rect _dragStartRect;
        private Point _dragStartMouse;
        private bool _enforcing;
        private double _designHeight = 150;
        private double _designWidth = DesignWidth;
        private Size _fullDesign;      // the same layout with nothing left out

        public MainWindow(OverlayViewModel viewModel)
        {
            DataContext = viewModel;
            OnScreen = PlaceOnScreen;
            InitializeComponent();
            CustomBar.SetUpFpsClicked += () => SetUpFpsRequested?.Invoke();
            ShowLayout(resize: false);
            viewModel.Custom.Changed += () => ShowLayout(resize: true);
            viewModel.Custom.Started += GoToShapeSpot;
            IsVisibleChanged += (_, __) => viewModel.IsOverlayVisible = IsVisible;
            viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(OverlayViewModel.StatusOk)) ShowLostDot(); };
            SizeChanged += (_, __) => { UpdateScale(); EnforceOnScreen(); };
            LocationChanged += (_, __) => EnforceOnScreen();
            StateChanged += (_, __) => { if (WindowState != WindowState.Normal) WindowState = WindowState.Normal; };
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            Closed += (_, __) => SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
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

        private void ShowLayout(bool resize)
        {
            double keepScale = Scale; // switching layouts must not change the text size, only the height
            var vm = (OverlayViewModel)DataContext;
            double designWidth = vm.Custom.DesignWidth;      // a Row is wider and a Column narrower than the 12-column grid
            double moreWidth = designWidth - _designWidth, moreHeight = vm.Custom.DesignHeight - _designHeight;
            bool widthChanged = Math.Abs(moreWidth) > 0.5;
            _designWidth = designWidth;
            double designHeight = vm.Custom.DesignHeight;
            // moving a free box or changing its opacity must not undo a window the user resized out of proportion
            if (!widthChanged && Math.Abs(designHeight - _designHeight) < 0.5) resize = false;
            if (_givingRoom) resize = false;   // the drag sets the window's size itself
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

        private bool IsFreeLayout => ((OverlayViewModel)DataContext).Custom.IsFree;

        /// <summary>The layout at its own size, or as large as fits the screen it is on.</summary>
        public void ResetSize()
        {
            double scale = Math.Min(1, PlacementMath.PickArea(new Rect(Left, Top, Width, Height), WorkAreasDip()).Width / _designWidth);
            Width = scale * _designWidth;
            Height = scale * ShownDesignHeight;
        }

        /// <summary>Puts a starting shape in its corner or on its edge of the current screen, shrunk in proportion if it is too big for it.</summary>
        private void GoToShapeSpot(FreeStart start)
        {
            if (!IsFreeLayout) return;
            var area = PlacementMath.PickArea(new Rect(Left, Top, Width, Height), WorkAreasDip());
            double scale = Math.Min(Scale, Math.Min(area.Width / _designWidth, area.Height / _designHeight));
            var size = new Size(Math.Max(MinWidth, scale * _designWidth), Math.Max(MinHeight, scale * _designHeight));
            var spot = PlacementMath.ShapeSpot(start, size, area);
            MoveTo(new Rect(spot, size));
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
            double scale = Math.Max(MinScale, Math.Min(saved.Width / _fullDesign.Width, saved.Height / _fullDesign.Height));
            var start = WithRoom(saved, (_designWidth - _fullDesign.Width) * scale, (_designHeight - _fullDesign.Height) * scale);
            Left = start.Left; Top = start.Top; Width = start.Width; Height = start.Height;
        }

        /// <summary>What gets saved: the window with the top row showing and with room for everything the layout has.</summary>
        public Rect SavedBounds => WithRoom(ShownBounds, (_fullDesign.Width - _designWidth) * Scale, (_fullDesign.Height - _designHeight) * Scale);

        /// <summary>Text and tile sizes scale with the smaller of width/height versus the layout's own size.</summary>
        public double Scale
        {
            get => (double)GetValue(ScaleProperty);
            private set => SetValue(ScaleProperty, value);
        }

        public void SetPanelOpacity(double opacity) => PanelBrush.Opacity = opacity;

        /// <summary>Opacity of the box backgrounds only; the board behind them and the text are unaffected.</summary>
        public void SetTileOpacity(double opacity) => ((OverlayViewModel)DataContext).TileOpacity = opacity;
        public void SetFadeBoxContent(bool on) => ((OverlayViewModel)DataContext).FadeBoxContent = on;
        public double TileOpacity => ((OverlayViewModel)DataContext).TileOpacity;

        /// <summary>Raised when the user right-clicks the overlay; the controller shows the shared menu.</summary>
        public event Action<string?>? MenuRequested;
        public event Action? LockToggleRequested;
        public event Action? HideRequested;
        public event Action? AlertToggleRequested;
        public event Action? EditRequested;
        public event Action? CloseRequested;
        public event Action? SetUpFpsRequested;

        /// <summary>How long the close button waits for its second click before it goes back to blue.</summary>
        public TimeSpan CloseWait { get; set; } = TimeSpan.FromSeconds(Settings.OverlaySettings.DefaultCloseWait);
        private System.Windows.Threading.DispatcherTimer? _closeTimer;

        /// <summary>The first click turns the blue X red, the second closes: one stray click must not end the app.</summary>
        private void OnCloseIconDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            bool ready = _closeTimer != null;
            ShowCloseReady(!ready);
            if (ready) CloseRequested?.Invoke();
        }

        private void ShowCloseReady(bool ready)
        {
            _closeTimer?.Stop();
            _closeTimer = null;
            CloseIcon.Tag = ready ? "Ready" : null;
            if (!ready) return;
            _closeTimer = new System.Windows.Threading.DispatcherTimer { Interval = CloseWait };
            _closeTimer.Tick += (_, __) => ShowCloseReady(false);
            _closeTimer.Start();
        }

        private void OnEditIconDown(object sender, MouseButtonEventArgs e) { EditRequested?.Invoke(); e.Handled = true; }

        private void OnAlertIconDown(object sender, MouseButtonEventArgs e) { AlertToggleRequested?.Invoke(); e.Handled = true; }

        private void OnLockIconDown(object sender, MouseButtonEventArgs e) { LockToggleRequested?.Invoke(); e.Handled = true; }
        private void OnHideIconDown(object sender, MouseButtonEventArgs e) { HideRequested?.Invoke(); e.Handled = true; }

        // ---- The fading top row ------------------------------------------------------------------

        private bool _headerHidden;
        private const double FullMinHeight = 60;
        private static readonly TimeSpan HeaderFade = TimeSpan.FromMilliseconds(150);

        private double ShownDesignHeight => _designHeight - (_headerHidden ? ShapeLayout.HiddenHeaderSaves : 0);

        /// <summary>A drag or resize is under way, so the top row must not go.</summary>
        public bool IsDragging => _dragEdge != ResizeEdge.None;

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
                if (!_headerHidden) return new Rect(Left, Top, Width, Height);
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
                if (value == _headerHidden) return;
                double scale = Scale, saves = ShapeLayout.HiddenHeaderSaves * scale;
                var shown = ShownBounds;
                var area = PlacementMath.PickArea(shown, WorkAreasDip());
                bool onBottom = Math.Abs(shown.Bottom - area.Bottom) < 2;   // an overlay on the bottom edge stays on it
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
                        if (onBottom) Top = shown.Top + saves;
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
                ShowLostDot();
            }
        }

        /// <summary>Hides or brings back the row with a short fade; the window changes height after it has faded out, and before it fades in.</summary>
        public void SetHeaderHidden(bool hidden)
        {
            if (hidden == _headerWanted) return;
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
            if (!_headerWanted) return;
            HeaderHidden = true;
            HeaderContent.BeginAnimation(OpacityProperty, null);
        }

        private void ShowLostDot() =>
            LostDot.Visibility = _headerHidden && !((OverlayViewModel)DataContext).StatusOk ? Visibility.Visible : Visibility.Collapsed;

        /// <summary>Screen rectangles (device pixels, slightly padded) of the header icons; used to make a locked overlay clickable only there.</summary>
        public IReadOnlyList<Rect> HotspotsOnScreen()
        {
            var list = new List<Rect>();
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget == null) return list;
            if (SetUpFpsOnScreen() is { } button) list.Add(button);
            foreach (var icon in new FrameworkElement[] { CloseIcon, EditIcon, AlertIcon, HideIcon, LockIcon })
            {
                if (!icon.IsVisible) continue;
                var topLeft = icon.PointToScreen(new Point(0, 0));
                var size = icon.PointToScreen(new Point(icon.ActualWidth, icon.ActualHeight)) - topLeft;   // as drawn: a narrow header shrinks them
                const double pad = 5;
                list.Add(new Rect(topLeft.X - pad, topLeft.Y - pad, size.X + 2 * pad, size.Y + 2 * pad));
            }
            return list;
        }

        /// <summary>The bar's "Set up FPS" button in device pixels; null when it is not there.</summary>
        public Rect? SetUpFpsOnScreen() => CustomBar.IsVisible && PresentationSource.FromVisual(CustomBar) != null && CustomBar.SetUpFpsArea is { } area
            ? new Rect(CustomBar.PointToScreen(area.TopLeft), CustomBar.PointToScreen(area.BottomRight)) : null;

        private void OnPanelRightUp(object sender, MouseButtonEventArgs e) => MenuRequested?.Invoke(ReadingAt(e));

        /// <summary>Below this design width the header has no room for the app icon or the status in words; the status dot stays.</summary>
        private const double NarrowHeader = 240;

        private void UpdateScale()
        {
            Scale = Math.Max(MinScale, Math.Min(ActualWidth / _designWidth, ActualHeight / ShownDesignHeight));
            if (_headerHidden) Header.Height = ShapeLayout.HiddenHeaderPad * Scale;
            HeaderButtons.MaxWidth = Math.Max(0, ActualWidth - 2 - 20 * Scale);   // the panel's border and the header's own margins
            bool narrow = _designWidth < NarrowHeader;
            bool tight = ActualWidth < _designWidth * Scale - 1;   // the text has stopped shrinking (MinScale): the name needs the room more than the status in words
            AppIcon.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
            StatusLabel.Visibility = narrow || tight ? Visibility.Collapsed : Visibility.Visible;
        }

        // ---- Keeping the window on a monitor -------------------------------------------------

        private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
            Dispatcher.BeginInvoke(new Action(EnforceOnScreen));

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
            if (Math.Abs(r.Left - Left) > 0.5) Left = r.Left;
            if (Math.Abs(r.Top - Top) > 0.5) Top = r.Top;
            if (Math.Abs(r.Width - Width) > 0.5) Width = r.Width;
            if (Math.Abs(r.Height - Height) > 0.5) Height = r.Height;
        }

        /// <summary>Monitor working areas (taskbar excluded) in WPF DIPs.</summary>
        public static IReadOnlyList<Rect> WorkAreasDip()
        {
            double scale = SystemScale();
            return System.Windows.Forms.Screen.AllScreens
                .Select(s => new Rect(s.WorkingArea.X / scale, s.WorkingArea.Y / scale, s.WorkingArea.Width / scale, s.WorkingArea.Height / scale))
                .ToList();
        }

        private static double SystemScale()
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
            var vm = (OverlayViewModel)DataContext;
            if (vm.ShowCustomBar) return CustomBar.ReadingAt(e.GetPosition(CustomBar));
            if (vm.ShowCustomText) return CustomText.ReadingAt(e.GetPosition(CustomText));
            return vm.ShowCustomTiles ? FindItem(on)?.Id : null;
        }

        /// <summary>Where a reading is in this window; null when it is not shown.</summary>
        public Rect? AreaOf(string id)
        {
            var vm = (OverlayViewModel)DataContext;
            FrameworkElement? of = null;
            Rect? area = null;
            if (vm.ShowCustomBar) { of = CustomBar; area = CustomBar.AreaOf(id); }
            else if (vm.ShowCustomText) { of = CustomText; area = CustomText.AreaOf(id); }
            else if (vm.ShowCustomTiles && vm.Custom.Tiles.FirstOrDefault(t => t.Id == id) is { } item
                && CustomItems.ItemContainerGenerator.ContainerFromItem(item) is FrameworkElement tile) { of = tile; area = new Rect(0, 0, tile.ActualWidth, tile.ActualHeight); }
            return area is { } a ? of!.TransformToVisual(this).TransformBounds(a) : null;
        }

        private void OnItemMouseDown(object sender, MouseButtonEventArgs e)
        {
            _pressPoint = e.GetPosition(this);
            var vm = (OverlayViewModel)DataContext;
            if (vm.IsEditing && vm.Custom.IsFree && !IsInsideButton(e.OriginalSource as DependencyObject)) BeginBoxDrag((FrameworkElement)sender, e);
        }

        /// <summary>Free layout: pressing a box moves it; pressing its right or bottom grip resizes it.</summary>
        private void BeginBoxDrag(FrameworkElement source, MouseButtonEventArgs e)
        {
            if (source.DataContext is not CustomItemViewModel item || CustomItems.ActualWidth <= 0 || CustomItems.ActualHeight <= 0) return;
            var custom = ((OverlayViewModel)DataContext).Custom;
            var edge = (e.OriginalSource as FrameworkElement)?.Tag switch
            {
                "BoxR" => ResizeEdge.Right, "BoxB" => ResizeEdge.Bottom, "BoxBR" => ResizeEdge.Right | ResizeEdge.Bottom, _ => ResizeEdge.Move,
            };
            var start = item.Box;
            var from = OnScreen(e);      // the overlay stays where it is while a box is dragged
            double sx = custom.CanvasSize.Width / CustomItems.ActualWidth, sy = custom.CanvasSize.Height / CustomItems.ActualHeight;

            bool dragged = false;
            void Drag(object s, MouseEventArgs args)
            {
                var now = OnScreen(args);
                var delta = new Vector((now.X - from.X) * sx, (now.Y - from.Y) * sy);
                if (delta.Length == 0) return;
                if (!dragged && edge == ResizeEdge.Move && !IsDragGesture(from, now)) return;      // a click with an unsteady hand
                dragged = true;
                if (edge == ResizeEdge.Move) custom.MoveBox(item.Id, start, delta);
                else custom.ResizeBox(item.Id, start, edge, delta);
            }
            void Up(object s, MouseButtonEventArgs args) => source.ReleaseMouseCapture();
            void Lost(object s, MouseEventArgs args)
            {
                source.MouseMove -= Drag; source.MouseLeftButtonUp -= Up; source.LostMouseCapture -= Lost;
                System.Windows.Controls.Panel.SetZIndex(source, 0);
                if (dragged) custom.Settle(item.Id, edge);   // only now: while dragging it may pass over other boxes
            }

            System.Windows.Controls.Panel.SetZIndex(source, 1);   // the box in hand is drawn over the others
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

        private void OnItemMouseMove(object sender, MouseEventArgs e)
        {
            var vm = (OverlayViewModel)DataContext;
            if (!vm.IsEditing || vm.Custom.IsFree || e.LeftButton != MouseButtonState.Pressed || IsInsideButton(e.OriginalSource as DependencyObject)
                || !IsDragGesture(_pressPoint, e.GetPosition(this)) || FindItem((DependencyObject)sender) is not { } item) return;
            var source = (FrameworkElement)sender;
            var root = (FrameworkElement)Content;
            var layer = System.Windows.Documents.AdornerLayer.GetAdornerLayer(root);
            DragGhostAdorner? ghost = null;
            if (layer != null) { ghost = new DragGhostAdorner(root, source, e.GetPosition(source)); layer.Add(ghost); }
            DragEventHandler over = (_, args) =>
            {
                var p = args.GetPosition(root);
                var others = OtherTileBounds(item.Id, out int _fromIgnored);
                ghost?.Update(p, DropPosition.IndicatorRect(others, DropPosition.InsertIndex(others, p), p));
            };
            GiveFeedbackEventHandler feedback = (_, args) => { args.UseDefaultCursors = false; Mouse.SetCursor(Cursors.Hand); args.Handled = true; };
            PreviewDragOver += over;
            source.GiveFeedback += feedback;
            source.Opacity = 0.35;
            try { DragDrop.DoDragDrop(source, new DataObject("wv2-layout-item", item.Id), DragDropEffects.Move); }
            finally
            {
                PreviewDragOver -= over;
                source.GiveFeedback -= feedback;
                source.Opacity = 1;
                if (ghost != null) layer!.Remove(ghost);
            }
        }

        /// <summary>Bounds (relative to the window content) of every Custom tile except the dragged one, in list order.</summary>
        private List<Rect> OtherTileBounds(string movedId, out int movedIndex)
        {
            var root = (FrameworkElement)Content;
            var tiles = ((OverlayViewModel)DataContext).Custom.Tiles;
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

        private void OnWindowDrop(object sender, DragEventArgs e)
        {
            var vm = (OverlayViewModel)DataContext;
            if (!e.Data.GetDataPresent("wv2-layout-item")) return;
            string movedId = (string)e.Data.GetData("wv2-layout-item")!;
            var others = OtherTileBounds(movedId, out int from);
            int to = DropPosition.InsertIndex(others, e.GetPosition((FrameworkElement)Content));
            vm.Custom.Move(from, to);
            e.Handled = true;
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

        private void BeginDrag(ResizeEdge edge, UIElement source, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || e.ButtonState != MouseButtonState.Pressed) return;
            _dragEdge = edge;
            _dragStartRect = new Rect(Left, Top, Width, Height);
            _dragStartMouse = MouseDip();
            _dragScale = Scale;
            source.CaptureMouse();
            source.MouseMove += OnDragMove;
            source.LostMouseCapture += OnDragEnd;
            source.MouseLeftButtonUp += OnDragUp;
            e.Handled = true;
        }

        private void OnDragMove(object sender, MouseEventArgs e)
        {
            if (_dragEdge == ResizeEdge.None) return;
            var now = MouseDip();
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
            var vm = (OverlayViewModel)DataContext;
            if (_dragEdge != ResizeEdge.Move && vm.IsEditing && IsFreeLayout) rect = GiveRoom(vm.Custom, rect);
            Apply(rect);
        }

        private double _dragScale;
        private bool _givingRoom;

        /// <summary>Editing a Free layout, the window's edge adds or removes room around the boxes; they keep their size.</summary>
        private Rect GiveRoom(CustomLayoutViewModel custom, Rect rect)
        {
            _givingRoom = true;
            try
            {
                // first make the arrangement match the window as it is, in case it had been resized out of proportion
                custom.FitCanvas(Room(Width, Height));
                custom.SetCanvas(Room(rect.Width, rect.Height));
            }
            finally { _givingRoom = false; }
            double width = custom.DesignWidth * _dragScale, height = custom.DesignHeight * _dragScale;
            double left = (_dragEdge & ResizeEdge.Left) != 0 ? _dragStartRect.Right - width : rect.Left;
            double top = (_dragEdge & ResizeEdge.Top) != 0 ? _dragStartRect.Bottom - height : rect.Top;
            return new Rect(left, top, width, height);

            // a big overlay dragged very short is lower than its own header: then there is no room, not less than none
            Size Room(double w, double h) => new Size(w / _dragScale, Math.Max(0, h / _dragScale - ShapeLayout.HeaderAndPadding));
        }

        private void OnDragUp(object sender, MouseButtonEventArgs e) => ((UIElement)sender).ReleaseMouseCapture();

        private void OnDragEnd(object sender, MouseEventArgs e)
        {
            var source = (UIElement)sender;
            source.MouseMove -= OnDragMove;
            source.LostMouseCapture -= OnDragEnd;
            source.MouseLeftButtonUp -= OnDragUp;
            _dragEdge = ResizeEdge.None;
        }
    }
}
