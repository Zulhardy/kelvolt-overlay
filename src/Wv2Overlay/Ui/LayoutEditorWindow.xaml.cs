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

        public LayoutEditorWindow(CustomLayoutViewModel vm)
        {
            _vm = vm;
            InitializeComponent();
            foreach (var (group, items) in ComponentCatalog.Groups())
            {
                Host.Children.Add(new TextBlock
                {
                    Text = ComponentCatalog.GroupTitle(group).ToUpperInvariant(), FontSize = 10.5, FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x6F, 0x83, 0x99)), Margin = new Thickness(0, 10, 0, 3),
                });
                foreach (var info in items) Host.Children.Add(MakeRow(info));
            }
            Sync();
            _vm.Changed += Sync;
            Closed += (_, __) => _vm.Changed -= Sync;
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
            return box;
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
            _syncing = false;
        }

        private void OnReset(object sender, RoutedEventArgs e) => _vm.Reset();
        private void OnDone(object sender, RoutedEventArgs e) => Close();
    }
}
