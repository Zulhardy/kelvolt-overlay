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
            first.IsVisibleChanged += (_, __) => FollowFirst();
            first.Closed += (_, __) => { foreach (var w in _others.ToList()) w.Close(); Title?.Close(); };
            first.PlaceChanged += PlaceTitle;
        }

        /// <summary>The windows by the number of their piece.</summary>
        public IReadOnlyList<MainWindow> Windows => _others.Prepend(_first).ToList();

        /// <summary>Everything of the overlay on the screen: the piece last pointed at, the others and the title bar.</summary>
        public IReadOnlyList<Rect> Bounds
        {
            get
            {
                var all = Windows.Where(w => w.IsVisible && w != Pointed).Prepend(Pointed).Select(w => w.Bounds).ToList();
                if (TitleShown) all.Add(new Rect(Title!.Left, Title.Top, Title.ActualWidth, Title.ActualHeight));
                return all;
            }
        }

        public bool IsDragging => Windows.Any(w => w.IsDragging);

        /// <summary>Whether a point in device pixels is on one of the pieces.</summary>
        public bool IsUnder(Point px) => OnTitle(px) || Windows.Any(w => w.IsVisible && w.OnScreenPixels().Contains(px));

        /// <summary>The window that shows a reading; null when none does.</summary>
        public MainWindow? WindowOf(string id) => Windows.FirstOrDefault(w => w.AreaOf(id) != null);

        public void SetClickThrough(bool on)
        {
            _clickThrough = on;
            foreach (var w in Windows) ClickThrough.Set(w, on);
            if (Title != null) ClickThrough.Set(Title, on);
        }

        // ---- The title bar ------------------------------------------------------------------------------

        private bool _titleWanted = true;

        /// <summary>Stands beside one of the pieces; a layout in one piece has its top row in the window instead. Null until it is first needed.</summary>
        public HeaderWindow? Title { get; private set; }
        public bool TitleShown => Title?.IsVisible == true;

        /// <summary>The piece last pointed at.</summary>
        public MainWindow Pointed
        {
            get
            {
                var windows = Windows;
                var at = windows[Math.Min(_custom.ActivePiece, windows.Count - 1)];
                return at.IsVisible ? at : windows.FirstOrDefault(w => w.IsVisible) ?? at;
            }
        }

        private bool OnTitle(Point px) => TitleShown && new Rect(Title!.PointToScreen(new Point()), Title.PointToScreen(new Point(Title.ActualWidth, Title.ActualHeight))).Contains(px);

        /// <summary>The pointer is there, in device pixels: the title bar goes to the piece under it.</summary>
        public void PointAt(Point px)
        {
            if (!_custom.ShowsPieces || IsDragging) return;
            if (!OnTitle(px) && Windows.FirstOrDefault(w => w.IsVisible && w.OnScreenPixels().Contains(px)) is { } under) _custom.ActivePiece = under.Piece;
            PlaceTitle();
        }

        internal void ShowTitle(bool on) { _titleWanted = on; PlaceTitle(); }

        /// <summary>How far the pointer is into the wait for the title bar, shown on the piece it rests on.</summary>
        public void SetWake(double progress) { foreach (var w in Windows) w.WakeProgress = w == Pointed ? progress : 0; }

        internal void PlaceTitle()
        {
            if (_busy) return;
            bool on = _titleWanted && _first.IsVisible && _custom.ShowsPieces && _others.Count > 0 && Pointed.IsVisible;
            bool was = TitleShown;
            if (on)
            {
                if (Title == null)
                {
                    Title = new HeaderWindow(_first);
                    Title.SetBinding(UIElement.OpacityProperty, new Binding(nameof(Window.Opacity)) { Source = _first });
                    Title.SourceInitialized += (_, __) => ClickThrough.Set(Title, _clickThrough);
                }
                Title.StandBeside(Pointed, _first.PanelBrush.Opacity);
                if (!was) { Title.Show(); Title.FadeIn(TimeSpan.FromMilliseconds(150)); }
            }
            else if (was) Title!.Hide();
            if (was != on) _first.ShowLostDot();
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
                foreach (var w in Windows) { double own = _custom.PlaceOf(w.Piece).Scale; w.ShowPiece(own > 0 ? own : usual); }
                FollowFirst();
                KeepPlaces();
            }
            finally { _busy = false; }
            _first.ShowTitleAsWanted();
        }

        /// <summary>The layout is shown in one window again.</summary>
        internal void Leave() { while (_others.Count > 0) CloseLast(); Title?.Hide(); }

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

        private void FollowFirst()
        {
            foreach (var w in _others)
            {
                bool wanted = _first.IsVisible && _custom.TilesOf(w.Piece).Count > 0;      // all its readings may be left out for now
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
                if (Math.Abs(place.Left - at.Left) > 1 || Math.Abs(place.Top - at.Top) > 1 || place.Scale <= 0)
                    w.SetPlace(place with { Left = at.Left, Top = at.Top, Scale = place.Scale > 0 ? place.Scale : w.Scale });
            }
        }

        /// <summary>Everything at its starting size, the pieces below each other from the starting place.</summary>
        internal void Reset(Point start)
        {
            foreach (var w in Windows)
            {
                _custom.SetPlace(w.Piece, new LayoutPiece(start.X, start.Y, Scale: 1));
                start.Y += w.ShownBounds.Height + 46;      // the title bar fits between
            }
        }

        // ---- Sizing -------------------------------------------------------------------------------------

        private Rect _start;
        private double _startScale;

        public void StartSizing(MainWindow dragged) { _start = dragged.ShownBounds; _startScale = dragged.Scale; }

        /// <summary>A corner sizes the piece, a side makes room in it. The other pieces stay as they are.</summary>
        public void SizeTo(MainWindow dragged, ResizeEdge edge, Rect wanted)
        {
            bool corner = (edge & (ResizeEdge.Left | ResizeEdge.Right)) != 0 && (edge & (ResizeEdge.Top | ResizeEdge.Bottom)) != 0;
            if (corner)
            {
                // the pointer's place along the diagonal
                double times = (wanted.Width * _start.Width + wanted.Height * _start.Height) / (_start.Width * _start.Width + _start.Height * _start.Height);
                var area = PlacementMath.PickArea(_start, MainWindow.WorkAreasDip());
                double most = Math.Min(area.Width / _start.Width, area.Height / _start.Height);
                double scale = Math.Max(MainWindow.MinScale, _startScale * Math.Min(times, most));
                dragged.PutAt(Opposite(_start, edge, dragged.SizeAt(scale)), scale);
            }
            else if (!_custom.IsFree)      // there the panel follows the readings
            {
                var least = dragged.SizeAt(_startScale, stretched: false);
                dragged.PutAt(Opposite(_start, edge, new Size(Math.Max(least.Width, wanted.Width), Math.Max(least.Height, wanted.Height))), _startScale);
            }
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
            if (!_custom.IsFree) place = place with { StretchX = Math.Max(1, at.Width / least.Width), StretchY = Math.Max(1, at.Height / least.Height) };
            dragged.SetPlace(place);
        }
    }
}
