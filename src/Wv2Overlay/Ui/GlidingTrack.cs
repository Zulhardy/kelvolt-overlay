using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>How the chosen one is marked: filled behind it, or with a small bar at its left.</summary>
    public enum TrackMark { Pill, Side }

    /// <summary>Holds the buttons of one choice, and marks the chosen one. The mark glides to the next one that is chosen.</summary>
    public sealed class GlidingTrack : Border
    {
        /// <summary>Set by the style of a button that is chosen.</summary>
        public static readonly DependencyProperty IsChosenProperty = DependencyProperty.RegisterAttached("IsChosen", typeof(bool), typeof(GlidingTrack), new PropertyMetadata(false, (button, _) =>
        {
            for (var up = VisualTreeHelper.GetParent(button); up != null; up = VisualTreeHelper.GetParent(up))
                if (up is GlidingTrack track) { track.InvalidateArrange(); return; }
        }));
        public static bool GetIsChosen(DependencyObject on) => (bool)on.GetValue(IsChosenProperty);
        public static void SetIsChosen(DependencyObject on, bool value) => on.SetValue(IsChosenProperty, value);

        private static readonly DependencyProperty WayProperty = DependencyProperty.Register("Way", typeof(double), typeof(GlidingTrack), new PropertyMetadata(1.0, (track, _) => ((GlidingTrack)track)._mark.InvalidateVisual()));

        private static readonly DependencyProperty InkProperty = DependencyProperty.Register("Ink", typeof(Brush), typeof(GlidingTrack), new PropertyMetadata(null, (track, _) => ((GlidingTrack)track)._mark.InvalidateVisual()));

        private readonly Drawn _mark;
        private UIElement? _chosen;
        private Rect _from = Rect.Empty, _to = Rect.Empty;
        private TrackMark _kind;

        public GlidingTrack()
        {
            _mark = new Drawn(this) { IsHitTestVisible = false };
            AddVisualChild(_mark);
            Mark = TrackMark.Pill;
        }

        public TrackMark Mark
        {
            get => _kind;
            set { _kind = value; SetResourceReference(InkProperty, value == TrackMark.Pill ? "Chosen" : "Accent"); }
        }

        /// <summary>Where the mark is now; empty while nothing is chosen.</summary>
        public Rect MarkPlace
        {
            get
            {
                double way = (double)GetValue(WayProperty);
                if (_to.IsEmpty || _from.IsEmpty || way >= 1) return _to;
                if (_kind == TrackMark.Pill) return Between(_from, _to, way);
                const double reached = 0.4;      // it stretches to the new one, and then lets go of the old one
                var both = Rect.Union(_from, _to);
                return way < reached ? Between(_from, both, way / reached) : Between(both, _to, (way - reached) / (1 - reached));
            }
        }

        private static Rect Between(Rect a, Rect b, double way)
        {
            double At(double from, double to) => from + (to - from) * way;
            return new Rect(At(a.X, b.X), At(a.Y, b.Y), At(a.Width, b.Width), At(a.Height, b.Height));
        }

        protected override Size ArrangeOverride(Size size)
        {
            size = base.ArrangeOverride(size);
            _mark.Arrange(new Rect(size));
            Follow(Child == null ? null : Find(Child));
            return size;
        }

        private static UIElement? Find(DependencyObject from)
        {
            if (from is UIElement { Visibility: Visibility.Visible } on && GetIsChosen(on)) return on;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(from); i++) if (Find(VisualTreeHelper.GetChild(from, i)) is { } found) return found;
            return null;
        }

        private void Follow(UIElement? chosen)
        {
            var to = Rect.Empty;
            if (chosen != null)
            {
                to = chosen.TransformToAncestor(this).TransformBounds(new Rect(chosen.RenderSize));
                if (_kind == TrackMark.Side) to = new Rect(to.X, to.Y + Math.Min(8, to.Height / 3), 3, Math.Max(0, to.Height - 2 * Math.Min(8, to.Height / 3)));
            }
            bool another = chosen != _chosen;
            var now = MarkPlace;
            _chosen = chosen;
            _to = to;
            if (another)
            {
                Stand();
                if (Motion.On && IsLoaded && IsVisible && !now.IsEmpty && !to.IsEmpty)
                {
                    _from = now;
                    var glide = Motion.Eased(0, 1, _kind == TrackMark.Pill ? Motion.Glide : Motion.Page, FillBehavior.HoldEnd);
                    glide.Completed += (_, __) => { if ((double)GetValue(WayProperty) >= 1) Stand(); };      // else it is on its way to another
                    SetValue(WayProperty, 0.0);      // this frame is drawn before the movement counts
                    BeginAnimation(WayProperty, glide);
                }
            }
            _mark.InvalidateVisual();
        }

        private void Stand()
        {
            SetValue(WayProperty, 1.0);
            BeginAnimation(WayProperty, null);
        }

        // behind the buttons that are filled, in front of the pages, which have a fill of their own
        protected override int VisualChildrenCount => base.VisualChildrenCount + 1;
        protected override Visual GetVisualChild(int index)
        {
            int mark = _kind == TrackMark.Pill ? 0 : base.VisualChildrenCount;
            return index == mark ? _mark : base.GetVisualChild(index > mark ? index - 1 : index);
        }

        private sealed class Drawn : FrameworkElement
        {
            private readonly GlidingTrack _track;
            public Drawn(GlidingTrack track) => _track = track;

            protected override void OnRender(DrawingContext dc)
            {
                var at = _track.MarkPlace;
                double round = _track._kind == TrackMark.Pill ? 5 : 1.5;
                if (!at.IsEmpty) dc.DrawRoundedRectangle((Brush)_track.GetValue(InkProperty), null, at, round, round);
            }
        }
    }
}
