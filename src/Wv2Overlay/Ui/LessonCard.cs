using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>The small card of the lessons, beside the overlay: the three to pick from, or the step of the one under way. It never takes the keyboard.</summary>
    public sealed class LessonCard : Window
    {
        /// <summary>The gap it leaves to the overlay: a title bar fits in it.</summary>
        public const double Past = 48;
        /// <summary>Between the longest name of a lesson and its Show me.</summary>
        private const double Wide = 300;
        private readonly StackPanel _lines = new StackPanel();
        private string _showing = "";

        public LessonCard()
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ResizeMode = ResizeMode.NoResize;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; Focusable = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Title = "KelVolt lesson";
            var box = new Border { Width = Wide, Padding = new Thickness(14, 12, 14, 12), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Child = _lines };
            MenuTheme.Attach(box);
            box.SetResourceReference(Border.BackgroundProperty, "Card");
            box.SetResourceReference(Border.BorderBrushProperty, "Edge");
            Content = box;
            SourceInitialized += (_, __) => ClickThrough.KeepFocusElsewhere(this);
        }

        /// <summary>Show me was clicked.</summary>
        public event Action<Lesson>? Wanted;

        /// <summary>Back to lesson, or Close, was clicked in one.</summary>
        public event Action? Stopped;

        /// <summary>The card is not wanted any more: Not now, or Close.</summary>
        public event Action? Dismissed;

        /// <summary>Reset lessons was clicked: the ticks go.</summary>
        public event Action? ResetWanted;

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
                var name = Text((learnt.Contains(lesson) ? "✓ " : "") + Lessons.Title(lesson), 13);
                name.Margin = new Thickness(0, 0, 14, 0);
                row.Children.Add(name);
                _lines.Children.Add(row);
            }
            var foot = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            foot.Children.Add(Add(all ? "Close" : "Not now", null, () => Dismissed?.Invoke()));
            if (learnt.Count > 0)
            {
                var reset = Add("Reset lessons", null, () => ResetWanted?.Invoke());
                reset.Margin = new Thickness(8, 0, 0, 0);
                foot.Children.Add(reset);
            }
            var also = Text("Also in Help", 12, secondary: true);
            also.Margin = new Thickness(10, 0, 0, 0);
            foot.Children.Add(also);
            _lines.Children.Add(foot);
        }

        public void ShowStep(Lesson lesson, string words, bool fromHelp = false)
        {
            if (!Begin("step " + lesson + words + fromHelp)) return;
            Head(Lessons.Title(lesson));
            _lines.Children.Add(Text(words, 13));
            // the three on the card are one starter lesson to go back to; one asked for in Help stands on its own
            Foot(fromHelp ? "Close" : "\u2039 Back to lesson", () => Stopped?.Invoke());
        }

        /// <summary>The end of a lesson that was asked for in Help.</summary>
        public void ShowDone(Lesson lesson)
        {
            if (!Begin("done " + lesson)) return;
            Head(Lessons.Title(lesson));
            _lines.Children.Add(Text("✓ That is it!", 13));
            Foot("Close", () => Dismissed?.Invoke());
        }

        /// <summary>
        /// Below the overlay, past where its title bar stands; above it where there is no room below; beside it where there is none either. Only the overlay decides,
        /// so it stays put as menus and the title bar come and go.
        /// </summary>
        public static Point Place(Size card, Rect overlay, Rect area)
        {
            double left = Math.Max(area.Left, Math.Min(overlay.Left, area.Right - card.Width));
            if (overlay.Bottom + Past + card.Height <= area.Bottom) return new Point(left, overlay.Bottom + Past);
            if (overlay.Top - Past - card.Height >= area.Top) return new Point(left, overlay.Top - Past - card.Height);
            double top = Math.Max(area.Top, Math.Min(overlay.Top, area.Bottom - card.Height));
            return new Point(overlay.Right + Past + card.Width <= area.Right ? overlay.Right + Past : Math.Max(area.Left, overlay.Left - Past - card.Width), top);
        }

        /// <summary>Where it stands while a menu lies over its place: the nearest spot clear of the menu, and its own place when there is none.</summary>
        public static Point Aside(Rect card, Rect menu, Rect area)
        {
            if (!card.IntersectsWith(menu)) return card.Location;
            const double gap = 12;
            var spots = new[]
            {
                new Point(menu.Right + gap, card.Y), new Point(menu.Left - gap - card.Width, card.Y),
                new Point(card.X, menu.Bottom + gap), new Point(card.X, menu.Top - gap - card.Height),
            };
            return spots.Where(p => area.Contains(new Rect(p, card.Size))).OrderBy(p => (p - card.Location).Length).DefaultIfEmpty(card.Location).First();
        }

        private Point? _at;

        /// <summary>Puts it there; on the screen already, it glides there.</summary>
        public void MoveTo(Point to)
        {
            if (IsVisible && _at == to) return;
            var from = IsVisible && _at != null ? new Point(Left, Top) : to;
            _at = to;
            Slide(LeftProperty, from.X, to.X);
            Slide(TopProperty, from.Y, to.Y);
            if (!IsVisible) Show();
        }

        private void Slide(DependencyProperty what, double from, double to)
        {
            BeginAnimation(what, null);
            SetValue(what, to);
            if (from != to && Motion.On) BeginAnimation(what, new DoubleAnimation(from, to, Motion.Open) { EasingFunction = new CubicEase(), FillBehavior = FillBehavior.Stop });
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
