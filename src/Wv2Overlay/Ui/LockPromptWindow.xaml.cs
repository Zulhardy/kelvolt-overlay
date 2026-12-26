using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>What was answered: lock or not, and whether to do the same from now on without asking.</summary>
    public readonly record struct LockAnswer(bool Lock, bool DontAskAgain);

    /// <summary>The question Done asks while the overlay is unlocked. Closing it without a button means "no, and ask me next time".</summary>
    public partial class LockPromptWindow : Window
    {
        public LockAnswer Answer { get; private set; }

        public LockPromptWindow()
        {
            InitializeComponent();
            MenuTheme.AttachWindow(this);
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private void OnYes(object sender, RoutedEventArgs e) => Finish(true);
        private void OnNo(object sender, RoutedEventArgs e) => Finish(false);

        private void Finish(bool locking)
        {
            Answer = new LockAnswer(locking, DontAskBox.IsChecked == true);
            Close();
        }
    }
}
