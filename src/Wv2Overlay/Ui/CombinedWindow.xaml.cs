using System;
using System.Windows;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>Says that overlays were combined, or one was removed, and offers to undo it. It goes away by itself, which keeps the change; not while the pointer is on it.</summary>
    public partial class CombinedWindow : Window
    {
        public static readonly TimeSpan Stays = TimeSpan.FromSeconds(15);
        private readonly Action _undo;

        public CombinedWindow(Action undo)
        {
            _undo = undo;
            InitializeComponent();
            MenuTheme.AttachWindow(this);
            var timer = new DispatcherTimer { Interval = Stays };
            timer.Tick += (_, __) => Close();
            Loaded += (_, __) => timer.Start();
            MouseEnter += (_, __) => timer.Stop();
            MouseLeave += (_, __) => timer.Start();
            Closed += (_, __) => timer.Stop();
        }

        public CombinedWindow(Action undo, string title, string line, string note, string keep) : this(undo)
        {
            Title = title;
            TitleLine.Text = line;
            NoteLine.Text = note;
            KeepButton.Content = keep;
        }

        private Action? _remember;

        /// <summary>Adds "Do not ask again". It counts only with the button that keeps the change: Undo, the X and time running out leave it as it was.</summary>
        public void OfferToRemember(Action remember)
        {
            _remember = remember;
            DoNotAskBox.Visibility = Visibility.Visible;
        }

        private void OnKeep(object sender, RoutedEventArgs e)
        {
            if (DoNotAskBox.IsChecked == true) _remember?.Invoke();
            Close();
        }
        private void OnUndo(object sender, RoutedEventArgs e) { Close(); _undo(); }
    }
}
