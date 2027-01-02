using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// The pictures of the topics under "More". Where a step is done in a menu, the picture is that menu, made of the same controls and drawn close up on
    /// the one being used; where the step shows on the overlay, it is the overlay.
    /// </summary>
    public sealed partial class HelpPicture
    {
        /// <summary>How long a reading is past its limit before it pulses, as set in Timing.</summary>
        public int Wait { get; set; } = AlarmTimes.DefaultWait;

        private Rectangle? _glow;      // the pulse of the first tile
        private readonly Canvas _closeStage = new Canvas();
        private Border? _close;
        private Point _camera;

        private void AddClose()
        {
            _close = new Border { Width = SceneWidth, Height = SceneHeight, ClipToBounds = true, Child = _closeStage, Opacity = 0 };
            _close.SetResourceReference(Border.BackgroundProperty, "Back");
            _stage.Children.Add(_close);
        }

        private string Pulse(int frame)
        {
            if (frame == 0)
            {
                ClickSettings(() => { });
                return "Mouse over it, then click the settings button";
            }
            if (frame == 1)
            {
                ShowWrench();
                OpenReading(() => { var options = Options(); Zoom(Reading(options), options.AlarmTick, 1.3, 0.93); });
                return "Click the reading: GPU Temp";
            }
            var alarm = _sample.Alerts.AlarmOf("gpuCore");
            if (frame == 2)
            {
                _sample.Alerts = _sample.Alerts.WithAlarm("gpuCore", alarm with { On = false });
                var options = Options();
                Rest();
                Zoom(Reading(options), options.AlarmTick, 1.3, 0.93);
                Later(LookSeconds, () => { options.AlarmTick.IsChecked = true; _sample.Alerts = _sample.Alerts.WithAlarm("gpuCore", alarm with { On = true }); });
                WhenMoving(LookSeconds, () => { Result(); Heat(82, "#F2C200", 600); });
                WhenMoving(ResultSeconds + 0.6, () => Heat(93, "#E5483B", 300));
                return Wait == 0 ? "Switch Alarm on: it pulsates as soon as your Warning value is reached" : $"Switch Alarm on: it pulsates {Seconds.Text(Wait)} after passing the Warning value";
            }
            _sample.Alerts = _sample.Alerts.WithAlarm("gpuCore", alarm with { On = true });
            Heat(93, "#E5483B", 300);
            var timing = Options();
            Rest();
            Zoom(Reading(timing), timing.AlarmTiming, 1.3, 0.5);
            Later(LookSeconds, () => { timing.AlarmTiming.Open(true); timing.UpdateLayout(); Aim(timing.AlarmTiming, 0.5); });
            Then();
            return "Timing sets how long it should pulsate for";
        }

        /// <summary>A click on the first tile of the overlay, whose menu is open; then its menu.</summary>
        private void OpenReading(Action opened)
        {
            Rest();
            Later(0.4, () => PointAtTile(SlotA, true));
            Later(LookSeconds, () => { _tiles["gpuCore"].Chosen.Visibility = Visibility.Visible; opened(); });
        }

        private string Sound(int frame)
        {
            var box = new ComboBox { Width = 150 };
            foreach (var name in new[] { "Off", "Glass chime", "Wooden tap", "Soft pulse" }) box.Items.Add(name);
            box.SelectedIndex = frame < 2 ? 0 : 1;
            var sound = Setting(IconArt.Sound, "Alarm sound", "", box);
            var volume = new Slider { Width = 150, Minimum = 5, Maximum = 100, Value = 50 };
            volume.SetResourceReference(StyleProperty, "ThinSlider");
            var loud = Setting(IconArt.Sound, "Volume", "", volume);
            var card = Sheet(Title("Sound", "CardTitle"), sound);
            card.Width = 460;
            if (frame == 0)
            {
                OpenPage("Alarms and alerts", () =>
                {
                    card.Children.Insert(0, Title("Alarms and alerts"));
                    Zoom(card, box, 1.15);
                });
                return "Open Alarms and alerts";
            }
            if (frame == 2) card.Children.Add(loud);
            Rest();
            if (frame == 1)
            {
                Zoom(card, box, 1.2);
                Later(LookSeconds, () => box.SelectedIndex = 1);
                return "Pick a sound and hear it";
            }
            Zoom(card, volume, 1.2, 0.5);
            Later(LookSeconds, () => { volume.Value = 75; Aim(volume, 0.75); });
            WhenMoving(LookSeconds, () => { Result(); Heat(82, "#F2C200", 600); });
            return "It chimes while the reading pulsates";
        }

        private string Preset(int frame)
        {
            if (frame == 0)
            {
                var create = new Button { Content = "+ Create overlay", HorizontalAlignment = HorizontalAlignment.Left };      // on the page, above the tiles
                OpenPage("Overlays", () => Zoom(Sheet(Title("Overlays"), Title("Your overlays", "CardTitle"), create), create, 1.5));
                return "Click on '+ Create overlay'";
            }
            Rest();
            if (frame == 1)
            {
                var (card, first) = Starts();
                Zoom(card, first, 1.1, 0.5);
                return "Choose an overlay, or 'Empty'";
            }
            if (frame == 2)
            {
                var box = new TextBox { Text = "", Width = 230, HorizontalAlignment = HorizontalAlignment.Left };
                Zoom(Sheet(Title("Your overlays", "CardTitle"), box, new TextBlock { Text = "Press Enter to create it, Esc to cancel.", FontSize = 12 }.Ink("Secondary")), box, 1.4, 0.5);
                Type(box, "Racing");
                return "For an empty one, type a name";
            }
            var save = new Button { Content = "Save and show", HorizontalAlignment = HorizontalAlignment.Left };
            save.SetResourceReference(StyleProperty, "PrimaryButton");
            Fade(_panel, 0);
            Zoom(Sheet(Title("Overlays"), save), save, 1.5);
            Later(LookSeconds, () => { Result(); Move(_panel, Beside, Top); Fade(_panel, 1); });
            return "On your screen";
        }

        /// <summary>Letters go into the box one after another.</summary>
        private void Type(TextBox box, string words)
        {
            for (int i = 1; i <= words.Length; i++) { int n = i; Later(0.12, () => box.Text = words[..n]); }
        }

        private string Games(int frame)
        {
            static Button Press(string words) => new Button { Content = words, HorizontalAlignment = HorizontalAlignment.Left };
            if (frame == 0)
            {
                var mine = Tile("My game");
                var page = Sheet(Title("Overlays"), Title("Your overlays", "CardTitle"), Tiles(3, mine, Tile("Raid"), Tile("Streaming")));
                OpenPage("Overlays", () => Zoom(page, mine, 1.2));
                return "Open 'Overlays'";
            }
            Rest();
            if (frame == 1)
            {
                static CheckBox Pick(string words)
                {
                    var box = new CheckBox { Content = words };
                    box.SetResourceReference(StyleProperty, "Tick");
                    return box;
                }
                var assign = Press("Assign games");
                Zoom(YourOverlays(3, new[] { assign }, Tile("My game", chosen: true), Tile("Raid")), assign, 1.4, 0.5);
                Later(LookSeconds, () =>
                {
                    var ticked = Pick("World of Warcraft");
                    var go = Press("Continue with 1 game");
                    go.SetResourceReference(StyleProperty, "PrimaryButton");
                    Zoom(Sheet(Title("Assign games to \u201CMy game\u201D", "CardTitle"), ticked, Pick("Cyberpunk 2077"), go), ticked, 1.4, 0.2);
                    Later(LookSeconds, () => ticked.IsChecked = true);
                    Later(0.6, () => Aim(go, 0.5));
                });
                return "Assign games, tick yours, 'Continue'";
            }
            if (frame == 2)
            {
                var drop = Press("Automatically switch overlays  \u25BE");
                Zoom(Sheet(Title("Game overlay behaviour", "CardTitle"), drop), drop, 1.2);
                return "Pick what happens";
            }
            if (frame == 3)
            {
                var everyday = ListButton(IconArt.Home);
                Zoom(YourOverlays(3, new[] { everyday }, Tile("Everyday stuff", chosen: true), Tile("Raid")), everyday, 1.4, 0.5);
                return "The house: for when no game is on";
            }
            var save = Press("Save and show");
            save.SetResourceReference(StyleProperty, "PrimaryButton");
            Fade(_panel, 0);
            Zoom(Sheet(Title("Overlays"), save), save, 1.5);
            Later(LookSeconds, () => { Result(); Move(_panel, Beside, Top); Fade(_panel, 1); });
            return "Ready for your game";
        }

        /// <summary>Several overlays of one game: the labels, the button that moves the mark, and the menu while playing.</summary>
        private string Share(int frame)
        {
            const string game = "World of Warcraft (Wow.exe)";
            if (frame == 0)
            {
                var choose = new Button { Content = "Assign games" };
                OpenPage("Overlays", () => Zoom(YourOverlays(2, new[] { choose }, Tile("Raid", chosen: true), Tile("Healing")), choose, 1.4, 0.5));
                return "Click 'Assign games' and tick its game";
            }
            Rest();
            if (frame == 1)
            {
                var second = Tile("Healing", game, grey: true, chosen: true);
                Zoom(YourOverlays(2, Array.Empty<Button>(), Tile("Raid", "\u25B6 " + game), second), second, 1.2, 0.5);
                return "The same game for another one";
            }
            if (frame == 2)
            {
                var use = ListButton(IconArt.Play);
                Zoom(YourOverlays(2, new[] { use }, Tile("Raid", "\u25B6 " + game), Tile("Healing", game, grey: true, chosen: true)), use, 1.3, 0.5);
                return "'Set as default game overlay' activates that overlay for that game";
            }
            PressKeys(OverlaySettings.DefaultNextHotkey, "Healing \u00B7 2 of 2", () => _sample.SetStyle("gpuCore", BoxStyles.Default("gpuCore") with { Normal = "#7E4BC9" }));
            return "The hotkey cycles to the next one";
        }

        /// <summary>The list of overlays: a tile moved, and the buttons for the one in use.</summary>
        private string Order(int frame)
        {
            if (frame == 0)
            {
                var first = Tile("Raid");
                var page = Sheet(Title("Overlays"), Title("Your overlays", "CardTitle"), Tiles(3, first, Tile("Racing"), Tile("Streaming")));
                OpenPage("Overlays", () => Zoom(page, first, 1.15, 0.5));
                return "Your overlays are tiles";
            }
            Rest();
            if (frame == 1)
            {
                var moved = Tile("Racing", chosen: true);
                var raid = Tile("Raid");
                var grid = Tiles(3, raid, moved, Tile("Streaming"));
                var page = Sheet(Title("Your overlays", "CardTitle"), grid);
                Zoom(page, moved, 1.15, 0.5);
                Later(LookSeconds, () =>
                {
                    grid.Children.Remove(moved);
                    grid.Children.Insert(0, moved);
                    grid.UpdateLayout();
                    Aim(moved, 0.5);
                    _ring.Opacity = 0.9;
                });
                return "Drag a tile to sort";
            }
            var pencil = ListButton(IconArt.Pencil);
            var buttons = new[] { pencil, ListButton(IconArt.Copy), ListButton(IconArt.Bin) };
            var racing = Tile("Racing");
            var list = YourOverlays(3, buttons, racing, Tile("Raid"), Tile("Streaming"));
            foreach (var button in buttons) button.Visibility = Visibility.Hidden;
            Zoom(list, racing, 1.4, 0.5);
            Later(LookSeconds, () =>
            {
                racing.SetResourceReference(Border.BorderBrushProperty, "Accent");
                racing.SetResourceReference(Border.BackgroundProperty, "Hover");
                foreach (var button in buttons) button.Visibility = Visibility.Visible;
            });
            Later(0.8, () => Aim(pencil, 0.5));
            return "Click one: rename, duplicate or delete";
        }

        private static Button ListButton(Geometry icon) => new Button { Content = IconArt.Icon(icon, 14), Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(6, 0, 0, 0) };
        /// <summary>The list as the Overlays page has it: one row of buttons for the overlay in use, and the tiles under it.</summary>
        private StackPanel YourOverlays(int across, Button[] actions, params Border[] tiles)
        {
            var bar = new StackPanel { Orientation = Orientation.Horizontal, MinHeight = 32, Margin = new Thickness(0, 0, 0, 6) };
            bar.Children.Add(new TextBlock { Text = "+ Create overlay", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(2, 0, 8, 0) }.Ink("Accent"));
            foreach (var button in actions) bar.Children.Add(button);
            return Sheet(Title("Your overlays", "CardTitle"), bar, Tiles(across, tiles));
        }

        private static UniformGrid Tiles(int across, params Border[] tiles)
        {
            var grid = new UniformGrid { Columns = across, Width = 390, HorizontalAlignment = HorizontalAlignment.Left };
            foreach (var tile in tiles) grid.Children.Add(tile);
            return grid;
        }

        /// <summary>A tile of that list, with the same label as there.</summary>
        private static Border Tile(string name, string? game = null, bool grey = false, bool chosen = false)
        {
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = name } } };
            if (game != null)
            {
                var chip = LayoutEditorWindow.Chip("WarningBack", "Warning");
                ((TextBlock)chip.Child).Text = game;
                LayoutEditorWindow.Paint(chip, !grey);
                (chip.HorizontalAlignment, chip.Margin, chip.Visibility) = (HorizontalAlignment.Left, new Thickness(0, 2, 0, 0), Visibility.Visible);
                words.Children.Add(chip);
            }
            var tile = new Border { Child = words, MinHeight = 42, Padding = new Thickness(8, 3, 8, 3), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Margin = new Thickness(2) };
            tile.SetResourceReference(Border.BorderBrushProperty, "Edge");
            if (chosen)
            {
                tile.SetResourceReference(Border.BorderBrushProperty, "Accent");
                tile.SetResourceReference(Border.BackgroundProperty, "Hover");
            }
            return tile;
        }

        private const double OtherX = 354, OtherY = 20, FirstX = 44;

        /// <summary>Two overlays, as in the picture of splitting: two tiles in the first, the last one in the second.</summary>
        private void TwoOverlays()
        {
            Move(_panel, FirstX, Top);
            _panel.Height = PanelHeight - 54;
            _other.Height = TileHeight + 16;
            Move(_other, OtherX, OtherY);
            Fade(_other, 1);
            Into("gpuPower", 0);
        }

        private void Into(string id, int row) => Move(_tiles[id].Holder, OtherX - FirstX + 8, OtherY - Top + 8 + 54 * row);

        /// <summary>The middle of a tile of the second overlay.</summary>
        private static (double X, double Y) InOther(int row) => (OtherX + 8 + TileWidth / 2, OtherY + 8 + 54 * row + TileHeight / 2);

        private string One(int frame)
        {
            TwoOverlays();
            var faint = FaultViewModel.Frozen("#60000000");
            if (frame == 0)
            {
                Rest();
                Fade(_wrench, 0);
                Later(0.4, () => { Point(OtherX + 90, OtherY + 40, false); Move(_wrench, OtherX - NumberTab.Side * TitleScale - 5, OtherY); Fade(_wrench, 1); });
                Later(TravelSeconds, () => Point(OtherX - Half - 5, OtherY + Half, true));
                Later(LookSeconds, () =>
                {
                    _wrench.Child = _litWrench;
                    var heading = Title("Overlay 2");
                    Zoom(Sheet(heading, Setting(IconArt.Layout, "Show as", "", Choice(0, "Tiles", "Bar", "Text line"))), heading, 1.2, 0.5);
                });
                return "Click its settings button, or right-click it";
            }
            if (frame == 1)
            {
                var slider = new Slider { Width = 140, Minimum = 0.2, Maximum = 1, Value = 0.9 };
                slider.SetResourceReference(StyleProperty, "ThinSlider");
                var opacity = Setting(IconArt.Drop, "Background opacity", "", slider);
                Rest();
                Zoom(Sheet(Title("Overlay 2"), opacity, Setting(IconArt.Layout, "Show as", "", Choice(0, "Tiles", "Bar", "Text line")), Setting(IconArt.Size, "Arrangement", "", Choice(0, "Grid", "Row", "Column"))), slider, 1.2, 0.9);
                Later(LookSeconds, () => { slider.Value = 0.4; Aim(slider, 0.25); });
                WhenMoving(LookSeconds, () => { _other.Background = faint; Result(); });
                return "Only this one changes";
            }
            _other.Background = faint;
            if (frame == 2)
            {
                var from = TileAt(SlotB, FirstX);
                var to = InOther(1);
                Rest();
                Later(0.4, () => Point(from.X, from.Y, false));
                Later(TravelSeconds, () => Press(from.X, from.Y));
                Later(0.6, () => { _other.Height = TileHeight + 70; Into("gpuLoad", 1); Drag(to.X, to.Y); });
                return "Drag its tiles";
            }
            _other.Height = TileHeight + 70;
            Into("gpuPower", 1);
            Rest();
            if (frame == 3)
            {
                Into("gpuLoad", 1);
                var on = Switch("GPU Load", false);
                Zoom(Sheet(Title("Readings"), new SettingLine { Child = on }), on, 1.3);
                Later(LookSeconds, () => { on.IsChecked = true; });
                WhenMoving(LookSeconds, () => { Into("gpuLoad", 0); Result(); });
                return "Switch a reading on to add it";
            }
            Into("gpuLoad", 0);
            var done = Done();
            Zoom(Sheet(done), done, 1.5);
            Then();
            return "\u2713 Saved";
        }

        private string Hide(int frame)
        {
            TwoOverlays();
            var words = frame == 0 ? "Hide overlay 2" : frame == 1 ? "Show overlay 2" : "Remove overlay 2";
            var line = Line(words);
            var (x, y) = frame == 1 ? TileAt(SlotA, FirstX) : InOther(0);
            if (frame == 1) { Fade(_other, 0); Fade(_tiles["gpuPower"].Holder, 0); }
            RightClickAt(x, y, () =>
            {
                Zoom(frame == 1 ? RightClick(line, Line("Readings\u2026"), Line("Settings")) : RightClick(Line("Overlay 2 settings"), line), line, 1.5, 0.6);
                Later(LookSeconds, () => line.SetResourceReference(Control.BackgroundProperty, "Hover"));
                Later(0.6, () =>
                {
                    Result();
                    Fade(_other, frame == 1 ? 1 : 0);
                    Fade(_tiles["gpuPower"].Holder, frame == 1 ? 1 : 0);
                });
            });
            return frame == 0 ? "Hide it: it keeps its place" : frame == 1 ? "Right-click another overlay to show it" : "Or remove it";
        }

        private string Looks(int frame)
        {
            var (core, load, power) = (_tiles["gpuCore"], _tiles["gpuLoad"], _tiles["gpuPower"]);
            var usual = BoxStyles.Default("gpuCore");
            _sample.SetStyle("gpuCore", usual);
            if (frame == 0)
            {
                ClickSettings(() => { });
                return "Mouse over it, then click the settings button";
            }
            if (frame == 1)
            {
                ShowWrench();
                OpenReading(() => { var look = Options().Look; Zoom(Sheet(Title("GPU Temp", "CardTitle"), look), look, 1.3, 0.5); });
                return "Click the reading";
            }
            Move(load.Holder, SlotA.X, SlotA.Y);
            Move(power.Holder, SlotB.X, SlotB.Y);
            Move(core.Holder, SlotC.X, SlotC.Y);
            Widen(core, PanelWidth - 16);
            if (frame == 2)
            {
                Set(core, AlertShape.Large);
                var colour = Options().Look;
                var size = Setting(IconArt.Size, "Size", "", Choice(2, "Small", "Medium", "Large"));
                Rest();
                Zoom(Sheet(Title("Look", "CardTitle"), size, colour), colour, 1.3, 0.64);
                Later(LookSeconds, () => _sample.SetStyle("gpuCore", usual with { Normal = "#7E4BC9" }));
                Then();
                return "Pick a size and a colour";
            }
            _sample.SetStyle("gpuCore", usual with { Normal = "#7E4BC9" });
            Set(core, AlertShape.Large);
            var done = Done();
            Rest();
            Zoom(Sheet(done), done, 1.5);
            Then();
            return "\u2713 Saved";
        }

        private string Keys(int frame)
        {
            var core = _tiles["gpuCore"];
            if (frame < 7) Move(_panel, 40, Top);
            switch (frame)
            {
                case 0:
                    PressKeys(OverlaySettings.DefaultVisibleHotkey, "Overlay hidden", () => Fade(_panel, 0));
                    return "This key shows or hides it";
                case 1:
                    PressKeys(OverlaySettings.DefaultLockHotkey, "Overlay locked", PaintLocked);
                    return "This one locks it";
                case 2:
                    PressKeys(OverlaySettings.DefaultNextHotkey, "Healing \u00B7 2 of 2", () => _sample.SetStyle("gpuCore", BoxStyles.Default("gpuCore") with { Normal = "#7E4BC9" }));
                    return "This one goes to the next overlay";
                case 3:
                    PressKeys(Input.PieceHotkeys.Of(OverlaySettings.DefaultPieceHotkey, 0), "Overlay 1 hidden", () => Fade(_panel, 0));
                    return "These hide or show one overlay, by its number";
                case 4:
                    PressKeys(OverlaySettings.DefaultSettingsHotkey, "", () =>
                    {
                        var page = Sheet(Title("Settings"));
                        page.Width = 300;
                        Zoom(page, page, 1.1, 0.5);
                        _mouse.Opacity = 0;
                        NoRing();
                    });
                    return "This one opens Settings";
                case 5:
                    PressKeys(OverlaySettings.DefaultHotkey(Input.HotkeyAction.OpacityDown), "Background opacity 60%", () => _panel.Background = FaultViewModel.Frozen("#60000000"));
                    return "These change the opacity";
                case 6:
                    PressKeys(OverlaySettings.DefaultHotkey(Input.HotkeyAction.Alerts), "On-screen alerts on", () => Fade(_bell, 1));
                    return "Alerts, sound and Show as have keys too";
                default:
                    var card = new HotkeysCard();
                    card.ShowKeys.Content = OverlaySettings.DefaultVisibleHotkey;
                    card.LockKeys.Content = OverlaySettings.DefaultLockHotkey;
                    card.NextKeys.Content = OverlaySettings.DefaultNextHotkey;
                    card.PieceKeys.Content = Input.PieceHotkeys.Range(OverlaySettings.DefaultPieceHotkey);
                    card.SettingsKeys.Content = OverlaySettings.DefaultSettingsHotkey;
                    foreach (var on in new[] { card.ShowOff, card.LockOff, card.NextOff, card.PieceOff, card.SettingsOff }) on.IsChecked = true;
                    foreach (var action in System.Enum.GetValues<Input.HotkeyAction>()) card.OffOf(action).IsChecked = true;
                    card.NextThrough.SelectedIndex = 0;
                    card.ThroughNote.Visibility = Visibility.Collapsed;      // the card has no settings here to write it from
                    var menu = Sheet(Title("Controls"), card);
                    menu.Width = 460;
                    Rest();
                    Zoom(menu, card.ShowKeys, 1.15, 0.5);
                    Later(LookSeconds, () => card.ShowKeys.Content = "Press keys\u2026");
                    return "Click one and press new keys";
            }
        }

        private string SeeThrough(int frame)
        {
            var back = new Slider { Width = 140, Minimum = 0.2, Maximum = 1, Value = frame < 2 ? 0.9 : 0.35 };
            var tiles = new Slider { Width = 140, Minimum = 0.25, Maximum = 1, Value = frame < 2 ? 0.95 : 0.55 };
            foreach (var slider in new[] { back, tiles }) slider.SetResourceReference(StyleProperty, "ThinSlider");
            var fade = Switch("Fade all text and bars", false);
            var card = Sheet(Title("Appearance"), Setting(IconArt.Drop, "Background opacity", "", back), Setting(IconArt.Drop, "Tile opacity", "", tiles), new SettingLine { Child = fade });
            if (frame == 0)
            {
                OpenPage("Appearance", () => Zoom(card, back, 1.2, 0.8));
                return "The Appearance menu";
            }
            Rest();
            void Faint(string panel, double tile)
            {
                _panel.Background = FaultViewModel.Frozen(panel);
                _title.Background = _panel.Background;
                foreach (var one in _tiles.Values) Fade(one.Holder, tile);
            }
            if (frame == 1)
            {
                Zoom(card, back, 1.2, 0.9);
                Later(LookSeconds, () => { back.Value = 0.35; Aim(back, 0.2); });
                WhenMoving(LookSeconds, () => { Faint("#40000000", 0.6); Result(); });
                return "Adjust the opacity";
            }
            Faint("#40000000", 0.6);
            Zoom(card, fade, 1.2, 0.9);
            Later(LookSeconds, () => fade.IsChecked = true);
            WhenMoving(LookSeconds, () => { Faint("#40000000", 0.3); Result(); });
            return "Text and bars fade too";
        }

        // ---- the parts of the menus ----

        private StackPanel Sheet(params UIElement[] lines)
        {
            var card = new StackPanel { Width = 400 };
            foreach (var line in lines) card.Children.Add(line);
            return card;
        }

        private static TextBlock Title(string text, string style = "PageTitle")
        {
            var title = new TextBlock { Text = text, Margin = new Thickness(2, 4, 0, 6) };
            title.SetResourceReference(StyleProperty, style);
            return title;
        }

        private static SettingLine Setting(Geometry icon, string name, string note, FrameworkElement control)
        {
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = name } } };
            if (note.Length > 0) words.Children.Add(new TextBlock { Text = note, FontSize = 12 }.Ink("Secondary"));
            DockPanel.SetDock(control, Dock.Right);
            control.VerticalAlignment = VerticalAlignment.Center;
            return new SettingLine { Icon = icon, Child = new DockPanel { Children = { control, words } } };
        }

        private static SwitchBox Switch(string name, bool on)
        {
            var box = new SwitchBox { IsChecked = on, Content = new TextBlock { Text = name } };
            box.SetResourceReference(StyleProperty, "Switch");
            return box;
        }

        private static FrameworkElement Choice(int chosen, params string[] names)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < names.Length; i++)
            {
                var button = new Button { Content = names[i], MinWidth = 58 };
                button.SetResourceReference(StyleProperty, i == chosen ? "SegmentOn" : "Segment");
                row.Children.Add(button);
            }
            var track = new Border { Child = row };
            track.SetResourceReference(StyleProperty, "Segments");
            return track;
        }

        private static Button Done()
        {
            var done = new Button { Content = "Done", MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right };
            done.SetResourceReference(StyleProperty, "PrimaryButton");
            return done;
        }

        private static MenuLine Line(string text)
        {
            var line = new MenuLine("help", text);
            line.SetResourceReference(StyleProperty, "MenuLine");
            return line;
        }

        /// <summary>The menu of the right mouse button.</summary>
        private static StackPanel RightClick(params MenuLine[] lines)
        {
            var list = new StackPanel();
            foreach (var line in lines) list.Children.Add(line);
            var frame = new Border { Child = list, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(5) };
            frame.SetResourceReference(Border.BackgroundProperty, "Back");
            frame.SetResourceReference(Border.BorderBrushProperty, "Edge");
            return new StackPanel { Width = 280, Children = { frame } };
        }

        private ReadingOptions? _options;      // one for the picture's life, as it follows the sample

        private ReadingOptions Options()
        {
            _options ??= new ReadingOptions(_sample, "gpuCore");
            foreach (var part in new FrameworkElement[] { _options, _options.Look })
                if (part.Parent is Panel was) was.Children.Remove(part);
            return _options;
        }

        private StackPanel Reading(ReadingOptions options) => Sheet(Title("GPU Temp Alarm", "CardTitle"), options);

        // ---- close up ----

        /// <summary>Shows a menu near enough to read, with <paramref name="target"/> in view and the pointer on it, <paramref name="along"/> of its width.</summary>
        private void Zoom(StackPanel menu, FrameworkElement target, double zoom, double along = 0.9) => Zoom(menu, () => target, zoom, along);

        /// <param name="find">Looks for the part to point at once the menu is laid out.</param>
        private void Zoom(StackPanel menu, Func<FrameworkElement> find, double zoom, double along = 0.9)
        {
            var host = new Border { Child = menu, Padding = new Thickness(10, 10, 10, 40) };      // room under the last line for the words of the picture
            TextElement(host);
            _closeStage.Children.Clear();
            _closeStage.Children.Add(host);
            host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var size = host.DesiredSize;
            _host = host;
            zoom = Math.Min(zoom, SceneWidth / size.Width);      // never cut at the sides
            host.Arrange(new Rect(size));
            host.UpdateLayout();
            var target = find();
            var spot = target.TransformToAncestor(host).Transform(new Point(target.ActualWidth * along, Math.Min(target.ActualHeight / 2, 30)));
            double x = Within(SceneWidth * 0.6 - spot.X * zoom, SceneWidth - size.Width * zoom);
            double y = Within(SceneHeight * 0.42 - spot.Y * zoom, SceneHeight - size.Height * zoom);
            var move = new TranslateTransform(x, y);
            host.RenderTransform = new TransformGroup { Children = { new ScaleTransform(zoom, zoom), move } };
            if (_glides)
            {
                move.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(_camera.X, x, Glide) { EasingFunction = Ease });
                move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(_camera.Y, y, Glide) { EasingFunction = Ease });
            }
            _camera = new Point(x, y);
            _zoom = zoom;
            if (_glides && _close!.Opacity == 0) _close.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300)) { FillBehavior = FillBehavior.Stop });
            _close!.Opacity = 1;
            Point(x + spot.X * zoom, y + spot.Y * zoom, true);

            // as far as the menu reaches; one that is smaller than the picture stands in the middle of it
            static double Within(double at, double least) => least >= 0 ? least / 2 : Math.Clamp(at, least, 0);
        }

        private Border? _host;
        private double _zoom = 1;

        /// <summary>The pointer goes to something else in the menu that is close up, and clicks it.</summary>
        private void Aim(FrameworkElement target, double along)
        {
            if (_host == null) return;
            _host.UpdateLayout();
            var spot = target.TransformToAncestor(_host).Transform(new Point(target.ActualWidth * along, Math.Min(target.ActualHeight / 2, 30)));
            Point(_camera.X + spot.X * _zoom, _camera.Y + spot.Y * _zoom, true);
        }

        /// <summary>The first part of this kind under here.</summary>
        private static T? Below<T>(DependencyObject part, Func<T, bool>? which = null) where T : FrameworkElement
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(part); i++)
            {
                var child = VisualTreeHelper.GetChild(part, i);
                if (child is T { IsVisible: var _ } found && found.ActualWidth > 0 && which?.Invoke(found) != false) return found;
                if (Below(child, which) is { } deeper) return deeper;
            }
            return null;
        }

        /// <summary>The control whose name, as a screen reader says it, holds these words.</summary>
        private static T? Named<T>(DependencyObject part, string words) where T : FrameworkElement =>
            Below<T>(part, c => System.Windows.Automation.AutomationProperties.GetName(c).Contains(words));

        private static void TextElement(Border host)
        {
            System.Windows.Documents.TextElement.SetFontFamily(host, new FontFamily("Segoe UI"));
            System.Windows.Documents.TextElement.SetFontSize(host, 13);
            host.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Text");
        }

        /// <summary>The menu is put away and what was done to the overlay is seen.</summary>
        private void Result()
        {
            Fade(_close!, 0);
            Fade(_mouse, 0);
            NoRing();
        }

        /// <summary>The menu for a moment, then the overlay it changed. A still picture stays at the menu.</summary>
        private void Then() => WhenMoving(ResultSeconds, Result);

        /// <summary>The first tile past a limit: in the colour of it, and pulsing.</summary>
        private void Heat(double degrees, string colour, int beat)
        {
            Feed(degrees);
            var usual = BoxStyles.Default("gpuCore");
            _sample.SetStyle("gpuCore", usual with { Normal = colour });
            Set(_tiles["gpuCore"], AlertShape.Small);
            if (_glow == null) return;
            _glow.Stroke = FaultViewModel.Frozen(colour);
            _glow.Opacity = 1;
            if (_glides) _glow.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0.1, TimeSpan.FromMilliseconds(beat)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
        }

        /// <summary>Takes back what one of these frames left, before the next is drawn.</summary>
        private void UsualMore()
        {
            Cut();
            _sample.HideIn = 0;
            ((TextBlock)_note.Child).Text = "";
            _mouse.BeginAnimation(OpacityProperty, null);
            _mouse.Opacity = 1;
            if (_close != null)
            {
                _close.BeginAnimation(OpacityProperty, null);
                _close.Opacity = 0;
                _closeStage.Children.Clear();
            }
            _panel.Height = PanelHeight;
            _note.Opacity = 0;
            _panel.Background = FaultViewModel.Frozen("#D0000000");
            _other.Background = FaultViewModel.Frozen("#D0000000");
            _title.Background = FaultViewModel.Frozen("#D0000000");
            if (_glow != null) { _glow.BeginAnimation(OpacityProperty, null); _glow.Opacity = 0; }
            if (_scene is HelpScene.Pulse or HelpScene.Sound)
            {
                Feed(62);
                _sample.SetStyle("gpuCore", BoxStyles.Default("gpuCore"));
                Set(_tiles["gpuCore"], AlertShape.Small);
            }
        }
    }
}
