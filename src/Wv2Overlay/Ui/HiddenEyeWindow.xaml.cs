using System;
using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The little button shown at the top-left of the screen while the overlay is off screen; clicking it brings the overlay back. An eye
    /// after the user hid it, or a bell (see <see cref="ForAlert"/>) while alert mode is waiting.
    /// </summary>
    public partial class HiddenEyeWindow : Window
    {
        public HiddenEyeWindow() => InitializeComponent();

        public static HiddenEyeWindow ForAlert()
        {
            var mark = new HiddenEyeWindow { Title = "KelVolt Overlay (waiting)" };
            mark.Glyph.Visibility = Visibility.Collapsed;
            mark.Bell.Visibility = Visibility.Visible;
            mark.SetPeek(Settings.AlertSettings.DefaultPeek);
            return mark;
        }

        /// <summary>Says on the bell how long a click shows the overlay.</summary>
        public void SetPeek(int seconds) => Bubble.ToolTip = $"On-screen alerts are on. Click to show the overlay for {seconds} seconds.";

        public event Action? Clicked;

        private void OnUp(object sender, MouseButtonEventArgs e) { Clicked?.Invoke(); e.Handled = true; }
    }
}
