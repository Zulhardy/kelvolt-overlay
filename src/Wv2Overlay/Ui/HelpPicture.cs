using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The moving pictures of the Help page.</summary>
    public enum HelpScene { None, Tiles, Lock, Alerts, Readings, Colours, Bar, Start, Buttons, Separate, Pulse, Sound, Preset, One, Hide, Looks, Keys, SeeThrough, Games, Share, Order }

    /// <summary>
    /// A small screen with an overlay on it, and a mouse pointer that shows a step. The tiles and the bar are the app's own drawings with made-up numbers, so they
    /// always look like the real ones. Each frame is described completely; going to another one lets things glide there.
    /// </summary>
    public sealed partial class HelpPicture : Border
    {
        public const double SceneWidth = 520, SceneHeight = 216;
        private const double PanelWidth = 300, PanelHeight = 120, TileWidth = 138, TileHeight = 50;
        private Duration Glide => TimeSpan.FromMilliseconds(Unhurried ? 900 : 600);
        private bool Unhurried => _scene is not (HelpScene.Lock or HelpScene.Buttons);      // the ones with menus to read

        /// <summary>How long a step stays before the next one: all that happens in it, and long enough to see what came of it.</summary>
        public TimeSpan Dwell => TimeSpan.FromSeconds(Math.Max(Unhurried ? 6 : 3.5, _length + ResultSeconds));
        private static readonly IEasingFunction Ease = (IEasingFunction)new CubicEase { EasingMode = EasingMode.EaseOut }.GetAsFrozen();
        private static readonly Brush Blue = FaultViewModel.Frozen("#17A9E1"), Yellow = FaultViewModel.Frozen("#F2C200"), Red = FaultViewModel.Frozen("#C0392B"),
            Grey = FaultViewModel.Frozen("#7F93A8"), Card = FaultViewModel.Frozen("#1D2835"), Edge = FaultViewModel.Frozen("#3A4859"), Dark = FaultViewModel.Frozen("#0B131B"), Words = FaultViewModel.Frozen("#DFE7EF");

        private readonly Canvas _stage = new Canvas { Width = SceneWidth, Height = SceneHeight, ClipToBounds = true };
        private readonly HelpScene _scene;
        private readonly OverlayViewModel _sample;
        private readonly Border _panel;
        private readonly Canvas _inside = new Canvas();
        private readonly Dictionary<string, (Canvas Holder, BoxArt Art, FrameworkElement Chosen)> _tiles = new();
        private readonly TitleRow _row;      // the title bar itself, beside the overlay as in the app
        private readonly Border _title, _wrench = new Border(), _litWrench = NumberTab.Picture(1, several: false), _darkWrench = NumberTab.Picture(1, several: false, lit: false);
        private const double TitleScale = 0.8, TitleHeight = 32 * TitleScale;
        private readonly Path _mouse;
        private readonly Ellipse _ring;
        private readonly Border _tag, _bell, _eye, _note;
        private readonly FrameworkElement _alert;
        private BarArt? _bar;
        private readonly Border _other = new Border { Width = TileWidth + 16, CornerRadius = new CornerRadius(8), Background = FaultViewModel.Frozen("#D0000000"), Opacity = 0 };      // a second overlay, under the tiles that go to it
        private readonly Dictionary<(FrameworkElement, DependencyProperty), double> _goals = new();      // where everything belongs in this frame
        private bool _glides;

        public HelpPicture(HelpScene scene)
        {
            _scene = scene;
            CornerRadius = new CornerRadius(6);
            BorderBrush = FaultViewModel.Frozen("#2E3B4A");
            BorderThickness = new Thickness(1);
            Background = new LinearGradientBrush(Color.FromRgb(0x26, 0x39, 0x4A), Color.FromRgb(0x14, 0x1C, 0x26), 60);
            IsHitTestVisible = false;
            Child = new Viewbox { Child = _stage };
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/KelVolt;component/Ui/MenuStyles.xaml", UriKind.Relative) });      // the menus drawn here are made of the same parts

            _sample = new OverlayViewModel(new[] { new NamedCustomLayout("Help", ComponentCatalog.Blank with { Bar = scene == HelpScene.Bar, Items = scene == HelpScene.Bar
                ? new[] { "fps", "gpuLoad", "gpuCore", "cpuLoad" }.Select(id => new LayoutItem(id, ComponentCatalog.Small)).ToArray() : Array.Empty<LayoutItem>() }) }, 0);
            Feed(62);
            for (int i = 0; i < 3; i++) _sample.ApplyFps(GpuSensorReading.Unavailable with { Fps = 144, FrameTimeMs = 7 });

            _panel = new Border { Width = PanelWidth, Height = PanelHeight, CornerRadius = new CornerRadius(8), Background = FaultViewModel.Frozen("#D0000000"), Child = _inside };
            _stage.Children.Add(_other);
            _stage.Children.Add(_panel);
            _sample.ShowPcName = false;      // no room for a name on so small a bar
            _row = new TitleRow { Scale = TitleScale, DataContext = _sample, Margin = new Thickness(0, -2, 0, -2) };
            _row.Fit(PanelWidth - 2, false, false);
            _row.Dot.Visibility = Visibility.Collapsed;      // no board is read here, so there is no status to show
            (_row.StatusLabel.MaxWidth, _row.StatusLabel.Margin) = (0, new Thickness(0));
            _title = new Border { Width = PanelWidth, Height = TitleHeight, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), BorderBrush = FaultViewModel.Frozen("#14FFFFFF"), Background = FaultViewModel.Frozen("#D0000000"), Child = _row };
            _stage.Children.Add(_title);
            _wrench.LayoutTransform = new ScaleTransform(TitleScale, TitleScale);
            _stage.Children.Add(_wrench);
            if (scene is not (HelpScene.Bar or HelpScene.Colours)) foreach (string id in new[] { "gpuCore", "gpuLoad", "gpuPower" }) AddTile(id);
            if (scene == HelpScene.Colours) AddTile("gpuCore");
            if (scene is HelpScene.Pulse or HelpScene.Sound)
            {
                _glow = new Rectangle { Width = TileWidth, Height = TileHeight, RadiusX = 6, RadiusY = 6, StrokeThickness = 4, Opacity = 0 };
                _tiles["gpuCore"].Holder.Children.Add(_glow);
            }

            var warm = AlertSample.Of(_sample, "gpuCore");
            _alert = new Viewbox { Width = 150, Child = AlertSample.Draw(_sample.AlertBox("gpuCore", new AlertLook(AlertShape.Small), warm), warm) };
            _bell = Bubble(IconArt.Bell, "#FFC61A", "#FFC61A", 2);
            _eye = Bubble(Geometry.Parse("M2 12c3-5 6.5-7 10-7s7 2 10 7c-3 5-6.5 7-10 7s-7-2-10-7z M9 12a3 3 0 1 0 6 0a3 3 0 1 0 -6 0"), "#FFFFFF", null, 2.4);
            foreach (var corner in new FrameworkElement[] { _alert, _bell, _eye }) _stage.Children.Add(corner);
            Place(_alert, 46, 12);
            Place(_bell, 12, 12);
            Place(_eye, 12, 12);

            if (scene == HelpScene.Bar)
            {
                _bar = new BarArt { Overlay = _sample, Width = SceneWidth - 40, Height = 34 };
                Place(_bar, 20, 90);
                _stage.Children.Add(_bar);
            }

            AddActing();
            AddClose();

            _tag = new Border { Background = Blue, CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 2, 10, 3), Child = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Dark, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = SceneWidth - 40 } };
            _stage.Children.Add(_tag);
            _note = new Border { Opacity = 0, Background = Card, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2, 7, 3), Child = new TextBlock { Text = "Healing \u00B7 2 of 2", FontSize = 11, Foreground = Words } };      // the name the Next overlay hotkey shows
            Place(_note, 398, Top);
            _stage.Children.Add(_note);
            _ring = new Ellipse { Width = 26, Height = 26, Stroke = Yellow, StrokeThickness = 2, Opacity = 0 };
            _stage.Children.Add(_ring);
            _stage.Children.Add(_grip);
            _stage.Children.Add(_rightClick);
            Place(_keys, 414, Top + 30);      // under the note of the shortcut
            _stage.Children.Add(_keys);
            _mouse = new Path { Data = Geometry.Parse("M0,0 L0,17 L4.5,13 L7.5,20 L10.5,18.7 L7.5,12 L13,12 Z"), Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 1 };
            _stage.Children.Add(_mouse);
            Show(0, false);
        }

        /// <summary>How many frames each picture has.</summary>
        public static int FramesOf(HelpScene scene) => scene switch
        {
            HelpScene.None => 0, HelpScene.Tiles or HelpScene.Bar or HelpScene.Separate or HelpScene.One or HelpScene.Games => 5, HelpScene.Alerts or HelpScene.Buttons or HelpScene.Preset or HelpScene.Share or HelpScene.Looks or HelpScene.Pulse => 4, HelpScene.Keys => 8, _ => 3,
        };

        public int Frame { get; private set; }

        /// <summary>The word on the picture, which says what is happening.</summary>
        public string Caption => ((TextBlock)_tag.Child).Text;

        /// <summary>Goes to a frame; without gliding it is there at once.</summary>
        public void Show(int frame, bool glide)
        {
            Frame = frame;
            _glides = glide;
            Usual();
            string tag = _scene switch
            {
                HelpScene.Tiles => Tiles(frame),
                HelpScene.Lock => Lock(frame),
                HelpScene.Alerts => Alerts(frame),
                HelpScene.Readings => Readings(frame),
                HelpScene.Colours => Colours(frame),
                HelpScene.Bar => Bar(frame),
                HelpScene.Start => Start(frame),
                HelpScene.Buttons => Buttons(frame),
                HelpScene.Separate => Separate(frame),
                HelpScene.Pulse => Pulse(frame),
                HelpScene.Sound => Sound(frame),
                HelpScene.Preset => Preset(frame),
                HelpScene.One => One(frame),
                HelpScene.Hide => Hide(frame),
                HelpScene.Looks => Looks(frame),
                HelpScene.Keys => Keys(frame),
                HelpScene.SeeThrough => SeeThrough(frame),
                HelpScene.Games => Games(frame),
                HelpScene.Share => Share(frame),
                HelpScene.Order => Order(frame),
                _ => "",
            };
            Flush();
            Play();
            ((TextBlock)_tag.Child).Text = tag;
            _tag.InvalidateMeasure();      // the border does not see for itself that the word in it changed
            _tag.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Place(_tag, (SceneWidth - _tag.DesiredSize.Width) / 2, SceneHeight - _tag.DesiredSize.Height - 8);
        }

        // ---- the frames ----

        private const double Left = 110, Top = 48, Beside = 208;      // of the panel, where a scene does not say otherwise
        private static readonly (double X, double Y) SlotA = (8, 8), SlotB = (154, 8), SlotC = (8, 62);

        /// <summary>What every frame starts from.</summary>
        private void Usual()
        {
            UsualMore();
            Move(_panel, Left, Top);
            Fade(_panel, 1);
            foreach (var part in new FrameworkElement[] { _alert, _bell, _eye, _wrench }) Fade(part, 0);
            _sample.IsLocked = false;
            _sample.Alerts = _sample.Alerts with { On = false };
            _row.CloseIcon.Tag = null;
            _wrench.Child = _darkWrench;
            int i = 0;
            foreach (var tile in _tiles.Values)
            {
                Set(tile, AlertShape.Small);
                var slot = new[] { SlotA, SlotB, SlotC }[i++];
                Move(tile.Holder, slot.X, slot.Y);
                Widen(tile, TileWidth);
                tile.Chosen.Visibility = Visibility.Collapsed;
                Fade(tile.Holder, 1);
            }
        }

        private string Tiles(int frame)
        {
            var (core, load, power) = (_tiles["gpuCore"], _tiles["gpuLoad"], _tiles["gpuPower"]);
            if (frame >= 1) ShowWrench();
            if (frame >= 2)
            {
                Move(load.Holder, SlotA.X, SlotA.Y);
                Move(core.Holder, SlotB.X, SlotB.Y);
            }
            switch (frame)
            {
                case 0:
                    ClickSettings(() => core.Chosen.Visibility = Visibility.Collapsed);
                    return "Mouse over it, then click the settings button";
                case 1:      // onto the other tile to change places, then far away for an overlay of its own
                {
                    var (x, y) = TileAt(SlotA);
                    var (x2, y2) = TileAt(SlotB);
                    Rest();
                    _other.Height = TileHeight + 16;
                    Later(0.4, () => Point(x, y, false));
                    Later(TravelSeconds, () => Press(x, y));
                    Later(0.6, () => { Drag(x2, y2); Move(core.Holder, SlotB.X, SlotB.Y); Move(load.Holder, SlotA.X, SlotA.Y); });
                    WhenMoving(LookSeconds, () => Press(x2, y2));
                    WhenMoving(0.6, () =>
                    {
                        Move(_other, 438 - 8 - TileWidth / 2, 150);
                        Fade(_other, 1);
                        Move(core.Holder, 438 - Left - TileWidth / 2, 158 - Top);
                        Drag(438, 183);
                    });
                    return "Drag a tile; far away makes a new overlay";
                }
                case 2:
                {
                    core.Chosen.Visibility = Visibility.Visible;
                    Rest();
                    Later(0.4, () => PointAtTile(SlotB, true));
                    Later(LookSeconds, () =>
                    {
                        var arrows = new StackPanel { Orientation = Orientation.Horizontal, Children = { Arrow("\u25C0"), new TextBlock { Text = "Fill", MinWidth = 90, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, Arrow("\u25B6") } };
                        var size = SideMenu.Line("Size", Choice(2, "Small", "Medium", "Large"), icon: IconArt.Size);
                        Zoom(Sheet(Title("Look", "CardTitle"), size, SideMenu.Line("Design", arrows, icon: IconArt.Bars)), size, 1.3, 0.85);
                    });
                    WhenMoving(ResultSeconds, () =>
                    {
                        LargeCore();
                        Result();
                    });
                    return "Click a tile: size and design are under Look";
                }
                case 3:
                {
                    LargeCore();
                    core.Chosen.Visibility = Visibility.Visible;
                    var opacity = new OpacityLine("This tile", OverlaySettings.MinBoxOpacity, _ => { }, null, 140);
                    opacity.Show(1, true);
                    Zoom(Sheet(Title("Opacity", "CardTitle"), opacity), opacity.Slider, 1.3, 0.9);
                    Later(LookSeconds, () => { opacity.Show(0.55, true); Aim(opacity.Slider, 0.55); });
                    WhenMoving(LookSeconds, () => { Fade(core.Holder, 0.55); Result(); });
                    return "Adjust its opacity";
                }
                default:
                    LargeCore();
                    Fade(core.Holder, 0.55);
                    Saved();
                    return "\u2713 Saved";
            }

            void LargeCore()
            {
                Set(core, AlertShape.Large);
                Move(core.Holder, SlotC.X, SlotC.Y);
                Widen(core, PanelWidth - 16);
                Move(power.Holder, SlotB.X, SlotB.Y);
                Move(load.Holder, SlotA.X, SlotA.Y);
            }
        }

        private static Button Arrow(string arrow) => new Button { Content = arrow, Padding = new Thickness(8, 4, 8, 4) };

        /// <summary>The wrench beside the overlay, blue as while its menu is open.</summary>
        private void ShowWrench()
        {
            _wrench.Child = _litWrench;
            Fade(_wrench, 1);
        }

        /// <summary>Done at the foot of the menu, then the overlay as it was left.</summary>
        private void Saved()
        {
            var done = Done();
            Rest();
            Zoom(Sheet(done), done, 1.5);
            Then();
        }

        private string Separate(int frame)
        {
            const double panel = 44, tall = TileHeight + 16;
            var (core, load, power) = (_tiles["gpuCore"], _tiles["gpuLoad"], _tiles["gpuPower"]);
            Move(_panel, panel, Top);
            if (frame >= 2) _panel.Height = PanelHeight - 54;
            double x = frame < 4 ? 354 : 360, y = frame < 4 ? 52 : 12;
            if (frame >= 2)
            {
                Move(_other, x, y);
                Fade(_other, 1);
                _other.Height = frame == 2 ? tall : tall + 54;
                Move(power.Holder, x - panel + 8, y - Top + 8);
            }
            if (frame >= 3)
            {
                Move(load.Holder, x - panel + 8, y - Top + 8 + 54);
                Widen(core, PanelWidth - 16);
            }
            var lowC = TileAt(SlotC, panel);
            switch (frame)
            {
                case 0:
                    ClickSettings(() => { }, panel);
                    return "Mouse over it, then click the settings button";
                case 1:
                    ShowWrench();
                    Rest();
                    _other.Height = tall;
                    Later(0.4, () => Point(lowC.X, lowC.Y, false));
                    Later(TravelSeconds, () => Press(lowC.X, lowC.Y));
                    Later(0.6, () =>
                    {
                        Move(_other, 354, 52);
                        Move(power.Holder, 354 - panel + 8, 52 - Top + 8);
                        Drag(354 + 8 + TileWidth / 2, 52 + 8 + TileHeight / 2);
                    });
                    Later(LookSeconds, () => { Fade(_other, 1); _panel.Height = PanelHeight - 54; _ring.Opacity = 0; });
                    return "Drag a tile out for a new overlay";
                case 2:
                {
                    ShowWrench();
                    var from = TileAt(SlotB, panel);
                    Rest();
                    Later(0.4, () => Point(from.X, from.Y, false));
                    Later(TravelSeconds, () => Press(from.X, from.Y));
                    Later(0.6, () =>
                    {
                        _other.Height = tall + 54;
                        Move(load.Holder, x - panel + 8, y - Top + 8 + 54);
                        Widen(core, PanelWidth - 16);
                        Drag(x + 8 + TileWidth / 2, y + 62 + TileHeight / 2);
                    });
                    return "Drag more onto it";
                }
                case 3:
                    ShowWrench();
                    _grip.Opacity = 1;
                    Place(_grip, 354, 24);
                    Rest();
                    Later(0.4, () => Point(384, 35, false));
                    Later(TravelSeconds, () => Press(384, 35));
                    Later(0.6, () =>
                    {
                        Move(_grip, 360, 2);
                        Move(_other, 360, 30);
                        Move(power.Holder, 360 - panel + 8, 30 - Top + 8);
                        Move(load.Holder, 360 - panel + 8, 30 - Top + 62);
                        Drag(390, 13);
                    });
                    return "Move puts it where you want it";
                default:
                    Saved();
                    return "\u2713 Saved";
            }
        }

        private string Lock(int frame)
        {
            switch (frame)
            {
                case 0:
                    ClickTitle(2, () => { });
                    WhenMoving(0.1, PaintLocked);
                    return "Click the padlock";
                case 1:      // a drag goes through to the game, and the overlay stays
                    PaintLocked();
                    Rest();
                    Later(0.4, () => Point(Left + 100, Top + 84, false));
                    Later(TravelSeconds, () => Press(Left + 100, Top + 84));
                    WhenMoving(0.5, () => Drag(Left + 200, Top + 104));
                    return "Your clicks do not affect the overlay";
                default:
                    PaintLocked();
                    ClickTitle(2, () => _sample.IsLocked = false);
                    return "Click again to unlock";
            }
        }

        private string Alerts(int frame)
        {
            switch (frame)
            {
                case 0:
                    OpenPage("Alarms and alerts", () =>
                    {
                        var on = Switch("On-screen alerts", false);
                        Zoom(Sheet(Title("Alarms and alerts"), new SettingLine { Child = on }), on, 1.3);
                        Later(LookSeconds, () => on.IsChecked = true);
                    });
                    return "Switch on-screen alerts on";
                case 1:
                {
                    _sample.Alerts = _sample.Alerts with { On = true };
                    var done = Done();
                    Rest();
                    Zoom(Sheet(done), done, 1.5);
                    Later(LookSeconds, () => { Result(); Fade(_panel, 0); Fade(_bell, 1); });
                    return "Click Done: the overlay hides, a bell stays";
                }
                case 2:
                    _sample.Alerts = _sample.Alerts with { On = true };
                    Rest(400, 150);
                    Fade(_panel, 0);
                    Fade(_bell, 1);
                    Later(1.2, () => Fade(_alert, 1));
                    return "Too hot: the alert appears";
                default:
                    _sample.Alerts = _sample.Alerts with { On = true };
                    Rest();
                    Fade(_panel, 0);
                    Fade(_bell, 1);
                    Later(0.4, () => Point(28, 28, true));
                    Later(LookSeconds, () => { Fade(_panel, 1); _sample.HideIn = 5; });
                    return "Click the bell to see all of it";
            }
        }

        /// <summary>The list of readings in the menu of an overlay, as it is, with these switched on.</summary>
        private ReadingsList Listed(params string[] on)
        {
            foreach (string id in new[] { "gpuCore", "gpuLoad", "gpuPower" }) _sample.Custom.SetEnabled(id, on.Contains(id));
            var list = new ReadingsList(_sample, new HashSet<string>(), _ => { });
            list.Refresh(0);
            return list;
        }

        /// <summary>The menu of an overlay, as far as a step needs it: the button that opens its readings.</summary>
        private void OverlayMenuReadings(Action opened)
        {
            var readings = new Button { Content = "Readings", HorizontalAlignment = HorizontalAlignment.Stretch };
            Zoom(Sheet(Title("Overlay"), Setting(IconArt.Layout, "Show as", "", Choice(0, "Tiles", "Bar", "Text line")), readings), readings, 1.3, 0.5);
            Later(LookSeconds, opened);
        }

        private void List(string[] on, string name, Action then)
        {
            var list = Listed(on);
            var sheet = Sheet(Title("Readings"), list);
            Zoom(sheet, () => Named<SwitchBox>(sheet, name) ?? (FrameworkElement)list, 1.2, 0.5);
            then();
        }

        private string Readings(int frame)
        {
            var power = _tiles["gpuPower"];
            Fade(power.Holder, frame < 2 ? 0 : 1);
            switch (frame)
            {
                case 0:
                    ClickSettings(() => OverlayMenuReadings(() => { }));
                    return "Settings button, then Readings";
                case 1:
                    ShowWrench();
                    List(new[] { "gpuCore", "gpuLoad", "gpuPower" }, "GPU Power", () =>
                    {
                        var on = Below<SwitchBox>(_closeStage, s => System.Windows.Automation.AutomationProperties.GetName(s).Contains("GPU Power"));
                        if (on == null) return;
                        on.IsChecked = false;
                        Later(LookSeconds, () => { on.IsChecked = true; Fade(power.Holder, 1); });
                        WhenMoving(LookSeconds, () => Result());
                    });
                    return "Switch a reading on or off";
                default:
                    ShowWrench();
                    Saved();
                    return "On the overlay at once";
            }
        }

        private string Colours(int frame)
        {
            var core = _tiles["gpuCore"];
            Widen(core, PanelWidth - 16);
            var usual = BoxStyles.Default("gpuCore");
            _sample.SetStyle("gpuCore", frame == 0 ? usual : usual with { Normal = "#7E4BC9", Warning = usual.Warning with { On = true, Limit = frame == 2 ? 60 : 200 } });
            Set(core, AlertShape.Medium);
            if (frame == 0)
            {
                ClickSettings(() => OverlayMenuReadings(() =>
                {
                    var list = Listed("gpuCore", "gpuLoad", "gpuPower");
                    var sheet = Sheet(Title("Readings"), list);
                    Zoom(sheet, () => Named<Button>(sheet, "Open the settings of GPU Temp") ?? (FrameworkElement)list, 1.2, 0.5);
                }));
                return "Settings button, Readings, then the reading";
            }
            ShowWrench();
            Rest();
            var options = Options();
            if (frame == 1) Zoom(Sheet(Title("Look", "CardTitle"), options.Look), options.Look, 1.3, 0.64);
            else
            {
                var menu = Reading(options);
                Zoom(menu, () => Below<TextBox>(options) ?? (FrameworkElement)options, 1.3, 0.5);
            }
            Then();
            return frame == 1 ? "New colour" : "Yellow from this value";
        }

        private string Bar(int frame)
        {
            Fade(_panel, 0);
            string[] order = frame >= 2 ? new[] { "GPU", "FPS", "CPU" } : new[] { "FPS", "GPU", "CPU" };
            Order(order);
            if (_sample.Custom.IsGroupOn("CPU") != frame < 3) _sample.Custom.SetGroupOn("CPU", frame < 3);
            _sample.SetGroupColour("GPU", frame >= 4 ? "#5BB8FF" : "#4ADE80");
            _bar!.InvalidateVisual();
            if (frame == 0)
            {
                Rest();
                Move(_wrench, 20, 60);
                Later(0.4, () => { Point(200, 107, false); Fade(_wrench, 1); });
                Later(TravelSeconds, () => Point(20 + Half, 60 + Half, true));
                Later(LookSeconds, () =>
                {
                    _wrench.Child = _litWrench;
                    var show = SideMenu.Line("Show as", Choice(1, "Tiles", "Bar", "Text line"), icon: IconArt.Layout);
                    Zoom(Sheet(Title("Overlay"), show), show, 1.3, 0.75);
                });
                return "Settings button, then Show as: Bar";
            }
            if (frame == 1)
            {
                var at = GroupAt("GPU");
                var to = GroupAt("FPS");
                Rest();
                Later(0.4, () => Point(at, 107, false));
                Later(TravelSeconds, () => Press(at, 107));
                Later(0.6, () => Drag(to - 14, 107));
                Later(LookSeconds, () => { Order(new[] { "GPU", "FPS", "CPU" }); _bar.InvalidateVisual(); _ring.Opacity = 0; });
                return "Drag a group by its name";
            }
            if (frame == 4) { Saved(); return "\u2713 Saved"; }
            var groups = new BarGroupList();
            groups.Attach(_sample);
            foreach (var one in groups.Rows) if (!RowNames.Contains(one.Group)) one.Visibility = Visibility.Collapsed;      // only the groups on the bar drawn here
            var menu = Sheet(Title("Groups on the bar", "CardTitle"), groups);
            var row = groups.Row(frame == 2 ? "CPU" : "GPU");
            Rest();
            Zoom(menu, () => frame == 2 ? Below<SwitchBox>(row) ?? (FrameworkElement)row : row.Square, 1.3, 0.5);
            Later(LookSeconds, () =>
            {
                if (frame == 2)
                {
                    if (Below<SwitchBox>(row) is { } on) on.IsChecked = false;
                    _sample.Custom.SetGroupOn("CPU", false);
                }
                else _sample.SetGroupColour("GPU", "#5BB8FF");
                _bar.InvalidateVisual();
            });
            Then();
            return frame == 2 ? "Turn a group off" : "Another colour";

            void Order(string[] groupsInOrder) => _sample.Custom.SetBarOrder(groupsInOrder.Concat(_sample.Custom.BarGroups.Except(groupsInOrder)).SelectMany(_sample.Custom.BarReadings).ToArray());
        }

        /// <summary>Where the name of a group is on the bar drawn here, about.</summary>
        private double GroupAt(string group) => group == "GPU" ? 180 : group == "CPU" ? 400 : 60;

        private string Start(int frame)
        {
            if (frame == 0)
            {
                Fade(_panel, 0);
                var create = new Button { Content = "Create overlay", MinWidth = 200 };
                create.SetResourceReference(StyleProperty, "PrimaryButton");
                Rest();
                Zoom(Sheet(Title("Welcome to KelVolt"), create, new Button { Content = "Load overlay", MinWidth = 200 }), create, 1.2, 0.5);
                Later(LookSeconds, () =>
                {
                    var name = new TextBox { Text = "", Width = 230, HorizontalAlignment = HorizontalAlignment.Left };
                    Zoom(Sheet(Title("Name your overlay", "CardTitle"), name), name, 1.4, 0.5);
                    Type(name, "My overlay");
                    Later(LookSeconds, () =>
                    {
                        var on = Switch("GPU Temp", false);
                        Zoom(Sheet(Title("Readings"), new SettingLine { Child = on }), on, 1.3);
                        Later(LookSeconds, () => on.IsChecked = true);
                    });
                });
                return "Create overlay, name it, switch readings on";
            }
            if (frame == 1)
            {
                var save = new Button { Content = "Save and show", HorizontalAlignment = HorizontalAlignment.Left };
                save.SetResourceReference(StyleProperty, "PrimaryButton");
                Fade(_panel, 0);
                Rest();
                Zoom(Sheet(Title("Overlays"), save), save, 1.5);
                Later(LookSeconds, () => { Result(); Fade(_panel, 1); });
                Later(0.8, () => { Fade(_mouse, 1); PointAt(_row.Grip, Left); });
                Later(TravelSeconds, () => { var at = GripAt(Left); Press(at.X, at.Y); });
                Later(0.5, () => { var at = GripAt(180); Move(_panel, 180, Top); Drag(at.X, at.Y); });
                return "Save and show, then drag it into place";
            }
            ClickTitle(2, () => { });
            WhenMoving(0.1, PaintLocked);
            return "Lock it before you play";
        }

        /// <summary>The ready-made layouts as the Overlays menu shows them, and the first of them.</summary>
        private (StackPanel Card, FrameworkElement First) Starts()
        {
            var row = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
            Button? first = null;
            for (int i = 0; i < StartLayout.All.Count; i++)
            {
                var button = new Button { Content = LayoutEditorWindow.StartPicture(i), Padding = new Thickness(2, 7, 2, 7), Margin = new Thickness(3, 0, 3, 0) };
                button.SetResourceReference(StyleProperty, i == 0 ? "PictureOn" : "Picture");
                first ??= button;
                row.Children.Add(button);
            }
            var card = Sheet(Title("Start from", "CardTitle"), row);
            card.Width = 460;
            return (card, first!);
        }

        private string Buttons(int frame)
        {
            switch (frame)      // the steps name X first, which stands last
            {
                case 0:
                    ClickTitle(3, () => _row.CloseIcon.Tag = "Ready");
                    return "Click twice to close";
                case 1:
                    ClickTitle(0, () => { _sample.Alerts = _sample.Alerts with { On = true }; });
                    WhenMoving(0.8, () => { Point(470, 180, false); _sample.HideIn = 5; });
                    for (int left = 4; left > 0; left--) { int now = left; WhenMoving(0.7, () => _sample.HideIn = now); }
                    WhenMoving(0.7, () => { _sample.HideIn = 0; Fade(_panel, 0); Fade(_bell, 1); });
                    return "On-screen alerts: it counts down, then hides";
                case 2:
                    ClickTitle(1, () => { Fade(_panel, 0); Fade(_eye, 1); });
                    return "Hidden: the eye brings it back";
                default:
                    ClickTitle(2, PaintLocked);
                    return "Locked";
            }
        }

        // ---- what is on the stage ----

        private static readonly string[] RowNames = { "FPS", "GPU", "CPU" };

        private void Feed(double core)
        {
            for (int i = 0; i < 3; i++)
                _sample.ApplyGpu(GpuSensorReading.Unavailable with { CoreC = core, GpuLoadPct = 74, GpuPowerW = 412, CpuLoadPct = 38 });
        }

        private void AddTile(string id)
        {
            var art = new BoxArt { Overlay = _sample, Height = TileHeight };
            var chosen = new Rectangle { Height = TileHeight, RadiusX = 6, RadiusY = 6, Stroke = Brushes.White, StrokeThickness = 2 };      // its menu is open, as on the overlay
            var holder = new Canvas { Height = TileHeight };
            holder.Children.Add(art);
            holder.Children.Add(chosen);
            _inside.Children.Add(holder);
            _tiles[id] = (holder, art, chosen);
        }

        /// <summary>The padlock of the title bar: solid red, and the overlay can't be moved.</summary>
        private void PaintLocked() => _sample.IsLocked = true;

        /// <summary>One of the round buttons at the corner of the screen, as the hidden overlay leaves it.</summary>
        private static Border Bubble(Geometry art, string stroke, string? fill, double thickness)
        {
            var path = new Path { Data = art, Stroke = FaultViewModel.Frozen(stroke), Fill = fill == null ? null : FaultViewModel.Frozen(fill), StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            return new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Background = FaultViewModel.Frozen("#0C1117"), BorderBrush = Brushes.White, BorderThickness = new Thickness(2),
                Child = new Viewbox { Width = 20, Height = 20, Child = new Canvas { Width = 24, Height = 24, Children = { path } } },
            };
        }

        private void Set((Canvas Holder, BoxArt Art, FrameworkElement Chosen) tile, AlertShape shape, TileDesign design = TileDesign.Fill)
        {
            string id = _tiles.First(t => t.Value.Art == tile.Art).Key;
            var box = _sample.AlertBox(id, new AlertLook(shape, design.ToString()), _sample);
            (tile.Art.Box, tile.Art.Design) = (box, box.Design);
            tile.Art.InvalidateVisual();
        }

        private void Widen((Canvas Holder, BoxArt Art, FrameworkElement Chosen) tile, double width)
        {
            _goals[(tile.Art, WidthProperty)] = width;
            _goals[(tile.Chosen, WidthProperty)] = width;
        }

        // ---- moving ----

        /// <summary>Points at a button of the title bar: bell, eye, padlock, X.</summary>
        private void PointAtIcon(int i, double panel = Left) => PointAt(new FrameworkElement[] { _row.AlertIcon, _row.HideIcon, _row.LockIcon, _row.CloseIcon }[i], panel);

        private Point GripAt(double panel)
        {
            var at = _row.Grip.TransformToAncestor(_title).Transform(new Point(_row.Grip.ActualWidth / 2, _row.Grip.ActualHeight / 2));
            return new Point(panel + at.X, Top - TitleHeight - 3 + at.Y);
        }

        /// <param name="panel">Where the overlay is going, as its title bar goes with it.</param>
        private void PointAt(FrameworkElement part, double panel)
        {
            _stage.Measure(new Size(SceneWidth, SceneHeight));      // the bar is laid out to see where its buttons are
            _stage.Arrange(new Rect(0, 0, SceneWidth, SceneHeight));
            var at = part.TransformToAncestor(_title).Transform(new Point(part.ActualWidth / 2, part.ActualHeight / 2));
            Point(panel + at.X, Top - TitleHeight - 3 + at.Y, true);
        }

        private void Point(double x, double y, bool click)
        {
            Move(_mouse, x, y);
            Place(_ring, x - 13, y - 13);
            _ring.BeginAnimation(OpacityProperty, null);
            _ring.Opacity = click && !_glides ? 0.9 : 0;      // a still picture keeps the ring
            if (click && _glides) _ring.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(700)) { BeginTime = Glide.TimeSpan });
        }

        private static void Place(UIElement e, double x, double y)
        {
            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);
        }

        private void Move(FrameworkElement e, double x, double y)
        {
            _goals[(e, Canvas.LeftProperty)] = x;
            _goals[(e, Canvas.TopProperty)] = y;
            if (e != _panel) return;      // the title bar and the wrench stand beside the overlay and go with it
            Move(_title, x, y - TitleHeight - 3);
            Move(_wrench, x - NumberTab.Side * TitleScale - 5, y);
        }

        private void Fade(FrameworkElement e, double to)
        {
            _goals[(e, OpacityProperty)] = to;
            if (e == _panel) _goals[(_title, OpacityProperty)] = to;
        }

        private void Animate(FrameworkElement e, DependencyProperty what, double to)
        {
            double from = (double)e.GetValue(what);
            e.BeginAnimation(what, null);
            e.SetValue(what, to);
            if (_glides && !double.IsNaN(from) && from != to) e.BeginAnimation(what, new DoubleAnimation(from, to, Glide) { EasingFunction = Ease, FillBehavior = FillBehavior.Stop });
        }
    }
}
