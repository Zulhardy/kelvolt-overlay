using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The small card of the lessons, beside the overlay: the three to pick from, or the step of the one under way. It never takes the keyboard.</summary>
    public sealed class LessonCard : Window
    {
        /// <summary>The gap it leaves beside what it stands by.</summary>
        public const double Away = 12;
        private readonly StackPanel _lines = new StackPanel();
        private string _showing = "";

        public LessonCard()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Focusable = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Title = "KelVolt lesson";
            var box = new Border { Width = 270, Padding = new Thickness(14, 12, 14, 12), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Child = _lines };
            MenuTheme.Attach(box);
            box.SetResourceReference(Border.BackgroundProperty, "Card");
            box.SetResourceReference(Border.BorderBrushProperty, "Edge");
            Content = box;
            SourceInitialized += (_, __) => ClickThrough.KeepFocusElsewhere(this);
        }

        /// <summary>Show me was clicked.</summary>
        public event Action<Lesson>? Wanted;

        /// <summary>Back to lessons was clicked in one.</summary>
        public event Action? Stopped;

        /// <summary>The card is not wanted any more: Not now, or Close.</summary>
        public event Action? Dismissed;

        /// <summary>The buttons on it now, by their accessible names.</summary>
        public IReadOnlyList<Button> Buttons { get; private set; } = Array.Empty<Button>();

        /// <summary>What it says, for tests.</summary>
        public string Words { get; private set; } = "";

        public void ShowOffer(IReadOnlyCollection<Lesson> learnt)
        {
            bool all = learnt.Count == Enum.GetValues<Lesson>().Length;
            if (!Begin("offer " + string.Join(",", learnt.OrderBy(l => l)))) return;
            Head(all ? "That is all. Enjoy!" : "Three things worth knowing");
            foreach (var lesson in Enum.GetValues<Lesson>())
            {
                var row = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
                if (!learnt.Contains(lesson))
                {
                    var show = Add("Show me", $"Show me: {Lessons.Title(lesson)}", () => Wanted?.Invoke(lesson), primary: true);
                    DockPanel.SetDock(show, Dock.Right);
                    row.Children.Add(show);
                }
                row.Children.Add(Text((learnt.Contains(lesson) ? "✓ " : "") + Lessons.Title(lesson), 13));
                _lines.Children.Add(row);
            }
            var foot = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            foot.Children.Add(Add(all ? "Close" : "Not now", null, () => Dismissed?.Invoke()));
            var also = Text("Also in Help", 12, secondary: true);
            also.Margin = new Thickness(10, 0, 0, 0);
            foot.Children.Add(also);
            _lines.Children.Add(foot);
        }

        public void ShowStep(Lesson lesson, string words)
        {
            if (!Begin("step " + lesson + words)) return;
            Head(Lessons.Title(lesson));
            _lines.Children.Add(Text(words, 13));
            Foot("\u2039 Back to lessons", () => Stopped?.Invoke());
        }

        /// <summary>The end of a lesson that was asked for in Help.</summary>
        public void ShowDone(Lesson lesson)
        {
            if (!Begin("done " + lesson)) return;
            Head(Lessons.Title(lesson));
            _lines.Children.Add(Text("✓ That is it!", 13));
            Foot("Close", () => Dismissed?.Invoke());
        }

        /// <summary>Beside the overlay, clear of it and of every menu; in a corner of the screen when there is no room.</summary>
        public static Point Place(Size card, Rect overlay, IReadOnlyList<Rect> menus, Rect area)
        {
            var taken = menus.Prepend(overlay).Where(r => !r.IsEmpty).ToList();
            foreach (var by in taken)
                foreach (var spot in new[] { new Point(by.Right + Away, by.Top), new Point(by.Left - Away - card.Width, by.Top),
                    new Point(by.Left, by.Bottom + Away), new Point(by.Left, by.Top - Away - card.Height) })
                {
                    var at = new Rect(spot, card);
                    if (area.Contains(at) && !taken.Any(t => t.IntersectsWith(at))) return spot;
                }
            return new Point(area.Right - card.Width - Away, area.Top + Away);
        }

        /// <summary>False when this is on it already: a button under the pointer is then left as it is.</summary>
        private bool Begin(string what)
        {
            if (what == _showing) return false;
            _showing = what;
            _lines.Children.Clear();
            Buttons = new List<Button>();
            Words = "";
            return true;
        }

        private void Head(string words)
        {
            var head = Text(words, 14);
            head.FontWeight = FontWeights.SemiBold;
            head.Margin = new Thickness(0, 0, 0, 4);
            _lines.Children.Add(head);
        }

        private void Foot(string words, Action click)
        {
            var button = Add(words, null, click);
            button.HorizontalAlignment = HorizontalAlignment.Left;
            button.Margin = new Thickness(0, 10, 0, 0);
            _lines.Children.Add(button);
        }

        private Button Add(string words, string? name, Action click, bool primary = false)
        {
            var button = new Button { Content = words, Padding = new Thickness(10, 3, 10, 3), VerticalAlignment = VerticalAlignment.Center };
            if (primary) button.SetResourceReference(StyleProperty, "PrimaryButton");
            AutomationProperties.SetName(button, name ?? words);
            button.Click += (_, __) => click();
            ((List<Button>)Buttons).Add(button);
            return button;
        }

        private TextBlock Text(string words, double size, bool secondary = false)
        {
            Words += InlineText.Plain(words) + "\n";
            var text = new TextBlock { FontSize = size, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            InlineText.Fill(text, words);
            text.SetResourceReference(TextBlock.ForegroundProperty, secondary ? "Secondary" : "Text");
            return text;
        }
    }
}
