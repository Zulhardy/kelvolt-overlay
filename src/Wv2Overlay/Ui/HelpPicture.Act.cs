using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// What the pointer does in a step, one thing after another: it comes to the overlay, rests, clicks, and then what came of it is shown.
    /// A picture that does not move is shown as it is when all that is done.
    /// </summary>
    public sealed partial class HelpPicture
    {
        private const double TravelSeconds = 1.2, LookSeconds = 1.4, ResultSeconds = 2.6;

        private readonly Queue<(double After, Action Do, bool MovingOnly)> _story = new();
        private readonly DispatcherTimer _beat = new DispatcherTimer();
        private double _length;      // of the step's story, in seconds

        private readonly StackPanel _keys = new StackPanel();
        private Border _rightClick = null!, _grip = null!;

        private void AddActing()
        {
            _beat.Tick += (_, __) => Beat();
            Unloaded += (_, __) => _beat.Stop();
            _rightClick = new Border { Opacity = 0, Background = Yellow, CornerRadius = new CornerRadius(3), Padding = new Thickness(5, 1, 5, 2), Child = new TextBlock { Text = "Right-click", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Dark } };
            _grip = new Border { Opacity = 0, Background = Dark, BorderBrush = Blue, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2, 8, 3), Child = new TextBlock { Text = "\u283F Move", FontSize = 11, Foreground = Words } };
        }

        /// <summary>The next thing to happen, so long after the one before it.</summary>
        private void Later(double after, Action act) => Add(after, act, false);

        /// <summary>One that a still picture leaves out: it stays at what was done, not at what came after.</summary>
        private void WhenMoving(double after, Action act) => Add(after, act, true);

        private void Add(double after, Action act, bool movingOnly)
        {
            _story.Enqueue((after, act, movingOnly));
            _length += after;
        }

        /// <summary>Forgets what was still to happen.</summary>
        private void Cut()
        {
            _beat.Stop();
            _story.Clear();
            _length = 0;
            _keys.Children.Clear();
            _rightClick.Opacity = _grip.Opacity = 0;
        }

        private void Play()
        {
            if (_glides) { Schedule(); return; }
            while (_story.Count > 0)
            {
                var (_, act, movingOnly) = _story.Dequeue();
                if (movingOnly) continue;
                act();
                Flush();
            }
        }

        private void Schedule()
        {
            if (_story.Count == 0) return;
            _beat.Interval = TimeSpan.FromSeconds(_story.Peek().After);
            _beat.Start();
        }

        private void Beat()
        {
            _beat.Stop();
            if (_story.Count == 0) return;
            _story.Dequeue().Do();
            Flush();
            Schedule();
        }

        /// <summary>Lets everything that was moved go to its place.</summary>
        private void Flush()
        {
            foreach (var ((element, what), to) in _goals) Animate(element, what, to);
            _goals.Clear();
        }

        // ---- the pointer ----

        /// <summary>The pointer is here as the step starts, without coming from anywhere.</summary>
        private void Rest(double x = 478, double y = 176)
        {
            foreach (var what in new[] { Canvas.LeftProperty, Canvas.TopProperty })
            {
                _goals.Remove((_mouse, what));
                _mouse.BeginAnimation(what, null);
            }
            Place(_mouse, x, y);
            NoRing();
        }

        private void NoRing()
        {
            _ring.BeginAnimation(OpacityProperty, null);
            _ring.Opacity = 0;
        }

        /// <summary>The button is held down and goes there, the ring with it.</summary>
        private void Drag(double x, double y)
        {
            Move(_mouse, x, y);
            _ring.BeginAnimation(OpacityProperty, null);
            Move(_ring, x - 13, y - 13);
            _ring.Opacity = 0.9;
        }

        private void Press(double x, double y)
        {
            Point(x, y, false);
            _ring.Opacity = 0.9;
        }

        private static (double X, double Y) TileAt((double X, double Y) slot, double panelX = Left) => (panelX + slot.X + TileWidth / 2, Top + slot.Y + TileHeight / 2);

        private void PointAtTile((double X, double Y) slot, bool click, double panelX = Left)
        {
            var (x, y) = TileAt(slot, panelX);
            Point(x, y, click);
        }

        /// <summary>The pointer comes to the overlay, and its title bar and settings button appear.</summary>
        private void MouseOver(double panelX = Left, bool wrench = true)
        {
            Rest();
            Fade(_title, 0);
            Fade(_wrench, 0);
            Later(0.5, () =>
            {
                Point(panelX + 232, Top + 88, false);
                Fade(_title, 1);
                if (wrench) Fade(_wrench, 1);
            });
        }

        private static double Half => NumberTab.Side * TitleScale / 2;

        /// <summary>Mouse over the overlay, then click the settings button beside it.</summary>
        private void ClickSettings(Action opened, double panelX = Left)
        {
            MouseOver(panelX);
            Later(TravelSeconds, () => Point(panelX - Half - 5, Top + Half, true));
            Later(LookSeconds, () => { _wrench.Child = _litWrench; opened(); });
        }

        /// <summary>Mouse over the overlay, then click a button of the title bar.</summary>
        private void ClickTitle(int icon, Action done, double panelX = Left)
        {
            MouseOver(panelX, wrench: false);
            Later(TravelSeconds, () => PointAtIcon(icon, panelX));
            Later(LookSeconds, done);
        }

        /// <summary>Right-click there; then the menu that opens.</summary>
        private void RightClickAt(double x, double y, Action opened)
        {
            Rest();
            Later(0.5, () => Point(x, y, true));
            Later(0.9, () => { Place(_rightClick, x + 18, y - 22); _rightClick.Opacity = 1; });
            Later(LookSeconds, () => { _rightClick.Opacity = 0; opened(); });
        }

        /// <summary>A click on a menu of Settings, in the list at the side of the window.</summary>
        private void OpenPage(string name, Action opened)
        {
            var rows = new[] { "Overlays", "Appearance", "Alarms and alerts", "Controls", "Help", "About" }.Select(Line).ToArray();
            var list = new StackPanel { Width = 220 };
            foreach (var row in rows) list.Children.Add(row);
            var chosen = rows.First(r => r.Text == name);
            Rest();
            Zoom(Sheet(list), chosen, 1.05, 0.45);
            Later(LookSeconds, () => chosen.SetResourceReference(Control.BackgroundProperty, "Hover"));
            Later(0.5, opened);
        }

        // ---- keys ----

        /// <summary>The keys of a shortcut beside the overlay, going down one step later; then what they did, with the note the app shows.</summary>
        private void PressKeys(string keys, string note, Action done)
        {
            var caps = new List<Border>();
            foreach (var key in keys.Split('+'))
            {
                var cap = new Border { Background = Card, BorderBrush = Edge, BorderThickness = new Thickness(1, 1, 1, 3), CornerRadius = new CornerRadius(5), Margin = new Thickness(0, 0, 0, 4), Padding = new Thickness(10, 2, 10, 3), MinWidth = 74,
                    Child = new TextBlock { Text = key, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Words, TextAlignment = TextAlignment.Center } };
                caps.Add(cap);
                _keys.Children.Add(cap);
            }
            _mouse.Opacity = 0;
            NoRing();
            Later(0.9, () => { foreach (var cap in caps) { cap.Background = Blue; ((TextBlock)cap.Child).Foreground = Dark; } });
            Later(0.5, () => { done(); if (note.Length > 0) Note(note); });
        }

        private void Note(string words)
        {
            ((TextBlock)_note.Child).Text = words;
            _note.Opacity = 1;
        }
    }
}
