using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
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
                var line = Line("GPU Core Temp settings\u2026");
                Zoom(RightClick(line, Line("Readings\u2026"), Line("Settings")), line, 1.5, 0.6);
                return "Right-click a reading";
            }
            _sample.Alerts = _sample.Alerts.WithAlarm("gpuCore", _sample.Alerts.AlarmOf("gpuCore") with { On = true });
            if (frame == 1) Heat(82, "#F2C200", 600);
            else Heat(93, "#E5483B", 300);
            var options = Options();
            if (frame == 1) Zoom(Reading(options), options.AlarmTick, 1.3, 0.93);
            else
            {
                options.AlarmTiming.Open(true);
                Zoom(Reading(options), options.AlarmTiming, 1.3, 0.5);
            }
            Then();
            return frame == 1 ? (Wait == 0 ? "Switch Alarm on: it pulses as soon as your Warning value is reached" : $"Switch Alarm on: it pulses {Seconds.Text(Wait)} after passing the Warning value") : "Timing sets how long it should pulse for";
        }

        private string Sound(int frame)
        {
            var box = new ComboBox { Width = 150 };
            foreach (var name in new[] { "Off", "Glass chime", "Wooden tap", "Soft pulse" }) box.Items.Add(name);
            box.SelectedIndex = frame == 0 ? 0 : 1;
            var sound = Setting(IconArt.Sound, "Alarm sound", "Plays when a reading passes its limits", box);
            var volume = new Slider { Width = 150, Minimum = 5, Maximum = 100, Value = frame == 2 ? 75 : 50 };
            volume.SetResourceReference(StyleProperty, "ThinSlider");
            var loud = Setting(IconArt.Sound, "Volume", "Plays when you let go", volume);
            var card = Sheet(Title("Sound", "CardTitle"), sound);
            if (frame == 0) card.Children.Insert(0, Title("Alarms and alerts"));      // left out close up, where it would be half cut off
            card.Width = 460;
            if (frame > 0) card.Children.Add(loud);
            if (frame == 0) { Zoom(card, box, 1.15); return "Open Alarms and alerts"; }
            if (frame == 1) { Zoom(card, box, 1.2); return "Pick a sound and hear it"; }
            Zoom(card, volume, 1.2, 0.75);
            Heat(82, "#F2C200", 600);
            Then();
            return "It chimes while the reading pulses";
        }

        private string Preset(int frame)
        {
            if (frame == 0)
            {
                var create = new Button { Content = "+ Create", HorizontalAlignment = HorizontalAlignment.Left };
                Zoom(Sheet(Title("Overlays"), create), create, 1.5);
                return "Click on '+ Create'";
            }
            if (frame == 1)
            {
                var (card, first) = Starts();
                Zoom(card, first, 1.1, 0.5);
                return "Click a picture";
            }
            var save = new Button { Content = "Save and deploy", HorizontalAlignment = HorizontalAlignment.Left };
            save.SetResourceReference(StyleProperty, "PrimaryButton");
            Zoom(Sheet(Title("Overlays"), save), save, 1.5);
            Move(_panel, Beside, Top);
            Then();
            return "On your screen";
        }

        private string Games(int frame)
        {
            static Button Press(string words) => new Button { Content = words, HorizontalAlignment = HorizontalAlignment.Left };
            if (frame == 0)
            {
                var mine = Press("Gaming");
                Zoom(Sheet(Title("Overlays"), Title("Your overlays", "CardTitle"), mine), mine, 1.3);
                return "Open 'Overlays'";
            }
            if (frame == 1)
            {
                var running = Line("World of Warcraft");
                Zoom(RightClick(running, Line("Browse for the game\u2026"), Line("No game")), running, 1.4, 0.6);
                return "Start the game, then choose it";
            }
            if (frame == 2)
            {
                var drop = Press("Change overlay with the game  \u25BE");
                Zoom(Sheet(Title("With your games", "CardTitle"), drop), drop, 1.2);
                return "Pick what happens";
            }
            if (frame == 3)
            {
                var everyday = Press("Make everyday");
                Zoom(Sheet(Title("Overlays"), everyday), everyday, 1.5);
                return "For when no game is on";
            }
            var save = Press("Save and deploy");
            save.SetResourceReference(StyleProperty, "PrimaryButton");
            Zoom(Sheet(Title("Overlays"), save), save, 1.5);
            Move(_panel, Beside, Top);
            Then();
            return "Ready for your game";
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

        private string One(int frame)
        {
            TwoOverlays();
            if (frame == 0)
            {
                var line = Line("Overlay 2 settings");
                Zoom(RightClick(line, Line("Hide overlay 2"), Line("Remove overlay 2")), line, 1.5, 0.6);
                return "Right-click on the overlay";
            }
            if (frame == 1)
            {
                var slider = new Slider { Width = 140, Minimum = 0.2, Maximum = 1, Value = 0.4 };
                slider.SetResourceReference(StyleProperty, "ThinSlider");
                var opacity = Setting(IconArt.Drop, "Background opacity", "", slider);
                Zoom(Sheet(Title("Overlay 2"), opacity, Setting(IconArt.Layout, "Show as", "", Choice(0, "Tiles", "Bar", "Text line")), Setting(IconArt.Size, "Arrange", "", Choice(0, "Grid", "Row", "Column"))), slider, 1.2, 0.4);
                _other.Background = FaultViewModel.Frozen("#60000000");
                Then();
                return "Only this one changes";
            }
            _other.Background = FaultViewModel.Frozen("#60000000");
            _other.Height = TileHeight + 70;
            Into("gpuPower", 1);
            if (frame == 2) { Point(OtherX + 70, OtherY + 88, true); return "Drag its tiles"; }
            Into("gpuLoad", 0);
            if (frame == 3)
            {
                var on = Switch("GPU Load", true);
                Zoom(Sheet(Title("Readings"), new SettingLine { Child = on }), on, 1.3);
                Then();
                return "Switch a reading on to add it";
            }
            var done = Done();
            Zoom(Sheet(done), done, 1.5);
            Then();
            return "\u2713 Saved";
        }

        private string Hide(int frame)
        {
            TwoOverlays();
            var line = Line(frame == 0 ? "Hide overlay 2" : frame == 1 ? "Show overlay 2" : "Remove overlay 2");
            Zoom(frame == 1 ? RightClick(line, Line("Readings\u2026"), Line("Settings")) : RightClick(Line("Overlay 2 settings"), line), line, 1.5, 0.6);
            if (frame == 0)
            {
                Fade(_other, 0);
                Fade(_tiles["gpuPower"].Holder, 0);
            }
            Then();
            return frame == 0 ? "Hide it: it keeps its place" : frame == 1 ? "Right-click another overlay to show it" : "Or remove it";
        }

        private string Looks(int frame)
        {
            var (core, load, power) = (_tiles["gpuCore"], _tiles["gpuLoad"], _tiles["gpuPower"]);
            var usual = BoxStyles.Default("gpuCore");
            if (frame == 0)
            {
                _sample.SetStyle("gpuCore", usual);
                var line = Line("GPU Core Temp settings\u2026");
                Zoom(RightClick(line, Line("Readings\u2026"), Line("Settings")), line, 1.5, 0.6);
                return "Right-click a reading";
            }
            _sample.SetStyle("gpuCore", usual with { Normal = "#7E4BC9" });
            Set(core, AlertShape.Large);
            Move(load.Holder, SlotA.X, SlotA.Y);
            Move(power.Holder, SlotB.X, SlotB.Y);
            Move(core.Holder, SlotC.X, SlotC.Y);
            Widen(core, PanelWidth - 16);
            if (frame == 1)
            {
                var colour = Options().Look;
                Zoom(Sheet(Title("Look", "CardTitle"), Setting(IconArt.Size, "Size", "", Choice(2, "Small", "Medium", "Large")), colour), colour, 1.3, 0.64);
                Then();
                return "Pick a size and a colour";
            }
            var done = Done();
            Zoom(Sheet(done), done, 1.5);
            Then();
            return "\u2713 Saved";
        }

        private string Keys(int frame)
        {
            var card = new HotkeysCard();
            card.ShowKeys.Content = OverlaySettings.DefaultVisibleHotkey;
            card.LockKeys.Content = OverlaySettings.DefaultLockHotkey;
            var menu = Sheet(Title("Controls"), card);
            menu.Width = 460;
            if (frame == 0) { Zoom(menu, card.ShowKeys, 1.15, 0.5); Fade(_panel, 0); Then(); return "This key shows or hides it"; }
            if (frame == 1) { Zoom(menu, card.LockKeys, 1.15, 0.5); PaintLocked(); Then(); return "This one locks it"; }
            Zoom(menu, card.ShowKeys, 1.15, 0.5);
            return "Click one and press new keys";
        }

        private string SeeThrough(int frame)
        {
            var back = new Slider { Width = 140, Minimum = 0.2, Maximum = 1, Value = frame == 0 ? 0.9 : 0.35 };
            var tiles = new Slider { Width = 140, Minimum = 0.25, Maximum = 1, Value = frame == 0 ? 0.95 : 0.55 };
            foreach (var slider in new[] { back, tiles }) slider.SetResourceReference(StyleProperty, "ThinSlider");
            var fade = Switch("Fade all tiles' text and bars", frame == 2);
            var card = Sheet(Title("Appearance"), Setting(IconArt.Drop, "Background opacity", "", back), Setting(IconArt.Drop, "Tile opacity", "", tiles), new SettingLine { Child = fade });
            if (frame == 0) { Zoom(card, back, 1.2, 0.8); return "The Appearance menu"; }
            _panel.Background = FaultViewModel.Frozen("#40000000");
            foreach (var tile in _tiles.Values) Fade(tile.Holder, frame == 1 ? 0.6 : 0.3);
            if (frame == 1) Zoom(card, back, 1.2, 0.3);
            else Zoom(card, fade, 1.2, 0.9);
            Then();
            return frame == 1 ? "Adjust the opacity" : "Text and bars fade too";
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

        private StackPanel Reading(ReadingOptions options) => Sheet(Title("GPU Core Temp Alarm", "CardTitle"), options);

        // ---- close up ----

        /// <summary>Shows a menu near enough to read, with <paramref name="target"/> in view and the pointer on it, <paramref name="along"/> of its width.</summary>
        private void Zoom(StackPanel menu, FrameworkElement target, double zoom, double along = 0.9) => Zoom(menu, () => target, zoom, along);

        /// <param name="find">Looks for the part to point at once the menu is laid out. The small picture on a card stays with the overlay: a menu there is too small to read.</param>
        private void Zoom(StackPanel menu, Func<FrameworkElement> find, double zoom, double along = 0.9)
        {
            if (_small) { Fade(_mouse, 0); return; }
            var host = new Border { Child = menu, Padding = new Thickness(10, 10, 10, 40) };      // room under the last line for the words of the picture
            TextElement(host);
            _closeStage.Children.Clear();
            _closeStage.Children.Add(host);
            host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var size = host.DesiredSize;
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
            _close!.Opacity = 1;
            Point(x + spot.X * zoom, y + spot.Y * zoom, true);

            // as far as the menu reaches; one that is smaller than the picture stands in the middle of it
            static double Within(double at, double least) => least >= 0 ? least / 2 : Math.Clamp(at, least, 0);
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

        /// <summary>The menu for a moment, then the overlay it changed, over and over, so a step that is being read shows both again. A still picture stays at the menu.</summary>
        private void Then()
        {
            if (!_glides) return;
            _close!.BeginAnimation(OpacityProperty, Turns());
            _mouse.BeginAnimation(OpacityProperty, Turns());

            static DoubleAnimationUsingKeyFrames Turns()
            {
                var turns = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
                foreach (var (at, shown) in new[] { (0.0, 1.0), (3.0, 1), (3.4, 0), (5.6, 0), (6.0, 1) })
                    turns.KeyFrames.Add(new LinearDoubleKeyFrame(shown, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(at))));
                return turns;
            }
        }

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
            _mouse.BeginAnimation(OpacityProperty, null);
            _mouse.Opacity = 1;
            if (_close != null)
            {
                _close.BeginAnimation(OpacityProperty, null);
                _close.Opacity = 0;
                _closeStage.Children.Clear();
            }
            _panel.Height = PanelHeight;
            _panel.Background = FaultViewModel.Frozen("#D0000000");
            _other.Background = FaultViewModel.Frozen("#D0000000");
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
