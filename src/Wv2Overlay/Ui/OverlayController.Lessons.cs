using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Wv2Overlay.Display;

namespace Wv2Overlay.Ui
{
    /// <summary>The three lessons: offered once after the first overlay is deployed, and started from Help at any time. Nothing of this is saved.</summary>
    public sealed partial class OverlayController
    {
        private readonly HashSet<Lesson> _learnt = new();
        private LessonRun? _lesson;
        private LessonCard? _card;
        private readonly List<LessonRing> _rings = new();
        private DispatcherTimer? _lessonTimer;
        private bool _offerWaits, _fromHelp, _lessonHolds;
        private readonly Dictionary<MainWindow, (Point Was, Point To)> _madeWay = new();
        private Mark _marked;
        private Rect _cardHome;

        /// <summary>The card of the lessons while it is on the screen.</summary>
        internal LessonCard? Card => _card is { IsVisible: true } ? _card : null;

        /// <summary>The rings around what to click while they are on the screen, and the first of them.</summary>
        internal IReadOnlyList<LessonRing> Rings => _rings.Where(r => r.IsVisible).ToList();
        internal LessonRing? Ring => Rings.FirstOrDefault();

        /// <summary>The first overlay was deployed: the lessons are offered once nothing else is being said or done.</summary>
        private void OfferLessons()
        {
            _learnt.Clear();
            _window.Pieces.FirstMoved = null;      // from this deploy on
            (_offerWaits, _fromHelp) = (true, false);
            WatchLessons();
        }

        internal void StartLesson(Lesson lesson, bool fromHelp)
        {
            if (fromHelp)
            {
                LeaveHelp();
                _fromHelp = true;
            }
            _offerWaits = false;
            if (lesson != Lesson.Lock && _locked) SetLocked(false);      // a locked overlay takes no click
            _lesson = new LessonRun(lesson);
            WatchLessons();
            LessonTick();
        }

        /// <summary>Asked for in Help: the card of the three comes back, none of them ticked.</summary>
        internal void ShowStarter()
        {
            LeaveHelp();
            EndRun();
            if (_locked) SetLocked(false);      // the card is put away while the game is on
            OfferLessons();
            LessonTick();
        }

        /// <summary>Puts Settings on the taskbar and has the overlay on the screen.</summary>
        private void LeaveHelp()
        {
            _menus.Close();
            _editor?.Column?.Close();
            bool hold = !_window.IsVisible || _vm.Alerts.On;
            if (hold) _lessonHolds = true;
            if (_editor != null && _editor.WindowState != WindowState.Minimized)
            {
                _editor.WindowState = WindowState.Minimized;
                _minimizedForLesson = true;
            }
            if (hold) KeepShown();
        }

        /// <summary>No lesson is under way any more.</summary>
        private void EndRun() => (_lesson, _marked) = (null, Mark.None);

        /// <summary>Back to the card of the three; a lesson asked for in Help is just closed.</summary>
        private void StopLesson()
        {
            if (_locked) SetLocked(false);      // not left locked halfway through
            if (_lesson?.TriedAlerts == true && _vm.Alerts.On) ToggleAlerts();      // nor with alerts it only tried
            if (_fromHelp) { EndLessons(); return; }
            (_lesson, _marked) = (null, Mark.None);
            LessonTick();
        }

        private void EndLessons()
        {
            _lessonTimer?.Stop();
            (_lesson, _offerWaits, _fromHelp) = (null, false, false);
            foreach (var ring in _rings) ring.Close();
            _rings.Clear();
            _card?.Close(); _card = null;
            _marked = Mark.None;
            GiveBack();
            (_window.Pieces.Held, _window.Pieces.FirstMoved) = (null, null);
            bool held = _lessonHolds;
            _lessonHolds = false;
            if (_minimizedForLesson)
            {
                _minimizedForLesson = false;
                if (!_locked && !_quitting && !_ended) _editor?.BringUp();      // not over a game
            }
            if (held && !SettingsHolds && _menus.Current == null) LetGo();
        }

        private void WatchLessons()
        {
            if (_lessonTimer == null)
            {
                _lessonTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
                _lessonTimer.Tick += (_, __) => LessonTick();
            }
            _lessonTimer.Start();
        }

