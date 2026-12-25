using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>One reading on the Readings page: its name, which opens its options below, its bell and its switch.</summary>
    public sealed class ReadingRow : StackPanel
    {
        private readonly OverlayViewModel _overlay;
        private readonly string _id;
        private readonly TextBlock _name = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        private readonly OpenMark _arrow = new OpenMark();
        private readonly Border _square = new Border { Width = 13, Height = 13, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center };

        public ReadingRow(OverlayViewModel overlay, ComponentInfo info, CheckBox show, UIElement? note)
        {
            _overlay = overlay;
            _id = info.Id;
            Switch = show;
            show.VerticalAlignment = VerticalAlignment.Center;
            _name.ToolTip = info.Tip;

            Bell = new SwitchBox { VerticalAlignment = VerticalAlignment.Center, };
            Bell.SetResourceReference(StyleProperty, "Bell");
            Bell.Click += (_, __) => _overlay.SetWatched(_id, Bell.IsChecked == true);

            var line = new DockPanel { MinHeight = 32 };
            DockPanel.SetDock(show, Dock.Right);
            DockPanel.SetDock(Bell, Dock.Right);
            _track.SetResourceReference(StyleProperty, "Segments");
            DockPanel.SetDock(_track, Dock.Right);
            line.Children.Add(show);
            line.Children.Add(Bell);
            line.Children.Add(_track);
            var name = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (_id == "checks") _name.Margin = new Thickness(22 + OpenMark.Room, 0, 0, 0);   // words in fixed colours and no limits: nothing to open
            else { name.Children.Add(_arrow); name.Children.Add(_square); }
            name.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _name, _where } });
            if (note != null) name.Children.Add(note);
            if (_id == "checks") line.Children.Add(name);
            else
            {
                OpenButton = new Button { Content = name };
                OpenButton.SetResourceReference(StyleProperty, "OpenLine");
                line.Children.Add(OpenButton);
            }
            Children.Add(line);
            Refresh();
        }

        private readonly Border _track = new Border { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0) };
        private readonly TextBlock _where = SideMenu.Small();
        private readonly System.Collections.Generic.List<Button> _overlays = new();

        /// <summary>The numbers of the overlays: the one the reading is in, and a click on another moves it there. Shown for a reading that is on, when there are several.</summary>
        public System.Collections.Generic.IReadOnlyList<Button> OverlayButtons => _overlays;

        private void ShowOverlays()
        {
            int count = _overlay.Custom.PieceCount, piece = _overlay.Custom.PieceOf(_id);
            bool on = count > 1 && piece >= 0;
            _track.Visibility = _where.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            int wanted = on ? count : 0;
            if (_overlays.Count != wanted)
            {
                _overlays.Clear();
                _track.Child = SideMenu.NumberRow(wanted, p => _overlay.Custom.MoveTo(_id, p), _overlays);
            }
            _where.Text = on ? $"In overlay {piece + 1}" : "";
            for (int i = 0; i < _overlays.Count; i++) SideMenu.Mark(_overlays[i], i == piece);
        }

        private const string NeedsToBeOn = "Switch this reading on too: only readings on the overlay can alert.";

        public CheckBox Switch { get; }
        public SwitchBox Bell { get; }

        /// <summary>Null for the WireView checks, which have no options.</summary>
        public Button? OpenButton { get; }

        /// <summary>The options below the line; null while they are closed.</summary>
        public ReadingOptions? Options { get; private set; }

        public string Title => _name.Text;

        /// <summary>Watched, but not on the overlay, so it cannot alert.</summary>
        public bool WatchedButOff { get; private set; }

        /// <summary>The square's colour, <c>#RRGGBB</c>.</summary>
        public string Colour { get; private set; } = "";

        /// <summary>Opens or closes the options. What is still being typed there counts.</summary>
        public void Show(bool open)
        {
            if (open == (Options != null)) return;
            if (open) Children.Add(Options = new ReadingOptions(_overlay, _id) { AlertNote = { Text = NeedsToBeOn } });
            else
            {
                var closing = Options!;
                closing.Commit();
                closing.Detach();
                Options = null;
                Children.Remove(closing);
            }
            Refresh();
        }

        public void Refresh()
        {
            _name.Text = _overlay.Custom.TitleOf(_id);
            _arrow.IsOpen = Options != null;
            ShowOverlays();
            Colour = _overlay.ShownStyleOf(_id).Normal;
            _square.Background = FaultViewModel.Frozen(Colour);
            bool watched = _overlay.IsWatched(_id);
            WatchedButOff = watched && !_overlay.BoxesOnScreen().Contains(_id);
            Bell.IsChecked = watched;
            Bell.Tag = WatchedButOff ? "Off" : null;   // an outline instead of a full bell
            Bell.ToolTip = WatchedButOff ? NeedsToBeOn : "Watch this reading in alert mode, which is in the Alerts menu";
            Options?.ShowAlertNote(WatchedButOff);
            AutomationProperties.SetName(Switch, "Show " + _name.Text);
            AutomationProperties.SetName(Bell, $"Watch {_name.Text} in alert mode");
            if (OpenButton != null) AutomationProperties.SetName(OpenButton, "Options for " + _name.Text);
        }
    }
}
