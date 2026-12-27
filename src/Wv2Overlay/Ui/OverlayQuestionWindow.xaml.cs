using System;
using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>A question about an overlay that was just let go, beside it on the screen. Closing it without a button means no.</summary>
    public partial class OverlayQuestionWindow : Window
    {
        private readonly Action _yes;

        public OverlayQuestionWindow(string title, string question, string note, Action yes)
        {
            _yes = yes;
            InitializeComponent();
            MenuTheme.AttachWindow(this);
            (Title, QuestionText.Text, Note.Text) = (title, question, note);
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private void OnYes(object sender, RoutedEventArgs e) { Close(); _yes(); }
        private void OnNo(object sender, RoutedEventArgs e) => Close();
    }
}
