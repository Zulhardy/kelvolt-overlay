using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Wv2Overlay.Settings;
using Wv2Overlay.Sound;

namespace Wv2Overlay.Ui
{
    /// <summary>When the alarm sounds are heard, as two bars in the style of <see cref="AlarmPicture"/>: a block for each sound, and a line that goes along while the beat is played.</summary>
    public sealed class RepeatPicture : FrameworkElement
    {
        /// <summary>The time a bar shows, in seconds: twice the longest repeat, so there is always one to be seen.</summary>
        public const int Span = 2 * AlertSettings.MaxRepeat;

        private const double Bar = 24, Gap = 5, Names = 56, SoundSeconds = 0.6;
        private static readonly Brush DimYellow = FaultViewModel.Frozen("#8F7A1C"), Yellow = FaultViewModel.Frozen("#F2C200"),
            DimRed = FaultViewModel.Frozen("#7A2E2A"), Red = FaultViewModel.Frozen("#E5483B");
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

        private (int Warning, int Critical) _repeats = (AlertSettings.DefaultRepeat, AlertSettings.DefaultRepeat);
        private (Chime Level, double Seconds)? _at;

        public RepeatPicture()
        {
            Height = 2 * Bar + Gap;
            Margin = new Thickness(0, 6, 0, 0);
            SetResourceReference(NameInkProperty, "Secondary");
        }

        public static readonly DependencyProperty NameInkProperty = DependencyProperty.Register(nameof(NameInk), typeof(Brush), typeof(RepeatPicture),
            new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>The colour of the names in front of the bars, also when the menus change from dark to light.</summary>
        public Brush NameInk { get => (Brush)GetValue(NameInkProperty); set => SetValue(NameInkProperty, value); }

        /// <summary>Seconds between the sounds of each level.</summary>
        public (int Warning, int Critical) Repeats { get => _repeats; set { _repeats = value; InvalidateVisual(); } }

        /// <summary>How far the beat being played is; null for none.</summary>
        public (Chime Level, double Seconds)? At { get => _at; set { if (_at == value) return; _at = value; InvalidateVisual(); } }

        /// <summary>When a level is heard in the time a bar shows.</summary>
        public static IReadOnlyList<int> Beats(int repeat) => Enumerable.Range(0, (Span + repeat - 1) / repeat).Select(i => i * repeat).ToList();

        protected override void OnRender(DrawingContext dc)
        {
            if (ActualWidth <= Names) return;
            Draw(dc, 0, Chime.Warning, Repeats.Warning, Yellow, DimYellow);
            Draw(dc, Bar + Gap, Chime.Critical, Repeats.Critical, Red, DimRed);
        }

        private void Draw(DrawingContext dc, double top, Chime level, int repeat, Brush sound, Brush quiet)
        {
            FormattedText Write(string s, Brush brush) => new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, 11.5, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            var name = Write(level.ToString(), NameInk);
            dc.DrawText(name, new Point(0, top + (Bar - name.Height) / 2));

            double width = ActualWidth - Names, second = width / Span;
            dc.PushTransform(new TranslateTransform(Names, top));
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, Bar), 5, 5));
            dc.DrawRectangle(quiet, null, new Rect(0, 0, width, Bar));
            foreach (int beat in Beats(repeat)) dc.DrawRectangle(sound, null, new Rect(beat * second, 0, SoundSeconds * second, Bar));
            var words = Write(Ui.Seconds.Text(repeat), Brushes.White);
            double room = (repeat - SoundSeconds) * second;
            if (words.Width + 6 <= room) dc.DrawText(words, new Point(SoundSeconds * second + (room - words.Width) / 2, (Bar - words.Height) / 2));
            if (At is { } at && at.Level == level) dc.DrawRectangle(Brushes.White, null, new Rect(Math.Min(width - 3, at.Seconds * second), 0, 3, Bar));
            dc.Pop();
            dc.Pop();
        }
    }
}
