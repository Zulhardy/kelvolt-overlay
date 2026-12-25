using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wv2Overlay.Hardware;

namespace Wv2Overlay.Ui
{
    /// <summary>The one-time FPS permission, in two steps, above the readings in the menu of an overlay. Gone once FPS works.</summary>
    public partial class FpsSetupCard : UserControl
    {
        /// <summary>Also covers an account that is already in the group: Windows refuses to add it again, and signing in again is all that is missing.</summary>
        public const string FailedNote = "That didn't go through. Try again and choose Yes. Still stuck? Sign out of Windows and back in first.";

        public static readonly Brush FailedColour = FaultViewModel.Frozen("#FFB4A8");

        public event Action? SetUpClicked;

        public FpsSetupCard()
        {
            InitializeComponent();
            ShowWhy(false);
        }

        public void Show(SetupStatus status, bool failed)
        {
            Visibility = status == SetupStatus.Ready ? Visibility.Collapsed : Visibility.Visible;
            bool allowed = status == SetupStatus.NeedsSignOut;
            Steps.Visibility = When(status != SetupStatus.Unavailable);
            TitleText.Text = status == SetupStatus.Unavailable ? "FPS is not available on this PC" : allowed ? "Set up FPS: one step left" : "Set up FPS in two steps";
            OneText.Text = allowed ? "Allowed in Windows" : "Allow it in Windows";
            OneNote.Text = failed ? FailedNote : "Windows asks once. Nothing is installed.";
            OneNote.Foreground = failed ? FailedColour : (Brush)FindResource("Muted");
            OneNote.Visibility = SetUpButton.Visibility = When(!allowed);
            SetUpButton.Content = failed ? "Try again" : "Set up FPS";
            OneNumber.Text = allowed ? "\u2713" : "1";
            TwoNote.Visibility = When(allowed);
            Mark(OneMark, OneNumber, OneText, current: !allowed);
            Mark(TwoMark, TwoNumber, TwoText, current: allowed);
        }

        private void Mark(Border circle, TextBlock number, TextBlock text, bool current)
        {
            var yellow = (Brush)FindResource("Yellow");
            var muted = (Brush)FindResource("Muted");
            circle.Background = current ? yellow : Brushes.Transparent;
            circle.BorderBrush = current ? yellow : muted;
            number.Foreground = current ? (Brush)FindResource("OnYellow") : muted;
            text.Foreground = current ? (Brush)FindResource("Text") : muted;
        }

        private static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

        private void OnSetUp(object sender, RoutedEventArgs e) => SetUpClicked?.Invoke();

        private void OnWhy(object sender, RoutedEventArgs e) => ShowWhy(WhyText.Visibility != Visibility.Visible);

        private void ShowWhy(bool open)
        {
            WhyText.Visibility = When(open);
            WhyMark.IsOpen = open;
        }
    }
}
