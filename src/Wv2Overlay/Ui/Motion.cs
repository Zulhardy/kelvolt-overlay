using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// How the menus move, in the style of Windows 11: every time and curve is here. A movement is only drawn: what was clicked counts at once, no window changes size for it,
    /// and at the end nothing of it is left. With "Animation effects" off in Windows there is none.
    /// </summary>
    public static class Motion
    {
        internal static readonly TimeSpan Open = Ms(250), Page = Ms(300), Unfold = Ms(333), Quick = Ms(167), Glide = Ms(200), Fade = Ms(83);

        /// <summary>For tests; null asks Windows.</summary>
        internal static bool? Force;

        public static bool On => Force ?? SystemParameters.ClientAreaAnimation;

        private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

        // ---- Something that opens ---------------------------------------------------------------------

        /// <summary>A right-click menu or its list: slides down from under the pointer.</summary>
        public static void SlideOpen(FrameworkElement menu) => Uncover(menu, 32, Open);

        /// <summary>What folds open inside a menu.</summary>
        public static void Uncover(FrameworkElement body) => Uncover(body, 60, Unfold);

        private static void Uncover(FrameworkElement body, double from, TimeSpan time) => Run(body, time, () =>
        {
            var clip = new RectangleGeometry(new Rect(0, from, 0, 0));
            body.Clip = clip;
            Shift(body, 0, -from, time);
            // how high it is shows once it is laid out, which is before anything of it is drawn
            void LaidOut(object? _, EventArgs __)
            {
                body.LayoutUpdated -= LaidOut;
                if (body.Clip != clip) return;
                var (w, h) = (body.ActualWidth, body.ActualHeight);
                clip.Rect = new Rect(0, from, w, 0);
                clip.BeginAnimation(RectangleGeometry.RectProperty, new RectAnimationUsingKeyFrames { KeyFrames = { new DiscreteRectKeyFrame(new Rect(0, from, w, 0), Start), new SplineRectKeyFrame(new Rect(0, 0, w, h), time, Curve) } });
            }
            body.LayoutUpdated += LaidOut;
            body.InvalidateArrange();
        });

        /// <summary>A menu beside the overlay.</summary>
        public static void GrowOpen(FrameworkElement content) => Run(content, Open, () =>
        {
            var scale = new ScaleTransform(0.92, 0.92, content.ActualWidth / 2, content.ActualHeight / 2);
            content.RenderTransform = scale;
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Eased(0.92, 1, Open, FillBehavior.HoldEnd));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, Eased(0.92, 1, Open, FillBehavior.HoldEnd));
            Appear(content, Open);
        });

        /// <summary>Another page of Settings.</summary>
        public static void RiseIn(FrameworkElement page) => Run(page, Page, () => { Shift(page, 0, 48, Page); Appear(page, Page); });

        /// <summary>A menu in the place of another: from the right going deeper, from the left coming back.</summary>
        public static void FromSide(FrameworkElement content, double dx) => Run(content, Open, () => { Shift(content, dx, 0, Open); Appear(content, Open); });

        /// <summary>Shows or hides what a line folds open. Closing is at once.</summary>
        public static void Fold(FrameworkElement body, bool open)
        {
            bool was = body.Visibility == Visibility.Visible;
            body.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            if (open && !was && body.IsLoaded && body.IsVisible) Uncover(body);
        }

        public static readonly DependencyProperty IsUnfoldedProperty = DependencyProperty.RegisterAttached("IsUnfolded", typeof(bool), typeof(Motion),
            new PropertyMetadata(false, (body, e) => Fold((FrameworkElement)body, (bool)e.NewValue)));
        public static void SetIsUnfolded(DependencyObject on, bool value) => on.SetValue(IsUnfoldedProperty, value);
        public static bool GetIsUnfolded(DependencyObject on) => (bool)on.GetValue(IsUnfoldedProperty);

        /// <summary>One movement of an element at a time. A new one ends the one before it.</summary>
        private sealed class Movement { public Action? End; }

        private static readonly DependencyProperty MovementProperty = DependencyProperty.RegisterAttached("Movement", typeof(Movement), typeof(Motion));

        private static void Run(FrameworkElement on, TimeSpan time, Action begin)
        {
            (on.GetValue(MovementProperty) as Movement)?.End?.Invoke();
            if (!On) return;
            var run = new Movement();
            on.SetValue(MovementProperty, run);
            run.End = () =>
            {
                run.End = null;
                on.ClearValue(UIElement.OpacityProperty);
                on.BeginAnimation(UIElement.OpacityProperty, null);
                on.ClearValue(UIElement.RenderTransformProperty);
                on.ClearValue(UIElement.ClipProperty);
                on.ClearValue(MovementProperty);
            };
            begin();
            // a clock of its own tells the end, also when the menu closed meanwhile
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = time + Ms(30) };
            timer.Tick += (_, __) => { timer.Stop(); run.End?.Invoke(); };
            timer.Start();
        }

        private static void Shift(FrameworkElement on, double dx, double dy, TimeSpan time)
        {
            var shift = new TranslateTransform(dx, dy);
            on.RenderTransform = shift;
            if (dx != 0) shift.BeginAnimation(TranslateTransform.XProperty, Eased(dx, 0, time, FillBehavior.HoldEnd));
            if (dy != 0) shift.BeginAnimation(TranslateTransform.YProperty, Eased(dy, 0, time, FillBehavior.HoldEnd));
        }

        private static void Appear(UIElement on, TimeSpan time)
        {
            on.Opacity = 0;
            on.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, time));
        }

        private static readonly KeyTime Start = KeyTime.FromTimeSpan(TimeSpan.Zero);
        private static readonly KeySpline Curve = Frozen(new KeySpline(0, 0, 0, 1));
        private static T Frozen<T>(T it) where T : Freezable { it.Freeze(); return it; }

        internal static DoubleAnimationUsingKeyFrames Eased(double from, double to, TimeSpan time, FillBehavior after = FillBehavior.Stop) =>
            new DoubleAnimationUsingKeyFrames { KeyFrames = { new DiscreteDoubleKeyFrame(from, Start), new SplineDoubleKeyFrame(to, time, Curve) }, FillBehavior = after };

        // ---- Parts of a button or switch: set by the triggers in MenuStyles --------------------------------

        /// <summary>How far to the right it stands: the knob of a switch.</summary>
        public static readonly DependencyProperty GlideXProperty = Part("GlideX", (on, to) =>
        {
            if (on.RenderTransform is not TranslateTransform { IsFrozen: false } shift) on.RenderTransform = shift = new TranslateTransform();
            Change(on, shift, TranslateTransform.XProperty, to, from => Eased(from, to, Quick));
        });
        public static void SetGlideX(DependencyObject on, double value) => on.SetValue(GlideXProperty, value);
        public static double GetGlideX(DependencyObject on) => (double)on.GetValue(GlideXProperty);

        /// <summary>How far it is turned, in degrees: the arrow in front of what folds open.</summary>
        public static readonly DependencyProperty TurnProperty = Part("Turn", (on, to) =>
        {
            if (on.RenderTransform is not RotateTransform { IsFrozen: false } turn) on.RenderTransform = turn = new RotateTransform();
            Change(on, turn, RotateTransform.AngleProperty, to, from => Eased(from, to, Quick));
        });
        public static void SetTurn(DependencyObject on, double value) => on.SetValue(TurnProperty, value);
        public static double GetTurn(DependencyObject on) => (double)on.GetValue(TurnProperty);

        /// <summary>How much it is seen: the shade under the mouse.</summary>
        public static readonly DependencyProperty ShadeProperty = Part("Shade", (on, to) =>
            Change(on, on, UIElement.OpacityProperty, to, from => new DoubleAnimation(from, to, Fade) { FillBehavior = FillBehavior.Stop }));
        public static void SetShade(DependencyObject on, double value) => on.SetValue(ShadeProperty, value);
        public static double GetShade(DependencyObject on) => (double)on.GetValue(ShadeProperty);

        private static DependencyProperty Part(string name, Action<FrameworkElement, double> change) =>
            DependencyProperty.RegisterAttached(name, typeof(double), typeof(Motion), new PropertyMetadata(0.0, (on, e) => change((FrameworkElement)on, (double)e.NewValue)));

        /// <summary>From where it is now, also halfway another change. What is not on screen yet just stands where it belongs.</summary>
        private static void Change(FrameworkElement on, IAnimatable what, DependencyProperty property, double to, Func<double, AnimationTimeline> move)
        {
            var it = (DependencyObject)what;
            double now = (double)it.GetValue(property);
            it.SetValue(property, to);
            what.BeginAnimation(property, null);
            if (!On || !on.IsLoaded || !on.IsVisible || now == to) return;
            var animation = move(now);
            animation.Completed += (_, __) => { if ((double)it.GetValue(property) == to) what.BeginAnimation(property, null); };      // else another change is under way
            what.BeginAnimation(property, animation);
        }

        // ---- Another colour ---------------------------------------------------------------------------------

        /// <summary>Changes windows at once, each under a picture of how it was that fades away.</summary>
        public static void CrossFade(IEnumerable<Window> windows, Action change)
        {
            var pictures = new List<(AdornerLayer Layer, Was Was)>();
            foreach (var window in windows)
            {
                if (!On || !window.IsVisible || window.Content is not FrameworkElement { ActualWidth: > 0, ActualHeight: > 0 } content || AdornerLayer.GetAdornerLayer(content) is not { } layer) continue;
                foreach (var old in layer.GetAdorners(content) ?? Array.Empty<Adorner>()) if (old is Was) layer.Remove(old);
                pictures.Add((layer, new Was(content, window.Background)));
            }
            change();
            foreach (var (layer, was) in pictures)
            {
                layer.Add(was);
                var fade = new DoubleAnimation(1, 0, Open);
                fade.Completed += (_, __) => layer.Remove(was);
                was.BeginAnimation(UIElement.OpacityProperty, fade);
            }
        }

        private sealed class Was : Adorner
        {
            private readonly RenderTargetBitmap _picture;

            public Was(FrameworkElement of, Brush back) : base(of)
            {
                IsHitTestVisible = false;
                var dpi = VisualTreeHelper.GetDpi(of);
                _picture = new RenderTargetBitmap((int)Math.Ceiling(of.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(of.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
                var under = new DrawingVisual();
                using (var dc = under.RenderOpen()) dc.DrawRectangle(back, null, new Rect(of.RenderSize));
                _picture.Render(under);
                _picture.Render(of);
            }

            protected override void OnRender(DrawingContext dc) => dc.DrawImage(_picture, new Rect(AdornedElement.RenderSize));
        }
    }
}
