using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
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
        private readonly OverlayViewModel? _overlay;
        private readonly Action<HotSpotProvider>? _chooseHotSpot;

        /// <summary>Which tool feeds GPU Hot Spot; sits beside that component's tick box. Items are in enum order.</summary>
        public ComboBox? HotSpotBox { get; private set; }

        /// <summary>Yes/No question before unsaved changes would be lost; true means save them.</summary>
        public Func<string, bool> AskSave { get; set; }

        public LayoutEditorWindow(CustomLayoutViewModel vm, OverlayViewModel? overlay = null, Action<HotSpotProvider>? chooseHotSpot = null)
        {
            _vm = vm;
            _overlay = overlay;
            _chooseHotSpot = chooseHotSpot;
            AskSave = question => MessageBox.Show(this, question, "Save layout", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
            InitializeComponent();
            _vm.BeginEdit();
            foreach (var (group, items) in ComponentCatalog.Groups())
            {
                // Hot Spot comes from another tool but belongs with the other GPU readings.
                var card = group == ComponentGroup.GpuZReadings ? ComponentGroup.GpuTemps : group;
                if (!_groups.ContainsKey(card)) AddCard(card);
                var rows = (StackPanel)_groups[card].Content;
                foreach (var info in items)
                {
                    rows.Children.Add(MakeRow(info));
                    _counts[card].Ids.Add(info.Id);
                }
            }
            // Decided once: afterwards only a click on a header opens or closes a card.
            foreach (var pair in _groups) pair.Value.IsExpanded = _counts[pair.Key].Ids.Exists(_vm.IsEnabled);
            Sync();
            _vm.Changed += Sync;
            Closing += (_, __) => { CommitNames(); SaveOrDiscard("Do you want to save your layout?"); };
            Closed += (_, __) => { _vm.Changed -= Sync; _vm.EndEdit(); };
            if (_overlay != null)
            {
                _overlay.PropertyChanged += OnOverlayChanged;
                Closed += (_, __) => _overlay.PropertyChanged -= OnOverlayChanged;
            }
        }

        private void AddCard(ComponentGroup group)
        {
            var count = new TextBlock { Margin = new Thickness(8, 0, 0, 0), Opacity = 0.65 };
            var header = new DockPanel { Background = Brushes.Transparent, ToolTip = ComponentCatalog.GroupNote(group) };
            DockPanel.SetDock(count, Dock.Right);
            header.Children.Add(count);
            header.Children.Add(new TextBlock { Text = ComponentCatalog.GroupTitle(group), FontWeight = FontWeights.SemiBold });
            var card = new Expander { Header = header, Content = new StackPanel(), Foreground = Foreground, Margin = new Thickness(0, 0, 0, 8) };
            _groups[group] = card;
            _counts[group] = (count, new List<string>());
            Host.Children.Add(card);
        }

        private UIElement MakeRow(ComponentInfo info)
        {
            var box = new CheckBox { Foreground = Foreground, Margin = new Thickness(0, 2, 0, 2), VerticalContentAlignment = VerticalAlignment.Center, Tag = info.Id };
            if (info.Id == "external1" || info.Id == "external2")
            {
                var name = new TextBox { Width = 150, Background = new SolidColorBrush(Color.FromRgb(0x0F, 0x14, 0x1A)), Foreground = Foreground, MaxLength = ComponentCatalog.MaxNameLength };
                name.SetBinding(TextBox.TextProperty, new Binding(info.Id == "external1" ? nameof(CustomLayoutViewModel.External1Name) : nameof(CustomLayoutViewModel.External2Name))
                { Source = _vm, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus });
                name.ToolTip = "Rename this sensor";
                box.Content = name;
            }
            else box.Content = new TextBlock { Text = info.Title, TextWrapping = TextWrapping.Wrap, MaxWidth = 290 };
            box.Checked += OnToggle; box.Unchecked += OnToggle;
            _boxes[info.Id] = box;
            if (info.Id != "gpuHotSpot" || _overlay == null) return box;

            HotSpotBox = new ComboBox
            {
                Foreground = Brushes.Black, Width = 175, Margin = new Thickness(12, 0, 0, 0),
                ItemsSource = new[] { "GPU-Z", "HWiNFO64", "AIDA64" },
                SelectedIndex = (int)_overlay.HotSpotProvider,
                ToolTip = "Where Hot Spot comes from. GPU-Z: keep it running. HWiNFO64: Shared Memory Support on. "
                          + "AIDA64: shared memory on.",
            };
            HotSpotBox.SelectionChanged += (_, __) =>
            {
                if (!_syncing && HotSpotBox.SelectedIndex >= 0) _chooseHotSpot?.Invoke((HotSpotProvider)HotSpotBox.SelectedIndex);
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            box.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(box);
            row.Children.Add(HotSpotBox);
            return row;
        }

        private void OnOverlayChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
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
            bool unsaved = _vm.HasUnsavedChanges;
            SaveButton.IsEnabled = unsaved;
            SaveButton.FontWeight = unsaved ? FontWeights.SemiBold : FontWeights.Normal;
            if (unsaved) SaveButton.Background = new SolidColorBrush(Color.FromRgb(0x17, 0xA9, 0xE1));
            else SaveButton.ClearValue(BackgroundProperty);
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

        private void OnReset(object sender, RoutedEventArgs e) => _vm.Reset();
        private void OnDone(object sender, RoutedEventArgs e) => Close();
    }
}
