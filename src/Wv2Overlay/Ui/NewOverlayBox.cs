using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Wv2Overlay.Ui
{
    /// <summary>A dashed box where a new overlay goes, until that has its first reading. Clicks go through it.</summary>
    public sealed class NewOverlayBox : Window
    {
        public const double WideAs = 220, HighAs = 92;

        public NewOverlayBox(Rect at)
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; IsHitTestVisible = false; Focusable = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Title = "KelVolt new overlay";
            Left = at.X; Top = at.Y; Width = at.Width; Height = at.Height;
            TextBlock Words(string text, double size, string colour) => new TextBlock
            {
                Text = text, FontSize = size, Foreground = FaultViewModel.Frozen(colour), HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center,
            };
            var name = Words("New overlay", 14, "#FFFFFF");
            name.FontWeight = FontWeights.SemiBold;
            Content = new Grid
            {
                Children =
                {
                    new Rectangle { RadiusX = 9, RadiusY = 9, Fill = FaultViewModel.Frozen("#D0101820"), Stroke = FaultViewModel.Frozen("#17A9E1"), StrokeThickness = 2, StrokeDashArray = { 4, 3 } },
                    new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { name, Words("Choose readings in the menu", 11.5, "#A9B8C6") } },
                },
            };
        }
    }
}
