using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>The Help page of the settings window: the topics of <see cref="HelpGuide"/> to search and pick from, and one topic at a time with its moving picture.</summary>
    public partial class HelpView : UserControl
    {
        private readonly DispatcherTimer _next = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.6) };
        private readonly List<Button> _categories = new();      // drawn once, as searching takes them away and back
        private HelpSection? _open;      // the category whose topics are listed below the pictures
        private readonly List<ButtonBase> _shown = new();
        private readonly List<(FrameworkElement Row, Border? Number)> _steps = new();
        private (string Show, string Lock, string Next, string Pieces, string Settings) _keys = ("", "", "", "", "");
        private HelpTimes _times = new HelpTimes();
        private double _listAt;      // where the list was scrolled to when a topic was opened

        public HelpView()
        {
            InitializeComponent();
            _next.Tick += (_, __) => Advance();
            // the pictures are only made, and only move, while somebody can see them
            IsVisibleChanged += (_, __) => { if (IsVisible && Host.Children.Count == 0) List(); SetTimer(); };
        }

        /// <summary>The button of a topic for a page of Settings was clicked.</summary>
        public event Action<SettingsPage>? PageWanted;

        /// <summary>A "Show me" link under an answer: the page it is on, and the option.</summary>
        public event Action<SettingsPage, string>? OptionWanted;

        /// <summary>The questions under the steps of the topic being read.</summary>
        internal IReadOnlyList<(string Text, Button Question, FrameworkElement Answer, Hyperlink? Link)> Questions => _questions;

        private readonly List<(string Text, Button Question, FrameworkElement Answer, Hyperlink? Link)> _questions = new();
        private readonly HashSet<string> _unfolded = new();      // by question, so they stay open when the text is written again

        /// <summary>The button of a topic about the readings of an overlay.</summary>
        public event Action? ReadingsWanted;

        /// <summary>Show me was clicked on a topic that has a lesson.</summary>
        public event Action<Lesson>? LessonWanted;

        /// <summary>The card of the three starter lessons was asked for again.</summary>
        public event Action? StarterWanted;

        /// <summary>The topics to pick from now, as buttons whose Tag is the topic.</summary>
        public IReadOnlyList<ButtonBase> Shown => _shown;

        /// <summary>The pictures of the categories, as buttons whose Tag is the section.</summary>
        public IReadOnlyList<ButtonBase> Categories => _categories;

        /// <summary>The topic being read; null on the start page.</summary>
        public HelpTopic? Topic { get; private set; }

        public HelpPicture? Picture { get; private set; }

        /// <summary>The step the picture shows.</summary>
        public int Step { get; private set; }

        /// <summary>True when the picture goes from step to step by itself.</summary>
        public bool Playing { get; private set; }

        /// <summary>True while it really does: not while the page is out of sight.</summary>
        public bool Moving => _next.IsEnabled;

        /// <summary>The rows of the topic's steps; buttons when there is a picture to show them in.</summary>
        public IReadOnlyList<FrameworkElement> StepRows => _steps.Select(s => s.Row).ToList();

        /// <summary>Names the user's own hotkeys in the steps; empty means that hotkey is off.</summary>
        public void SetHotkeys(string show, string @lock, string next = "", string pieces = "", string settings = "")
        {
            if (_keys == (show, @lock, next, pieces, settings)) return;
            _keys = (show, @lock, next, pieces, settings);
            WriteSteps();
        }

        /// <summary>Names the times set in Settings in the steps.</summary>
        public void SetTimes(HelpTimes times)
        {
            if (_times == times) return;
            _times = times;
            if (Picture != null) Picture.Wait = times.Wait;
            WriteSteps();
        }

        // ---- the start page ----

        private void OnSearch(object sender, TextChangedEventArgs e)
        {
            SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            ClearSearch.Visibility = SearchBox.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            List();
        }

        private void OnClearSearch(object sender, RoutedEventArgs e)
        {
            SearchBox.Clear();
            SearchBox.Focus();      // ready for another word
        }

        private void OnSearchKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Escape || SearchBox.Text.Length == 0) return;
            SearchBox.Clear();
            e.Handled = true;
        }

        /// <summary>The pictures of the categories with the open one's topics below; while searching, every topic found, under its category.</summary>
        private void List()
        {
            _shown.Clear();
            foreach (var grid in Host.Children.OfType<UniformGrid>()) grid.Children.Clear();      // the pictures are used again
            Host.Children.Clear();
            if (SearchBox.Text.Length == 0)
            {
                if (_categories.Count == 0) _categories.AddRange(HelpGuide.Sections.Select((section, i) => Category(section, i)));
                var grid = new UniformGrid { Columns = 3, Margin = new Thickness(-4, 4, -4, 4) };
                foreach (var card in _categories)
                {
                    card.SetResourceReference(StyleProperty, card.Tag == _open ? "PictureOn" : "Picture");
                    grid.Children.Add(card);
                }
                Host.Children.Add(grid);
                if (_open != null) Rows(_open.Title, _open.Topics);
            }
            else
                foreach (var section in HelpGuide.Sections)
                {
                    var found = section.Topics.Where(t => t.Matches(SearchBox.Text)).ToList();
                    if (found.Count > 0) Rows(section.Title, found);
                }
            NothingText.Visibility = SearchBox.Text.Length > 0 && _shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Rows(string title, IEnumerable<HelpTopic> topics)
        {
            Host.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 10, 0, 6) }.Ink("Secondary"));
            var rows = new StackPanel();
            foreach (var topic in topics)
            {
                var row = Pick(topic);
                rows.Children.Add(new Border { Style = (Style)FindResource("Line"), Child = row });
                _shown.Add(row);
            }
            Host.Children.Add(new Border { Style = (Style)FindResource("CardBox"), Child = rows });
        }

        private TextBlock Arrow()
        {
            var arrow = new TextBlock { Text = "›", Margin = new Thickness(8, 0, 2, 0) }.Ink("Secondary");
            DockPanel.SetDock(arrow, Dock.Right);
            return arrow;
        }

        private Button Category(HelpSection section, int place)
        {
            var words = new StackPanel
            {
                Children =
                {
                    new Viewbox { Child = new CategoryArt(place) },
                    new TextBlock { Text = section.Title, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 7, 2, 0) }.Ink("Text"),
                    new TextBlock { Text = $"{section.Topics.Length} topics", FontSize = 12, Margin = new Thickness(2, 0, 2, 2) }.Ink("Secondary"),
                },
            };
            var card = new Button { Content = words, Tag = section, Margin = new Thickness(4), Padding = new Thickness(6), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top };
            AutomationProperties.SetName(card, section.Title);
            card.Click += (_, __) =>
            {
                _open = _open == section ? null : section;      // the same one again folds it away
                List();
                card.Focus();
                if (_open != null) Host.Children.OfType<Border>().LastOrDefault()?.BringIntoView();
            };
            return card;
        }

        private Button Pick(HelpTopic topic)
        {
            var button = new Button { Style = (Style)FindResource("OpenLine"), Content = new DockPanel { Children = { Arrow(), new TextBlock { Text = topic.Title, TextWrapping = TextWrapping.Wrap } } }, Tag = topic, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(button, topic.Title);
            button.Click += (_, __) => Open(topic);
            return button;
        }

        // ---- a topic ----

        public void Open(HelpTopic topic)
        {
            var scroll = Scroll();
            if (Topic == null) _listAt = scroll?.VerticalOffset ?? 0;
            (Topic, Step) = (topic, 0);
            _unfolded.Clear();
            foreach (var point in Found(topic)) _unfolded.Add(point.Question);
            Playing = topic.Scene != HelpScene.None && SystemParameters.ClientAreaAnimation;      // off in Windows: only moves on when asked to
            TopicTitle.Text = topic.Title;
            Picture = topic.Scene == HelpScene.None ? null : new HelpPicture(topic.Scene) { Wait = _times.Wait };
            PictureHost.Child = Picture;
            PlayRow.Visibility = Picture == null ? Visibility.Collapsed : Visibility.Visible;
            PageButton.Visibility = topic.Page == null && !topic.Readings ? Visibility.Collapsed : Visibility.Visible;
            ShowMeButton.Visibility = topic.Lesson == null ? Visibility.Collapsed : Visibility.Visible;
            PageButton.Content = topic.Readings ? "Open readings" : $"Open the {(topic.Page == SettingsPage.Alerts ? "Alarms and alerts" : topic.Page.ToString())} menu";
            (StartPage.Visibility, TopicPage.Visibility) = (Visibility.Collapsed, Visibility.Visible);
            WriteSteps();
            Picture?.Show(topic.FrameOf(0), false);
            SetTimer();
            scroll?.ScrollToTop();
            BackButton.Focus();
        }

        private void OnBack(object sender, RoutedEventArgs e)
        {
            var from = Topic;
            (Topic, Picture, PictureHost.Child, Playing) = (null, null, null, false);
            SetTimer();
            (StartPage.Visibility, TopicPage.Visibility) = (Visibility.Visible, Visibility.Collapsed);
            UpdateLayout();      // the list is as long as it was before it can be scrolled
            Scroll()?.ScrollToVerticalOffset(_listAt);
            _shown.FirstOrDefault(b => ReferenceEquals(b.Tag, from))?.Focus();
        }

        private ScrollViewer? Scroll()
        {
            for (DependencyObject? at = this; at != null; at = VisualTreeHelper.GetParent(at)) if (at is ScrollViewer s) return s;
            return null;
        }

        private void Advance()
        {
            if (Window.GetWindow(this)?.WindowState == WindowState.Minimized) return;
            Go((Step + 1) % Topic!.Steps.Length);
        }

        private void Go(int step)
        {
            Step = step;
            Picture?.Show(Topic!.FrameOf(step), SystemParameters.ClientAreaAnimation);
            if (Picture != null && _next.IsEnabled) _next.Interval = Picture.Dwell;      // each step has its own length
            MarkStep();
        }

        private void OnPlay(object sender, RoutedEventArgs e)
        {
            Playing = !Playing;
            if (Playing) Advance();      // something happens at once
            SetTimer();
        }

        private void OnStarter(object sender, RoutedEventArgs e) => StarterWanted?.Invoke();

        private void OnShowMe(object sender, RoutedEventArgs e)
        {
            if (Topic?.Lesson is { } lesson) LessonWanted?.Invoke(lesson);
        }

        private void OnPage(object sender, RoutedEventArgs e) 
        {
            if (Topic is { Readings: true }) ReadingsWanted?.Invoke();
            else if (Topic?.Page is { } page) PageWanted?.Invoke(page);
        }

        private void OnIssuesClick(object sender, RoutedEventArgs e) => AboutView.Open(AboutInfo.IssuesPage);

        private void SetTimer()
        {
            _next.Stop();
            if (Picture != null) _next.Interval = Picture.Dwell;
            if (Playing && IsVisible) _next.Start();
            PlayButton.Content = Playing ? "Pause" : "Play";
        }

        /// <summary>Writes the steps again, for other hotkeys or times too; the reader keeps their place.</summary>
        private void WriteSteps()
        {
            if (Topic is not { } topic) return;
            StepHost.Children.Clear();
            _steps.Clear();
            for (int i = 0; i < topic.Steps.Length; i++)
            {
                int step = i;
                var number = new Border { Style = (Style)FindResource("StepNumber"), VerticalAlignment = VerticalAlignment.Top, Child = new TextBlock { Text = (i + 1).ToString(), Style = (Style)FindResource("StepText") } };
                var text = Rich(topic.Steps[i]);
                text.VerticalAlignment = VerticalAlignment.Center;
                FrameworkElement row = new DockPanel { Margin = new Thickness(6, 2, 6, 2), Children = { number, text } };
                if (Picture != null)
                {
                    var button = new Button { Style = (Style)FindResource("OpenLine"), Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch, Cursor = System.Windows.Input.Cursors.Hand };
                    AutomationProperties.SetName(button, $"Step {i + 1}. {string.Concat(text.Inlines.OfType<Run>().Select(r => r.Text))}");
                    button.Click += (_, __) => { Playing = false; Go(step); SetTimer(); };
                    row = button;
                }
                _steps.Add((row, Picture == null ? null : number));
                StepHost.Children.Add(new Border { CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 1, 0, 1), Child = row });
            }
            WritePoints(topic);
            MarkStep();
        }

        /// <summary>Found by a search: the questions that have one of its words open by themselves.</summary>
        private IEnumerable<HelpPoint> Found(HelpTopic topic)
        {
            var words = SearchBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var inSteps = InlineText.Plain(string.Join(" ", topic.Steps.Append(topic.Title)));
            var sought = words.Where(w => !inSteps.Contains(w, StringComparison.CurrentCultureIgnoreCase)).ToList();      // what the steps say is in sight already
            return topic.Points.Where(p => sought.Any(w => InlineText.Plain(p.Question + " " + p.Answer).Contains(w, StringComparison.CurrentCultureIgnoreCase)));
        }

        /// <summary>Under the steps: what everybody needs to know, then the questions.</summary>
        private void WritePoints(HelpTopic topic)
        {
            _questions.Clear();
            if (topic.Must.Length > 0)
            {
                var must = new Border { Child = Rich(topic.Must), CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(6, 10, 6, 2) };
                must.SetResourceReference(Border.BackgroundProperty, "WarningBack");
                must.SetResourceReference(Border.BorderBrushProperty, "Warning");
                StepHost.Children.Add(must);
            }
            if (topic.Points.Length == 0) return;
            StepHost.Children.Add(new TextBlock { Text = "Helpful tips", FontWeight = FontWeights.SemiBold, Margin = new Thickness(6, 12, 6, 6) }.Ink("Secondary"));
            var rows = new StackPanel();
            foreach (var point in topic.Points) rows.Children.Add(new Border { Style = (Style)FindResource("Line"), Child = Question(point) });
            StepHost.Children.Add(new Border { Style = (Style)FindResource("CardBox"), Child = rows });
        }

        private FrameworkElement Question(HelpPoint point)
        {
            var words = Rich(point.Question);
            string text = string.Concat(words.Inlines.OfType<Run>().Select(r => r.Text)).Replace("\u2060", "");
            var answer = new StackPanel { Margin = new Thickness(6, 0, 6, 8) };
            var body = Rich(point.Answer);
            body.Ink("Secondary");
            answer.Children.Add(body);
            Hyperlink? link = null;
            if (point.Page is { } page)
            {
                link = new Hyperlink(new Run($"Show me: {point.Link} \u2192"));
                link.SetResourceReference(TextElement.ForegroundProperty, "Accent");
                link.Click += (_, __) => OptionWanted?.Invoke(page, point.Link);
                answer.Children.Add(new TextBlock(link) { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0) });
            }
            var mark = new TextBlock { Margin = new Thickness(8, 0, 2, 0) }.Ink("Secondary");
            DockPanel.SetDock(mark, Dock.Right);
            var question = new Button { Style = (Style)FindResource("OpenLine"), Content = new DockPanel { Children = { mark, words } }, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(question, text);
            void Set(bool open)
            {
                answer.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
                mark.Text = open ? "\u2304" : "\u203A";
                AutomationProperties.SetHelpText(question, open ? "Open" : "Closed");
                if (open) _unfolded.Add(point.Question); else _unfolded.Remove(point.Question);
            }
            question.Click += (_, __) => Set(answer.Visibility != Visibility.Visible);
            Set(_unfolded.Contains(point.Question));
            _questions.Add((text, question, answer, link));
            return new StackPanel { Children = { question, answer } };
        }

        /// <summary>Shows which step the picture is at.</summary>
        private void MarkStep()
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                if (_steps[i].Number is not { } number) continue;
                bool now = i == Step;
                if (now) number.SetResourceReference(Border.BackgroundProperty, "Accent"); else number.ClearValue(Border.BackgroundProperty);
                var row = (Border)StepHost.Children[i];
                if (now) row.SetResourceReference(Border.BackgroundProperty, "Card"); else row.Background = null;
            }
        }

        /// <summary>Text with its **marked** parts in bold. Word joiners keep a hotkey on one line.</summary>
        private TextBlock Rich(string text)
        {
            static string Key(string keys, string what) => keys.Length > 0 ? $"**{keys.Replace("+", "\u2060+\u2060")}**" : $"the {what} hotkey (off now)";
            text = _times.Fill(text).Replace("{show}", Key(_keys.Show, "show/hide")).Replace("{lock}", Key(_keys.Lock, "lock")).Replace("{next}", Key(_keys.Next, "next overlay"))
                .Replace("{pieces}", Key(_keys.Pieces, "one overlay")).Replace("{settings}", Key(_keys.Settings, "Settings"));
            var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
            InlineText.Fill(block, text);
            return block;
        }
    }
}
