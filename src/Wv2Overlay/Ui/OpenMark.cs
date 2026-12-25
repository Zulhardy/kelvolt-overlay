using System.Windows;
using System.Windows.Controls;

namespace Wv2Overlay.Ui
{
    /// <summary>The small arrow button in front of everything in Settings that opens: it points right while closed and down while open. The whole line is what one clicks.</summary>
    public sealed class OpenMark : Control
    {
        /// <summary>What it takes of the line, with the room after it.</summary>
        public const double Room = 28;

        public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(OpenMark), new PropertyMetadata(false));

        public OpenMark()
        {
            Focusable = false;
            VerticalAlignment = VerticalAlignment.Center;
        }

        public bool IsOpen { get => (bool)GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    }
}
