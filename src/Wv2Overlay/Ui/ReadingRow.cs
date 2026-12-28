using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One reading in the menu of an overlay. One that is in it has its colour, its name, the category it goes back to, a wrench for its own menu, its bell and its switch; any other has only its name and its switch.</summary>
    public sealed class ReadingRow : DockPanel
    {
        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly string _id;
        private readonly TextBlock _name = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock _plain = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly Border _square = new Border { Width = 13, Height = 13, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center, BorderThickness = new Thickness(1) };
        private readonly TextBlock _elsewhere = SideMenu.Small();
        private readonly StackPanel _off;
        private readonly Button _wrench;
        private readonly TextBlock _category = SideMenu.Small(), _plainCategory = SideMenu.Small();

        /// <param name="open">Opens the menu of the reading.</param>
        /// <param name="turn">Its switch was clicked: into the overlay, or out of it.</param>
        public ReadingRow(OverlayViewModel overlay, ComponentInfo info, Action<string> open, Action<string, bool> turn)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _id = info.Id;
            MinHeight = 34;

            Switch = new SwitchBox { VerticalAlignment = VerticalAlignment.Center };
            Switch.SetResourceReference(StyleProperty, "Switch");
            ToolTipService.SetShowOnDisabled(Switch, true);
            Switch.Click += (_, __) => turn(_id, Switch.IsChecked == true);
            Bell = new SwitchBox { VerticalAlignment = VerticalAlignment.Center, ToolTip = "Include this reading in on-screen alerts, which are in the Alarms and alerts menu" };
            Bell.SetResourceReference(StyleProperty, "Bell");
            Bell.Click += (_, __) => _overlay.SetWatched(_id, Bell.IsChecked == true);
            _wrench = new Button { Content = IconArt.Icon(IconArt.Wrench, 15), ToolTip = "Its size, colour, limits and alarm" };
            _wrench.SetResourceReference(StyleProperty, "RowIcon");
            _wrench.Click += (_, __) => open(_id);
            foreach (var right in new FrameworkElement[] { Switch, Bell, _wrench }) { SetDock(right, Dock.Right); Children.Add(right); }
            foreach (var category in new[] { _category, _plainCategory })
            {
                category.Width = 104;
                category.TextWrapping = TextWrapping.NoWrap;
                category.VerticalAlignment = VerticalAlignment.Center;
                SetDock(category, Dock.Right);
            }
            Children.Add(_plainCategory);

            _plain.ToolTip = info.Tip;
            _off = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _plain, _elsewhere } };
            Children.Add(_off);
            if (_id != "checks")      // words in fixed colours, and no limits: nothing to open
            {
                var name = new DockPanel { Children = { _square, _category, _name } };
                OpenButton = new Button { Content = name, HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = (info.Tip is { Length: > 0 } tip ? tip + "\n" : "") + "Click for its size, colour, limits and alarm" };
                OpenButton.SetResourceReference(StyleProperty, "OpenLine");
                OpenButton.Click += (_, __) => open(_id);
                Children.Add(OpenButton);
            }
        }

        public SwitchBox Switch { get; }
        public SwitchBox Bell { get; }

        /// <summary>Opens the reading's own menu; null for the WireView checks, which have none.</summary>
        public Button? OpenButton { get; }

        /// <summary>Opens the same menu, for who does not think of clicking the name.</summary>
        public Button Wrench => _wrench;

        /// <summary>Where it is in the groups below once it is switched off.</summary>
        public string Category => _category.Text;

        public string Title => _plain.Text;

        /// <summary>The square's colour, <c>#RRGGBB</c>.</summary>
        public string Colour { get; private set; } = "";

        /// <summary>The words under a reading that is in another overlay; empty for any other.</summary>
        public string Elsewhere => _elsewhere.Text;

        /// <param name="piece">The overlay the menu is about.</param>
        /// <param name="last">It is the only one in that overlay, and stays.</param>
        public void Refresh(int piece, bool last)
        {
            int at = _layout.PieceOf(_id);
            bool here = at == piece;
            static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            _name.Text = _plain.Text = _layout.TitleOf(_id);
            _elsewhere.Text = at >= 0 && !here ? $"in overlay {at + 1}, switch on to move it here" : "";
            _elsewhere.Visibility = When(Elsewhere.Length > 0);
            Switch.IsChecked = here;
            Switch.IsEnabled = !last;
            Switch.ToolTip = !last ? null : _layout.PieceCount > 1 ? "The last reading here stays. Remove takes the whole overlay away" : "The last reading stays";
            var group = _overlay.CardOf(ComponentCatalog.Find(_id)!);
            _category.Text = _plainCategory.Text = group == ComponentGroup.WvpPower && _overlay.Connector == PinsFrom.Card ? _overlay.PinCard!.Short : _overlay.CardTitle(group);
            Bell.IsChecked = _overlay.IsWatched(_id);
            Bell.Visibility = When(here);
            if (OpenButton != null) OpenButton.Visibility = When(here);
            _wrench.Visibility = !here ? Visibility.Collapsed : OpenButton == null ? Visibility.Hidden : Visibility.Visible;      // hidden keeps the columns straight
            _off.Visibility = When(!here || OpenButton == null);
            _off.Margin = new Thickness(here ? _square.Width + _square.Margin.Right + 1 : 0, 0, 0, 0);      // in line with the names above and below
            _plainCategory.Visibility = When(here && OpenButton == null);
            Colour = _overlay.ShownStyleOf(_id).Normal;
            _square.Background = FaultViewModel.Frozen(Colour);
            _square.SetResourceReference(Border.BorderBrushProperty, "KnobEdge");
            AutomationProperties.SetName(Switch, $"Show {Title}" + (Elsewhere.Length > 0 ? $", in overlay {at + 1}" : ""));
            AutomationProperties.SetName(Bell, $"Include {Title} in on-screen alerts");
            if (OpenButton != null) AutomationProperties.SetName(OpenButton, Title + " settings");
            AutomationProperties.SetName(_wrench, "Open the settings of " + Title);
        }
    }
}
