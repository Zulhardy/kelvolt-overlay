using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>A question with two or three answers. Closing it without a button is the same as the last one, which changes nothing.</summary>
    public sealed class QuestionWindow : Window
    {
        /// <param name="note">What the answers do.</param>
        /// <param name="yes">The button that goes on; in red when it cannot be undone, and then Enter does not press it.</param>
        /// <param name="no">Null for a question with only yes and Cancel.</param>
        public QuestionWindow(string title, string question, string note, string yes = "Yes", string? no = "No", bool danger = false, string cancel = "Cancel")
        {
            MenuTheme.AttachWindow(this);
            Title = title;
            Width = 420;
            SizeToContent = SizeToContent.Height;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };

            QuestionText = new TextBlock { Text = question, FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            Note = new TextBlock { Text = note, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
            Note.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            Button Add(string text, bool? answer)
            {
                var button = new Button { Content = text, MinWidth = 76, Margin = new Thickness(row.Children.Count == 0 ? 0 : 8, 0, 0, 0) };
                button.Click += (_, __) => { Answer = answer; Close(); };
                row.Children.Add(button);
                return button;
            }
            YesButton = Add(yes, true);
            if (no != null) NoButton = Add(no, false);
            CancelButton = Add(cancel, null);
            if (danger) { YesButton.Ink("Danger"); CancelButton.IsDefault = true; }
            else { YesButton.SetResourceReference(StyleProperty, "PrimaryButton"); YesButton.IsDefault = true; }

            var all = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };
            all.Children.Add(QuestionText);
            all.Children.Add(Note);
            all.Children.Add(row);
            Content = all;
        }

        /// <summary>The tick "Do not ask again"; null where the question is always asked.</summary>
        public CheckBox? DoNotAsk { get; private set; }

        /// <summary>Adds that tick; <paramref name="remember"/> runs when yes is answered with it ticked.</summary>
        public void OfferToRemember(Action remember)
        {
            DoNotAsk = new CheckBox { Content = "Do not ask again", Margin = new Thickness(0, 12, 0, 0) };
            DoNotAsk.SetResourceReference(StyleProperty, "Tick");
            var all = (StackPanel)Content;
            all.Children.Insert(all.Children.Count - 1, DoNotAsk);      // above the buttons
            Closed += (_, __) => { if (Answer == true && DoNotAsk.IsChecked == true) remember(); };
        }

        /// <summary>True for yes, false for no, null for Cancel or closing it.</summary>
        public bool? Answer { get; private set; }

        public TextBlock QuestionText { get; }
        public TextBlock Note { get; }
        public Button YesButton { get; }
        public Button? NoButton { get; }
        public Button CancelButton { get; }
    }
}
