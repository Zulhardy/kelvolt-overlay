using System;
using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>The question after one overlay was dropped on another. Closing it without a button means no.</summary>
    public partial class CombinePromptWindow : Window
    {
        private readonly Action _combine;

        public CombinePromptWindow(Action combine)
        {
            _combine = combine;
            InitializeComponent();
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private void OnYes(object sender, RoutedEventArgs e) { Close(); _combine(); }
        private void OnNo(object sender, RoutedEventArgs e) => Close();
    }
}
