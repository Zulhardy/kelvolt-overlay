using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    /// <summary>The three lessons: offered once after the first overlay is deployed, and started from Help at any time. Nothing of this is saved.</summary>
    public sealed partial class OverlayController
    {
        private readonly HashSet<Lesson> _learnt = new();
        private LessonRun? _lesson;
        private LessonCard? _card;
        private LessonRing? _ring;
        private DispatcherTimer? _lessonTimer;
        private bool _offerWaits, _fromHelp, _lessonHolds;

        /// <summary>The card of the lessons while it is on the screen.</summary>
        internal LessonCard? Card => _card is { IsVisible: true } ? _card : null;

        /// <summary>The ring around what to click while it is on the screen.</summary>
        internal LessonRing? Ring => _ring is { IsVisible: true } ? _ring : null;

        /// <summary>The first overlay was deployed: the lessons are offered once nothing else is being said or done.</summary>
        private void OfferLessons()
        {
            _learnt.Clear();
            (_offerWaits, _fromHelp) = (true, false);
            WatchLessons();
        }

        internal void StartLesson(Lesson lesson, bool fromHelp)
        {
            if (fromHelp)
            {
                _editor?.Close();
                if (_editor != null) return;      // it asked about unsaved changes and was kept open
                _fromHelp = true;
                _menus.Close();
                if (!_window.IsVisible || _vm.Alerts.On) { KeepShown(); _lessonHolds = true; }
            }
            _offerWaits = false;
            if (lesson != Lesson.Lock && _locked) SetLocked(false);      // a locked overlay takes no click
            _lesson = new LessonRun(lesson);
            WatchLessons();
            LessonTick();
        }

        private void StopLesson()
        {
            if (_fromHelp) { EndLessons(); return; }
            _lesson = null;
            LessonTick();
        }

        private void EndLessons()
        {
            _lessonTimer?.Stop();
            (_lesson, _offerWaits, _fromHelp) = (null, false, false);
            _ring?.Close(); _ring = null;
            _card?.Close(); _card = null;
            if (!_lessonHolds) return;
            _lessonHolds = false;
            if (_editor == null && _menus.Current == null) LetGo();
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
                if (_hint is { IsVisible: true } || _menu.IsOpen || _menus.Current != null || _editor != null || !_window.IsVisible) return;
                _offerWaits = false;
                NewCard().ShowOffer(_learnt);
            }
            if (_card == null && _lesson == null) return;
            var card = _card ?? NewCard();
            var mark = Mark.None;
            if (_lesson is { } run)
            {
                var (words, what) = run.Look(Scene(run.Lesson));
                if (!run.Done) { card.ShowStep(run.Lesson, words); mark = what; }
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
                if (!_window.IsVisible) { card.Hide(); return; }
                card.ShowOffer(_learnt);
            }
            PlaceCard(card);
            if (Target(mark) is { } target) (_ring ??= new LessonRing()).Mark(target);
            else _ring?.Away();
        }

        private LessonCard NewCard()
        {
            var card = _card = new LessonCard();
            card.Wanted += lesson => StartLesson(lesson, fromHelp: false);
            card.Stopped += StopLesson;
            card.Dismissed += EndLessons;
            return card;
        }

        private MenuLine? ReadingLine => _menu.IsOpen ? _menu.Menu.Items.OfType<MenuLine>().FirstOrDefault(m => m.Key == "reading" && m.IsVisible) : null;

        private LessonScene Scene(Lesson lesson) => new LessonScene(_locked,
            lesson == Lesson.AddReading ? _window.Pieces.Numbers.Count > 0 : _window.Pieces.TitleShown,
            ReadingLine != null, _menus.Reading != null, _menus.Overlay != null, _menus.Overlay?.ShowsReadings == true,
            _vm.Custom.AllTiles().Select(t => t.Id).ToList());

        private Rect? Target(Mark mark) => mark switch
        {
            Mark.Padlock => _window.Pieces.TitleShown ? ScreenRect(_window.Pieces.Title!.Row.LockIcon) : null,
            Mark.Reading => FirstReading(),
            Mark.ReadingLine => ReadingLine is { } line ? ScreenRect(line) : null,
            Mark.Done => _menus.Reading is { } menu ? ScreenRect(menu.DoneButton) : null,
            Mark.SettingsButton => _window.Pieces.Numbers.FirstOrDefault() is { } tab ? ScreenRect(tab.Wrench) : null,
            Mark.ReadingsButton => _menus.Overlay is { } menu ? ScreenRect(menu.ReadingsButton) : null,
            Mark.ReadingsList => _menus.Overlay is { } menu && ScreenRect(menu.List) is { } list && ScreenRect((FrameworkElement)menu.Content) is { } inside
                ? Rect.Intersect(list, inside) is { IsEmpty: false } seen ? seen : null : null,
            _ => null,
        };

        private Rect? FirstReading()
        {
            var on = _window.Pieces.Lead;
            foreach (var tile in _vm.Custom.AllTiles())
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

        private void PlaceCard(LessonCard card)
        {
            var overlay = _window.Pieces.Windows.Where(w => w.IsShown).Select(w => w.ShownBounds).Aggregate(Rect.Empty, Rect.Union);
            var menus = new List<Rect>();
            if (_window.Pieces.TitleShown) menus.Add(PlaceOf(_window.Pieces.Title!));
            menus.AddRange(_window.Pieces.Numbers.Select(PlaceOf));
            if (_menus.Current is { } side) menus.Add(PlaceOf(side));
            if (_menu.IsOpen && ScreenRect(_menu.Menu) is { } open) menus.Add(open);
            if (!card.IsVisible) card.Show();
            card.UpdateLayout();
            var spot = LessonCard.Place(new Size(card.ActualWidth, card.ActualHeight), overlay, menus, ScreenNear(overlay));
            // it stays put unless it came to stand on something: a button must not run from the pointer
            var now = new Rect(card.Left, card.Top, card.ActualWidth, card.ActualHeight);
            bool clear = !double.IsNaN(card.Left) && ScreenNear(overlay).Contains(now) && !menus.Append(overlay).Any(r => r.IntersectsWith(now))
                && Math.Abs(now.X - overlay.X) < overlay.Width + now.Width + 100 && Math.Abs(now.Y - overlay.Y) < overlay.Height + now.Height + 100;
            if (!clear) { card.Left = spot.X; card.Top = spot.Y; }
        }

        private static Rect PlaceOf(Window w) => new Rect(w.Left, w.Top, w.ActualWidth, w.ActualHeight);
    }
}
