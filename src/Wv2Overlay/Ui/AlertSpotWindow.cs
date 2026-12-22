using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The marker the user drags to where alerts should appear. The first box of an alert goes where its top-left corner is.</summary>
    public sealed class AlertSpotWindow : Window
    {
        private Point? _grip;

        /// <summary>The user let go of the marker at this spot.</summary>
        public event Action<Point>? Moved;

        public AlertSpotWindow()
        {
            Title = "KelVolt Overlay (alert spot)";
            Width = 230; Height = 84;
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Cursor = Cursors.SizeAll;
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 6, 12, 6) };
            text.Children.Add(new TextBlock { Text = "Place where you want the alert to appear", Foreground = Brushes.White, FontWeight = FontWeights.SemiBold, FontSize = 13, TextWrapping = TextWrapping.Wrap });
            text.Children.Add(new TextBlock { Text = "Drag me", Foreground = FaultViewModel.Frozen("#F2C200"), FontSize = 12, Margin = new Thickness(0, 3, 0, 0) });
            Content = new Border
            {
                Background = FaultViewModel.Frozen("#1E3A4A"), BorderBrush = FaultViewModel.Frozen("#F2C200"), BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(8), Child = text,
            };
            // Moved by hand: Windows' own drag would snap it to the screen's edges.
            MouseLeftButtonDown += (_, e) => { _grip = e.GetPosition(this); CaptureMouse(); };
            MouseMove += (_, e) =>
            {
                if (_grip is not Point grip) return;
                var by = e.GetPosition(this) - grip;
                Left += by.X; Top += by.Y;
            };
            MouseLeftButtonUp += (_, __) => ReleaseMouseCapture();
            LostMouseCapture += (_, __) => { if (_grip != null) { _grip = null; Settle(); } };
        }

        /// <summary>Keeps the marker on a screen and reports where it is.</summary>
        public void Settle()
        {
            var kept = PlacementMath.Clamp(new Rect(Left, Top, Width, Height), MainWindow.WorkAreasDip(), Width, Height);
            Left = kept.Left; Top = kept.Top;
            Moved?.Invoke(kept.TopLeft);
        }
    }
}
