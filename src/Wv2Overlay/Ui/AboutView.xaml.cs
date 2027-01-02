using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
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
            VersionText.Text = $"Version {AboutInfo.Version} · by {AboutInfo.Author} · MIT licence";
            CreditCount.Text = AboutInfo.Credits.Count + " projects";
            foreach (var credit in AboutInfo.Credits) CreditList.Children.Add(Line(credit));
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
            StatusText.Ink("Secondary");
            StatusText.Text = "Checking…";
            DownloadLine.Visibility = Visibility.Collapsed;
            ShowNotes(null, "");
            var s = await _check(AboutInfo.Version);
            StatusText.Text = s.Message;
            StatusText.Ink(s.State switch { UpdateState.Available => "Warning", UpdateState.UpToDate => "Good", _ => "Danger" });
            _downloadUrl = s.State == UpdateState.Available ? s.Url : null;
            DownloadLine.Visibility = _downloadUrl != null ? Visibility.Visible : Visibility.Collapsed;
            ShowNotes(s.Notes, s.Details);
            CheckButton.IsEnabled = true;
        }

        private void ShowNotes(IReadOnlyList<NoteLine>? notes, string details)
        {
            DetailsText.Text = details;
            DetailsText.Visibility = details.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            NotesPanel.Children.Clear();
            foreach (var line in notes ?? Array.Empty<NoteLine>()) NotesPanel.Children.Add(Line(line, first: NotesPanel.Children.Count == 0));
            NotesLine.Visibility = NotesPanel.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            NotesScroll.ScrollToTop();
        }

        /// <summary>At the end of the notes the wheel goes on with the page; left alone the box would keep it.</summary>
        private void OnNotesWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta > 0 ? NotesScroll.VerticalOffset > 0 : NotesScroll.VerticalOffset < NotesScroll.ScrollableHeight) return;
            e.Handled = true;
            NotesLine.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent });
        }

        private UIElement Line(Credit credit)
        {
            var link = new Hyperlink(new Run(credit.Project)) { ToolTip = "Opens " + credit.Url.Replace("https://", "") + " in your browser" };
            link.Click += (_, __) => Open(credit.Url);
            var name = new TextBlock(link);
            if (credit.Author.Length > 0) name.Inlines.Add(new Run(" by " + credit.Author));
            var what = new TextBlock { Text = credit.What, FontSize = 12, TextWrapping = TextWrapping.Wrap }.Ink("Secondary");
            return new Border { Style = (Style)FindResource("SubLine"), Child = new StackPanel { Children = { name, what } } };
        }

        private static UIElement Line(NoteLine line, bool first)
        {
            var text = new TextBlock { Text = line.Text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 2) };
            if (line.Kind == NoteKind.Heading) { text.FontWeight = FontWeights.SemiBold; text.Margin = new Thickness(0, first ? 0 : 10, 0, 2); }
            if (line.Kind != NoteKind.Bullet) return text;
            var row = new DockPanel { Margin = new Thickness(4 + 16 * line.Level, 0, 0, 0) };
            row.Children.Add(new TextBlock { Text = "•", Width = 14, Margin = text.Margin });
            row.Children.Add(text);
            return row;
        }

        public event Action? ExportWanted;
        public event Action? ImportWanted;
        public event Action? CrashExportWanted;

        /// <summary>The buttons come with something to answer them.</summary>
        public void ShowTransfer(bool crashes)
        {
            TransferCard.Visibility = Visibility.Visible;
            TransferNote.Visibility = Visibility.Collapsed;
            CrashNote.Visibility = Visibility.Collapsed;
            CrashExportButton.IsEnabled = crashes;
        }

        /// <summary>How the last export went.</summary>
        public void ShowExported(string? problem) => Saved(TransferNote, problem);

        public void ShowCrashExported(string? problem) => Saved(CrashNote, problem);

        private static void Saved(TextBlock note, string? problem)
        {
            note.Text = problem == null ? "\u2713 Saved" : "Unable to save: " + problem;
            note.Ink(problem == null ? "Good" : "Danger");
            note.Visibility = Visibility.Visible;
        }

        private void OnExportClick(object sender, RoutedEventArgs e) => ExportWanted?.Invoke();
        private void OnExportCrashClick(object sender, RoutedEventArgs e) => CrashExportWanted?.Invoke();
        private void OnImportClick(object sender, RoutedEventArgs e) => ImportWanted?.Invoke();

        private async void OnCheckClick(object sender, RoutedEventArgs e) => await RunCheckAsync();
        private void OnRepoClick(object sender, RoutedEventArgs e) => Open("https://github.com/Zulhardy/kelvolt-overlay");
        private void OnIssuesClick(object sender, RoutedEventArgs e) => Open(AboutInfo.IssuesPage);
        private void OnSupportClick(object sender, RoutedEventArgs e) => Open(AboutInfo.SupportPage);
        private void OnDownloadClick(object sender, RoutedEventArgs e) { if (_downloadUrl != null) Open(_downloadUrl); }

        internal static void Open(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }
    }
}
