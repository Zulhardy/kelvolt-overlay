using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>A few words beside what is being dragged that say what letting go will do. Clicks go through it.</summary>
    public sealed class DragHint : Window
    {
        private readonly TextBlock _words = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = FaultViewModel.Frozen("#0B131B") };

        private readonly MoveLesson? _lesson;

        /// <param name="lesson">A moving picture in place of the line of words.</param>
        public DragHint(MoveLesson? lesson = null)
        {
            _lesson = lesson;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; Focusable = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Title = "KelVolt hint";
            Content = new Border { Background = FaultViewModel.Frozen("#17A9E1"), CornerRadius = new CornerRadius(5), Padding = new Thickness(11, 4, 11, 5), VerticalAlignment = VerticalAlignment.Top, Child = _words };
            if (lesson != null) Content = lesson;
        }

        public string Words => _lesson?.Words ?? _words.Text;

        /// <summary>Says it below something on the screen, or above that when there is no room; null takes it away.</summary>
        public void Say(string? words, Rect beside)
        {
            if (words == null) { _lesson?.Stop(); if (IsVisible) Hide(); return; }
            _words.Text = words;      // a lesson has its own
            if (!IsVisible) { Show(); ClickThrough.Set(this, true); }
            UpdateLayout();
            var area = PlacementMath.PickArea(beside, MainWindow.WorkAreasDip());
            Left = Math.Clamp(beside.X + (beside.Width - ActualWidth) / 2, area.Left, Math.Max(area.Left, area.Right - ActualWidth));
            Top = beside.Bottom + 6 + ActualHeight <= area.Bottom ? beside.Bottom + 6 : beside.Top - 6 - ActualHeight;
        }
    }
}
