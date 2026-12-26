using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The group or reading in the user's hand on a bar or in text, while the layout is being edited. Its picture follows the pointer and a blue line shows
    /// where it will go; nothing changes until it is let go. A whole group can also leave, as a tile can: to another overlay or to one of its own.
    /// </summary>
    public sealed class StripHand
    {
        private static readonly Brush Blue = FaultViewModel.Frozen("#17A9E1"), Tint = FaultViewModel.Frozen("#3317A9E1"), Dim = FaultViewModel.Frozen("#A0141D26");
        private static readonly Pen Mark = MarkPen();
        private static Pen MarkPen() { var pen = new Pen(Blue, 1.5); pen.Freeze(); return pen; }

        public const string Stays = "A reading stays in its group. Drag the group name to move them all", Full = "There can be no more overlays";

        private readonly FrameworkElement _art;
        private readonly Func<IReadOnlyList<StripGroup>> _groups;
        private readonly Func<Point, string?> _readingAt;
        private readonly Func<CustomLayoutViewModel?> _custom;      // null while nothing can be arranged
        private readonly Func<int> _piece;
        private TileDrag.FloatingTile? _picture;      // of a reading
        private TileDrag? _group;
        private DragHint? _hint;
        private (string Group, string? Reading)? _held, _hover;
        private StripDrop? _drop;
        private Point _from;
        private Vector _grab;

        /// <param name="groups">The groups as they are drawn, in the art's own units.</param>
        public StripHand(FrameworkElement art, Func<IReadOnlyList<StripGroup>> groups, Func<Point, string?> readingAt, Func<CustomLayoutViewModel?> custom, Func<int> piece)
        {
            _art = art; _groups = groups; _readingAt = readingAt; _custom = custom; _piece = piece;
            art.MouseLeftButtonDown += (_, e) =>
            {
                if (!Grab(e.GetPosition(art))) return;
                MainWindow.EscapeWasPressed();      // an earlier press does not count
                art.CaptureMouse();
                CompositionTarget.Rendering += Watch;
                e.Handled = true;      // or the press would move the window
            };
            art.MouseMove += (_, e) => { var at = e.GetPosition(art); DragTo(at); Hover(at); };
            art.MouseLeave += (_, __) => Hover(null);
            art.MouseLeftButtonUp += (_, __) => { if (_held == null) return; Drop(); art.ReleaseMouseCapture(); };
            art.LostMouseCapture += (_, __) => Cancel();
        }

        private void Watch(object? sender, EventArgs e) { if (MainWindow.EscapeWasPressed()) { Cancel(); _art.ReleaseMouseCapture(); } }

        public string? HeldGroup => _held?.Group;
        public string? HeldReading => _held?.Reading;

        /// <summary>The line where it would go, in the art's own units; empty when letting go changes nothing.</summary>
        public Rect Line => _drop?.Mark ?? Rect.Empty;

        /// <summary>What the pointer is told beside the overlay; null for nothing.</summary>
        public string? Words => _hint?.IsVisible == true ? _hint.Words : null;

        /// <summary>The group on its way over the screen, for tests.</summary>
        public TileDrag? Group => _group;

        /// <summary>A reading, or the whole group: for its name, the space around it and a reading that is alone in it.</summary>
        private (string Group, string? Reading)? At(Point at)
        {
            if (_custom() == null) return null;
            var groups = _groups();
            string? reading = _readingAt(at);
            var group = reading != null ? groups.FirstOrDefault(g => g.Name == BarOrder.GroupOf(reading)) : groups.FirstOrDefault(g => g.Area.Contains(at));
            if (group == null) return null;
            return (group.Name, reading != null && group.Readings.Count > 1 ? reading : null);
        }

        /// <summary>Boxes what a press would take while the layout is being edited; null when the pointer has gone.</summary>
        public void Hover(Point? at)
        {
            var over = at is { } p ? At(p) : null;
            _art.Cursor = over != null || _held != null ? Cursors.SizeAll : null;
            if (over == _hover) return;
            _hover = over;
            _art.InvalidateVisual();
        }

        public bool Grab(Point at)
        {
            _held = At(at);
            if (_held == null) return false;
            _from = at;
            _grab = at - PlaceOf(_held.Value).TopLeft;
            _art.InvalidateVisual();
            return true;
        }

        public void DragTo(Point at)
        {
            if (_held is not { } held) return;
            if (_picture == null && _group == null && (at - _from).Length < 4) return;      // a click is no drag
            var groups = _groups();
            Follow(at, held);
            _drop = _group is { StaysHome: false } ? null : StripArrange.Decide(groups, held.Group, held.Reading, at);
            Say(held.Reading != null && StripArrange.LeavesGroup(groups, held.Group, at) ? Stays : _group is { StaysHome: true, IsFull: true } ? Full : null);
            _art.InvalidateVisual();
        }

        public void Drop()
        {
            var (drop, group) = (_drop, _group);
            _group = null;
            End();
            group?.Drop();
            if (drop != null) _custom()?.Arrange(_piece(), drop.Rows, StripArrange.RowsOf(_groups()));
        }

        /// <summary>A drag cut short changes nothing.</summary>
        public void Cancel() { if (_held != null) End(); }

        private void End()
        {
            _held = _hover = null;
            _drop = null;
            CompositionTarget.Rendering -= Watch;
            _picture?.Close(); _picture = null;
            _group?.Cancel(); _group = null;
            _hint?.Close(); _hint = null;
            _art.Cursor = null;
            _art.InvalidateVisual();
        }

        private Rect PlaceOf((string Group, string? Reading) what)
        {
            if (_groups().FirstOrDefault(g => g.Name == what.Group) is not { } group) return Rect.Empty;
            return what.Reading == null ? group.Area : group.Readings.FirstOrDefault(r => r.Id == what.Reading)?.Place ?? group.Area;
        }

        private void Follow(Point at, (string Group, string? Reading) held)
        {
            if (Window.GetWindow(_art) is not { IsVisible: true } window) return;
            var part = PlaceOf(held);
            if (part.IsEmpty || part.Width < 1 || part.Height < 1) return;
            if (held.Reading == null && window is MainWindow overlay)
            {
                Point OnScreen(Point p) => new Point(window.Left, window.Top) + (Vector)_art.TranslatePoint(p, window);
                _group ??= new TileDrag(overlay, _art, held.Group, OnScreen(_from), part);
                _group.Move(OnScreen(at));
                return;
            }
            bool first = _picture == null;
            _picture ??= new TileDrag.FloatingTile(_art, 4, part);
            _picture.ShowPanel(true);
            var spot = _art.TranslatePoint(at - _grab, window);
            _picture.Left = window.Left + spot.X - 4; _picture.Top = window.Top + spot.Y - 4;
            if (first) { _picture.Show(); ClickThrough.Set(_picture, true); }
        }

        private void Say(string? words)
        {
            if (words == null) { _hint?.Say(null, Rect.Empty); return; }
            if (Window.GetWindow(_art) is { } window) (_hint ??= new DragHint()).Say(words, new Rect(window.Left, window.Top, window.ActualWidth, window.ActualHeight));
        }

        /// <summary>The box around what is held or pointed at, or that group being changed in Settings, and the line where it would go; over everything else, in the art's own units.</summary>
        public void Draw(DrawingContext dc)
        {
            if (_custom() is not { } custom) return;
            if (_held is { } held)
            {
                if (_picture != null || _group != null) dc.DrawRectangle(Dim, null, PlaceOf(held));
                else Box(held);
                if (!Line.IsEmpty) dc.DrawRoundedRectangle(Blue, null, Line, 1.5, 1.5);
            }
            else if (_hover is { } hover) Box(hover);
            else if (custom.MarkedGroup is { } marked && (custom.MarkedPiece ?? _piece()) == _piece()) Box((marked, null));

            void Box((string, string?) what)
            {
                var place = PlaceOf(what);
                if (place.Width > 6 && place.Height > 4) dc.DrawRoundedRectangle(Tint, Mark, Rect.Inflate(place, -1.5, -1), 4, 4);
            }
        }
    }
}