        internal void LessonTick()
        {
            if (_offerWaits)
            {
                if (_hint is { IsVisible: true } || _menu.IsOpen || _menus.Current != null || _editor is { WindowState: not WindowState.Minimized } || !_window.IsVisible) return;
                _offerWaits = false;
                NewCard().ShowOffer(_learnt);
            }
            if (_card == null && _lesson == null) return;
            var card = _card ?? NewCard();
            var mark = Mark.None;
            if (_lesson is { } run)
            {
                var (words, what) = run.Look(Scene(run.Lesson));
                if (!run.Done) { card.ShowStep(run.Lesson, words, _fromHelp); mark = what; }
                else
                {
                    _learnt.Add(run.Lesson);
                    _lesson = null;
                    if (_fromHelp) card.ShowDone(run.Lesson); else card.ShowOffer(_learnt);
                }
            }
            else if (!_fromHelp)
            {
                if (_locked) { EndLessons(); return; }      // the game is on: the offer is in the way
                if (!_window.IsVisible) { card.Hide(); GiveBack(); return; }
                card.ShowOffer(_learnt);
            }
            _window.Pieces.Held = _lesson != null ? Anchor : null;
            if (mark == Mark.AlertsOff && _lessonHolds) { _lessonHolds = false; LetGo(); }      // nothing holds it up while the alerts are tried
            PlaceCard(card);
            if (mark != _marked) Reveal(mark);
            _marked = mark;
            var targets = Targets(mark).ToList();
            while (_rings.Count < targets.Count) _rings.Add(new LessonRing());
            for (int i = 0; i < _rings.Count; i++)
                if (i < targets.Count) _rings[i].Mark(targets[i]); else _rings[i].Away();
        }

        /// <summary>The overlay the lessons stand by: the one the user moved first, and the first one where none was moved.</summary>
        private MainWindow Anchor => _window.Pieces.FirstMoved is { IsShown: true } moved && _window.Pieces.Windows.Contains(moved) ? moved : _window.Pieces.Lead;

        private LessonCard NewCard()
        {
            var card = _card = new LessonCard();
            card.ResetWanted += () => { _learnt.Clear(); LessonTick(); };
            card.Wanted += lesson => StartLesson(lesson, fromHelp: false);
            card.Stopped += StopLesson;
            card.Dismissed += EndLessons;
            return card;
        }

        private MenuLine? ReadingLine => _menu.IsOpen ? _menu.Menu.Items.OfType<MenuLine>().FirstOrDefault(m => m.Key == "reading" && m.IsVisible) : null;

        private LessonScene Scene(Lesson lesson) => new LessonScene(_locked, _window.Pieces.TitleShown, ReadingLine?.Text, _menus.Reading?.AlarmHeading?.Text,
            _menus.Reading != null, _menus.Overlay != null, _menus.Overlay?.ShowsReadings == true, _menus.Overlay?.List.OpenGroup != null,
            _vm.Custom.AllTiles().Select(t => t.Id).ToList())
        {
            AlarmOn = _menus.Reading?.Options?.AlarmTick.IsChecked == true,
            Limit = _menus.Reading is { } open && _vm.HasLimit(open.Id),
            Alerts = _vm.Alerts.On,
        };

        /// <summary>A step starts: what it marks is scrolled into sight.</summary>
        private void Reveal(Mark mark)
        {
            if (mark == Mark.GroupArrows) _menus.Overlay?.List.Arrows.LastOrDefault()?.BringIntoView();
            if (mark == Mark.AlarmSwitch) _menus.Reading?.Options?.AlarmTick.BringIntoView();
            if (mark == Mark.AlarmLimits) _menus.Reading?.Options?.LimitBox(BoxLevel.Critical).BringIntoView();
        }

        private IEnumerable<Rect> Targets(Mark mark)
        {
            var reading = _menus.Reading;
            var overlay = _menus.Overlay;
            IEnumerable<Rect?> found = mark switch
            {
                Mark.Padlock => new[] { _window.Pieces.TitleShown ? ScreenRect(_window.Pieces.Title!.Row.LockIcon) : null },
                Mark.Overlay => new[] { ScreenRect(Anchor.Panel) },      // what is seen, not the room kept for the title bar
                Mark.Reading => new[] { FirstReading() },
                Mark.ReadingLine => new[] { ReadingLine is { } line ? ScreenRect(line) : null },
                Mark.ReadingMenu when reading != null => reading.Headings.Select(h => Seen(h, reading)).Append(ScreenRect(reading.DoneButton)),
                Mark.AlarmSwitch when reading?.Options is { } options => new[] { Seen(options.AlarmTick, reading) },
                Mark.AlarmLimits when reading?.Options is { } options => new[] { BoxLevel.Warning, BoxLevel.Critical }
                    .Select(level => Seen((FrameworkElement)options.LimitBox(level).Parent, reading)).Append(ScreenRect(reading.DoneButton)),
                Mark.Bell => new[] { TitleBell() },
                Mark.AlertsOff => new[] { TitleBell() ?? (_alertMark.IsVisible ? PlaceOf(_alertMark) : (Rect?)null) },
                Mark.SettingsButton => new[] { _window.Pieces.TabOf(Anchor) is { } tab ? ScreenRect(tab.Wrench) : null },
                Mark.ReadingsButton when overlay != null => new[] { Seen(overlay.ReadingsButton, overlay) },
                Mark.GroupArrows when overlay != null => overlay.List.Arrows.Select(a => Seen(a, overlay)),
                Mark.OpenGroup when overlay != null => new[] { overlay.List.OpenGroup is { } group ? Seen(group, overlay) : null },
                _ => Enumerable.Empty<Rect?>(),
            };
            return found.Where(r => r != null).Select(r => r!.Value);
        }

