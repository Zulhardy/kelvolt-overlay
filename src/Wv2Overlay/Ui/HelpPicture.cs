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

        /// <summary>How long a step stays before the next one: long enough to read a menu and see what it did.</summary>
        public TimeSpan Dwell => TimeSpan.FromSeconds(Unhurried ? 6 : 2.6);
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

            AddClose();

            _tag = new Border { Background = Blue, CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 2, 10, 3), Child = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Dark, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, MaxWidth = SceneWidth - 40 } };
            _stage.Children.Add(_tag);
            _note = new Border { Opacity = 0, Background = Card, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 2, 7, 3), Child = new TextBlock { Text = "Healing \u00B7 2 of 2", FontSize = 11, Foreground = Words } };      // the name the Next overlay hotkey shows
            Place(_note, 416, Top);
            _stage.Children.Add(_note);
            _ring = new Ellipse { Width = 26, Height = 26, Stroke = Yellow, StrokeThickness = 2, Opacity = 0 };
            _stage.Children.Add(_ring);
            _mouse = new Path { Data = Geometry.Parse("M0,0 L0,17 L4.5,13 L7.5,20 L10.5,18.7 L7.5,12 L13,12 Z"), Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 1 };
            _stage.Children.Add(_mouse);
            Show(0, false);
        }

        /// <summary>How many frames each picture has.</summary>
        public static int FramesOf(HelpScene scene) => scene switch
        {
            HelpScene.None => 0, HelpScene.Tiles or HelpScene.Bar or HelpScene.Separate or HelpScene.One or HelpScene.Games => 5, HelpScene.Alerts or HelpScene.Buttons or HelpScene.Preset or HelpScene.Share => 4, HelpScene.Keys => 8, _ => 3,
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
            foreach (var ((element, what), to) in _goals) Animate(element, what, to);
            _goals.Clear();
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
            if (frame < 4) ShowWrench();
            if (frame is 0 or 2 or 3) core.Chosen.Visibility = Visibility.Visible;
            if (frame >= 1) Move(load.Holder, SlotA.X, SlotA.Y);
            if (frame == 1) { Move(core.Holder, SlotB.X, SlotB.Y); Point(Left + 225, Top + 26, true); return "Drag"; }
            if (frame >= 2)
            {
                Set(core, AlertShape.Large);
                Move(core.Holder, SlotC.X, SlotC.Y);
                Widen(core, PanelWidth - 16);
                Move(power.Holder, SlotB.X, SlotB.Y);
            }
            if (frame >= 3) Fade(core.Holder, 0.55);
            if (frame == 2)
            {
                var arrows = new StackPanel { Orientation = Orientation.Horizontal, Children = { Arrow("\u25C0"), new TextBlock { Text = "Fill", MinWidth = 90, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, Arrow("\u25B6") } };
                var size = SideMenu.Line("Size", Choice(2, "Small", "Medium", "Large"), icon: IconArt.Size);
                Zoom(Sheet(Title("Look", "CardTitle"), size, SideMenu.Line("Design", arrows, icon: IconArt.Bars)), size, 1.3, 0.85);
                Then();
                return "Size: Large";
            }
            if (frame == 3)
            {
                var opacity = new OpacityLine("This tile", OverlaySettings.MinBoxOpacity, _ => { }, null, 140);
                opacity.Show(0.55, true);
                Zoom(Sheet(Title("Opacity", "CardTitle"), opacity), opacity.Slider, 1.3, 0.55);
                Then();
                return "Adjust its opacity";
            }
            if (frame == 4) { Saved(); return "✓ Saved"; }
            Point(Left + SlotA.X + 80, Top + SlotA.Y + 30, true);
            return "Click a tile for its menu";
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
            Zoom(Sheet(done), done, 1.5);
            Then();
        }

        private string Separate(int frame)
        {
            const double panel = 44, tall = TileHeight + 16;
            var (core, load, power) = (_tiles["gpuCore"], _tiles["gpuLoad"], _tiles["gpuPower"]);
            Move(_panel, panel, Top);
            _panel.Height = frame == 0 ? PanelHeight : PanelHeight - 54;
            double x = frame < 3 ? 354 : 360, y = frame < 3 ? 52 : 12;
            Move(_other, x, y);
            Fade(_other, frame == 0 ? 0 : 1);
            _other.Height = frame < 2 ? tall : tall + 54;
            if (frame >= 1) Move(power.Holder, x - panel + 8, y - Top + 8);
            if (frame >= 2)
            {
                Move(load.Holder, x - panel + 8, y - Top + 8 + 54);
                Widen(core, PanelWidth - 16);
            }
            switch (frame)
            {
                case 0: ShowWrench(); Point(panel + SlotC.X + 80, Top + SlotC.Y + 30, false); return "Tiles";
                case 1: Point(x + 90, y + 38, true); return "A new overlay";
                case 2: Point(x + 90, y + 92, true); return "Joined";
                case 3: Point(x + 30, y + 3, true); return "Moved";
                default: Saved(); return "✓ Saved";
            }
        }

        private string Lock(int frame)
        {
            if (frame == 1)
            {
                PaintLocked();
                Point(Left + 200, Top + 84, true);
                return "Your clicks do not affect the overlay";
            }
            PointAtIcon(2);
            return frame == 0 ? "Lock" : "Unlocked";
        }

        private string Alerts(int frame)
        {
            _sample.Alerts = _sample.Alerts with { On = true };
            if (frame == 0)
            {
                var on = Switch("On-screen alerts", true);
                Zoom(Sheet(Title("Alarms and alerts"), new SettingLine { Child = on }), on, 1.3);
                Then();
                return "On-screen alerts are on";
            }
            Fade(_bell, 1);
            if (frame == 3) { Point(28, 28, true); return "Back for a moment"; }
            Fade(_panel, 0);
            Point(400, 150, false);
            if (frame == 1) return "Hidden, waiting";
            Fade(_alert, 1);
            return "Too hot";
        }

        /// <summary>The list of readings in the menu of an overlay, as it is, with these switched on.</summary>
        private ReadingsList Listed(params string[] on)
        {
            foreach (string id in new[] { "gpuCore", "gpuLoad", "gpuPower" }) _sample.Custom.SetEnabled(id, on.Contains(id));
            var list = new ReadingsList(_sample, new HashSet<string>(), _ => { });
            list.Refresh(0);
            return list;
        }

        private string Readings(int frame)
        {
            var power = _tiles["gpuPower"];
            Fade(power.Holder, frame == 0 ? 0 : 1);
            ShowWrench();
            if (frame == 2) { Saved(); return "On the overlay at once"; }
            var list = Listed(frame == 0 ? new[] { "gpuCore", "gpuLoad" } : new[] { "gpuCore", "gpuLoad", "gpuPower" });
            var sheet = Sheet(Title("Readings"), list);
            Zoom(sheet, () => Named<SwitchBox>(sheet, frame == 0 ? "GPU Core Temp" : "GPU Power") ?? (FrameworkElement)list, 1.2, 0.5);
            if (frame == 1) Then();
            return frame == 0 ? "The readings" : "On";
        }

        private string Colours(int frame)
        {
            var core = _tiles["gpuCore"];
            Widen(core, PanelWidth - 16);
            ShowWrench();
            var usual = BoxStyles.Default("gpuCore");
            _sample.SetStyle("gpuCore", frame == 0 ? usual : usual with { Normal = "#7E4BC9", Warning = usual.Warning with { On = true, Limit = frame == 2 ? 60 : 200 } });
            Set(core, AlertShape.Medium);
            if (frame == 0)
            {
                var list = Listed("gpuCore", "gpuLoad", "gpuPower");
                var sheet = Sheet(Title("Readings"), list);
                Zoom(sheet, () => Named<Button>(sheet, "GPU Core Temp") ?? (FrameworkElement)list, 1.2, 0.5);
                return "The menu of a reading";
            }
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
            string[] order = frame >= 1 ? new[] { "GPU", "FPS", "CPU" } : new[] { "FPS", "GPU", "CPU" };
            _sample.Custom.SetBarOrder(order.Concat(_sample.Custom.BarGroups.Except(order)).SelectMany(_sample.Custom.BarReadings).ToArray());
            if (_sample.Custom.IsGroupOn("CPU") != frame < 2) _sample.Custom.SetGroupOn("CPU", frame < 2);
            _sample.SetGroupColour("GPU", frame >= 3 ? "#5BB8FF" : "#4ADE80");
            _bar!.InvalidateVisual();
            if (frame == 1) { Point(90, 108, true); return "Drag"; }
            if (frame == 4) { Saved(); return "✓ Saved"; }
            if (frame == 0)
            {
                var show = SideMenu.Line("Show as", Choice(1, "Tiles", "Bar", "Text line"), icon: IconArt.Layout);
                Zoom(Sheet(Title("Overlay"), show), show, 1.3, 0.75);
                Then();
                return "The bar and its groups";
            }
            var groups = new BarGroupList();
            groups.Attach(_sample);
            foreach (var one in groups.Rows) if (!RowNames.Contains(one.Group)) one.Visibility = Visibility.Collapsed;      // only the groups on the bar drawn here
            var menu = Sheet(Title("Groups on the bar", "CardTitle"), groups);
            var row = groups.Row(frame == 2 ? "CPU" : "GPU");
            Zoom(menu, () => frame == 2 ? Below<SwitchBox>(row) ?? (FrameworkElement)row : row.Square, 1.3, 0.5);
            Then();
            return frame == 2 ? "Off" : "Another colour";
        }

        private string Start(int frame)
        {
            if (frame == 0)
            {
                Move(_panel, 180, Top);
                PointAt(_row.Grip, 180);
                return "Drag";
            }
            if (frame == 1)
            {
                var (card, first) = Starts();
                Zoom(card, first, 1.1, 0.5);
                Then();
                return "Pick an overlay";
            }
            PaintLocked();
            PointAtIcon(2);
            return "Locked";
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
            if (frame == 0) _row.CloseIcon.Tag = "Ready";
            if (frame == 1) _sample.Alerts = _sample.Alerts with { On = true };
            if (frame == 3) PaintLocked();
            PointAtIcon(frame == 0 ? 3 : frame - 1);      // the steps name X first, which stands last
            switch (frame)
            {
                case 0: return "Click again to close";
                case 1: return "On-screen alerts are on";
                case 2: Fade(_panel, 0); Fade(_eye, 1); return "Hidden: the eye brings it back";
                default: return "Locked";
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
        private void PointAtIcon(int i) => PointAt(new FrameworkElement[] { _row.AlertIcon, _row.HideIcon, _row.LockIcon, _row.CloseIcon }[i], Left);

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
