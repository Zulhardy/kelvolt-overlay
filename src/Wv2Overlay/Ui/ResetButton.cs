using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The one look of everything that puts something back as it came with the app: a round arrow. Alone beside a single value, where it is grey while there is
    /// nothing to put back; with words where it puts back several things at once.
    /// </summary>
    public sealed class ResetButton : Button
    {
        public const double IconWidth = 27;
        private readonly Viewbox _icon;
        private string _words = "";

        public ResetButton()
        {
            SetResourceReference(StyleProperty, typeof(Button));
            var arrow = new Path { Data = IconArt.Reset, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            arrow.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { Source = this });
            _icon = new Viewbox { Width = 13, Height = 13, Child = new Canvas { Width = 24, Height = 24, Children = { arrow } } };
            Content = _icon;
            Width = IconWidth;
            Padding = new Thickness(0, 5, 0, 5);
            VerticalAlignment = VerticalAlignment.Center;
            ToolTipService.SetShowOnDisabled(this, true);
        }

        /// <param name="name">What a screen reader calls it, as the arrow has no words.</param>
        public ResetButton(string name, string tip) : this()
        {
            ToolTip = tip;
            AutomationProperties.SetName(this, name);
        }

        /// <summary>
        /// With nothing left to put back it is switched off. Windows would then give the cursor to the whole card around it and scroll that into view,
        /// so the page would jump. The control beside it gets the cursor instead.
        /// </summary>
        protected override void OnClick()
        {
            base.OnClick();
            if (IsKeyboardFocused && !IsEnabled) MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }

        /// <summary>What it puts back, when that is more than the value beside it.</summary>
        public string Words
        {
            get => _words;
            set
            {
                _words = value;
                Content = null;                 // the arrow can only be in one place
                _icon.Margin = new Thickness(0, 0, 6, 0);
                Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { _icon, new TextBlock { Text = value, VerticalAlignment = VerticalAlignment.Center } } };
                ClearValue(WidthProperty);
                ClearValue(PaddingProperty);
                AutomationProperties.SetName(this, value);
            }
        }
    }
}
