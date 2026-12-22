using System;
using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The little button shown at the top-left of the screen while the overlay is off screen; clicking it brings the overlay back. An eye
    /// after the user hid it, or a ! (see <see cref="ForAlert"/>) while alert mode is waiting.
    /// </summary>
    public partial class HiddenEyeWindow : Window
    {
        public HiddenEyeWindow() => InitializeComponent();

        public static HiddenEyeWindow ForAlert()
        {
            var mark = new HiddenEyeWindow { Title = "WV2 Overlay (waiting)" };
            mark.Glyph.Text = "!";
            mark.Glyph.FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
            mark.Glyph.FontWeight = FontWeights.Bold;
            mark.Bubble.ToolTip = "Alert mode is waiting. Click to show the overlay.";
            return mark;
        }

        public event Action? Clicked;

        private void OnUp(object sender, MouseButtonEventArgs e) { Clicked?.Invoke(); e.Handled = true; }
    }
}
