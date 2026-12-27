using System;
using System.Windows;

namespace Wv2Overlay.Ui
{
    public enum UpdateAnswer { Yes, No, Never }

    /// <summary>"Download update?" at the bottom right of the main screen. It never takes the keyboard focus, and stays until it is answered.</summary>
    public partial class UpdateNoticeWindow : Window
    {
        private const double Edge = 12;

        public UpdateNoticeWindow(string version)
        {
            InitializeComponent();
            MenuTheme.AttachWindow(this);
            Message.Text = $"KelVolt Overlay {version} is available. You have {AboutInfo.Version}.";
            SourceInitialized += (_, __) => ClickThrough.KeepFocusElsewhere(this);
            SizeChanged += (_, __) =>
            {
                var area = SystemParameters.WorkArea;   // the main screen without the taskbar
                Left = area.Right - ActualWidth - Edge;
                Top = area.Bottom - ActualHeight - Edge;
            };
        }

        public event Action<UpdateAnswer>? Answered;

        private void OnYes(object sender, RoutedEventArgs e) => Answered?.Invoke(UpdateAnswer.Yes);
        private void OnNo(object sender, RoutedEventArgs e) => Answered?.Invoke(UpdateAnswer.No);
        private void OnNever(object sender, RoutedEventArgs e) => Answered?.Invoke(UpdateAnswer.Never);
    }
}
