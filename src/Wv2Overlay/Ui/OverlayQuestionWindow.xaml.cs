using System;
using System.Windows;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>A question about an overlay that was just let go, beside it on the screen. Closing it without a button means no.</summary>
    public partial class OverlayQuestionWindow : Window
    {
        private readonly Action _yes;

        public OverlayQuestionWindow(string title, string question, string note, Action yes, string yesText, string noText)
        {
            _yes = yes;
            InitializeComponent();
            MenuTheme.AttachWindow(this);
            (Title, QuestionText.Text, Note.Text) = (title, question, note);
            (YesButton.Content, NoButton.Content) = (yesText, noText);
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
        }

        private Action<bool>? _remember;

        /// <summary>Adds "Do not ask again"; ticked, the answer is handed on to be kept.</summary>
        public void OfferToRemember(Action<bool> remember)
        {
            _remember = remember;
            DoNotAskBox.Visibility = Visibility.Visible;
        }

        private void Answer(bool yes)
        {
            Close();
            if (DoNotAskBox.IsChecked == true) _remember?.Invoke(yes);
            if (yes) _yes();
        }

        private void OnYes(object sender, RoutedEventArgs e) => Answer(true);
        private void OnNo(object sender, RoutedEventArgs e) => Answer(false);
    }
}
