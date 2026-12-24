using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Wv2Overlay.Updates;

namespace Wv2Overlay.Ui
{
    /// <summary>The About page of the settings window: version, author, licence and the update check.</summary>
    public partial class AboutView : UserControl
    {
        private readonly Func<string, Task<UpdateStatus>> _check;
        private string? _downloadUrl;

        public AboutView() : this(UpdateChecker.CheckAsync) { }

        public AboutView(Func<string, Task<UpdateStatus>> check)
        {
            InitializeComponent();
            _check = check;
            VersionText.Text = "Version " + AboutInfo.Version;
            AuthorText.Text = AboutInfo.Author;
        }

        private IOverlayOptions? _options;

        /// <summary>Shows the switch for the check at startup; without the options (in a test) there is none.</summary>
        public void Attach(IOverlayOptions options)
        {
            _options = options;
            TellLine.Visibility = Visibility.Visible;
            Sync();
        }

        public void Sync() => TellBox.IsChecked = _options?.TellAboutUpdates;

        private void OnTell(object sender, RoutedEventArgs e) => _options!.TellAboutUpdates = TellBox.IsChecked == true;

        /// <summary>Runs the update check and shows the result; awaitable so tests can wait for it.</summary>
        public async Task RunCheckAsync()
        {
            CheckButton.IsEnabled = false;
            StatusLine.Visibility = Visibility.Visible;
            StatusText.Foreground = Brushes.LightGray;
            StatusText.Text = "Checking…";
            DownloadLine.Visibility = Visibility.Collapsed;
            var s = await _check(AboutInfo.Version);
            StatusText.Text = s.Message;
            StatusText.Foreground = s.State switch
            {
                UpdateState.Available => new SolidColorBrush(Color.FromRgb(0xF2, 0xC2, 0x00)),
                UpdateState.UpToDate => new SolidColorBrush(Color.FromRgb(0x2E, 0xCC, 0x71)),
                _ => new SolidColorBrush(Color.FromRgb(0xE5, 0x48, 0x3B)),
            };
            _downloadUrl = s.State == UpdateState.Available ? s.Url : null;
            DownloadLine.Visibility = _downloadUrl != null ? Visibility.Visible : Visibility.Collapsed;
            CheckButton.IsEnabled = true;
        }

        private async void OnCheckClick(object sender, RoutedEventArgs e) => await RunCheckAsync();
        private void OnRepoClick(object sender, RoutedEventArgs e) => Open("https://github.com/Zulhardy/kelvolt-overlay");
        private void OnSupportClick(object sender, RoutedEventArgs e) => Open(AboutInfo.SupportPage);
        private void OnDownloadClick(object sender, RoutedEventArgs e) { if (_downloadUrl != null) Open(_downloadUrl); }

        internal static void Open(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }
    }
}
