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
        private double _designHeight = DesignHeightFor(OverlayLayout.Basic);
        private double _designWidth = DesignWidth;

        public MainWindow(OverlayViewModel viewModel)
        {
            DataContext = viewModel;
            InitializeComponent();
            ShowLayout(viewModel.Layout, resize: false);
            viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(OverlayViewModel.Layout)) ShowLayout(viewModel.Layout, resize: true);
            };
            viewModel.Custom.Changed += () => { if (viewModel.Layout == OverlayLayout.Custom) ShowLayout(viewModel.Layout, resize: true, onlyIfResized: true); };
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

        /// <summary>Design height (at 520 wide) per layout; the window height follows so tiles keep their proportions.</summary>
        public static double DesignHeightFor(OverlayLayout layout, int customRows = 0) => layout switch
        {
            OverlayLayout.Power => 240,
            OverlayLayout.All => 440,
            OverlayLayout.Custom => System.Math.Max(150, 40 + customRows * 78 + 8),
            _ => 150,
        };

        private double? _beforeFit;     // the scale a bar had to give up to fit the screen, while nobody has resized it
        private double _fitted;

        private void ShowLayout(OverlayLayout layout, bool resize, bool onlyIfResized = false)
        {
            double keepScale = Scale; // switching layouts must not change the text size, only the height
            var vm = (OverlayViewModel)DataContext;
            bool custom = layout == OverlayLayout.Custom;
            double designWidth = custom ? vm.Custom.DesignWidth : DesignWidth;      // a Row is wider and a Column narrower than the 12-column grid
            bool widthChanged = Math.Abs(designWidth - _designWidth) > 0.5;
            _designWidth = designWidth;
            double designHeight = custom ? vm.Custom.DesignHeight : DesignHeightFor(layout);
            // moving a free box or changing its opacity must not undo a window the user resized out of proportion
            if (onlyIfResized && !widthChanged && Math.Abs(designHeight - _designHeight) < 0.5) resize = false;
            if (_givingRoom) resize = false;   // the drag sets the window's size itself
            _designHeight = designHeight;
            MetricsRow.Height = layout == OverlayLayout.Power || layout == OverlayLayout.All ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            TempsRow.Height = layout == OverlayLayout.All ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            GpuRow.Height = layout == OverlayLayout.All ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            FaultsRow.Height = vm.ShowFaults ? GridLength.Auto : new GridLength(0);
            if (resize && ActualWidth > 0)
            {
                // a bar is never cut off: it shrinks to the screen it is on, and the size from before comes back afterwards
                if (_beforeFit is { } before && Math.Abs(keepScale - _fitted) < 0.01) keepScale = before;
                _beforeFit = null;
                if (custom && vm.Custom.Bar)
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

        private bool IsFreeLayout => DataContext is OverlayViewModel { Layout: OverlayLayout.Custom } vm && vm.Custom.IsFree;

        /// <summary>Puts a starting shape in its corner or on its edge of the current screen, shrunk in proportion if it is too big for it.</summary>
        private void GoToShapeSpot(FreeStart start)
        {
            if (!IsFreeLayout) return;
            var area = PlacementMath.PickArea(new Rect(Left, Top, Width, Height), WorkAreasDip());
            double scale = Math.Min(Scale, Math.Min(area.Width / _designWidth, area.Height / _designHeight));
            var size = new Size(Math.Max(MinWidth, scale * _designWidth), Math.Max(MinHeight, scale * _designHeight));
            var spot = PlacementMath.ShapeSpot(start, size, area);
            _enforcing = true;   // the four values are set one at a time
            try { Apply(new Rect(spot, size)); }
            finally { _enforcing = false; }
        }

        /// <summary>Text and tile sizes scale with the smaller of width/height versus the 520x150 design size.</summary>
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
        public event Action? MenuRequested;
        public event Action? LockToggleRequested;
        public event Action? HideRequested;
        public event Action? AlertToggleRequested;
        public event Action? EditRequested;
        public event Action? CloseRequested;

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
        /// Where the window is with the top row showing, which is what gets saved. The row goes on top and the readings move down;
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

        private void OnPanelRightUp(object sender, MouseButtonEventArgs e) => MenuRequested?.Invoke();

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
            var from = e.GetPosition(CustomItems);
            double sx = custom.CanvasSize.Width / CustomItems.ActualWidth, sy = custom.CanvasSize.Height / CustomItems.ActualHeight;

            bool dragged = false;
            void Drag(object s, MouseEventArgs args)
            {
                var now = args.GetPosition(CustomItems);
                var delta = new Vector((now.X - from.X) * sx, (now.Y - from.Y) * sy);
                if (delta.Length == 0) return;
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
