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
    public enum HelpScene { None, Tiles, Lock, Alerts, Readings, Colours, Bar, Start, Buttons, Separate }

    /// <summary>
    /// A small screen with an overlay on it, and a mouse pointer that shows a step. The tiles and the bar are the app's own drawings with made-up numbers, so they
    /// always look like the real ones. Each frame is described completely; going to another one lets things glide there.
    /// </summary>
    public sealed class HelpPicture : Border
    {
        public const double SceneWidth = 520, SceneHeight = 216;
        private const double PanelWidth = 300, PanelHeight = 146, TileWidth = 138, TileHeight = 50;
        private static readonly Duration Glide = TimeSpan.FromMilliseconds(600);
        private static readonly IEasingFunction Ease = (IEasingFunction)new CubicEase { EasingMode = EasingMode.EaseOut }.GetAsFrozen();
        private static readonly Brush Blue = FaultViewModel.Frozen("#17A9E1"), Amber = FaultViewModel.Frozen("#E0A93B"), Yellow = FaultViewModel.Frozen("#F2C200"), Red = FaultViewModel.Frozen("#C0392B"),
            Grey = FaultViewModel.Frozen("#7F93A8"), Card = FaultViewModel.Frozen("#1D2835"), Edge = FaultViewModel.Frozen("#3A4859"), Dark = FaultViewModel.Frozen("#0B131B"), Words = FaultViewModel.Frozen("#DFE7EF");

        private readonly Canvas _stage = new Canvas { Width = SceneWidth, Height = SceneHeight, ClipToBounds = true };
        private readonly HelpScene _scene;
        private readonly OverlayViewModel _sample;
        private readonly Border _panel;
        private readonly Canvas _inside = new Canvas();
        private readonly Dictionary<string, (Canvas Holder, BoxArt Art, TextBlock Size, FrameworkElement Buttons)> _tiles = new();
        private readonly Dictionary<string, (Border Frame, FrameworkElement Glyph)> _icons = new();
        private readonly Path _mouse;
        private readonly Ellipse _ring;
        private readonly Border _tag, _bell, _eye;
        private readonly FrameworkElement _alert;
        private readonly Border _side = new Border { Background = Card, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Width = 188 };
        private readonly Canvas _lines = new Canvas();
        private readonly List<(Canvas Line, Border Switch, Border Square)> _rows = new();
        private BarArt? _bar;
        private readonly Border _other = new Border { Width = TileWidth + 16, CornerRadius = new CornerRadius(8), Background = FaultViewModel.Frozen("#D0000000"), Opacity = 0 };      // a second overlay, under the tiles that go to it
        private readonly Dictionary<(FrameworkElement, DependencyProperty), double> _goals = new();      // where everything belongs in this frame
        private bool _glides;

        /// <param name="small">On a card, where the word on it would be too small to read.</param>
        public HelpPicture(HelpScene scene, bool small = false)
        {
            _scene = scene;
            CornerRadius = new CornerRadius(6);
            BorderBrush = FaultViewModel.Frozen("#2E3B4A");
            BorderThickness = new Thickness(1);
            Background = new LinearGradientBrush(Color.FromRgb(0x26, 0x39, 0x4A), Color.FromRgb(0x14, 0x1C, 0x26), 60);
            IsHitTestVisible = false;
            Child = new Viewbox { Child = _stage };

            _sample = new OverlayViewModel(new[] { new NamedCustomLayout("Help", ComponentCatalog.Blank with { Bar = scene == HelpScene.Bar, Items = scene == HelpScene.Bar
                ? new[] { "fps", "gpuLoad", "gpuCore", "cpuLoad" }.Select(id => new LayoutItem(id, ComponentCatalog.Small)).ToArray() : Array.Empty<LayoutItem>() }) }, 0);
            Feed(62);
            for (int i = 0; i < 3; i++) _sample.ApplyFps(GpuSensorReading.Unavailable with { Fps = 144, FrameTimeMs = 7 });

            _panel = new Border { Width = PanelWidth, Height = PanelHeight, CornerRadius = new CornerRadius(8), Background = FaultViewModel.Frozen("#D0000000"), Child = _inside };
            _stage.Children.Add(_other);
            _stage.Children.Add(_panel);
            var name = new TextBlock { Text = "Gaming PC", FontSize = 11, Foreground = FaultViewModel.Frozen("#9FB0C3") };
            Place(name, 10, 7);
            _inside.Children.Add(name);
            string[] icons = { "close", "bell", "eye", "lock" };
            for (int i = 0; i < icons.Length; i++) AddIcon(icons[i], IconLeft(i));
            if (scene is not (HelpScene.Bar or HelpScene.Colours)) foreach (string id in new[] { "gpuCore", "gpuLoad", "gpuPower" }) AddTile(id);
            if (scene == HelpScene.Colours) AddTile("gpuCore");

            var warm = AlertSample.Of(_sample, "gpuCore");
            _alert = new Viewbox { Width = 150, Child = AlertSample.Draw(_sample.AlertBox("gpuCore", new AlertLook(AlertShape.Small), warm), warm) };
            _bell = Round(BellGlyph(16, Yellow));
            _eye = Round(Glyph("\uE7B3", 12, Words));
            foreach (var corner in new FrameworkElement[] { _alert, _bell, _eye }) _stage.Children.Add(corner);
            Place(_alert, 46, 12);
            Place(_bell, 12, 12);
            Place(_eye, 12, 12);

            _side.Child = _lines;
            _stage.Children.Add(_side);
            BuildSide();

            _tag = new Border { Visibility = small ? Visibility.Collapsed : Visibility.Visible, Background = Blue, CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 2, 10, 3), Child = new TextBlock { FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Dark } };
            _stage.Children.Add(_tag);
            _ring = new Ellipse { Width = 26, Height = 26, Stroke = Yellow, StrokeThickness = 2, Opacity = 0 };
            _stage.Children.Add(_ring);
            _mouse = new Path { Data = Geometry.Parse("M0,0 L0,17 L4.5,13 L7.5,20 L10.5,18.7 L7.5,12 L13,12 Z"), Fill = Brushes.White, Stroke = Brushes.Black, StrokeThickness = 1 };
            _stage.Children.Add(_mouse);
            Show(0, false);
        }

        /// <summary>How many frames each picture has.</summary>
        public static int FramesOf(HelpScene scene) => scene switch
        {
            HelpScene.None => 0, HelpScene.Tiles or HelpScene.Bar or HelpScene.Separate => 5, HelpScene.Alerts or HelpScene.Buttons => 4, _ => 3,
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

        private const double Left = 110, Top = 26, Beside = 208;      // of the panel, where a scene does not say otherwise
        private static readonly (double X, double Y) SlotA = (8, 34), SlotB = (154, 34), SlotC = (8, 88);

        /// <summary>What every frame starts from.</summary>
        private void Usual()
        {
            Move(_panel, Left, Top);
            Fade(_panel, 1);
            foreach (var part in new FrameworkElement[] { _alert, _bell, _eye, _side }) Fade(part, 0);
            Paint("close", FaultViewModel.Frozen("#1475AD"), Blue, Brushes.White);
            Paint("bell", Dark, Grey, Grey);
            Paint("eye", Dark, Grey, Words);
            Paint("lock", Dark, Blue, Blue, "\uE785");
            int i = 0;
            foreach (var tile in _tiles.Values)
            {
                Set(tile, AlertShape.Small);
                var slot = new[] { SlotA, SlotB, SlotC }[i++];
                Move(tile.Holder, slot.X, slot.Y);
                Widen(tile, TileWidth);
                tile.Buttons.Visibility = Visibility.Collapsed;
                Fade(tile.Holder, 1);
            }
        }

        private string Tiles(int frame)
        {
            var (core, load, power) = (_tiles["gpuCore"], _tiles["gpuLoad"], _tiles["gpuPower"]);
            if (frame < 4) (frame == 3 ? power : core).Buttons.Visibility = Visibility.Visible;      // only on the tile the mouse is on
            if (frame >= 1) Move(load.Holder, SlotA.X, SlotA.Y);
            if (frame == 1) { Move(core.Holder, SlotB.X, SlotB.Y); Point(Left + 225, Top + 52, true); return "Drag"; }
            if (frame >= 2)
            {
                Set(core, AlertShape.Large);
                Move(core.Holder, SlotC.X, SlotC.Y);
                Widen(core, PanelWidth - 16);
                Move(power.Holder, SlotB.X, SlotB.Y);
            }
            if (frame == 2) { Point(Left + SlotC.X + 14, Top + SlotC.Y + 14, true); return "Large"; }
            if (frame >= 3) Set(power, AlertShape.Small, 1);
            if (frame == 3) { Point(Left + SlotB.X + TileWidth - 7, Top + SlotB.Y + 44, true); return "Another design"; }
            if (frame == 4) { Point(330, SceneHeight - 16, true); return "✓ Saved"; }
            Point(Left + SlotA.X + 80, Top + SlotA.Y + 30, false);
            return "Buttons appear";
        }

        private string Separate(int frame)
        {
            const double panel = 14, tall = TileHeight + 16;
            var (core, load, power) = (_tiles["gpuCore"], _tiles["gpuLoad"], _tiles["gpuPower"]);
            Move(_panel, panel, Top);
            _panel.Height = frame == 0 ? PanelHeight : PanelHeight - 54;
            double x = frame < 3 ? 338 : 352, y = frame < 3 ? 52 : 12;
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
                case 0: Point(panel + SlotC.X + 80, Top + SlotC.Y + 30, false); return "Tiles";
                case 1: Point(x + 90, y + 38, true); return "A new overlay";
                case 2: Point(x + 90, y + 92, true); return "Joined";
                case 3: Point(x + 30, y + 3, true); return "Moved";
                default: Point(330, SceneHeight - 16, true); return "✓ Saved";
            }
        }

        private string Lock(int frame)
        {
            if (frame == 1)
            {
                Paint("lock", Dark, Amber, Amber, "\uE72E");
                Point(Left + 200, Top + 110, true);
                return "Your click goes to the game";
            }
            PointAtIcon(3);
            return frame == 0 ? "Lock" : "Unlocked";
        }

        private string Alerts(int frame)
        {
            Paint("bell", Dark, Yellow, Yellow);
            if (frame == 0) { PointAtIcon(1); return "Alert mode is on"; }
            Fade(_bell, 1);
            if (frame == 3) { Point(26, 26, true); return "Back for a moment"; }
            Fade(_panel, 0);
            Point(400, 150, false);
            if (frame == 1) return "Hidden, waiting";
            Fade(_alert, 1);
            return "Too hot";
        }

        private string Readings(int frame)
        {
            Move(_panel, Beside, Top);
            Fade(_side, 1);
            var power = _tiles["gpuPower"];
            Fade(power.Holder, frame == 0 ? 0 : 1);
            Turn(_rows[2].Switch, frame > 0);
            if (frame == 1) { Point(177, Top + 126, true); return "On"; }
            Point(frame == 0 ? 60 : 330, frame == 0 ? Top + 18 : SceneHeight - 16, false);
            return frame == 0 ? "The Readings menu" : "On the overlay at once";
        }

        private string Colours(int frame)
        {
            Move(_panel, Beside, Top);
            Fade(_side, 1);
            var core = _tiles["gpuCore"];
            Widen(core, PanelWidth - 16);
            var usual = BoxStyles.Default("gpuCore");
            _sample.SetStyle("gpuCore", frame == 0 ? usual : usual with { Normal = "#7E4BC9", Warning = usual.Warning with { On = true, Limit = frame == 2 ? 60 : 200 } });
            Set(core, AlertShape.Medium);
            if (frame == 0) { Point(80, Top + 18, true); return "The menu of a reading"; }
            if (frame == 1) { Point(114, Top + 62, true); return "New colour"; }
            Point(152, Top + 100, true);
            return "Yellow from this number";
        }

        private string Bar(int frame)
        {
            bool moved = frame >= 1;
            Fade(_panel, 0);
            Fade(_side, 1);
            Move(_side, 165, 62);
            string[] order = moved ? new[] { "GPU", "FPS", "CPU" } : new[] { "FPS", "GPU", "CPU" };
            for (int i = 0; i < 3; i++) Move(_rows[i].Line, 0, 8 + 32 * Array.IndexOf(order, RowNames[i]));
            _sample.Custom.SetBarOrder(order.Concat(_sample.Custom.BarGroups.Except(order)).SelectMany(_sample.Custom.BarReadings).ToArray());
            if (_sample.Custom.IsGroupOn("CPU") != frame < 2) _sample.Custom.SetGroupOn("CPU", frame < 2);
            Turn(_rows[2].Switch, frame < 2);
            string green = "#4ADE80", colour = frame >= 3 ? "#5BB8FF" : green;
            _rows[1].Square.Background = FaultViewModel.Frozen(colour);
            _sample.SetGroupColour("GPU", colour);
            _bar!.InvalidateVisual();
            switch (frame)
            {
                case 0: Point(440, 170, false); return "The bar and its groups";
                case 1: Point(250, 88, true); return "Drag";
                case 2: Point(330, 156, true); return "Off";
                case 3: Point(184, 88, true); return "Another colour";
                default: Point(330, SceneHeight - 16, true); return "✓ Saved";
            }
        }

        private string Start(int frame)
        {
            if (frame == 0) { Move(_panel, 180, 34); Point(270, 48, true); return "Drag"; }
            if (frame == 1) { Fade(_side, 1); Move(_side, 240, 62); Point(300, 88, true); return "Pick a layout"; }
            Paint("lock", Dark, Amber, Amber, "\uE72E");
            PointAtIcon(3);
            return "Locked";
        }

        private string Buttons(int frame)
        {
            PointAtIcon(frame);
            switch (frame)
            {
                case 0: Paint("close", Red, Red, Brushes.White); return "Click again to close";
                case 1: Paint("bell", Dark, Yellow, Yellow); return "Alert mode is on";
                case 2: Fade(_panel, 0); Fade(_eye, 1); return "Hidden: the small eye brings it back";
                default: Paint("lock", Dark, Amber, Amber, "\uE72E"); return "Locked";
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
            var size = new TextBlock { Text = "S", FontSize = 9, FontWeight = FontWeights.Bold, Foreground = Dark, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var buttons = new Grid { Height = TileHeight };      // in the corners, as on the overlay
            void Button(TextBlock content, HorizontalAlignment side, VerticalAlignment edge, double inset = 3)
            {
                content.Foreground = Dark;
                buttons.Children.Add(new Border
                {
                    Width = 15, Height = 15, Background = Blue, CornerRadius = new CornerRadius(3), Child = content, HorizontalAlignment = side, VerticalAlignment = edge, Margin = new Thickness(inset, 3, inset, 3),
                });
            }
            TextBlock Sign(string text) => new TextBlock { Text = text, FontSize = 8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Button(size, HorizontalAlignment.Left, VerticalAlignment.Top);
            Button(Sign("◐"), HorizontalAlignment.Left, VerticalAlignment.Bottom);
            Button(Sign("✕"), HorizontalAlignment.Right, VerticalAlignment.Top);
            Button(Sign("▶"), HorizontalAlignment.Right, VerticalAlignment.Bottom);
            Button(Sign("◀"), HorizontalAlignment.Right, VerticalAlignment.Bottom, 20);
            var holder = new Canvas { Height = TileHeight };
            holder.Children.Add(art);
            holder.Children.Add(buttons);
            _inside.Children.Add(holder);
            _tiles[id] = (holder, art, size, buttons);
        }

        private static double IconLeft(int i) => PanelWidth - 100 + i * 24;

        private void AddIcon(string name, double left)
        {
            FrameworkElement glyph = name == "bell" ? BellGlyph(13, Grey) : Glyph(name switch { "close" => "\uE711", "eye" => "\uE7B3", _ => "\uE785" }, name == "close" ? 9 : 10, Words);
            var frame = new Border { Width = 19, Height = 19, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Child = glyph };
            Place(frame, left, 6);
            _inside.Children.Add(frame);
            _icons[name] = (frame, glyph);
        }

        private void Paint(string icon, Brush back, Brush edge, Brush glyph, string? text = null)
        {
            var (frame, drawing) = _icons[icon];
            (frame.Background, frame.BorderBrush) = (back, edge);
            if (drawing is TextBlock t) { t.Foreground = glyph; if (text != null) t.Text = text; }
            else ((Path)((Canvas)((Viewbox)drawing).Child).Children[0]).Stroke = glyph;
        }

        private static TextBlock Glyph(string text, double size, Brush brush) => new TextBlock
        {
            Text = text, FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = size, Foreground = brush, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        };

        private static Viewbox BellGlyph(double size, Brush brush) => new Viewbox
        {
            Width = size, Height = size,
            Child = new Canvas { Width = 24, Height = 24, Children = { new Path { Data = IconArt.Bell, Stroke = brush, StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round } } },
        };

        private static Border Round(UIElement glyph) => new Border { Width = 27, Height = 27, CornerRadius = new CornerRadius(6), Background = Dark, BorderBrush = Grey, BorderThickness = new Thickness(1), Child = glyph };

        /// <summary>The part of Settings, or the menu, that a scene is about.</summary>
        private void BuildSide()
        {
            Place(_side, 12, Top);
            void Say(string text, double x, double y, bool strong = false)
            {
                var block = new TextBlock { Text = text, FontSize = 12, Foreground = Words, FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal };
                Place(block, x, y);
                _lines.Children.Add(block);
            }
            void Row(string text, string colour, double y)
            {
                var line = new Canvas();
                var square = new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(2), Background = FaultViewModel.Frozen(colour) };
                var words = new TextBlock { Text = text, FontSize = 12, Foreground = Words };
                var knob = new Border { Width = 26, Height = 14, CornerRadius = new CornerRadius(7), Child = new Ellipse { Width = 10, Height = 10, Fill = Brushes.White, Margin = new Thickness(2, 0, 2, 0) } };
                Place(square, 12, 5); Place(words, 30, 0); Place(knob, 150, 3);
                foreach (var part in new UIElement[] { square, words, knob }) line.Children.Add(part);
                Place(line, 0, y);
                Turn(knob, true);
                _lines.Children.Add(line);
                _rows.Add((line, knob, square));
            }
            switch (_scene)
            {
                case HelpScene.Readings:
                    _side.Height = PanelHeight;
                    Say("On the overlay", 10, 10, true);
                    Row("GPU Core Temp", "#E5483B", 44); Row("GPU Load", "#109FDA", 78); Row("GPU Power", "#7E4BC9", 112);
                    break;
                case HelpScene.Colours:
                    _side.Height = PanelHeight;
                    Say("▾ GPU Core Temp", 10, 10, true);
                    string[] swatches = { "#E5483B", "#2ECC71", "#17A9E1", "#7E4BC9", "#FB8C00" };
                    for (int i = 0; i < swatches.Length; i++)
                    {
                        var swatch = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(3), Background = FaultViewModel.Frozen(swatches[i]) };
                        Place(swatch, 12 + 26 * i, 42);
                        _lines.Children.Add(swatch);
                    }
                    Say("Warning", 12, 80); Say("Critical", 12, 110);
                    foreach (var (value, y) in new[] { ("60", 78.0), ("90", 108.0) })
                    {
                        var field = new Border { Width = 46, Height = 21, Background = Dark, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Child = new TextBlock { Text = value, FontSize = 12, Foreground = Words, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                        Place(field, 104, y);
                        _lines.Children.Add(field);
                    }
                    break;
                case HelpScene.Bar:
                    _side.Height = 108;
                    Row("FPS", "#F2C200", 8); Row("GPU", "#4ADE80", 40); Row("CPU", "#FF7B72", 72);
                    _bar = new BarArt { Overlay = _sample, Width = SceneWidth - 40, Height = 34 };
                    Place(_bar, 20, 14);
                    _stage.Children.Add(_bar);
                    break;
                case HelpScene.Start:
                    (_side.Width, _side.Height) = (150, 86);
                    Say("Gaming", 26, 8); Say("WireView Pro 2", 26, 33); Say("Temperatures", 26, 58); Say("✓", 9, 8);
                    break;
            }
        }

        private void Set((Canvas Holder, BoxArt Art, TextBlock Size, FrameworkElement Buttons) tile, AlertShape shape, int design = 0)
        {
            string id = _tiles.First(t => t.Value.Art == tile.Art).Key;
            int span = new AlertLook(shape).Span;
            var box = _sample.AlertBox(id, new AlertLook(shape, BoxDesigns.For(id, span, design).ToString()), _sample);
            (tile.Art.Box, tile.Art.Design) = (box, box.Design);
            tile.Size.Text = shape.ToString()[..1];
            tile.Art.InvalidateVisual();
        }

        private void Widen((Canvas Holder, BoxArt Art, TextBlock Size, FrameworkElement Buttons) tile, double width)
        {
            _goals[(tile.Art, WidthProperty)] = width;
            _goals[(tile.Buttons, WidthProperty)] = width;
        }

        private static void Turn(Border toggle, bool on)
        {
            toggle.Background = on ? Blue : FaultViewModel.Frozen("#4A5A6C");
            ((Ellipse)toggle.Child).HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        }

        // ---- moving ----

        /// <summary>Points at the corner of an icon, so the icon stays in sight.</summary>
        private void PointAtIcon(int i) => Point(Left + IconLeft(i) + 15, Top + 21, true);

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
        }

        private void Fade(FrameworkElement e, double to) => _goals[(e, OpacityProperty)] = to;

        private void Animate(FrameworkElement e, DependencyProperty what, double to)
        {
            double from = (double)e.GetValue(what);
            e.BeginAnimation(what, null);
            e.SetValue(what, to);
            if (_glides && !double.IsNaN(from) && from != to) e.BeginAnimation(what, new DoubleAnimation(from, to, Glide) { EasingFunction = Ease, FillBehavior = FillBehavior.Stop });
        }
    }
}
