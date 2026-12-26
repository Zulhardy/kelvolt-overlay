using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>The name, the status, the buttons and, while it can be moved, the handle that moves the overlay: on top in the overlay's window, or beside a piece.</summary>
    public partial class TitleRow : UserControl
    {
        public static readonly DependencyProperty ScaleProperty = DependencyProperty.Register(nameof(Scale), typeof(double), typeof(TitleRow), new PropertyMetadata(1.0));

        /// <summary>Design units of the handle, with the word and with the dots only.</summary>
        private const double GripWidth = 60, GripDots = 18;

        private double _width;
        private bool _narrow, _tight;
        private System.Windows.Threading.DispatcherTimer? _closeTimer;

        public TitleRow()
        {
            InitializeComponent();
            Grip.IsVisibleChanged += (_, __) => Fit(_width, _narrow, _tight);
        }

        public double Scale { get => (double)GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }

        public event Action? CloseRequested, EditRequested, AlertToggleRequested, HideRequested, LockToggleRequested;

        /// <summary>How long the close button waits for its second click before it goes back to blue.</summary>
        public Func<TimeSpan> CloseWait { get; set; } = () => TimeSpan.FromSeconds(Settings.OverlaySettings.DefaultCloseWait);

        /// <param name="width">What there is for the row, with its margins.</param>
        /// <param name="narrow">No room for the app icon or the status in words; the status dot stays.</param>
        /// <param name="tight">The name needs the room more than the status in words.</param>
        public void Fit(double width, bool narrow, bool tight)
        {
            _width = width; _narrow = narrow; _tight = tight;
            double grip = !Grip.IsVisible ? 0 : (narrow || tight ? GripDots : GripWidth) * Scale;
            Grip.Width = grip > 0 ? grip : double.NaN;
            GripLabel.Visibility = narrow || tight ? Visibility.Collapsed : Visibility.Visible;
            HeaderButtons.MaxWidth = Math.Max(0, width - 20 * Scale - grip);      // less the row's own margins
            if (tight) HeaderButtons.MaxWidth = Math.Min(HeaderButtons.MaxWidth, 36 + 123 * Scale);      // smaller buttons, so the name has room
            AppIcon.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
            AppIcon.Margin = new Thickness(grip > 0 ? 7 * Scale : 0, 0, 0, 0);
            StatusLabel.Visibility = narrow || tight ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>The buttons, and the dot for its tip, in device pixels, slightly padded.</summary>
        public IEnumerable<Rect> ButtonsOnScreen()
        {
            if (PresentationSource.FromVisual(this)?.CompositionTarget == null) yield break;
            foreach (var icon in new FrameworkElement[] { CloseIcon, Dot, EditIcon, AlertIcon, HideIcon, LockIcon }.Where(i => i.IsVisible))
            {
                var topLeft = icon.PointToScreen(new Point(0, 0));
                var size = icon.PointToScreen(new Point(icon.ActualWidth, icon.ActualHeight)) - topLeft;   // as drawn: a narrow row shrinks them
                const double pad = 5;
                yield return new Rect(topLeft.X - pad, topLeft.Y - pad, size.X + 2 * pad, size.Y + 2 * pad);
            }
        }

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
            _closeTimer = new System.Windows.Threading.DispatcherTimer { Interval = CloseWait() };
            _closeTimer.Tick += (_, __) => ShowCloseReady(false);
            _closeTimer.Start();
        }

        private void OnEditIconDown(object sender, MouseButtonEventArgs e) { EditRequested?.Invoke(); e.Handled = true; }
        private void OnAlertIconDown(object sender, MouseButtonEventArgs e) { AlertToggleRequested?.Invoke(); e.Handled = true; }
        private void OnLockIconDown(object sender, MouseButtonEventArgs e) { LockToggleRequested?.Invoke(); e.Handled = true; }
        private void OnHideIconDown(object sender, MouseButtonEventArgs e) { HideRequested?.Invoke(); e.Handled = true; }
    }
}
