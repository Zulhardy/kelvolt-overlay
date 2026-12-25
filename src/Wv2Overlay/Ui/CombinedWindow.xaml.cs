using System;
using System.Windows;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>Says that overlays were combined and offers to undo it. It goes away by itself, which keeps them combined; not while the pointer is on it.</summary>
    public partial class CombinedWindow : Window
    {
        public static readonly TimeSpan Stays = TimeSpan.FromSeconds(15);
        private readonly Action _undo;

        public CombinedWindow(Action undo)
        {
            _undo = undo;
            InitializeComponent();
            var timer = new DispatcherTimer { Interval = Stays };
            timer.Tick += (_, __) => Close();
            Loaded += (_, __) => timer.Start();
            MouseEnter += (_, __) => timer.Stop();
            MouseLeave += (_, __) => timer.Start();
            Closed += (_, __) => timer.Stop();
        }

        private void OnKeep(object sender, RoutedEventArgs e) => Close();
        private void OnUndo(object sender, RoutedEventArgs e) { Close(); _undo(); }
    }
}
