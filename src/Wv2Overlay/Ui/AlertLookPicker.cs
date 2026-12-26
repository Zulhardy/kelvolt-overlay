using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The looks a reading's alert can have, open below its line on the Alerts page: as in the layout, a tile in any size and design, a strip or text.</summary>
    public sealed class AlertLookPicker : Border
    {
        private static readonly (AlertShape? Shape, string Text, string Tip)[] Shapes =
        {
            (null, "As in layout", "The size and design it has in your layout"), (AlertShape.Small, "Small", "A small tile"), (AlertShape.Medium, "Medium", "A medium tile"),
            (AlertShape.Large, "Large", "A large tile"), (AlertShape.Bar, "Bar", "One short strip"), (AlertShape.Text, "Text", "A line of text"),
        };

        private readonly OverlayViewModel _overlay;
        private readonly string _id;
        private readonly Action<Action> _change;
        private readonly Dictionary<string, Button> _shapes = new Dictionary<string, Button>();
        private readonly WrapPanel _pictures = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) };
        private readonly TextBlock _unused = new TextBlock
        {
            Text = "Not used while Show is set to Everything: then your whole layout appears.", FontSize = 12, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 7, 0, 0),
        }.Ink("Warning");
        private string _drawn = "";

        /// <param name="change">Runs a change to the settings, once what is still being typed on the page has been taken.</param>
        public AlertLookPicker(OverlayViewModel overlay, string id, Action<Action> change, Action<AlertLook?> useForAll)
        {
            (_overlay, _id, _change) = (overlay, id, change);
            SetResourceReference(BackgroundProperty, "Hover");
            CornerRadius = new CornerRadius(6);
            Padding = new Thickness(12, 10, 12, 10);
            Margin = new Thickness(0, 8, 0, 2);

            var row = new UniformGrid { Rows = 1 };
            foreach (var (shape, text, tip) in Shapes)
            {
                var button = new Button { Content = text, ToolTip = tip, Padding = new Thickness(2, 3, 2, 3) };
                button.Click += (_, __) => Choose(shape is { } s ? new AlertLook(s) : null);
                _shapes[text] = button;
                row.Children.Add(button);
            }
            var track = new Border { Child = row };
            track.SetResourceReference(StyleProperty, "Segments");
            AllButton = new Button { Content = "Use for all readings", FontSize = 12, Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 9, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "Gives every reading in this list the same look" };
            AllButton.Click += (_, __) => useForAll(Look);
            var stack = new StackPanel();
            foreach (var part in new UIElement[] { track, _pictures, _unused, AllButton }) stack.Children.Add(part);
            Child = stack;
            Refresh();
        }

        private AlertLook? Look => _overlay.Alerts.LookOf(_id);

        public Button AllButton { get; }
        public TextBlock UnusedNote => _unused;
        public Button ShapeButton(string text) => _shapes[text];

        /// <summary>A picture for each design of the chosen size; none when there is nothing to choose.</summary>
        public IReadOnlyList<Button> Pictures => _pictures.Children.OfType<Button>().ToList();

        /// <summary>A look in a few words, for the button on the reading's line.</summary>
        public static string Describe(AlertLook? look) => look?.Shape switch
        {
            null => "As in layout", AlertShape.Bar => "Bar", AlertShape.Text => "Text", AlertShape.Large => "Large tile", AlertShape.Medium => "Medium tile", _ => "Small tile",
        };

        private void Choose(AlertLook? look)
        {
            if (look?.Shape == Look?.Shape && look?.Design == null) return;      // the size it already has: the design stays
            _change(() => _overlay.Alerts = _overlay.Alerts.WithLook(_id, look));
        }

        public void Refresh()
        {
            var look = Look;
            for (int i = 0; i < Shapes.Length; i++) Mark(_shapes[Shapes[i].Text], Shapes[i].Shape == look?.Shape, "Segment");
            _unused.Visibility = _overlay.Alerts.Show == AlertShow.Everything ? Visibility.Visible : Visibility.Collapsed;
            var designs = look is { IsTile: true } ? BoxDesigns.Options(_id) : Array.Empty<TileDesign>();
            if (designs.Length < 2) designs = Array.Empty<TileDesign>();
            string now = designs.Length == 0 ? "" : $"{look!.Shape} {AlertSample.Key(_overlay, _id)}";
            if (now != _drawn) { _drawn = now; Draw(designs, look); }
            _pictures.Visibility = designs.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            for (int i = 0; i < designs.Length; i++) Mark((Button)_pictures.Children[i], designs[i].ToString() == look!.Design, "Picture");
        }

        private static void Mark(Button button, bool on, string style)
        {
            button.SetResourceReference(StyleProperty, on ? style + "On" : style);
            AutomationProperties.SetItemStatus(button, on ? "Chosen" : "");
        }

        private void Draw(TileDesign[] designs, AlertLook? look)
        {
            _pictures.Children.Clear();
            if (designs.Length == 0) return;
            var sample = AlertSample.Of(_overlay, _id);
            for (int i = 0; i < designs.Length; i++)
            {
                var choice = new AlertLook(look!.Shape, designs[i].ToString());
                var picture = new Button
                {
                    Padding = new Thickness(3), Margin = new Thickness(0, 0, 6, 6),
                    Content = new Viewbox { Width = look.Shape switch { AlertShape.Small => 76, AlertShape.Medium => 136, _ => 210 }, Child = AlertSample.Draw(_overlay.AlertBox(_id, choice, sample), sample) },
                };
                string name = BoxDesigns.Name(BoxDesigns.At(designs[i], look.Shape == AlertShape.Small ? 3 : 6));
                picture.ToolTip = name;
                AutomationProperties.SetName(picture, $"{name}, design {i + 1} of {designs.Length}");
                picture.Click += (_, __) => Choose(choice);
                _pictures.Children.Add(picture);
            }
        }
    }
}
