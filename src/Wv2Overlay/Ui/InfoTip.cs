using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace Wv2Overlay.Ui
{
    /// <summary>The small "i" at the top right of a setting's name. A click shows the setting's hover tip and keeps it up until the next click anywhere.</summary>
    public sealed class InfoTip : Button
    {
        public static readonly DependencyProperty OfProperty =
            DependencyProperty.Register(nameof(Of), typeof(FrameworkElement), typeof(InfoTip), new PropertyMetadata(null));

        private readonly TextBlock _text = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 280, FontSize = 12, Foreground = FaultViewModel.Frozen("#DFE7EF") };
        private readonly Popup _popup;
        private DateTime _closed;

        public InfoTip()
        {
            _popup = new Popup
            {
                PlacementTarget = this, Placement = PlacementMode.Bottom, VerticalOffset = 4, StaysOpen = false, AllowsTransparency = true,
                Child = new Border
                {
                    Child = _text, Padding = new Thickness(10, 7, 10, 8), CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1),
                    Background = FaultViewModel.Frozen("#22303F"), BorderBrush = FaultViewModel.Frozen("#3A4859"),
                },
            };
            _popup.Closed += (_, __) => _closed = DateTime.UtcNow;
            Unloaded += (_, __) => _popup.IsOpen = false;
            IsVisibleChanged += (_, __) => { if (!IsVisible) _popup.IsOpen = false; };
            System.Windows.Automation.AutomationProperties.SetName(this, "More information");
        }

        /// <summary>The control whose hover tip this shows; for a row of choices, the panel that holds them, and every choice is explained.</summary>
        public FrameworkElement? Of { get => (FrameworkElement?)GetValue(OfProperty); set => SetValue(OfProperty, value); }

        public bool IsOpen => _popup.IsOpen;

        /// <summary>What a click shows.</summary>
        public string Message => Of switch
        {
            { ToolTip: string own } => own,
            Panel choices => string.Join(Environment.NewLine, choices.Children.OfType<Button>().Where(b => b is not InfoTip && b.ToolTip is string).Select(b => $"{b.Content}: {b.ToolTip}")),
            _ => "",
        };

        /// <summary>An element with an "i" after it that shows its hover tip; the element alone when it has none.</summary>
        public static FrameworkElement Beside(FrameworkElement element, FrameworkElement? of = null)
        {
            of ??= element;
            if (of.ToolTip is not string) return element;
            var info = new InfoTip { Of = of };
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, Margin = element.Margin };
            element.Margin = new Thickness(0);   // the row has it now, so the "i" sits at the element's own top
            row.SetBinding(VisibilityProperty, new Binding(nameof(Visibility)) { Source = element });
            row.Children.Add(element);
            row.Children.Add(info);
            return row;
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            ToolTip = _popup.IsOpen ? null : Message;   // hovering it works like hovering the setting
            base.OnMouseEnter(e);
        }

        /// <summary>Raises no Click: it would bubble up to the switch or group heading this sits in.</summary>
        protected override void OnClick()
        {
            if (DateTime.UtcNow - _closed < TimeSpan.FromMilliseconds(300)) return;   // this same click has just closed it
            ToolTip = null;
            _text.Text = Message;
            _text.FontFamily = FontFamily;
            _popup.IsOpen = _text.Text.Length > 0;
        }
    }
}
