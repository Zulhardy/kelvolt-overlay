using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>A small window beside the overlay with the settings of one part of it: a title to drag it by, the settings, and a bar of buttons as Settings has.</summary>
    public abstract class SideMenu : Window
    {
        private readonly TextBlock _title = new TextBlock { FontSize = 17, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly DockPanel _foot = new DockPanel { LastChildFill = false };
        private bool _placed;
        private FrameworkElement? _inside;
        private Panel? _head;

        protected SideMenu()
        {
            MoveWithMouse = DragMove;
            MenuTheme.AttachWindow(this);
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 480;
            SizeToContent = SizeToContent.Height;

            CloseButton = new Button { Content = "\u2715", ToolTip = "Close", Padding = new Thickness(8, 5, 8, 5), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Arrow };
            AutomationProperties.SetName(CloseButton, "Close");
            CloseButton.Click += (_, __) => Close();
            DoneButton = new Button { Content = "Done", MinWidth = 76, Margin = new Thickness(0) };
            DoneButton.SetResourceReference(StyleProperty, "PrimaryButton");
            DoneButton.Click += (_, __) => Close();
            DockPanel.SetDock(DoneButton, Dock.Right);
            UndoButton = new Button { Content = "Undo", MinWidth = 64, ToolTip = "Put back what you changed since this menu opened", Visibility = Visibility.Collapsed };
            ToolTipService.SetShowOnDisabled(UndoButton, true);
            UndoButton.Click += (_, __) =>
            {
                Commit();
                IsUndoing = true;
                try { _undo?.Restore(); }
                finally { IsUndoing = false; }
                Undone();
                SyncUndo();
            };

            // anywhere that is not a button, a switch or a box to type in: those keep their own press
            MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) { e.Handled = true; Drag(); } };
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
            Deactivated += (_, __) => { if (!IsClosing) Commit(); };      // a click on the overlay: what was typed counts
            Closing += (_, __) => { IsClosing = true; Commit(); };
            SizeChanged += (_, __) => { if (Foot is { } foot && _placed) Top = foot - ActualHeight; StayOnScreen(); };      // what folds open makes it higher
        }

        protected bool IsClosing { get; private set; }

        /// <summary>Puts it together. What is not in the bar at the bottom scrolls when the screen is too low for it.</summary>
        protected void Build(UIElement? mark, UIElement settings, params Button[] buttons)
        {
            var head = new DockPanel { Margin = new Thickness(14, 10, 14, 6), Background = System.Windows.Media.Brushes.Transparent, Cursor = Cursors.SizeAll, ToolTip = "Drag to move" };
            DockPanel.SetDock(CloseButton, Dock.Right);
            head.Children.Add(CloseButton);
            if (mark != null) { DockPanel.SetDock(mark, Dock.Left); head.Children.Add(mark); }
            head.Children.Add(_title);

            foreach (var button in buttons.Append(UndoButton)) { button.Margin = new Thickness(0, 0, 8, 0); _foot.Children.Add(button); }
            _foot.Children.Add(DoneButton);
            var foot = new Border { Child = _foot, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(14, 8, 14, 8) };
            foot.SetResourceReference(Border.BorderBrushProperty, "Edge");

            var all = new DockPanel();
            DockPanel.SetDock(head, Dock.Top);
            DockPanel.SetDock(foot, Dock.Bottom);
            all.Children.Add(head);
            all.Children.Add(foot);
            _head = head;
            // not focusable: a focusable one keeps every press for itself, and the window could not be dragged
            all.Children.Add(Scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Content = settings });
            _inside = all;
            var edge = new Border { BorderThickness = new Thickness(1), Child = all, Background = System.Windows.Media.Brushes.Transparent, FocusVisualStyle = null };
            edge.SetResourceReference(Border.BorderBrushProperty, "Edge");
            // a click on an empty part leaves a box typed in, so that Del takes the tile again; on the contents, which may be in Settings
            edge.MouseLeftButtonDown += (_, __) =>
            {
                if (Keyboard.FocusedElement is not System.Windows.Controls.TextBox) return;
                edge.Focusable = true;
                edge.Focus();
            };
            Content = edge;
        }

        /// <summary>Takes the contents out, to show them in another window; this one is then never shown, and still looks after them.</summary>
        /// <summary>The menu is shown inside the KelVolt window, not beside the overlay.</summary>
        protected bool IsEmbedded { get; private set; }

        protected virtual void OnEmbedded() { }

        internal FrameworkElement Embed()
        {
            var inside = (FrameworkElement)Content;
            Content = null;
            IsEmbedded = true;
            OnEmbedded();
            if (_head != null) { _head.Cursor = null; _head.ToolTip = null; }   // there is no window of its own to drag
            return inside;
        }

        /// <summary>Buttons for the whole of what the menu is about, right after its name.</summary>
        protected void PutBesideName(params Button[] buttons)
        {
            DockPanel.SetDock(_title, Dock.Left);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(14, 0, 0, 0) };
            foreach (var button in buttons)
            {
                button.Margin = new Thickness(0, 0, 8, 0);
                button.Cursor = Cursors.Arrow;
                row.Children.Add(button);
            }
            ((DockPanel)_title.Parent).Children.Add(row);
        }

        /// <summary>Something to type the name in, in place of the name; the window keeps that as its title.</summary>
        protected void PutForTitle(UIElement name)
        {
            var head = (DockPanel)_title.Parent;
            head.Children.Remove(_title);
            head.LastChildFill = false;
            head.Children.Add(name);
        }

        /// <summary>What scrolls when the screen is too low for it.</summary>
        public ScrollViewer? Scroll { get; private set; }

        private UndoPoint? _undo;

        /// <summary>Puts back what was changed since this menu opened; grey while that is nothing.</summary>
        public Button UndoButton { get; }

        /// <summary>From here on changes can be undone.</summary>
        public void UseUndo(UndoPoint point)
        {
            _undo = point;
            UndoButton.Visibility = Visibility.Visible;
            SyncUndo();
        }

        /// <summary>The layout is on its way back, and not all of it is there yet.</summary>
        protected bool IsUndoing { get; private set; }

        /// <summary>Everything is as it was when the menu opened.</summary>
        protected virtual void Undone() { }

        /// <summary>Something may have changed.</summary>
        protected void SyncUndo() { if (!IsClosing) UndoButton.IsEnabled = _undo?.Changed == true; }

        protected string Heading { set => Title = _title.Text = value; }

        public Button CloseButton { get; }
        public Button DoneButton { get; }

        /// <summary>Takes everything still being typed.</summary>
        public virtual void Commit() { }

        /// <summary>Moves the window with the mouse until the button is let go; replaceable for tests.</summary>
        public Action MoveWithMouse { get; set; }

        /// <summary>The user put the window somewhere else.</summary>
        public event Action? Moved;

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Edges { public int Left, Top, Right, Bottom; }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ((System.Windows.Interop.HwndSource)PresentationSource.FromVisual(this)).AddHook(StopAtEdge);
        }

        /// <summary>While Windows drags the menu it asks where it may go: not past the edge of a monitor, as for the overlays.</summary>
        private static IntPtr StopAtEdge(IntPtr window, int message, IntPtr w, IntPtr at, ref bool handled)
        {
            const int moving = 0x0216;      // WM_MOVING
            if (message != moving) return IntPtr.Zero;
            var px = System.Runtime.InteropServices.Marshal.PtrToStructure<Edges>(at);
            double scale = MainWindow.SystemScale();
            var wanted = new Rect(px.Left / scale, px.Top / scale, (px.Right - px.Left) / scale, (px.Bottom - px.Top) / scale);
            var kept = PlacementMath.Clamp(wanted, MainWindow.WorkAreasDip(), 0, 0);
            int right = (int)Math.Round((kept.Left - wanted.Left) * scale), down = (int)Math.Round((kept.Top - wanted.Top) * scale);
            System.Runtime.InteropServices.Marshal.StructureToPtr(new Edges { Left = px.Left + right, Top = px.Top + down, Right = px.Right + right, Bottom = px.Bottom + down }, at, false);
            handled = true;
            return 1;
        }

        private void Drag()
        {
            var from = new Point(Left, Top);
            MoveWithMouse();
            if (new Point(Left, Top) == from) return;
            Foot = null;
            StayOnScreen();
            Moved?.Invoke();
        }

        /// <summary>Shows the window where the user put the one before it, or else beside the overlay. Its height is known only once it is laid out.</summary>
        public void Open(Rect overlay, Rect part, Point? chosen)
        {
            Left = Top = -32000;
            LimitHeight(chosen is { } at ? new Rect(at, new Size(Width, 1)) : part);
            Show();
            UpdateLayout();
            if (chosen is { } spot) { Left = spot.X; Top = spot.Y; }
            else Place(overlay, part);
            _placed = true;
            StayOnScreen();
        }

        /// <summary>It just opened: by itself, or in the place of another menu that it comes after or goes back to.</summary>
        internal void Arrive(int from)
        {
            if (_inside is not { } inside) return;
            if (from == 0) Motion.GrowOpen(inside); else Motion.FromSide(inside, 60 * from);
        }

        /// <summary>A window the menu is put clear of, such as Settings; none while this says nothing.</summary>
        internal Func<Rect?>? KeepOff { get; set; }

        /// <summary>Moves that window out of the menu's way.</summary>
        internal Action<Point>? MoveKeptOff { get; set; }

        /// <summary>The lower edge the menu stands on, where it opened above or level with the bottom of its overlay: it grows upwards from there.</summary>
        protected double? Foot { get; set; }

        public void Place(Rect overlay, Rect part)
        {
            Foot = null;
            LimitHeight(part);
            var spot = Spot(overlay, part);
            Left = spot.X; Top = spot.Y;
        }

        protected virtual Point Spot(Rect overlay, Rect part) =>
            PlacementMath.PanelSpot(overlay, part, new Size(ActualWidth, ActualHeight), MainWindow.WorkAreasDip(), KeepOff?.Invoke());

        private void LimitHeight(Rect part)
        {
            var areas = MainWindow.WorkAreasDip();
            if (areas.Count > 0) MaxHeight = PlacementMath.PickArea(part, areas).Height;
        }

        private void StayOnScreen()
        {
            if (!_placed) return;
            var kept = PlacementMath.Clamp(new Rect(Left, Top, ActualWidth, ActualHeight), MainWindow.WorkAreasDip(), 0, 0);
            Left = kept.Left; Top = kept.Top;
        }

        // ---- The parts of its lines -----------------------------------------------------------------------

        internal static SettingLine Line(string name, UIElement right, TextBlock? note = null, System.Windows.Media.Geometry? icon = null, FrameworkElement? info = null)
        {
            var dock = new DockPanel();
            DockPanel.SetDock(right, Dock.Right);
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var label = new TextBlock { Text = name };
            words.Children.Add(info == null ? label : new StackPanel { Orientation = Orientation.Horizontal, Children = { label, new InfoTip { Of = info } } });
            if (note != null) words.Children.Add(note);
            dock.Children.Add(right);
            dock.Children.Add(words);
            return new SettingLine { Child = dock, Icon = icon };
        }

        internal static TextBlock Small(string text = "")
        {
            var small = new TextBlock { Text = text, FontSize = 12, TextWrapping = TextWrapping.Wrap };
            small.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            return small;
        }

        internal static Border Card(UIElement lines)
        {
            var card = new Border { Child = lines };
            card.SetResourceReference(StyleProperty, "CardBox");
            card.Margin = new Thickness(14, 0, 14, 8);
            return card;
        }

        /// <summary>A choice between a few names in one track.</summary>
        internal static Border Choice(IEnumerable<(string Name, Action Pick)> options, IList<Button> buttons)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var (name, pick) in options)
            {
                var button = new Button { Content = name };
                button.Click += (_, __) => pick();
                buttons.Add(button);
                row.Children.Add(button);
            }
            var track = new GlidingTrack { Child = row };
            track.SetResourceReference(StyleProperty, "Segments");
            return track;
        }

        /// <summary>The numbers of the overlays, one to pick.</summary>
        internal static StackPanel NumberRow(int count, Action<int> pick, IList<Button> buttons)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < count; i++)
            {
                int piece = i;
                var button = new Button { Content = (i + 1).ToString(), MinWidth = 30, ToolTip = $"Overlay {i + 1}" };
                AutomationProperties.SetName(button, $"Overlay {i + 1}");
                button.Click += (_, __) => pick(piece);
                buttons.Add(button);
                row.Children.Add(button);
            }
            return row;
        }

        internal static void Mark(Button button, bool on) => button.SetResourceReference(StyleProperty, on ? "SegmentOn" : "Segment");
    }
}
