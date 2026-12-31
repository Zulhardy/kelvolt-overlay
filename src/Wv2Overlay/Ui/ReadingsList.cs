using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The readings in the menu of an overlay: what is in it at the top, everything else folded into its category.</summary>
    public sealed class ReadingsList : StackPanel
    {
        private readonly OverlayViewModel _overlay;
        private readonly CustomLayoutViewModel _layout;
        private readonly ISet<string> _open;
        private readonly Dictionary<string, ReadingRow> _rows = new();
        private readonly StackPanel _here = new StackPanel();
        private readonly Dictionary<ComponentGroup, (Border Card, Button Button, TextBlock Title, TextBlock More, StackPanel Rows)> _categories = new();
        private readonly Dictionary<ComponentGroup, StackPanel> _insides = new();
        private readonly TextBlock _nothingOn = SideMenu.Small("Nothing yet. Open a category below and switch a reading on."), _nothingLeft = SideMenu.Small("Every reading is on this overlay.");
        private readonly Border _nothingLeftCard;
        private readonly Dictionary<string, Action> _folds = new();      // shows each category open or closed, as _open says
        private (string Id, SpotLight? Light)? _lit;
        private int _piece;
        private bool _keepsStill;

        /// <summary>The arrows of the groups that have something to open.</summary>
        public IReadOnlyList<FrameworkElement> Arrows => _categories.Values.Where(c => c.Card.Visibility == Visibility.Visible)
            .Select(c => (FrameworkElement)((DockPanel)c.Button.Content).Children[0]).ToList();

        /// <summary>The readings of the first group that is open; null while all are closed.</summary>
        public FrameworkElement? OpenGroup => _categories.Where(c => c.Value.Card.Visibility == Visibility.Visible && _open.Contains(c.Key.ToString()))
            .Select(c => (FrameworkElement)c.Value.Rows).FirstOrDefault();

        /// <param name="open">What is folded open. The caller keeps it, for coming back from the menu of a reading.</param>
        /// <param name="openReading">Opens the menu of a reading.</param>
        public ReadingsList(OverlayViewModel overlay, ISet<string> open, Action<string> openReading, Action? setUpFps = null)
        {
            _overlay = overlay;
            _layout = overlay.Custom;
            _open = open;
            foreach (var info in ComponentCatalog.All) _rows[info.Id] = new ReadingRow(overlay, info, openReading, Turn);

            FpsCard.Margin = new Thickness(0, 4, 0, 6);
            FpsCard.SetUpClicked += () => setUpFps?.Invoke();
            Children.Add(FpsCard);

            ConnectorBox = new ComboBox { MinWidth = 190, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(ConnectorBox, "Connector");
            ConnectorBox.SelectionChanged += (_, __) => PickConnector();
            DockPanel.SetDock(ConnectorBox, Dock.Right);
            ConnectorLine = Inner(new DockPanel { Margin = new Thickness(0, 6, 0, 6), Children = { ConnectorBox, new TextBlock { Text = "Connector", VerticalAlignment = VerticalAlignment.Center } } });
            Children.Add(ConnectorLine);

            Children.Add(Section("On this overlay"));
            _nothingOn.Margin = _nothingLeft.Margin = new Thickness(0, 9, 0, 9);
            Children.Add(Inner(new StackPanel { Children = { _nothingOn, _here } }));

            foreach (var group in ComponentCatalog.All.GroupBy(ComponentCatalog.CardOf))
            {
                var rows = new StackPanel();
                var inside = new StackPanel { Margin = new Thickness(OpenMark.Room, 0, 0, 6), Children = { rows } };
                if (group.Key == ComponentGroup.WvpPower) inside.Children.Insert(0, PinsNote);
                if (group.Key == ComponentGroup.WvpTemps) inside.Children.Insert(0, BoardNote);
                if (group.Key == ComponentGroup.Cpu) inside.Children.Insert(0, CpuTempNote);
                if (group.Key == ComponentGroup.Performance)
                    inside.Children.Add(FpsLine = SideMenu.Line("FPS is not set up yet", GoToFpsButton = new Button { Content = "Go to setup", VerticalAlignment = VerticalAlignment.Center }, SideMenu.Small("The steps are above the readings")));
                    FpsLine?.SetResourceReference(StyleProperty, "SubLine");
                var more = SideMenu.Small();
                var title = new TextBlock { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Text = ComponentCatalog.GroupTitle(group.Key) };
                var (button, card) = Fold(group.Key.ToString(), title, inside, more);
                button.ToolTip = ComponentCatalog.GroupNote(group.Key);
                _categories[group.Key] = (card, button, title, more, rows);
                _insides[group.Key] = inside;
                Children.Add(card);
            }
            GoToFpsButton!.Click += (_, __) => ShowTop();
            Children.Add(_nothingLeftCard = Inner(_nothingLeft));

            SourcesLink = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Where readings come from")) { ToolTip = "Open it in Settings" };
            SourcesLink.Click += (_, __) => overlay.OpenSetting(GlobalSetting.ReadingSources);
            Children.Add(new TextBlock(SourcesLink) { FontSize = 12, Margin = new Thickness(2, 2, 0, 8) });

            RequestBringIntoView += (_, e) => { if (_keepsStill) e.Handled = true; };      // before it gets to the scroller
            ShowSources();
            ShowFps();
            ShowConnector();
            _overlay.PropertyChanged += OnOverlayChanged;
        }

        /// <summary>The menu closed.</summary>
        public void Stop() => _overlay.PropertyChanged -= OnOverlayChanged;

        /// <summary>What it scrolls in.</summary>
        public ScrollViewer? Scroll { get; set; }

        public FpsSetupCard FpsCard { get; } = new FpsSetupCard();

        /// <summary>In the category of FPS while its setup, above the readings, is still to be done: that may be out of sight.</summary>
        public Border? FpsLine { get; }
        public Button? GoToFpsButton { get; }

        /// <summary>Why the connector's or the WireView's readings have no numbers, or some of them.</summary>
        public TextBlock PinsNote { get; } = SideMenu.Small();
        public TextBlock BoardNote { get; } = SideMenu.Small();

        /// <summary>What CPU Temp needs while it has no number.</summary>
        public TextBlock CpuTempNote { get; } = SideMenu.Small();

        /// <summary>Goes to the pin source, the GPU tool and the way back out of the FPS setup, which are the same for all overlays.</summary>
        public System.Windows.Documents.Hyperlink SourcesLink { get; }

        /// <summary>Whose connector readings these are; there with a WireView or a card with pin sensors, and to be picked with both.</summary>
        public Border ConnectorLine { get; }
        public ComboBox ConnectorBox { get; }
        private bool _showingConnector;

        /// <summary>The same choice as the pin source in the Controls menu. Picking the WireView leaves it first and the card for while it is unplugged.</summary>
        private void PickConnector()
        {
            if (!_showingConnector && ConnectorBox.SelectedIndex >= 0 && ConnectorBox.Items.Count > 1)
                _overlay.PinSource = ConnectorBox.SelectedIndex == 1 ? PinSource.Card : PinSource.Automatic;
        }

        private void ShowConnector()
        {
            var card = _overlay.PinCard?.Name;
            bool wireView = _overlay.WireViewConnected || card != null && _overlay.PinSource == PinSource.WireView;
            var names = new[] { wireView || card != null && _overlay.PinSource != PinSource.Automatic ? _overlay.WireViewModel ?? "WireView" : null, card }.Where(n => n != null).Cast<string>().ToList();
            _showingConnector = true;
            if (!ConnectorBox.Items.Cast<string>().SequenceEqual(names))
            {
                ConnectorBox.Items.Clear();
                foreach (var name in names) ConnectorBox.Items.Add(name);
            }
            ConnectorBox.SelectedIndex = names.Count == 0 ? -1 : _overlay.Connector == PinsFrom.Card ? names.Count - 1 : 0;
            ConnectorBox.IsEnabled = names.Count > 1;
            ConnectorLine.Visibility = When(names.Count > 0);
            _showingConnector = false;
        }

        /// <summary>The reading that lit up last, until it is back in the overlay.</summary>
        public string? Lit => _lit?.Id;

        /// <summary>Takes the first reading of an overlay that is not there yet; null for any other.</summary>
        public Action<string>? StartWith { get; set; }

        public ReadingRow Row(string id) => _rows[id];

        /// <summary>The readings in the overlay, in order.</summary>
        public IReadOnlyList<string> Shown => Ids(_here);

        /// <summary>The readings of a category that are not in the overlay.</summary>
        public IReadOnlyList<string> Off(ComponentGroup category) => Ids(_categories[category].Rows);


        private IReadOnlyList<string> Ids(Panel rows) => rows.Children.Cast<ReadingRow>().Select(r => _rows.First(p => p.Value == r).Key).ToList();

        /// <summary>The line that opens a category; not on screen when nothing is left in it.</summary>
        public Button Category(ComponentGroup category) => _categories[category].Button;
        public string CountText(ComponentGroup category) => _categories[category].More.Text;

        /// <summary>Whether the mouse pointer is on a category line; tests put their own in.</summary>
        public Func<Button, bool> Pointed { get; set; } = line => line.IsMouseOver;

        /// <summary>Moves the mouse pointer down by so many pixels of the screen, up when negative; tests put their own in.</summary>
        public Action<double> NudgePointer { get; set; } = MainWindow.NudgePointer;

        /// <summary>The top of the list in sight, with the FPS card when there is one.</summary>
        public void ShowTop()
        {
            if (Scroll == null) return;
            Scroll.UpdateLayout();
            Scroll.ScrollToVerticalOffset(Scroll.VerticalOffset + TranslatePoint(new Point(), Scroll).Y);
            Scroll.UpdateLayout();
        }

        /// <summary>One in another overlay comes over here as it is. One switched off lights up in its category, which opens for it: that is where to find it again.</summary>
        private void Turn(string id, bool on)
        {
            if (!on)
            {
                string category = _overlay.CardOf(ComponentCatalog.Find(id)!).ToString();
                OpenOnly(category);
                _layout.SetEnabled(id, false);
                if (_layout.PieceOf(id) == _piece) return;
                _lit?.Light?.Remove();
                UpdateLayout();
                _lit = (id, SpotLight.On(_rows[id]));
            }
            else if (StartWith is { } start) start(id);
            else if (_layout.IsEnabled(id)) _layout.MoveTo(id, _piece);
            else _layout.SetEnabled(id, true, _piece);
        }

        private static TextBlock Section(string text) => new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 4, 0, 6) };

        /// <summary>A card on the card of the menu, a little lighter.</summary>
        private static Border Inner(UIElement lines)
        {
            var card = SideMenu.Card(lines);
            card.SetResourceReference(BackgroundProperty, "Hover");
            card.CornerRadius = new CornerRadius(5);
            card.Padding = new Thickness(10, 2, 10, 2);
            card.Margin = new Thickness(0, 0, 0, 6);
            return card;
        }

        private (Button Button, Border Card) Fold(string key, TextBlock title, FrameworkElement inside, TextBlock more)
        {
            var mark = new OpenMark();
            DockPanel.SetDock(more, Dock.Right);
            more.VerticalAlignment = VerticalAlignment.Center;
            var line = new DockPanel { Children = { mark, more, title } };
            var button = new Button { Content = line, HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 3, 0, 3) };
            button.SetResourceReference(StyleProperty, "OpenLine");
            void Show()
            {
                mark.IsOpen = _open.Contains(key);
                Motion.Fold(inside, mark.IsOpen);
                AutomationProperties.SetName(button, title.Text + (mark.IsOpen ? ", open" : ", closed"));
            }
            button.Click += (_, __) =>
            {
                // the categories above may close: the list scrolls so the clicked line stays put, and where it cannot, the pointer goes along
                double Y() => button.TranslatePoint(new Point(), Scroll).Y;
                double OnScreen() => button.PointToScreen(new Point()).Y;
                double? before = Scroll != null && button.IsVisible ? Y() : null;
                double? screen = button.IsVisible && Pointed(button) ? OnScreen() : null;
                if (_open.Remove(key)) Show(); else OpenOnly(key);
                if (before is { } was)
                {
                    Scroll!.UpdateLayout();
                    Scroll.ScrollToVerticalOffset(Scroll.VerticalOffset + Y() - was);
                }
                if (screen is not { } from) return;
                UpdateLayout();
                Scroll?.UpdateLayout();
                if (Math.Abs(OnScreen() - from) >= 1) NudgePointer(OnScreen() - from);
            };
            Show();
            _folds[key] = Show;
            return (button, Inner(new StackPanel { Children = { button, inside } }));
        }

        /// <summary>One category is open at a time, so the list does not get long.</summary>
        private void OpenOnly(string category)
        {
            foreach (var (key, show) in _folds)
                if (key == category ? _open.Add(key) : _open.Remove(key)) show();
        }

        private static Visibility When(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

        /// <param name="piece">The overlay the menu is about.</param>
        public void Refresh(int piece)
        {
            _piece = piece;
            if (_lit is { } lit && _layout.PieceOf(lit.Id) == piece) { lit.Light?.Remove(); _lit = null; }      // it is back
            var held = _rows.Values.FirstOrDefault(r => r.Switch.IsKeyboardFocused);
            var here = _layout.ReadingsOf(piece);
            bool only = _layout.AllTiles().Count() == 1;      // a new overlay cannot take it either: the other would be empty
            foreach (var (id, row) in _rows) row.Refresh(piece, last: (here.Count == 1 && here[0] == id) || (only && _layout.IsEnabled(id)));
            Fill(_here, here);
            bool left = false;
            var notHere = ComponentCatalog.All.Where(i => _layout.PieceOf(i.Id) != piece).ToLookup(_overlay.CardOf, i => i.Id);
            foreach (var (group, (card, button, title, more, rows)) in _categories)
            {
                var off = notHere[group].ToList();
                left |= off.Count > 0;
                card.Visibility = When(off.Count > 0);
                more.Text = $"{off.Count} more";
                title.Text = _overlay.CardTitle(group);
                AutomationProperties.SetName(button, title.Text + (_open.Contains(group.ToString()) ? ", open" : ", closed"));
                Fill(rows, off);
            }
            // the note about the WireView's own goes where those are listed
            var notes = _insides[_overlay.Connector == PinsFrom.WireView ? ComponentGroup.WvpPower : ComponentGroup.WvpTemps];
            if (BoardNote.Parent != notes) { ((Panel)BoardNote.Parent).Children.Remove(BoardNote); notes.Children.Insert(notes.Children.Count - 1, BoardNote); }
            _nothingOn.Visibility = When(here.Count == 0);
            _nothingLeftCard.Visibility = When(!left);
            if (held != null) KeepKeyboardOn(held);
        }

        /// <summary>A line that went to the other list takes the keyboard along, or leaves it on the category it went into when that is closed. The list stays where it is.</summary>
        private void KeepKeyboardOn(ReadingRow row)
        {
            _keepsStill = true;
            UpdateLayout();
            if (row.Switch.IsVisible) row.Switch.Focus();
            else Category(_overlay.CardOf(ComponentCatalog.Find(_rows.First(r => r.Value == row).Key)!)).Focus();
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, () => _keepsStill = false);      // Windows looks at the focus once more by itself
        }

        private void Fill(Panel into, IReadOnlyList<string> ids)
        {
            var rows = ids.Select(id => _rows[id]).ToList();
            if (into.Children.Cast<UIElement>().SequenceEqual(rows)) return;
            into.Children.Clear();
            foreach (var row in rows)
            {
                (row.Parent as Panel)?.Children.Remove(row);
                into.Children.Add(row);
            }
        }

        private void OnOverlayChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(OverlayViewModel.FpsStatus) or nameof(OverlayViewModel.FpsChange)) ShowFps();
            if (e.PropertyName is nameof(OverlayViewModel.PinsFrom) or nameof(OverlayViewModel.WireViewConnected) or nameof(OverlayViewModel.StatusText) or nameof(OverlayViewModel.HotSpotProvider) or nameof(OverlayViewModel.CpuTempKnown)) ShowSources();
            if (e.PropertyName is nameof(OverlayViewModel.PinSource) or nameof(OverlayViewModel.PinsFrom) or nameof(OverlayViewModel.WireViewConnected) or nameof(OverlayViewModel.GpuName)) { ShowConnector(); Refresh(_piece); }
        }

        private void ShowSources()
        {
            static void Say(TextBlock note, string text)
            {
                note.Text = text;
                note.Margin = new Thickness(0, 0, 0, 4);
                note.Visibility = When(text.Length > 0);
            }
            Say(PinsNote, _overlay.PinsFrom != PinsFrom.None ? "" : "No WireView or pin sensor found. Total Power, Total Current and Average Voltage need GPU-Z, HWiNFO64 or AIDA64 running. Pins, Pin Max and Imbalance need a WireView or a card with pin sensors.");
            if (PinsNote.Text.Length > 0) AddSettingsLink(PinsNote, "Get one or pick yours");
            Say(CpuTempNote, _overlay.CpuTempKnown ? "" : "CPU Temp needs MSI Afterburner running, with CPU temperature ticked in its Monitoring settings.");
            if (CpuTempNote.Text.Length > 0) AddSettingsLink(CpuTempNote, "Get it in Settings");
            Say(BoardNote, !_overlay.WireViewConnected ? "These come only from a WireView connected over USB" : _overlay.WireViewModel?.StartsWith("WireView II") == true ? "A WireView II has no probes" : "");
        }

        private void AddSettingsLink(TextBlock note, string words)
        {
            var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(words)) { ToolTip = "Open it in Settings" };
            link.Click += (_, __) => _overlay.OpenSetting(GlobalSetting.ReadingSources);
            note.Inlines.Add(new System.Windows.Documents.LineBreak());
            note.Inlines.Add(link);
        }

        private void ShowFps()
        {
            var status = _overlay.FpsStatus;
            double Room() => FpsCard.IsVisible ? FpsCard.ActualHeight + FpsCard.Margin.Top + FpsCard.Margin.Bottom : 0;
            double before = Room(), offset = Scroll?.VerticalOffset ?? 0;
            FpsCard.Show(status, _overlay.FpsChange == FpsChange.Failed);
            if (offset > 0 && FpsCard.IsVisible != before > 0)   // the switch that was just clicked, further down, stays under the pointer
            {
                Scroll!.UpdateLayout();
                Scroll.ScrollToVerticalOffset(offset + Room() - before);
            }
            FpsLine!.Visibility = When(status is SetupStatus.NeedsSetup or SetupStatus.NeedsSignOut);
        }
    }
}
