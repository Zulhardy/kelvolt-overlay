using System;
using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>The question after one overlay was dropped on another. Closing it without a button means no.</summary>
    public partial class CombinePromptWindow : Window
    {
        private readonly Action _combine;

        /// <param name="first">Whether the tiles that were dropped come before the others; null when their order does not show.</param>
        public CombinePromptWindow(Action combine, bool? first = null, bool sameFormat = true)
        {
            _combine = combine;
            InitializeComponent();
            DarkTitle.On(this);
            Note.Text = (first is { } f ? $"Yes puts the tiles you dropped {(f ? "before" : "after")} the others. " : "")
                + (sameFormat ? "" : "They take the format of the overlay you dropped them on. ") + "No leaves them separate.";
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private void OnYes(object sender, RoutedEventArgs e) { Close(); _combine(); }
        private void OnNo(object sender, RoutedEventArgs e) => Close();
    }
}
