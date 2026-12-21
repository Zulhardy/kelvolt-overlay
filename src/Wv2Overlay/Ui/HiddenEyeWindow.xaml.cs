using System;
using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>The little eye shown at the top-left of the screen while the overlay is hidden; clicking it brings the overlay back.</summary>
    public partial class HiddenEyeWindow : Window
    {
        public HiddenEyeWindow() => InitializeComponent();

        public event Action? Clicked;

        private void OnUp(object sender, MouseButtonEventArgs e) { Clicked?.Invoke(); e.Handled = true; }
    }
}
