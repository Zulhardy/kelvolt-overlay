using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Only the boxes of an alert, at the place chosen for alerts, whatever layout the overlay has. The mouse goes through it.</summary>
    public partial class AlertStripWindow : Window
    {
        public static readonly DependencyProperty ScaleProperty =
            DependencyProperty.Register(nameof(Scale), typeof(double), typeof(AlertStripWindow), new PropertyMetadata(1.0));

        public static readonly DependencyProperty CanvasSizeProperty =
            DependencyProperty.Register(nameof(CanvasSize), typeof(Size), typeof(AlertStripWindow), new PropertyMetadata(new Size(130, 78)));

        /// <summary>A box's fades, and the slide of the others into the room it leaves or takes.</summary>
        public static readonly TimeSpan FadeIn = TimeSpan.FromMilliseconds(500), FadeOut = TimeSpan.FromMilliseconds(800), Slide = TimeSpan.FromMilliseconds(350);

        private readonly OverlayViewModel _vm;
        private readonly List<CustomItemViewModel> _order = new List<CustomItemViewModel>();        // left to right, with the ones on their way out
        private readonly HashSet<CustomItemViewModel> _leaving = new HashSet<CustomItemViewModel>();
        private Action _again = () => { };
        private string _placedFor = "";

        public AlertStripWindow(OverlayViewModel vm)
        {
            DataContext = _vm = vm;
            InitializeComponent();
            IsVisibleChanged += (_, __) =>
            {
                vm.IsAlertStripVisible = IsVisible;
                if (IsVisible) return;
                Shown.Clear(); _order.Clear(); _leaving.Clear();   // the next alert starts afresh
            };
            SourceInitialized += (_, __) => ClickThrough.Set(this, true);
        }

        /// <summary>The boxes in the window: the alert's, and any that are still fading away.</summary>
        public ObservableCollection<CustomItemViewModel> Shown { get; } = new ObservableCollection<CustomItemViewModel>();

        /// <summary>The element a box is drawn in.</summary>
        public UIElement? Container(string id) =>
            Shown.LastOrDefault(b => b.Id == id) is { } box ? Boxes.ItemContainerGenerator.ContainerFromItem(box) as UIElement : null;

        /// <summary>The size of the alerts without a size of their own.</summary>
        public double Scale { get => (double)GetValue(ScaleProperty); private set => SetValue(ScaleProperty, value); }

        /// <summary>What the boxes take up in design units.</summary>
        public Size CanvasSize { get => (Size)GetValue(CanvasSizeProperty); private set => SetValue(CanvasSizeProperty, value); }

        /// <summary>Arranges the alert's boxes, each at its own size or else the overlay's, and puts them where the user wants alerts: on the overlay's screen, or at a spot of their own. They never cover the corner bell: where they would, they start beside it.</summary>
        public void Place(double scale, Rect overlay, Rect bell, IReadOnlyList<Rect> workAreas)
        {
            if (_vm.AlertBoxes.Count == 0 || workAreas.Count == 0) return;
            _again = () => Place(scale, overlay, bell, workAreas);
            bool fresh = !IsVisible;   // then the whole window fades in
            var before = Shown.ToDictionary(b => b, b => ScreenSpot(b));
            var arrived = TakeBoxes(fresh);

            Point? own = _vm.Alerts.OwnSpot;
            var area = AreaFor(_vm.Alerts, overlay, workAreas);
            var (placed, at, size) = Fit(area, scale);
            if (new Rect(at.Spot, size).IntersectsWith(bell))
            {
                double left = bell.Right + BellGap;
                (placed, at, size) = Fit(new Rect(left, area.Top, Math.Max(1, area.Right - left), area.Height), scale);
            }

            // While boxes come and go the window only grows, so one that is sliding is never cut off.
            var window = new Rect(at.Spot, size);
            string placedFor = $"{_vm.Alerts.Place} {own} {area} {at.Scale}";
            if (!fresh && placedFor == _placedFor) window.Union(new Rect(Left, Top, Width, Height));
            _placedFor = placedFor;
            var offset = at.Spot - window.TopLeft;
            for (int i = 0; i < _order.Count; i++)
            {
                _order[i].Free = new Rect(placed[i].TopLeft + offset / at.Scale, _order[i].Box.Size);
                _order[i].AlertPlace = new Rect(_order[i].Box.TopLeft, placed[i].Size);
                _order[i].AlertScale = at.Scale * placed[i].Width / _order[i].Box.Width;
            }
            Scale = at.Scale;
            CanvasSize = new Size(window.Width / at.Scale, window.Height / at.Scale);
            Width = window.Width; Height = window.Height;
            Left = window.Left; Top = window.Top;
            if (fresh) return;

            UpdateLayout();   // new boxes need their elements before they can fade
            foreach (var box in _order)
            {
                if (Element(box) is not { } element) continue;
                if (arrived.Contains(box)) element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, FadeIn));
                else if (before.TryGetValue(box, out var from)) SlideFrom(element, from - ScreenSpot(box));
            }
        }

        private const double BellGap = 4;

        /// <summary>The screen alerts appear on: the overlay's, or the one with the user's own spot.</summary>
        public static Rect AreaFor(AlertSettings alerts, Rect overlay, IReadOnlyList<Rect> workAreas) =>
            PlacementMath.PickArea(alerts.Place == AlertPlace.Own && alerts.OwnSpot is Point p ? new Rect(p, new Size(1, 1)) : overlay, workAreas);

        /// <summary>Takes over the alert's boxes in their order; those no longer in it keep their place while they fade away. Returns the new ones.</summary>
        private HashSet<CustomItemViewModel> TakeBoxes(bool fresh)
        {
            if (fresh) { Shown.Clear(); _order.Clear(); _leaving.Clear(); }
            var arrived = _vm.AlertBoxes.Where(b => !Shown.Contains(b)).ToHashSet();
            var going = _order.Select((box, index) => (box, index)).Where(o => !_vm.AlertBoxes.Contains(o.box)).ToList();
            _order.Clear();
            _order.AddRange(_vm.AlertBoxes);
            foreach (var (box, index) in going) _order.Insert(Math.Min(index, _order.Count), box);
            foreach (var box in arrived) Shown.Add(box);
            foreach (var (box, _) in going) if (_leaving.Add(box)) Leave(box);
            foreach (var box in _vm.AlertBoxes)
                if (_leaving.Remove(box)) Element(box)?.BeginAnimation(OpacityProperty, new DoubleAnimation(1, FadeIn));   // back before it was gone
            return arrived;
        }

        private void Leave(CustomItemViewModel box)
        {
            var fade = new DoubleAnimation(0, FadeOut);
            fade.Completed += (_, __) =>
            {
                if (!_leaving.Remove(box)) return;   // it came back, or the window has closed up
                Shown.Remove(box);
                _order.Remove(box);
                _again();
            };
            Element(box)?.BeginAnimation(OpacityProperty, fade);
        }

        private UIElement? Element(CustomItemViewModel box) => Boxes.ItemContainerGenerator.ContainerFromItem(box) as UIElement;

        /// <summary>Where a box is seen now, a slide that is under way included.</summary>
        private Point ScreenSpot(CustomItemViewModel box)
        {
            var spot = new Point(Left + box.Box.X * Scale, Top + box.Box.Y * Scale);
            return Element(box)?.RenderTransform is TranslateTransform t ? spot + new Vector(t.X, t.Y) : spot;
        }

        private static void SlideFrom(UIElement element, Vector by)
        {
            if (Math.Abs(by.X) < 0.5 && Math.Abs(by.Y) < 0.5) return;
            var move = new TranslateTransform();
            element.RenderTransform = move;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(by.X, 0, Slide) { EasingFunction = ease });
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(by.Y, 0, Slide) { EasingFunction = ease });
        }

        private (IReadOnlyList<Rect> Placed, (Point Spot, double Scale) At, Size Size) Fit(Rect area, double scale)
        {
            var alerts = _vm.Alerts;
            var (each, shared) = AlertLayout.Scales(_order, alerts, scale, area.Size);
            scale = shared;
            var sizes = _order.Zip(each, (b, own) => new Size(b.Box.Width * own / shared, b.Box.Height * own / shared)).ToList();
            var (placed, total) = AlertLayout.Arrange(sizes, area.Width / scale, alerts.Place);
            scale = Math.Min(scale, area.Height / total.Height);
            var size = new Size(total.Width * scale, total.Height * scale);
            return (placed, (AlertLayout.Spot(alerts.Place, alerts.OwnSpot, size, area), scale), size);
        }
    }
}
