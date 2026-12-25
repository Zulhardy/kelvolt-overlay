using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The Help page of the settings window: the topics of <see cref="HelpGuide"/>, one open at a time.</summary>
    public partial class HelpView : UserControl
    {
        private readonly List<Expander> _topics = new List<Expander>();
        private (string Show, string Lock) _keys = ("", "");
        private HelpTimes _times = new HelpTimes();

        public HelpView()
        {
            InitializeComponent();
            Build();
        }

        /// <summary>The link under a topic was clicked.</summary>
        public event Action<SettingsPage>? PageWanted;

        public IReadOnlyList<Expander> Topics => _topics;

        /// <summary>Names the user's own hotkeys in the steps; empty means that hotkey is off.</summary>
        public void SetHotkeys(string show, string @lock)
        {
            if (_keys == (show, @lock)) return;
            _keys = (show, @lock);
            Build();
        }

        /// <summary>Names the times set in Settings in the steps.</summary>
        public void SetTimes(HelpTimes times)
        {
            if (_times == times) return;
            _times = times;
            Build();
        }

        private void Build()
        {
            int open = Math.Max(0, _topics.FindIndex(t => t.IsExpanded));   // the first topic to start with
            _topics.Clear();
            Host.Children.Clear();
            foreach (var section in HelpGuide.Sections)
            {
                Host.Children.Add(new TextBlock { Text = section.Title, FontWeight = FontWeights.SemiBold, Foreground = Secondary, Margin = new Thickness(2, Host.Children.Count == 0 ? 0 : 10, 0, 6) });
                foreach (var topic in section.Topics)
                {
                    var expander = new Expander { Header = topic.Title, Content = Body(topic), IsExpanded = _topics.Count == open, Margin = new Thickness(0, 0, 0, 6) };
                    expander.Expanded += (_, __) => { foreach (var other in _topics) if (other != expander) other.IsExpanded = false; };
                    _topics.Add(expander);
                    Host.Children.Add(expander);
                }
            }
        }

        private void OnIssuesClick(object sender, RoutedEventArgs e) => AboutView.Open(AboutInfo.IssuesPage);

        private Brush Secondary => (Brush)FindResource("Secondary");

        private UIElement Body(HelpTopic topic)
        {
            var body = new StackPanel { Margin = new Thickness(14, 2, 0, 6) };
            for (int i = 0; i < topic.Steps.Length; i++)
            {
                var number = new Border { Style = (Style)FindResource("StepNumber"), VerticalAlignment = VerticalAlignment.Top, Child = new TextBlock { Text = (i + 1).ToString(), Style = (Style)FindResource("StepText") } };
                var text = Rich(topic.Steps[i]);
                text.VerticalAlignment = VerticalAlignment.Center;
                body.Children.Add(new DockPanel { Margin = new Thickness(0, 5, 0, 5), Children = { number, text } });
            }
            if (topic.Note.Length > 0)
            {
                var note = Rich(topic.Note);
                note.Foreground = Secondary;
                note.Margin = new Thickness(36, 4, 0, 4);
                body.Children.Add(note);
            }
            if (topic.Page is { } page)
            {
                var link = new Hyperlink(new Run($"Open the {PageName(page)} page")) { Foreground = new SolidColorBrush(Color.FromRgb(0x5D, 0xAD, 0xE2)) };
                link.Click += (_, __) => PageWanted?.Invoke(page);
                body.Children.Add(new TextBlock(link) { Margin = new Thickness(36, 4, 0, 4) });
            }
            return body;
        }

        private static string PageName(SettingsPage page) => page == SettingsPage.Boxes ? "Readings" : page.ToString();

        /// <summary>Text with its **marked** parts in bold. Word joiners keep a hotkey on one line.</summary>
        private TextBlock Rich(string text)
        {
            static string Key(string keys, string what) => keys.Length > 0 ? $"**{keys.Replace("+", "\u2060+\u2060")}**" : $"the {what} hotkey (off now)";
            text = _times.Fill(text).Replace("{show}", Key(_keys.Show, "show/hide")).Replace("{lock}", Key(_keys.Lock, "lock"));
            var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
            var parts = text.Split("**");
            for (int i = 0; i < parts.Length; i++)
                block.Inlines.Add(new Run(parts[i]) { FontWeight = i % 2 == 1 ? FontWeights.SemiBold : FontWeights.Normal });
            return block;
        }
    }
}
