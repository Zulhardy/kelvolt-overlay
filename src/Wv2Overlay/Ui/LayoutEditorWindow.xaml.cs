using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Checklist of every component, grouped by source, plus rename boxes for the two external sensors.</summary>
    public partial class LayoutEditorWindow : Window
    {
        private readonly CustomLayoutViewModel _vm;
        private readonly Dictionary<string, CheckBox> _boxes = new Dictionary<string, CheckBox>();
        private bool _syncing;
        private readonly Dictionary<ComponentGroup, Expander> _groups = new Dictionary<ComponentGroup, Expander>();
        private readonly Dictionary<ComponentGroup, (TextBlock Count, List<string> Ids)> _counts = new Dictionary<ComponentGroup, (TextBlock, List<string>)>();

        /// <summary>The collapsible cards, in the order shown.</summary>
        public IReadOnlyDictionary<ComponentGroup, Expander> GroupPanels => _groups;

        /// <summary>The "2 of 4" text on a card's header.</summary>
        public string CountText(ComponentGroup group) => _counts[group].Count.Text;

        private readonly Dictionary<ComponentGroup, (TextBlock Source, TextBlock Device)> _labels = new Dictionary<ComponentGroup, (TextBlock, TextBlock)>();

        /// <summary>The coloured label on a card's header saying where its readings come from; empty for none.</summary>
        public string SourceText(ComponentGroup group) => _labels[group].Source.Text;

        /// <summary>The name of the device a card is about (the graphics card, the processor); empty for none.</summary>
        public string DeviceText(ComponentGroup group) => _labels[group].Device.Text;
        private readonly OverlayViewModel? _overlay;
        private readonly Action<HotSpotProvider>? _chooseHotSpot;

        /// <summary>Which tool feeds GPU Hot Spot; sits beside that component's tick box. Items are in enum order.</summary>
        public ComboBox? HotSpotBox { get; private set; }

        /// <summary>Yes/No question before unsaved changes would be lost; true means save them.</summary>
        public Func<string, bool> AskSave { get; set; }

        /// <summary>Yes/No question asked by Done; true means lock the overlay.</summary>
        public Func<bool> AskLock { get; set; }

        /// <summary>The note at the top of the Performance card while FPS cannot read frames yet; null when the editor has no overlay.</summary>
        public Border? FpsBanner { get; private set; }
        public TextBlock? FpsBannerText { get; private set; }
        public Button? FpsSetupButton { get; private set; }
        public Button? FpsUndoButton { get; private set; }

        public LayoutEditorWindow(CustomLayoutViewModel vm, OverlayViewModel? overlay = null, Action<HotSpotProvider>? chooseHotSpot = null,
            Action? setUpFps = null, Action? undoFpsSetup = null, IOverlayOptions? options = null)
        {
            _options = options;
            _vm = vm;
            _overlay = overlay;
            _chooseHotSpot = chooseHotSpot;
            AskSave = question => MessageBox.Show(this, question, "Save layout", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
            AskLock = () => MessageBox.Show(this,
                "Do you want to lock the overlay?\n\nLocked, you can't click or drag it by accident while gaming. To unlock, click the lock icon or use the hotkey.",
                "Lock overlay", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
            InitializeComponent();
            MaxHeight = Math.Min(MaxHeight, SystemParameters.WorkArea.Height - 24);   // as tall as the screen allows
            _vm.BeginEdit();
            foreach (var (group, items) in ComponentCatalog.Groups())
            {
                // Board temps join the power connector's card, and Hot Spot (another tool feeds it) the GPU's.
                var card = ComponentCatalog.CardOf(group);
                if (!_groups.ContainsKey(card)) AddCard(card);
                var rows = (StackPanel)_groups[card].Content;
                foreach (var info in items)
                {
                    rows.Children.Add(MakeRow(info));
                    _counts[card].Ids.Add(info.Id);
                }
            }
            if (_overlay != null && _groups.TryGetValue(ComponentGroup.Performance, out var performance))
                AddFpsBanner((StackPanel)performance.Content, setUpFps, undoFpsSetup);
            // Decided once: afterwards only a click on a header opens or closes a card.
            foreach (var pair in _groups) pair.Value.IsExpanded = _counts[pair.Key].Ids.Exists(_vm.IsEnabled);
            Sync();
            _vm.Changed += Sync;
            if (_overlay != null)
            {
                AlertCard.Visibility = Visibility.Visible;
                SyncAlerts();
                _overlay.AlertSettingsChanged += SyncAlerts;
                _vm.Changed += SyncAlerts;   // ticking a box changes how many are watched
                Closed += (_, __) => { _overlay.AlertSettingsChanged -= SyncAlerts; _vm.Changed -= SyncAlerts; _alertWindow?.Close(); };
            }
            if (_options != null)
            {
                OptionCards.Visibility = Visibility.Visible;
                SyncOptions();
                _options.Changed += SyncOptions;
                Closed += (_, __) => _options.Changed -= SyncOptions;
            }
            Closing += (_, __) => { CommitNames(); SaveOrDiscard("Do you want to save your layout?"); };
            Closed += (_, __) => { _vm.Changed -= Sync; _vm.EndEdit(); _styleWindow?.Close(); };
            if (_overlay != null)
            {
                _overlay.PropertyChanged += OnOverlayChanged;
                Closed += (_, __) => _overlay.PropertyChanged -= OnOverlayChanged;
            }
        }

        private readonly IOverlayOptions? _options;
        private bool _showingOptions = true;   // building the sliders moves them to their minimum, which is not a choice

        /// <summary>Puts the current values on the Appearance and hotkey cards.</summary>
        private void SyncOptions()
        {
            var o = _options!;
            _showingOptions = true;   // showing a value must not set it again
            PanelSlider.Value = o.Opacity;
            BoxSlider.Value = o.BoxOpacity;
            FadeBox.IsChecked = o.FadeBoxContent;
            PcNameBox.IsChecked = o.ShowPcName;
            OverlayNameBox.Text = o.OverlayName;
            foreach (var button in new[] { Decimals1, Decimals2, Decimals3 })
                button.Style = (Style)FindResource(int.Parse((string)button.Tag) == o.Decimals ? "PrimaryButton" : (object)typeof(Button));
            string Keys(string text) => string.IsNullOrEmpty(text) ? "off" : text;
            HotkeyText.Text = $"Show or hide: {Keys(o.VisibleHotkey)}\nLock or unlock: {Keys(o.LockHotkey)}";
            _showingOptions = false;
        }

        private void OnPanelOpacity(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_showingOptions && _options != null) _options.Opacity = e.NewValue;
        }

        private void OnBoxOpacity(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_showingOptions && _options != null) _options.BoxOpacity = e.NewValue;
        }

        private void OnFade(object sender, RoutedEventArgs e) => _options!.FadeBoxContent = FadeBox.IsChecked == true;
        private void OnPcName(object sender, RoutedEventArgs e) => _options!.ShowPcName = PcNameBox.IsChecked == true;

        private void OnDecimals(object sender, RoutedEventArgs e)
        {
            _options!.Decimals = int.Parse((string)((Button)sender).Tag);
            SyncOptions();
        }

        private void OnOverlayName(object sender, RoutedEventArgs e) => CommitOverlayName();

        private void OnOverlayNameKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter) { CommitOverlayName(); e.Handled = true; }
        }

        private void CommitOverlayName()
        {
            if (_options == null || OverlayNameBox.Text == _options.OverlayName) return;
            _options.OverlayName = OverlayNameBox.Text;
            SyncOptions();   // shows the cleaned name, or the PC name again
        }

        private void OnChangeHotkeys(object sender, RoutedEventArgs e) => _options!.OpenHotkeys();

        /// <summary>Editing needs the mouse, so the editor closes first (asking about unsaved changes) and then the overlay locks.</summary>
        private void OnLock(object sender, RoutedEventArgs e)
        {
            Close();
            _options!.Locked = true;
        }

        private AlertWindow? _alertWindow;

        private void SyncAlerts()
        {
            var alerts = _overlay!.Alerts;
            AlertBox.IsChecked = alerts.On;
            AlertOptions.Visibility = alerts.On ? Visibility.Visible : Visibility.Collapsed;
            foreach (var button in new[] { AlertEverything, AlertTripped, AlertChosen })
                button.Style = (Style)FindResource(int.Parse((string)button.Tag) == (int)alerts.Show ? "PrimaryButton" : (object)typeof(Button));
            int watched = _overlay.WatchedOnScreen;
            AlertNote.Text = watched == 0 ? "Nothing in this layout is watched, so the overlay stays visible."
                : $"Watching {watched} {(watched == 1 ? "box" : "boxes")} in this layout.";
        }

        private void OnAlertMode(object sender, RoutedEventArgs e) => _overlay!.Alerts = _overlay.Alerts with { On = AlertBox.IsChecked == true };

        private void OnAlertShow(object sender, RoutedEventArgs e) =>
            _overlay!.Alerts = _overlay.Alerts with { Show = (Settings.AlertShow)int.Parse((string)((Button)sender).Tag) };

        private void OnChooseAlerts(object sender, RoutedEventArgs e)
        {
            _alertWindow?.Close();
            var window = new AlertWindow(_overlay!);
            window.Closed += (_, __) => { if (_alertWindow == window) _alertWindow = null; };
            _alertWindow = window;
            window.Show();
        }

        private void AddFpsBanner(StackPanel rows, Action? setUpFps, Action? undoFpsSetup)
        {
            FpsBannerText = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
            FpsSetupButton = new Button
            {
                Content = "Set up FPS", HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(12, 3, 12, 3),
                ToolTip = "Windows asks once for permission, then adds your account to its \"Performance Log Users\" group. "
                          + "Nothing is installed. You can undo it here at any time.",
            };
            FpsSetupButton.Click += (_, __) => setUpFps?.Invoke();
            var panel = new StackPanel();
            panel.Children.Add(FpsBannerText);
            panel.Children.Add(FpsSetupButton);
            FpsBanner = new Border
            {
                Child = panel, Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 6), CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 193, 7)), BorderBrush = new SolidColorBrush(Color.FromArgb(120, 255, 193, 7)), BorderThickness = new Thickness(1),
            };
            FpsUndoButton = new Button
            {
                Content = "Undo FPS setup", HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 2, 10, 2), Margin = new Thickness(0, 0, 0, 6),
                ToolTip = "Removes your account from the \"Performance Log Users\" group again (Windows asks for permission once).",
            };
            FpsUndoButton.Click += (_, __) => undoFpsSetup?.Invoke();
            rows.Children.Insert(0, FpsUndoButton);
            rows.Children.Insert(0, FpsBanner);
            UpdateFpsBanner();
        }

        private void UpdateFpsBanner()
        {
            if (FpsBanner == null || _overlay == null) return;
            var status = _overlay.FpsStatus;
            FpsBanner.Visibility = status == SetupStatus.Ready ? Visibility.Collapsed : Visibility.Visible;
            FpsBannerText!.Text = status switch
            {
                SetupStatus.NeedsSetup => "FPS needs a one-time permission.",
                SetupStatus.NeedsSignOut => "Almost done: sign out of Windows and back in once.",
                SetupStatus.Unavailable => "FPS is not available on this PC.",
                _ => "",
            };
            FpsSetupButton!.Visibility = status == SetupStatus.NeedsSetup ? Visibility.Visible : Visibility.Collapsed;
            FpsUndoButton!.Visibility = status == SetupStatus.Ready && _overlay.FpsSetupRequested ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AddCard(ComponentGroup group)
        {
            var count = new TextBlock { Margin = new Thickness(8, 0, 0, 0), Opacity = 0.65, VerticalAlignment = VerticalAlignment.Center };
            var header = new DockPanel { Background = Brushes.Transparent, ToolTip = ComponentCatalog.GroupNote(group) };
            DockPanel.SetDock(count, Dock.Right);
            header.Children.Add(count);
            var source = new TextBlock { Text = ComponentCatalog.SourceLabel(group), FontSize = 10.5, FontWeight = FontWeights.SemiBold };
            if (source.Text.Length > 0)
            {
                var (back, front) = SourceColors(source.Text);
                source.Foreground = front;
                var pill = new Border { Child = source, Background = back, CornerRadius = new CornerRadius(9), Padding = new Thickness(8, 1, 8, 2), VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(pill, Dock.Right);
                header.Children.Add(pill);
            }
            header.Children.Add(new TextBlock { Text = ComponentCatalog.GroupTitle(group), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
            var device = new TextBlock
            {
                Margin = new Thickness(8, 0, 8, 0), Opacity = 0.65, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.NoWrap,
            };
            header.Children.Add(device);
            _labels[group] = (source, device);
            UpdateDeviceNames();
            var card = new Expander { Header = header, Content = new StackPanel(), Foreground = Foreground, Margin = new Thickness(0, 0, 0, 8) };
            _groups[group] = card;
            _counts[group] = (count, new List<string>());
            Host.Children.Add(card);
        }

        private static (Brush Back, Brush Front) SourceColors(string source) => source switch
        {
            "WireView Pro II" => (Frozen("#4A2F12"), Frozen("#FFB45E")),
            "NVIDIA driver" => (Frozen("#16401F"), Frozen("#7BE08F")),
            _ => (Frozen("#16324F"), Frozen("#7CC0FF")),
        };

        private static Brush Frozen(string color)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            return brush;
        }

        /// <summary>The GPU and CPU cards carry the names of those chips.</summary>
        private void UpdateDeviceNames()
        {
            if (_labels.TryGetValue(ComponentGroup.Gpu, out var gpu)) gpu.Device.Text = _overlay?.GpuName ?? "";
            if (_labels.TryGetValue(ComponentGroup.Cpu, out var cpu)) cpu.Device.Text = _overlay?.CpuName ?? "";
        }

        private UIElement MakeRow(ComponentInfo info)
        {
            var box = new CheckBox { Style = (Style)FindResource("Switch"), Tag = info.Id };
            if (info.Id == "external1" || info.Id == "external2")
            {
                var name = new TextBox { Width = 170, MaxLength = ComponentCatalog.MaxNameLength };
                name.SetBinding(TextBox.TextProperty, new Binding(info.Id == "external1" ? nameof(CustomLayoutViewModel.External1Name) : nameof(CustomLayoutViewModel.External2Name))
                { Source = _vm, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus });
                name.ToolTip = "Rename this sensor";
                box.Content = name;
            }
            else box.Content = new TextBlock { Text = info.Title, TextWrapping = TextWrapping.Wrap, MaxWidth = 290 };
            box.Checked += OnToggle; box.Unchecked += OnToggle;
            _boxes[info.Id] = box;
            if (_overlay == null) return box;

            var row = new Grid();   // the colour button and the Hot Spot drop-down lie over the row rather than inside the tick box
            row.Children.Add(box);
            row.Children.Add(MakeColourButton(info));
            if (info.Id != "gpuHotSpot") return row;

            HotSpotBox = new ComboBox
            {
                Width = 110, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 76, 0),   // clear of the colour button and the switch underneath
                ItemsSource = new[] { "GPU-Z", "HWiNFO64", "AIDA64" },
                SelectedIndex = (int)_overlay.HotSpotProvider,
                ToolTip = "Where Hot Spot comes from. GPU-Z: keep it running. HWiNFO64: Shared Memory Support on. "
                          + "AIDA64: shared memory on.",
            };
            HotSpotBox.SelectionChanged += (_, __) =>
            {
                if (!_syncing && HotSpotBox.SelectedIndex >= 0) _chooseHotSpot?.Invoke((HotSpotProvider)HotSpotBox.SelectedIndex);
            };
            row.Children.Add(HotSpotBox);
            return row;
        }

        /// <summary>One small button per row, filled with the box's own colour, that opens "Colours and limits" for that box.</summary>
        public IReadOnlyDictionary<string, Button> ColourButtons => _colourButtons;
        private readonly Dictionary<string, Button> _colourButtons = new Dictionary<string, Button>();
        private BoxStyleWindow? _styleWindow;

        private UIElement MakeColourButton(ComponentInfo info)
        {
            var swatch = new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), BorderBrush = FaultViewModel.Frozen("#8FA3B8") };
            var button = new Button
            {
                Content = swatch, Width = 26, Height = 22, Padding = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 44, 0),   // clear of the switch underneath
                ToolTip = "Colours and limits", Tag = info.Id,
            };
            void Paint() => swatch.Background = FaultViewModel.Frozen(_overlay!.StyleOf(info.Id).Normal);
            Paint();
            _overlay!.StylesChanged += Paint;
            Closed += (_, __) => _overlay.StylesChanged -= Paint;
            button.Click += (_, __) => OpenStyleWindow(info.Id);
            _colourButtons[info.Id] = button;
            return button;
        }

        private void OpenStyleWindow(string id)
        {
            _styleWindow?.Close();
            var window = new BoxStyleWindow(_overlay!, id);
            // beside the editor when there is room, else wherever all of it can be seen
            var spot = PlacementMath.EditorSpot(new Rect(Left, Top, ActualWidth, ActualHeight),
                new Size(double.IsNaN(window.Width) ? 320 : window.Width, double.IsNaN(window.Height) ? window.MaxHeight : window.Height), MainWindow.WorkAreasDip());
            window.Left = spot.X; window.Top = spot.Y;
            _styleWindow = window;
            window.Closed += (_, __) => { if (_styleWindow == window) _styleWindow = null; };
            window.Show();
        }

        private void OnOverlayChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(OverlayViewModel.FpsStatus) || e.PropertyName == nameof(OverlayViewModel.FpsSetupRequested)) UpdateFpsBanner();
            if (e.PropertyName == nameof(OverlayViewModel.GpuName) || e.PropertyName == nameof(OverlayViewModel.CpuName)) UpdateDeviceNames();
            if (e.PropertyName != nameof(OverlayViewModel.HotSpotProvider) || HotSpotBox == null) return;
            _syncing = true;
            HotSpotBox.SelectedIndex = (int)_overlay!.HotSpotProvider;
            _syncing = false;
        }

        private void OnToggle(object sender, RoutedEventArgs e)
        {
            if (_syncing) return;
            var box = (CheckBox)sender;
            _vm.SetEnabled((string)box.Tag, box.IsChecked == true);
        }

        private void Sync()
        {
            _syncing = true;
            foreach (var pair in _boxes) pair.Value.IsChecked = _vm.IsEnabled(pair.Key);
            foreach (var (count, ids) in _counts.Values) count.Text = $"{ids.FindAll(_vm.IsEnabled).Count} of {ids.Count}";
            LayoutBox.ItemsSource = _vm.LayoutNames;
            LayoutBox.SelectedIndex = _vm.ActiveIndex;
            NameBox.Text = _vm.ActiveName;
            DeleteButton.IsEnabled = _vm.LayoutNames.Count > 1;
            foreach (var (button, shape) in new[] { (ShapeGrid, LayoutShape.Grid), (ShapeRow, LayoutShape.Row), (ShapeColumn, LayoutShape.Column), (ShapeFree, LayoutShape.Free) })
                button.Style = (Style)FindResource(_vm.Shape == shape ? "PrimaryButton" : (object)typeof(Button));
            ShowTiles.Style = (Style)FindResource(_vm.TextLine ? (object)typeof(Button) : "PrimaryButton");
            ShowText.Style = (Style)FindResource(_vm.TextLine ? "PrimaryButton" : (object)typeof(Button));
            CompactBox.IsChecked = !_vm.Roomy;
            FreeTools.Visibility = _vm.IsFree ? Visibility.Visible : Visibility.Collapsed;
            TileTools.Visibility = _vm.IsFree ? Visibility.Collapsed : Visibility.Visible;
            SnapBox.IsChecked = _vm.SnapToGrid;
            HintText.Text = (_vm.IsFree ? "Drag boxes anywhere." : "Drag tiles to reorder.") + " The size button steps Small, Medium, Large.";
            bool unsaved = _vm.HasUnsavedChanges;
            SaveButton.IsEnabled = unsaved;
            ResetButton.IsEnabled = unsaved;
            SaveButton.Style = (Style)FindResource(unsaved ? "PrimaryButton" : (object)typeof(Button));
            UnsavedText.Visibility = unsaved ? Visibility.Visible : Visibility.Hidden;
            _syncing = false;
        }

        private void OnLayoutSelected(object sender, SelectionChangedEventArgs e)
        {
            if (!_syncing && LayoutBox.SelectedIndex >= 0) SwitchLayout(LayoutBox.SelectedIndex);
        }

        /// <summary>Switches layout, asking about unsaved changes first. Also used by the tray menu.</summary>
        public void SwitchLayout(int index)
        {
            var names = _vm.LayoutNames;
            if (index < 0 || index >= names.Count || index == _vm.ActiveIndex) return;
            string target = names[index];
            SaveOrDiscard($"Save your changes to \"{_vm.ActiveName}\" first?");
            // Discarding can remove a new layout or undo a rename, so find the target again by name.
            var now = _vm.LayoutNames;
            for (int i = 0; i < now.Count; i++)
                if (now[i] == target) { _vm.SwitchTo(i); return; }
        }

        private void SaveOrDiscard(string question)
        {
            if (!_vm.HasUnsavedChanges) return;
            if (AskSave(question)) _vm.Save();
            else _vm.Discard();
        }

        /// <summary>A name box only commits when it loses focus, which Enter and the title-bar close button do not cause.</summary>
        private void CommitNames()
        {
            if (System.Windows.Input.FocusManager.GetFocusedElement(this) is not TextBox box) return;
            if (box == NameBox) _vm.Rename(box.Text);
            else if (box == OverlayNameBox) CommitOverlayName();
            else box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }

        private void OnNew(object sender, RoutedEventArgs e)
        {
            SaveOrDiscard($"Save your changes to \"{_vm.ActiveName}\" first?");
            _vm.New();
        }

        private void OnDuplicate(object sender, RoutedEventArgs e)
        {
            SaveOrDiscard($"Save your changes to \"{_vm.ActiveName}\" first?");
            _vm.Duplicate();
        }

        private void OnSave(object sender, RoutedEventArgs e) { CommitNames(); _vm.Save(); }
        private void OnCancel(object sender, RoutedEventArgs e) { _vm.Discard(); Close(); }

        private void OnDelete(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, $"Delete the layout \"{_vm.ActiveName}\"?", "Delete layout", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK)
                _vm.DeleteActive();
        }

        private void OnNameCommit(object sender, RoutedEventArgs e)
        {
            _vm.Rename(NameBox.Text);
            NameBox.Text = _vm.ActiveName;
        }

        private void OnNameKey(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter) { OnNameCommit(sender, e); e.Handled = true; }
        }

        private void OnShape(object sender, RoutedEventArgs e) =>
            _vm.Shape = Enum.Parse<LayoutShape>((string)((Button)sender).Tag);

        private void OnShowAs(object sender, RoutedEventArgs e) => _vm.TextLine = (string)((Button)sender).Tag == "Text";

        private void OnCompact(object sender, RoutedEventArgs e) => _vm.Roomy = CompactBox.IsChecked != true;

        private void OnSnap(object sender, RoutedEventArgs e) => _vm.SnapToGrid = SnapBox.IsChecked == true;

        private void OnStartFrom(object sender, RoutedEventArgs e) => _vm.StartFrom(Enum.Parse<FreeStart>((string)((Button)sender).Tag));

        private void OnReset(object sender, RoutedEventArgs e) => _vm.Reset();

        /// <summary>Settles unsaved changes, then offers to lock an unlocked overlay.</summary>
        private void OnDone(object sender, RoutedEventArgs e)
        {
            CommitNames();
            SaveOrDiscard("Do you want to save your layout?");
            bool locking = _options is { Locked: false } && AskLock();
            Close();
            if (locking) _options!.Locked = true;
        }
    }
}
