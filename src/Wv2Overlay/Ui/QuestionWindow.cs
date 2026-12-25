using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace Wv2Overlay.Ui
{
    /// <summary>A dark question with two or three answers. Closing it without a button is the same as the last one, which changes nothing.</summary>
    public sealed class QuestionWindow : Window
    {
        /// <param name="note">What the answers do.</param>
        /// <param name="yes">The button that goes on; in red when it cannot be undone, and then Enter does not press it.</param>
        /// <param name="no">Null for a question with only yes and Cancel.</param>
        public QuestionWindow(string title, string question, string note, string yes = "Yes", string? no = "No", bool danger = false)
        {
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/KelVolt;component/Ui/DarkTheme.xaml", UriKind.Relative) });
            Title = title;
            Width = 420;
            SizeToContent = SizeToContent.Height;
            Topmost = true;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            SetResourceReference(BackgroundProperty, "Back");
            SetResourceReference(ForegroundProperty, "Text");
            DarkTitle.On(this);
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
            CancelButton = Add("Cancel", null);
            if (danger) { YesButton.Foreground = FaultViewModel.Frozen("#FF8A80"); CancelButton.IsDefault = true; }
            else { YesButton.SetResourceReference(StyleProperty, "PrimaryButton"); YesButton.IsDefault = true; }

            var all = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };
            all.Children.Add(QuestionText);
            all.Children.Add(Note);
            all.Children.Add(row);
            Content = all;
        }

        /// <summary>True for yes, false for no, null for Cancel or closing it.</summary>
        public bool? Answer { get; private set; }

        public TextBlock QuestionText { get; }
        public TextBlock Note { get; }
        public Button YesButton { get; }
        public Button? NoButton { get; }
        public Button CancelButton { get; }
    }

    /// <summary>Makes the strip Windows draws above a window as dark as the window.</summary>
    public static class DarkTitle
    {
        private const int DarkMode = 20, CaptionColour = 35;

        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        public static void On(Window window) => window.SourceInitialized += (_, __) =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            int on = 1, colour = 0x201911;      // #111920, as Windows writes it; Windows 10 does not know this one and keeps its own dark grey
            DwmSetWindowAttribute(handle, DarkMode, ref on, sizeof(int));
            DwmSetWindowAttribute(handle, CaptionColour, ref colour, sizeof(int));
        };
    }
}
