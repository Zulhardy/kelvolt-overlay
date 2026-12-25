using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One reading in the Readings menu. On the overlay it has its colour, its name, which opens its own menu, its bell and its switch; one that is off has only its name and its switch.</summary>
    public sealed class ReadingRow : DockPanel
    {
        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly string _id;
        private readonly TextBlock _name = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock _plain = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly Border _square = new Border { Width = 13, Height = 13, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center };
        private readonly Border _track = new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) };
        private readonly List<Button> _overlays = new();

        /// <param name="open">Opens the menu of the reading.</param>
        public ReadingRow(OverlayViewModel overlay, ComponentInfo info, Action<string> open)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _id = info.Id;
            MinHeight = 34;

            Switch = new SwitchBox { VerticalAlignment = VerticalAlignment.Center };
            Switch.SetResourceReference(StyleProperty, "Switch");
            Switch.Click += (_, __) => _layout.SetEnabled(_id, Switch.IsChecked == true);
            Bell = new SwitchBox { VerticalAlignment = VerticalAlignment.Center, ToolTip = "Watch this reading in alert mode, which is in the Alerts menu" };
            Bell.SetResourceReference(StyleProperty, "Bell");
            Bell.Click += (_, __) => _overlay.SetWatched(_id, Bell.IsChecked == true);
            _track.SetResourceReference(StyleProperty, "Segments");
            foreach (var right in new FrameworkElement[] { Switch, Bell, _track }) { SetDock(right, Dock.Right); Children.Add(right); }

            _plain.ToolTip = info.Tip;
            Children.Add(_plain);
            if (_id != "checks")      // words in fixed colours, and no limits: nothing to open
            {
                var name = new DockPanel { Children = { _square, _name } };
                OpenButton = new Button { Content = name, HorizontalContentAlignment = HorizontalAlignment.Stretch, ToolTip = (info.Tip is { Length: > 0 } tip ? tip + "\n" : "") + "Click for its size, colour, limits and alarm" };
                OpenButton.SetResourceReference(StyleProperty, "OpenLine");
                OpenButton.Click += (_, __) => open(_id);
                Children.Add(OpenButton);
            }
            Refresh();
        }

        public SwitchBox Switch { get; }
        public SwitchBox Bell { get; }

        /// <summary>Opens the reading's own menu; null for the WireView checks, which have none.</summary>
        public Button? OpenButton { get; }

        /// <summary>The numbers of the overlays: the one the reading is in, and a click on another moves it there. Only for a reading that is on, when there are several.</summary>
        public IReadOnlyList<Button> OverlayButtons => _overlays;

        public string Title => _plain.Text;

        /// <summary>The square's colour, <c>#RRGGBB</c>.</summary>
        public string Colour { get; private set; } = "";

        public void Refresh()
        {
            bool on = _layout.IsEnabled(_id);
            static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;
            _name.Text = _plain.Text = _layout.TitleOf(_id);
            Switch.IsChecked = on;
            Bell.IsChecked = _overlay.IsWatched(_id);
            Bell.Visibility = When(on);
            if (OpenButton != null) OpenButton.Visibility = When(on);
            _plain.Visibility = When(!on || OpenButton == null);
            Colour = _overlay.ShownStyleOf(_id).Normal;
            _square.Background = FaultViewModel.Frozen(Colour);
            ShowOverlays(on);
            AutomationProperties.SetName(Switch, "Show " + Title);
            AutomationProperties.SetName(Bell, $"Watch {Title} in alert mode");
            if (OpenButton != null) AutomationProperties.SetName(OpenButton, Title + " settings");
        }

        private void ShowOverlays(bool on)
        {
            int count = on && _layout.PieceCount > 1 ? _layout.PieceCount : 0, piece = _layout.PieceOf(_id);
            _track.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_overlays.Count != count)
            {
                _overlays.Clear();
                _track.Child = SideMenu.NumberRow(count, p => _layout.MoveTo(_id, p), _overlays);
            }
            for (int i = 0; i < count; i++) SideMenu.Mark(_overlays[i], i == piece);
        }
    }
}
