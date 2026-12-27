using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The times of the alarms in one line that opens: three sliders and a picture of one round. On the Alerts page they are everyone's; in a
    /// reading's options they follow the global ones until one is moved.
    /// </summary>
    public class AlarmTiming : StackPanel
    {
        private readonly string? _id;
        private OverlayViewModel? _overlay;
        private bool _showing;
        private readonly StackPanel _body = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(OpenMark.Room, 4, 0, 6) };
        private readonly OpenMark _arrow = new OpenMark();
        private readonly List<(Slider Slider, TextBlock Value)> _lines = new List<(Slider, TextBlock)>();

        /// <summary>For every reading, on the Alerts page.</summary>
        public AlarmTiming() : this(null) { }

        /// <param name="inAlertMode">Only the pulse and the rest, as lines among the other times of alert mode, which has a wait of its own.</param>
        public AlarmTiming(string? id, bool inAlertMode = false)
        {
            _id = id;
            Summary.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            var words = new StackPanel();
            words.Children.Add(new TextBlock { Text = "Timing" });
            words.Children.Add(Summary);
            var line = new DockPanel();
            line.Children.Add(_arrow);
            line.Children.Add(words);
            OpenButton = new Button { Content = line, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            OpenButton.SetResourceReference(StyleProperty, "OpenLine");
            OpenButton.Click += (_, __) => Open(_body.Visibility != Visibility.Visible);

            AutoButton = new ResetButton("Reset Timing", id == null ? "Reset to the usual times" : OpacityLine.Again);
            AutoButton.Click += (_, __) => Change(own => new TileAlarm(own.On), _ => new AlarmTimes());

            var head = new DockPanel();
            DockPanel.SetDock(AutoButton, Dock.Right);
            head.Children.Add(AutoButton);
            head.Children.Add(OpenButton);
            if (!inAlertMode) Children.Add(head);
            if (id != null)      // under the line that opens, so a click on the link does not open it
            {
                Note = new SettingNote("this reading", () => _overlay?.OpenSetting(GlobalSetting.AlarmTiming), "Alerts menu") { Margin = new Thickness(OpenMark.Room, -3, 0, 7) };
                Children.Add(Note);
            }
            Children.Add(_body);

            WaitSlider = Add("Wait before alarm", "Skips short spikes", 0, AlarmTimes.Most, (own, v) => own with { Wait = v }, (times, v) => times with { Wait = v });
            PulseSlider = Add("Alarm for", "How long it pulses", 1, AlarmTimes.Most, (own, v) => own with { Pulse = v }, (times, v) => times with { Pulse = v });
            RestSlider = Add("Then rest for", "Before it pulses again", 0, AlarmTimes.Once, (own, v) => own with { Rest = v }, (times, v) => times with { Rest = v });
            Picture = new AlarmPicture();
            _body.Children.Add(Picture);
            var note = new TextBlock { Text = "At Critical it pulses twice as fast, without a rest", FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 0) };
            note.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            _body.Children.Add(note);
            if (!inAlertMode) return;
            _body.Children[0].Visibility = Picture.Visibility = Visibility.Collapsed;
            _body.Margin = new Thickness(0);
            _body.Visibility = Visibility.Visible;
            note.Margin = new Thickness(0, 0, 0, 7);
        }

        public Button OpenButton { get; }
        public Button AutoButton { get; }
        public TextBlock Summary { get; } = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap };
        /// <summary>For one reading: whether it has times of its own.</summary>
        public SettingNote? Note { get; }
        public Slider WaitSlider { get; }
        public Slider PulseSlider { get; }
        public Slider RestSlider { get; }
        public AlarmPicture Picture { get; }

        public void Attach(OverlayViewModel overlay)
        {
            _overlay = overlay;
            if (_id != null) Picture.Follow(() => overlay.AlarmAt(_id));
            Refresh();
        }

        public void Open(bool open)
        {
            _body.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            _arrow.IsOpen = open;
        }

        /// <summary>The times as they are set now.</summary>
        public void Refresh()
        {
            if (_overlay is not { } overlay) return;
            var times = _id == null ? overlay.Alerts.SharedAlarm : overlay.Alerts.AlarmTimesOf(_id);
            _showing = true;
            (WaitSlider.Value, PulseSlider.Value, RestSlider.Value) = (times.Wait, times.Pulse, times.Rest);
            _showing = false;
            (_lines[0].Value.Text, _lines[1].Value.Text, _lines[2].Value.Text) = (WaitText(times), Seconds.Text(times.Pulse), RestText(times));
            string rest = times.Rest == 0 ? "no rest" : times.Rest == AlarmTimes.Once ? "once" : "rest " + Seconds.Text(times.Rest);
            Summary.Text = $"{(times.Wait == 0 ? "right away" : "wait " + Seconds.Text(times.Wait))}, alarm {Seconds.Text(times.Pulse)}, {rest}";
            var own = _id == null ? new TileAlarm() : overlay.Alerts.AlarmOf(_id);
            bool auto = own with { On = null } == new TileAlarm();
            AutoButton.IsEnabled = _id == null ? times != new AlarmTimes() : !auto;
            Note?.Show(!auto);
            AutomationProperties.SetName(OpenButton, "Timing: " + Summary.Text);
            Picture.Times = times;
        }

        private static string WaitText(AlarmTimes times) => times.Wait == 0 ? "Right away" : Seconds.Text(times.Wait);
        private static string RestText(AlarmTimes times) => times.Rest == 0 ? "No rest" : times.Rest == AlarmTimes.Once ? "Don't repeat" : Seconds.Text(times.Rest);

        private void Change(Func<TileAlarm, TileAlarm> own, Func<AlarmTimes, AlarmTimes> shared)
        {
            if (_overlay is not { } overlay) return;
            overlay.Alerts = _id == null ? overlay.Alerts with { Alarm = shared(overlay.Alerts.SharedAlarm) } : overlay.Alerts.WithAlarm(_id, own(overlay.Alerts.AlarmOf(_id)));
            Refresh();
        }

        private Slider Add(string name, string hint, int least, int most, Func<TileAlarm, int, TileAlarm> own, Func<AlarmTimes, int, AlarmTimes> shared)
        {
            var slider = new Slider { Minimum = least, Maximum = most, TickFrequency = 1, SmallChange = 1, LargeChange = 5, IsSnapToTickEnabled = true };
            slider.SetResourceReference(StyleProperty, "ThinSlider");
            slider.Width = _id == null ? 190 : 120;
            AutomationProperties.SetName(slider, name);
            slider.ValueChanged += (_, e) =>
            {
                int seconds = (int)Math.Round(e.NewValue);
                if (!_showing) Change(o => own(o, seconds), t => shared(t, seconds));
            };
            var value = new TextBlock();
            value.SetResourceReference(StyleProperty, "SliderValue");
            value.Width = 78;
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(new TextBlock { Text = name });
            var small = new TextBlock { Text = hint, FontSize = 12, TextWrapping = TextWrapping.Wrap };
            small.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");
            words.Children.Add(small);
            var dock = new DockPanel();
            DockPanel.SetDock(value, Dock.Right);
            DockPanel.SetDock(slider, Dock.Right);
            dock.Children.Add(value);
            dock.Children.Add(slider);
            dock.Children.Add(words);
            var line = new Border { Child = dock };
            line.SetResourceReference(StyleProperty, "SubLine");
            _body.Children.Add(line);
            _lines.Add((slider, value));
            return slider;
        }
    }

    /// <summary>The pulse and the rest among the times of alert mode. They are the same ones as those of the alarms.</summary>
    public sealed class AlertPulseTimes : AlarmTiming
    {
        public AlertPulseTimes() : base(null, inAlertMode: true) { }
    }

    /// <summary>One round of an alarm as a bar: the wait, the pulsing and the rest, and for one reading a line that shows where its alarm is now.</summary>
    public sealed class AlarmPicture : FrameworkElement
    {
        private static readonly Brush WaitBrush = FaultViewModel.Frozen("#1E3A4A"), PulseBrush = FaultViewModel.Frozen("#F2C200"), RestBrush = FaultViewModel.Frozen("#8F7A1C"),
            DarkText = FaultViewModel.Frozen("#0F141A");
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        private Func<double?>? _where;
        private AlarmTimes _times = new AlarmTimes();

        /// <summary>How long a rest without an end is drawn.</summary>
        private const int LongRest = 10;

        public AlarmPicture()
        {
            Height = 24;
            Margin = new Thickness(0, 6, 0, 0);
            _timer.Tick += (_, __) => { if (_where?.Invoke() != At) { At = _where?.Invoke(); InvalidateVisual(); } };
            IsVisibleChanged += (_, __) => { if (IsVisible && _where != null) _timer.Start(); else _timer.Stop(); };
            Unloaded += (_, __) => _timer.Stop();
        }

        public double? At { get; private set; }

        public AlarmTimes Times { get => _times; set { _times = value; InvalidateVisual(); } }

        public void Follow(Func<double?> where) => _where = where;

        /// <summary>The parts of the bar, with the seconds each takes of it.</summary>
        public static IReadOnlyList<(AlarmPart Part, int Seconds, string Text)> PartsOf(AlarmTimes times)
        {
            var parts = new List<(AlarmPart, int, string)>();
            if (times.Wait > 0) parts.Add((AlarmPart.Wait, times.Wait, "Wait " + Ui.Seconds.Text(times.Wait)));
            parts.Add((AlarmPart.Pulse, times.Pulse, "Alarm " + Ui.Seconds.Text(times.Pulse)));
            if (times.Rest > 0) parts.Add(times.Rest == AlarmTimes.Once ? (AlarmPart.Rest, LongRest, "Rest") : (AlarmPart.Rest, times.Rest, "Rest " + Ui.Seconds.Text(times.Rest)));
            return parts;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (ActualWidth <= 0) return;
            var parts = PartsOf(Times);
            double all = 0, x = 0;
            foreach (var part in parts) all += part.Seconds;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight), 5, 5));
            foreach (var (part, seconds, words) in parts)
            {
                double width = ActualWidth * seconds / all;
                dc.DrawRectangle(part == AlarmPart.Wait ? WaitBrush : part == AlarmPart.Pulse ? PulseBrush : RestBrush, null, new Rect(x, 0, width, ActualHeight));
                FormattedText Write(string s) => new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 11.5, part == AlarmPart.Pulse ? DarkText : Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
                var text = Write(words);
                if (text.Width + 6 > width) text = Write(words.Split(' ')[0]);      // no room for the time as well
                if (text.Width + 6 <= width) dc.DrawText(text, new Point(x + (width - text.Width) / 2, (ActualHeight - text.Height) / 2));      // a sliver has no room for its name
                x += width;
            }
            if (At is { } at) dc.DrawRectangle(Brushes.White, null, new Rect(Math.Min(ActualWidth - 3, ActualWidth * at / all), 0, 3, ActualHeight));
            dc.Pop();
        }
    }
}
