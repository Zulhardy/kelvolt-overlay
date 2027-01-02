using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// All windows of the overlay as one. The first window is always there and shows the whole layout while that is in one piece; with more, every piece has a
    /// window, and what is done to the first (showing, hiding, fading) the others do too.
    /// </summary>
    public sealed class PieceSet
    {
        private readonly MainWindow _first;
        private readonly CustomLayoutViewModel _custom;
        private readonly List<MainWindow> _others = new();
        private bool _busy, _clickThrough;

        public PieceSet(MainWindow first, CustomLayoutViewModel custom)
        {
            _first = first; _custom = custom;
            first.IsVisibleChanged += (_, __) => Follow();
            first.Closed += (_, __) => { foreach (var w in _others.ToList()) w.Close(); Title?.Close(); Question?.Close(); Undo?.Close(); _mark?.Close(); Hint?.Close(); foreach (var n in _numbers) n.Close(); _numbers.Clear(); };
            first.PlaceChanged += PlaceTitle;
        }

        /// <summary>The windows by the number of their piece.</summary>
        public IReadOnlyList<MainWindow> Windows => _others.Prepend(_first).ToList();

        /// <summary>The first one the user has not hidden.</summary>
        public MainWindow Lead => Windows.FirstOrDefault(w => !w.IsAway) ?? _first;

        /// <summary>Everything of the overlay on the screen: the piece last pointed at, the others and the title bar.</summary>
        public IReadOnlyList<Rect> Bounds
        {
            get
            {
                var all = Windows.Where(w => w.IsShown && w != Pointed).Prepend(Pointed).Select(w => w.Bounds).ToList();
                if (TitleShown) all.Add(new Rect(Title!.Left, Title.Top, Title.ActualWidth, Title.ActualHeight));
                return all;
            }
        }

        /// <summary>How see-through every piece without an opacity of its own is; null until it is set.</summary>
        internal double? PanelOpacity { get; set; }

        internal void ShowOpacity()
        {
            foreach (var w in Windows) if ((_custom.OwnOpacityOf(w.Piece) ?? PanelOpacity) is { } opacity) w.PanelBrush.Opacity = opacity;
            if (TitleShown) Title!.Follow(Pointed);
        }

        public bool IsDragging => Windows.Any(w => w.IsDragging);

        /// <summary>Whether a point in device pixels is on one of the pieces.</summary>
        public bool IsUnder(Point px) => OnTitle(px) || TabAt(px) != null || Windows.Any(w => w.IsShown && w.OnScreenPixels().Contains(px));

        /// <summary>The window that shows a reading; null when none does.</summary>
        public MainWindow? WindowOf(string id) => Windows.FirstOrDefault(w => w.AreaOf(id) != null);

        /// <summary>Whether a point in device pixels is on a button of an overlay itself: "Set up FPS" or "Add a reading".</summary>
        public bool IsOnButton(Point px) => Windows.Any(w => w.ButtonsInSight().Any(b => b.Contains(px)));

        public void SetClickThrough(bool on)
        {
            _clickThrough = on;
            foreach (var w in Windows) ClickThrough.Set(w, on);
            if (Title != null) ClickThrough.Set(Title, on);
        }

        // ---- The title bar ------------------------------------------------------------------------------

        private bool _titleWanted = true;

        /// <summary>Stands beside one of the pieces, or beside the only one. Null until it is first needed.</summary>
        public HeaderWindow? Title { get; private set; }
        public bool TitleShown => Title?.IsVisible == true;

        /// <summary>The piece last pointed at.</summary>
        public MainWindow Pointed
        {
            get
            {
                var windows = Windows;
                if (_held is { IsShown: true } held && windows.Contains(held)) return held;
                var at = windows[Math.Min(_custom.ActivePiece, windows.Count - 1)];
                return at.IsShown ? at : windows.FirstOrDefault(w => w.IsShown) ?? Lead;
            }
        }

        /// <summary>The first piece the user moved since this was last cleared: the lessons stay with it.</summary>
        internal MainWindow? FirstMoved { get; set; }

        private MainWindow? _held;

        /// <summary>A lesson keeps the title bar and the settings button at one piece, wherever the pointer goes; null lets them follow it again.</summary>
        internal MainWindow? Held
        {
            set { if (_held == value) return; _held = value; PlaceTitle(); }
        }

        /// <summary>The number and wrench of a piece, while it is on the screen.</summary>
        internal NumberTab? TabOf(MainWindow piece) => piece.Piece < _numbers.Count && _numbers[piece.Piece].IsVisible ? _numbers[piece.Piece] : null;

        private bool OnTitle(Point px) => TitleShown && new Rect(Title!.PointToScreen(new Point()), Title.PointToScreen(new Point(Title.ActualWidth, Title.ActualHeight))).Contains(px);

        /// <summary>The pointer is there, in device pixels: the title bar goes to the piece under it.</summary>
        public void PointAt(Point px)
        {
            if (IsDragging) return;
            if (!OnTitle(px) && TabAt(px) == null && Windows.FirstOrDefault(w => w.IsShown && w.OnScreenPixels().Contains(px)) is { } under) _custom.ActivePiece = under.Piece;
            PlaceTitle();
        }

        internal void ShowTitle(bool on) { _titleWanted = on; PlaceTitle(); }

        /// <summary>How far the pointer is into the wait for the title bar, shown on the piece it rests on.</summary>
        public void SetWake(double progress) { foreach (var w in Windows) w.WakeProgress = w == Pointed ? progress : 0; }

        public void PlaceTitle()
        {
            if (_busy) return;
            bool on = _titleWanted && _first.IsVisible && Pointed.IsShown;
            bool was = TitleShown;
            if (on)
            {
                if (Title == null)
                {
                    Title = new HeaderWindow(_first);
                    Title.SetBinding(UIElement.OpacityProperty, new Binding(nameof(Window.Opacity)) { Source = _first });
                    Title.SourceInitialized += (_, __) => ClickThrough.Set(Title, _clickThrough);
                }
                Title.StandBeside(Pointed);
                if (!was) { Title.Show(); Title.FadeIn(TimeSpan.FromMilliseconds(150)); }
            }
            else if (was) Title!.Hide();
            PlaceNumbers();      // past the title bar, where they cannot stand beside the overlay
            if (was != on) foreach (var w in Windows) w.ShowLostDot();
        }

        // ---- The numbers and wrenches --------------------------------------------------------------------

        private readonly List<NumberTab> _numbers = new();
        private bool _menuOpen, _pointedAt;

        /// <summary>The tabs on screen: the number of each overlay when there are several, and its wrench. All of them while Settings or a menu is open, which name
        /// overlays by their number; otherwise only that of the overlay being pointed at.</summary>
        public IReadOnlyList<NumberTab> Numbers => _numbers.Where(n => n.IsVisible).ToList();

        /// <summary>The wrench of an overlay was clicked.</summary>
        public event Action<int>? MenuWanted;
        /// <summary>The X beside an overlay was clicked.</summary>
        public event Action<int>? RemoveWanted;

        /// <summary>The user is pointing at the overlay, and its title bar shows.</summary>
        public bool PointedAt
        {
            get => _pointedAt;
            set { if (_pointedAt == value) return; _pointedAt = value; PlaceNumbers(); }
        }

        private NumberTab? TabAt(Point px) => _numbers.FirstOrDefault(n => n.IsVisible && PresentationSource.FromVisual(n) != null
            && new Rect(n.PointToScreen(new Point()), n.PointToScreen(new Point(n.ActualWidth, n.ActualHeight))).Contains(px));

        /// <summary>The menu has lines for single overlays, so the numbers show which one that is.</summary>
        public void SetMenuOpen(bool on) { _menuOpen = on; PlaceNumbers(); }

        internal void PlaceNumbers()
        {
            var windows = Windows;
            var overlay = (OverlayViewModel)_first.DataContext;
            bool several = _custom.PieceCount > 1 && _custom.ShowsPieces;
            // numbers name the overlays while a window or menu speaks of them; a lone wrench has nothing to name, and comes only with the pointer or its own menu
            bool all = overlay.IsEditing || several && (overlay.KeepShown || _menuOpen), on = all || _pointedAt;
            while (_numbers.Count > (on ? windows.Count : 0)) { var last = _numbers[^1]; _numbers.RemoveAt(_numbers.Count - 1); last.Close(); }
            if (!on) return;
            while (_numbers.Count < windows.Count)
            {
                int piece = _numbers.Count;
                var made = new NumberTab(piece + 1, () => _custom.ActivePiece = _custom.NewPiece = piece, () => MenuWanted?.Invoke(piece), () => RemoveWanted?.Invoke(piece));
                made.SetBinding(UIElement.OpacityProperty, new Binding(nameof(Window.Opacity)) { Source = _first });
                _numbers.Add(made);
            }
            var pointed = Pointed;
            foreach (var w in windows)
            {
                var tab = _numbers[w.Piece];
                if (!w.IsShown || !(all || w == pointed)) { tab.Hide(); continue; }
                tab.HasNumber = several;
                tab.CanRemove = _custom.CanRemove(w.Piece);
                tab.SaysHidden = w.IsFaint;
                // the panel of Free has gaps: beside the first and the last tile of its top
                var boxes = w.Format.IsFree ? _custom.TilesOf(w.Piece).Select(t => Rect.Inflate(w.ToScreen(t.Box), w.PanelPad, w.PanelPad)).ToList() : new List<Rect>();
                if (boxes.Count == 0) boxes.Add(w.Bounds);      // also while a layout is being opened, and its windows are still those of the last one
                boxes = boxes.Select(w.Painted).ToList();      // the tab stands level with what is seen
                // outside the whole overlay, level with the tile that reaches furthest to that side
                var whole = boxes.Aggregate(Rect.Union);
                var (first, last) = (boxes.OrderBy(b => b.X).ThenBy(b => b.Y).First(), boxes.OrderByDescending(b => b.Right).ThenBy(b => b.Y).First());
                var spot = NumberTab.Spot(new Rect(whole.X, first.Y, first.Width, first.Height), new Rect(whole.Right - last.Width, last.Y, last.Width, last.Height),
                    PlacementMath.PickArea(w.Bounds, MainWindow.WorkAreasDip()),
                    at => windows.Any(o => o.IsShown && o != w && o.Bounds.IntersectsWith(at)), new Size(tab.Width, tab.Height), TitleShown && w == pointed ? new Rect(Title!.Left, Title.Top, Title.Width, Title.Height) : Rect.Empty, whole);
                tab.Left = spot.X; tab.Top = spot.Y;
                tab.IconSide = spot.X < w.Bounds.Left ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                tab.Pick(w.Piece == _custom.MarkedPiece);
                if (!tab.IsVisible) tab.Show();
            }
        }

        // ---- One piece dropped on another ---------------------------------------------------------------

        private TileDrag.LandingMark? _mark;      // around the piece the one in the hand would be combined with

        /// <summary>That frame, for tests.</summary>
        public Window? Mark => _mark;

        /// <summary>Says that letting go combines, while an overlay is held on another.</summary>
        public DragHint? Hint { get; private set; }

        /// <summary>The question about an overlay that was let go, while it is on screen.</summary>
        public OverlayQuestionWindow? Question { get; private set; }

        /// <summary>The frame around the other piece, on the screen; empty while there is none.</summary>
        public Rect MeetingMark => _mark?.IsVisible == true ? new Rect(_mark.Left, _mark.Top, _mark.Width, _mark.Height) : Rect.Empty;

        /// <summary>The piece a moved one is dropped on: the pointer is on it, or a third of the smaller one is covered. Pieces may stand close without a question.</summary>
        private MainWindow? Meeting(MainWindow moved, Point pointer)
        {
            if (!_custom.ShowsPieces) return null;
            var own = Shape(moved);
            var others = Windows.Where(w => w != moved && w.IsShown).ToList();
            if (others.FirstOrDefault(w => Shape(w).Any(r => Rect.Inflate(r, w.PanelPad, w.PanelPad).Contains(pointer))) is { } under) return under;
            return others.Select(w => (Window: w, Covered: Covered(own, Shape(w)))).Where(o => o.Covered >= 1.0 / 3).OrderByDescending(o => o.Covered).FirstOrDefault().Window;

            // the panel of Free has gaps: only its tiles count
            IReadOnlyList<Rect> Shape(MainWindow w) => w.Format.IsFree ? _custom.TilesOf(w.Piece).Select(t => w.ToScreen(t.Box)).ToList() : new[] { w.Bounds };
            static double Area(Rect r) => r.IsEmpty ? 0 : r.Width * r.Height;
            static double Covered(IReadOnlyList<Rect> a, IReadOnlyList<Rect> b)
            {
                double least = Math.Min(a.Sum(Area), b.Sum(Area));
                return least > 0 ? a.Sum(x => b.Sum(y => Area(Rect.Intersect(x, y)))) / least : 0;
            }
        }

        /// <summary>Whether the tiles of the moved piece would come before those of the other: it is higher, or in a Row further left.</summary>
        private bool GoesFirst(MainWindow moved, MainWindow onto) => onto.Format.Shape == LayoutShape.Row
            ? moved.Left + moved.ActualWidth / 2 < onto.Left + onto.ActualWidth / 2 : moved.Top + moved.ActualHeight / 2 < onto.Top + onto.ActualHeight / 2;

        /// <summary>In Free the tiles go where they are dropped, and the bar and grouped text have an order of their own.</summary>
        private static bool OrderShows(MainWindow onto) => onto.Format switch
        {
            { ShowAs: ShowAs.Tiles } f => !f.IsFree,
            var f => f.ShowAs == ShowAs.Text && f.Shape == LayoutShape.Row,
        };

        /// <summary>While a piece is moved: a frame around the one it would be combined with, thick on the side its tiles go to.</summary>
        internal void ShowMeeting(MainWindow moved, Point pointer)
        {
            if (Meeting(moved, pointer) is not { } onto) { _mark?.Hide(); Hint?.Say(null, Rect.Empty); return; }
            var mark = _mark ??= new TileDrag.LandingMark();
            bool? first = OrderShows(onto) ? GoesFirst(moved, onto) : null;
            mark.Thicken(first is not { } f ? null : onto.Format.Shape == LayoutShape.Row ? f ? ResizeEdge.Left : ResizeEdge.Right : f ? ResizeEdge.Top : ResizeEdge.Bottom);
            var at = Rect.Inflate(onto.Bounds, 2, 2);
            _mark.Left = at.X; _mark.Top = at.Y; _mark.Width = at.Width; _mark.Height = at.Height;
            if (!_mark.IsVisible) { _mark.Show(); ClickThrough.Set(_mark, true); }
            (Hint ??= new DragHint()).Say(first switch { true => "Let go to combine, with these tiles first", false => "Let go to combine, with these tiles last", _ => "Let go to combine" }, at);
        }

        /// <summary>The piece was let go: the one it is on, if any.</summary>
        internal MainWindow? EndMeeting(MainWindow moved, Point pointer)
        {
            _mark?.Close();
            _mark = null;
            Hint?.Close();
            Hint = null;
            return Meeting(moved, pointer);
        }

        /// <summary>Asks whether to combine the one that was let go with the one it is on.</summary>
        internal void AskToCombine(MainWindow moved, MainWindow onto, Point pointer)
        {
            var before = moved.BeforeDrag ?? _custom.ToSettings();      // undone, the moved one is not left on the other
            bool order = OrderShows(onto), format = moved.Format != onto.Format;
            string about = order && format ? "The moved tiles join the existing ones and adopt the destination overlay's layout."
                : order ? "The moved tiles join the existing ones." : format ? "They adopt the destination overlay's layout." : "";
            void Join()
            {
                _custom.Combine(moved.Piece, onto.Piece,
                    !onto.Format.IsFree ? null : onto.FromScreen(moved.Format.IsFree ? moved.ToScreen(_custom.AreaOfPiece(moved.Piece)).TopLeft : moved.ShownBounds.TopLeft),
                    before: GoesFirst(moved, onto));
                OfferUndo(before, pointer);
            }
            if (!_custom.AskCombine) { Join(); return; }      // the box with Undo that follows is the way back
            var question = new OverlayQuestionWindow("Combine overlays", "Combine these overlays?", about, Join, "Combine", "Keep separate");
            question.OfferToRemember(yes => { if (yes) _custom.AskCombine = false; });
            Ask(question, new[] { onto.Bounds, moved.Bounds }, pointer);
        }

        /// <summary>Asks whether tiles that were let go at the left or right side of the screen become a column. Until the answer they stay as they are.</summary>
        internal void AskForColumn(MainWindow moved, Point pointer)
        {
            var question = new OverlayQuestionWindow("Switch to Column", "Switch to Column?",
                "The tiles go below each other. Move the overlay away from the side and they are as before.", () => MakeColumn(moved), "Switch", "Don\u2019t switch");
            question.OfferToRemember(yes => _custom.AtSide = yes ? SideColumn.Column : SideColumn.Stay);
            Ask(question, new[] { moved.Bounds }, pointer);
        }

        /// <summary>The overlay stays against its side while it becomes narrower.</summary>
        internal void MakeColumn(MainWindow moved)
        {
            int piece = moved.Piece;
            var area = PlacementMath.PickArea(moved.Bounds, moved.ScreenAreas());
            bool left = moved.ShownBounds.Left - area.Left < area.Right - moved.ShownBounds.Right;
            _custom.SwitchToColumn(piece);
            var now = _custom.ShowsPieces ? Windows.FirstOrDefault(w => w.Piece == piece) : _first;      // the last one of Freeform gives way to the first window
            if (now == null) return;
            now.UpdateLayout();
            double by = left ? area.Left - now.ShownBounds.Left : area.Right - now.ShownBounds.Right;
            if (Math.Abs(by) < 0.5) return;
            now.Left += by;
            if (_custom.ShowsPieces) _custom.SetPlace(piece, _custom.PlaceOf(piece) with { Left = now.ShownBounds.Left });
        }

        /// <summary>Asks near the pointer. The question goes away by itself when the overlays change meanwhile.</summary>
        private void Ask(OverlayQuestionWindow question, IReadOnlyList<Rect> clearOf, Point pointer)
        {
            Question?.Close();
            void Changed() => question.Close();
            question.Closed += (_, __) => { _custom.Changed -= Changed; if (Question == question) Question = null; };
            Question = question;
            ShowNear(question, clearOf, pointer);
            question.Activate();
            _custom.Changed += Changed;
        }

        /// <summary>Just below and right of the pointer, kept on its screen.</summary>
        private static void ShowBy(Window window, Point pointer)
        {
            window.Opacity = 0;      // its height is only known once it is there
            window.Show();
            var area = PlacementMath.PickArea(new Rect(pointer, new Size(1, 1)), MainWindow.WorkAreasDip());
            window.Left = Math.Clamp(pointer.X + 12, area.Left, Math.Max(area.Left, area.Right - window.ActualWidth));
            window.Top = Math.Clamp(pointer.Y + 12, area.Top, Math.Max(area.Top, area.Bottom - window.ActualHeight));
            window.Opacity = 1;
        }

        private static void ShowNear(Window window, IReadOnlyList<Rect> clearOf, Point pointer)
        {
            window.Opacity = 0;      // its height is only known once it is there
            window.Show();
            var at = PlacementMath.EditorSpot(clearOf, new Size(window.ActualWidth, window.ActualHeight), MainWindow.WorkAreasDip(), pointer);
            window.Left = at.X; window.Top = at.Y; window.Opacity = 1;
        }

        /// <summary>The offer to undo combining, while it is on screen.</summary>
        public CombinedWindow? Undo { get; private set; }

        /// <summary>From the menu: everything in one piece.</summary>
        internal void CombineAll(Point pointer)
        {
            if (_custom.PieceCount < 2) return;
            var before = _custom.ToSettings();
            _custom.Combine();
            OfferUndo(before, pointer);
        }

        /// <summary>Whether Settings is on the screen. The user is looking there then, not at the overlay.</summary>
        internal Func<bool>? SettingsOpen;

        /// <summary>A reading goes, from a menu, Settings or the Del key.</summary>
        internal void RemoveReading(string id, Point pointer)
        {
            if (!_custom.IsEnabled(id)) return;
            var before = _custom.ToSettings();
            string name = _custom.TitleOf(id);
            _custom.SetEnabled(id, false);
            if (!_custom.AskRemoveReading) { Undo?.Close(); return; }
            bool byPointer = SettingsOpen?.Invoke() == true;
            OfferUndo(before, pointer, byPointer: byPointer, make: back =>
            {
                var box = new CombinedWindow(back, "Reading removed", $"{name} is removed", "Undo puts it back where it was.", "OK");
                box.OfferToRemember(() => _custom.AskRemoveReading = false);
                return box;
            });
        }

        /// <summary>One piece goes, with its readings. The user has said yes to that.</summary>
        internal void Remove(int piece, Point pointer)
        {
            if (!_custom.CanRemove(piece)) return;
            var before = _custom.ToSettings();
            _custom.RemovePiece(piece);
            OfferUndo(before, pointer, back => new CombinedWindow(back, "Overlay removed", $"Overlay {piece + 1} is removed", "Undo puts it back where it was, with its readings.", "OK"));
        }

        /// <summary>With Settings closed the layout is saved at once, so this is the only way back. It goes when the layout is changed further.</summary>
        private void OfferUndo(CustomLayoutSettings before, Point pointer, Func<Action, CombinedWindow>? make = null, bool byPointer = false)
        {
            Undo?.Close();
            if (!_first.IsVisible) return;
            string Now() => $"{_custom.ActiveIndex} {_custom.Shape} {_custom.ShowAs} {string.Join(" ", Windows.Select(w => $"{w.Format} {_custom.IsHidden(w.Piece)}"))} {string.Join(" ", _custom.AllTiles().Select(t => t.Id + t.Piece))}";
            string changed = Now();
            void Back() => _custom.Restore(before);
            var offer = make?.Invoke(Back) ?? new CombinedWindow(Back);
            void Changed() { if (Now() != changed) offer.Close(); }
            offer.Closed += (_, __) => { _custom.Changed -= Changed; if (Undo == offer) Undo = null; };
            Undo = offer;
            if (byPointer) ShowBy(offer, pointer);
            else ShowNear(offer, Windows.Where(w => w.IsShown).Select(w => w.Bounds).ToList(), pointer);
            _custom.Changed += Changed;
        }

        // ---- Showing the layout -------------------------------------------------------------------------

        /// <summary>Gives every piece its window, where and as large as the layout has it.</summary>
        /// <param name="scale">The size of a piece that has none yet; left out, that of the overlay.</param>
        internal void Show(double? scale = null)
        {
            if (_busy) return;      // writing the places back tells everyone the layout changed
            _busy = true;
            try
            {
                double usual = scale ?? _first.Scale;
                int count = _custom.PieceCount;
                while (_others.Count > count - 1) CloseLast();
                while (_others.Count < count - 1) _others.Add(Make(_others.Count + 1));
                ShowOpacity();
                foreach (var w in Windows) { double own = _custom.PlaceOf(w.Piece).Scale; w.ShowPiece(own > 0 ? own : usual); }
                Follow();
                KeepPlaces();
            }
            finally { _busy = false; }
            PlaceTitle();
        }

        /// <summary>The layout is shown in one window again.</summary>
        internal void Leave() { while (_others.Count > 0) CloseLast(); _first.Stand(away: false, faint: false); }

        private MainWindow Make(int piece)
        {
            var window = new MainWindow(_first, piece);
            window.SetBinding(UIElement.OpacityProperty, new Binding(nameof(Window.Opacity)) { Source = _first });      // a fade is one for all
            window.SourceInitialized += (_, __) => ClickThrough.Set(window, _clickThrough);
            return window;
        }

        private void CloseLast()
        {
            var last = _others[^1];
            _others.RemoveAt(_others.Count - 1);
            last.Close();
        }

        /// <summary>Shows what is there to be seen: every piece while the overlay is up, except those the user hid. One whose menu is open shows faintly, and an alert brings up the one it is about.</summary>
        internal void Follow()
        {
            var overlay = (OverlayViewModel)_first.DataContext;
            foreach (var w in Windows)
            {
                bool hidden = _custom.IsHidden(w.Piece);
                bool changing = overlay.Edits(w.Piece) || _custom.MarkedPiece == w.Piece || (_custom.ChosenReading is { } id && _custom.PieceOf(id) == w.Piece);      // its menu is open
                w.Stand(away: hidden && !changing && !overlay.AlertIn(w.Piece), faint: hidden && changing);
            }
            if (!_first.IsVisible) { Question?.Close(); Undo?.Close(); }
            foreach (var w in _others)
            {
                bool wanted = _first.IsVisible && !w.IsAway && _custom.TilesOf(w.Piece).Count > 0;      // all its readings may be left out for now
                if (wanted == w.IsVisible) continue;
                if (wanted) w.Show(); else w.Hide();
            }
            PlaceTitle();
        }

        /// <summary>Tells the layout where its pieces are: one at the right edge moves when it grows, and one that was off the screen has come back.</summary>
        private void KeepPlaces()
        {
            foreach (var w in Windows)
            {
                var place = _custom.PlaceOf(w.Piece);
                var at = w.ShownBounds;
                if (w.WaitsForMonitor && place.Scale > 0 && _custom.HasPlace(w.Piece)) continue;      // it keeps its place there
                if (Math.Abs(place.Left - at.Left) > 1 || Math.Abs(place.Top - at.Top) > 1 || place.Scale <= 0 || !_custom.HasPlace(w.Piece))
                    w.SetPlace(place with { Left = at.Left, Top = at.Top, Scale = place.Scale > 0 ? place.Scale : w.Scale }, byUser: false);
            }
        }

        private const double BarBetween = 54;      // room for the title bar

        /// <summary>Everything at its starting size, the pieces below each other from the starting place.</summary>
        internal void Reset(Point start)
        {
            foreach (var w in Windows)
            {
                w.StayHere();
                _custom.SetPlace(w.Piece, new LayoutPiece(start.X, start.Y, Scale: 1));
                start.Y += w.ShownBounds.Height + BarBetween;
            }
        }

        /// <summary>One piece at its starting size and place, or below the pieces that are there.</summary>
        internal void ResetOne(int piece, Point start)
        {
            var window = Windows[piece];
            window.StayHere();
            _custom.SetPlace(piece, new LayoutPiece(start.X, start.Y, Scale: 1));
            var others = Windows.Where(w => w != window && w.IsShown).Select(w => w.ShownBounds).OrderBy(b => b.Top).ToList();
            var at = window.ShownBounds;
            foreach (var other in others) if (at.IntersectsWith(other)) at.Y = other.Bottom + BarBetween;
            if (at.Top != window.ShownBounds.Top) _custom.SetPlace(piece, _custom.PlaceOf(piece) with { Top = at.Top });
        }

        // ---- Sizing -------------------------------------------------------------------------------------

        private Rect _start;
        private double _startScale;
        private Size _arm;

        /// <param name="arm">From the corner that stays to the one in the hand, which can be anywhere on the panel of Free; left out, the one across.</param>
        public void StartSizing(MainWindow dragged, Size? arm = null) { _start = dragged.ShownBounds; _startScale = dragged.Scale; _arm = arm ?? _start.Size; }

        /// <summary>A corner sizes the piece, a side makes room in it. The other pieces stay as they are.</summary>
        public void SizeTo(MainWindow dragged, ResizeEdge edge, Rect wanted)
        {
            bool corner = (edge & (ResizeEdge.Left | ResizeEdge.Right)) != 0 && (edge & (ResizeEdge.Top | ResizeEdge.Bottom)) != 0;
            if (corner)
            {
                // the pointer's place along the diagonal
                double times = 1 + ((wanted.Width - _start.Width) * _arm.Width + (wanted.Height - _start.Height) * _arm.Height) / (_arm.Width * _arm.Width + _arm.Height * _arm.Height);
                double most = MostTimes(dragged);
                double scale = Math.Max(Math.Min(MainWindow.MinScale, _startScale * most), _startScale * Math.Min(times, most));
                dragged.PutAt(Opposite(_start, edge, dragged.SizeAt(scale)), scale);
            }
            else if (!dragged.ShowsTiles)      // a bar or text has no room to give, so a side sizes it too
            {
                bool across = (edge & (ResizeEdge.Left | ResizeEdge.Right)) != 0;
                double most = MostTimes(dragged);
                double scale = Math.Max(Math.Min(MainWindow.MinScale, _startScale * most), _startScale * Math.Min(across ? wanted.Width / _start.Width : wanted.Height / _start.Height, most));
                dragged.PutAt(Opposite(_start, edge, dragged.SizeAt(scale)), scale);
            }
            else if (!dragged.Format.IsFree)      // there the panel follows the readings
            {
                var least = dragged.SizeAt(_startScale, stretched: false);
                dragged.PutAt(Opposite(_start, edge, new Size(Math.Max(least.Width, wanted.Width), Math.Max(least.Height, wanted.Height))), _startScale);
            }
        }

        /// <summary>How many times larger it can get on its screen. Less than one for a piece that is too full for the screen and was squeezed onto it.</summary>
        private double MostTimes(MainWindow dragged)
        {
            var (area, full) = (PlacementMath.PickArea(_start, dragged.ScreenAreas()), dragged.SizeAt(_startScale));
            return Math.Min(area.Width / Math.Max(full.Width, _start.Width), area.Height / Math.Max(full.Height, _start.Height));
        }

        /// <summary>The start with another size; the side across from the one being dragged stays.</summary>
        private static Rect Opposite(Rect start, ResizeEdge edge, Size size) => new Rect(
            new Point((edge & ResizeEdge.Left) != 0 ? start.Right - size.Width : start.Left, (edge & ResizeEdge.Top) != 0 ? start.Bottom - size.Height : start.Top), size);

        public void EndSizing(MainWindow dragged)
        {
            var at = dragged.ShownBounds;
            double scale = dragged.Scale;
            var least = dragged.SizeAt(scale, stretched: false);
            var place = _custom.PlaceOf(dragged.Piece) with { Left = at.Left, Top = at.Top, Scale = scale };
            if (dragged.ShowsTiles && !dragged.Format.IsFree) place = place with { StretchX = Math.Max(1, at.Width / least.Width), StretchY = Math.Max(1, at.Height / least.Height) };
            dragged.SetPlace(place);
        }
    }
}