        /// <summary>The part of something in a menu that is not scrolled out of sight.</summary>
        private static Rect? Seen(FrameworkElement of, SideMenu menu)
        {
            if (ScreenRect(of) is not { } rect || menu.Scroll is not { } scroll || ScreenRect(scroll) is not { } view) return null;
            rect.Intersect(view);
            return rect.IsEmpty || rect.Height < 8 ? null : rect;
        }

        private Rect? TitleBell() => _window.Pieces.TitleShown ? ScreenRect(_window.Pieces.Title!.Row.AlertIcon) : null;

        private Rect? FirstReading()
        {
            var on = Anchor;
            // the alarm lesson points at one that has something to go off at
            var tiles = _vm.Custom.AllTiles().OrderByDescending(t => _lesson?.Lesson == Lesson.SetAlarm && _vm.HasLimit(t.Id));
            foreach (var tile in tiles)
                if (on.AreaOf(tile.Id) is { } area) { area.Offset(on.Left, on.Top); return area; }
            return null;
        }

        /// <summary>Where something is on the screen, in the units windows are placed in; null when it is not there.</summary>
        private static Rect? ScreenRect(FrameworkElement of)
        {
            if (!of.IsVisible || of.ActualWidth <= 0 || PresentationSource.FromVisual(of) is not { CompositionTarget: { } target }) return null;
            return new Rect(target.TransformFromDevice.Transform(of.PointToScreen(new Point())),
                target.TransformFromDevice.Transform(of.PointToScreen(new Point(of.ActualWidth, of.ActualHeight))));
        }

        /// <summary>
        /// The card stands by one overlay and nowhere else. Another overlay in its place makes way, and goes back when the card is closed;
        /// for a right-click menu the card itself steps aside until the menu is gone.
        /// </summary>
        private void PlaceCard(LessonCard card)
        {
            var lead = Anchor.ShownBounds;
            if (!card.IsVisible) card.Show();      // to be measured; it has no place until then
            card.UpdateLayout();
            var size = new Size(card.ActualWidth, card.ActualHeight);
            var area = ScreenNear(lead);
            var home = new Rect(LessonCard.Place(size, lead, area), size);
            var menu = _menu.IsOpen ? ScreenRect(_menu.Menu) : null;
            card.MoveTo(menu is { } over ? LessonCard.Aside(home, over, area) : home.Location);
            _cardHome = home;
            MakeWay(home);
        }

        private void MakeWay(Rect card)
        {
            if (_window.Pieces.IsDragging) return;
            var lead = Anchor;
            var shown = _window.Pieces.Windows.Where(w => w.IsShown).ToList();
            foreach (var other in shown.Where(w => w != lead && w.ShownBounds.IntersectsWith(card)))
            {
                var at = other.ShownBounds;
                var to = PlacementMath.NewSpot(lead.ShownBounds, at.Size, shown.Where(w => w != other).Select(w => w.ShownBounds).Append(card).ToList(), MainWindow.WorkAreasDip());
                var was = _madeWay.TryGetValue(other, out var earlier) ? earlier.Was : new Point(other.Left, other.Top);
                other.Left += to.X - at.X; other.Top += to.Y - at.Y;
                _madeWay[other] = (was, new Point(other.Left, other.Top));
            }
        }

        /// <summary>Puts them back, but not one the user has since put somewhere else.</summary>
        private void GiveBack()
        {
            foreach (var (window, (was, to)) in _madeWay)
            {
                if (!window.IsLoaded || Math.Abs(window.Left - to.X) > 1 || Math.Abs(window.Top - to.Y) > 1) continue;
                var moved = window.ShownBounds;
                window.Left = was.X; window.Top = was.Y;
                // a click on it while it stood aside would have written that place down
                var place = _vm.Custom.PlaceOf(window.Piece);
                if (_vm.Custom.ShowsPieces && Math.Abs(place.Left - moved.Left) < 1 && Math.Abs(place.Top - moved.Top) < 1)
                    _vm.Custom.SetPlace(window.Piece, place with { Left = window.ShownBounds.Left, Top = window.ShownBounds.Top }, byUser: false);
            }
            _madeWay.Clear();
        }

        /// <summary>A menu beside an overlay stays clear of the card too.</summary>
        private Rect Clear(Rect overlay) => Card != null ? Rect.Union(overlay, _cardHome) : overlay;

        private static Rect PlaceOf(Window w) => new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight);
    }
}
