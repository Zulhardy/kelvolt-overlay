using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Which boxes of the layout can bring the overlay up, and which others come with them.</summary>
    public sealed class AlertWindow : Window
    {
        private readonly OverlayViewModel _overlay;
        private readonly Dictionary<string, CheckBox> _watch = new Dictionary<string, CheckBox>();
        private readonly Dictionary<string, CheckBox> _extra = new Dictionary<string, CheckBox>();
        private readonly TextBlock _extraHeading;

        public CheckBox WatchTick(string id) => _watch[id];
        public CheckBox ExtraTick(string id) => _extra[id];

        public AlertWindow(OverlayViewModel overlay)
        {
            _overlay = overlay;
            Title = "Alert mode \u2013 boxes";
            Width = 420; SizeToContent = SizeToContent.Height; MaxHeight = 720;
            Topmost = true; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = FaultViewModel.Frozen("#161F29"); Foreground = FaultViewModel.Frozen("#DFE7EF");
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Wv2Overlay;component/Ui/DarkTheme.xaml", UriKind.Relative) });
            var grey = FaultViewModel.Frozen("#8FA3B8");

            var root = new StackPanel { Margin = new Thickness(14, 12, 14, 12) };
            root.Children.Add(new TextBlock
            {
                Text = "A ticked box brings the overlay up when it reaches its Warning number. Change the number with the box's colour button in the layout editor.",
                Foreground = grey, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8),
            });

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            void Put(UIElement element, int row, int column) { Grid.SetRow(element, row); Grid.SetColumn(element, column); grid.Children.Add(element); }

            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Put(new TextBlock { Text = "Watch", FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 0, 4) }, 0, 1);
            _extraHeading = new TextBlock { Text = "Also show", FontWeight = FontWeights.SemiBold, Margin = new Thickness(14, 0, 0, 4) };
            Put(_extraHeading, 0, 2);

            int at = 1;
            foreach (var id in overlay.BoxesOnScreen())
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var style = overlay.StyleOf(id);
                var name = new StackPanel { Margin = new Thickness(0, 3, 0, 3) };
                name.Children.Add(new TextBlock { Text = ComponentCatalog.Find(id)?.Title ?? id });
                name.Children.Add(new TextBlock
                {
                    Text = $"{(style.HigherIsWorse ? "above" : "below")} {style.Warning.Limit} {BoxStyles.UnitOf(id)}",
                    Foreground = grey, FontSize = 11,
                });
                Put(name, at, 0);

                var watch = new CheckBox { Style = (Style)FindResource("Switch"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                watch.Click += (_, __) => _overlay.SetWatched(id, watch.IsChecked == true);
                _watch[id] = watch;
                Put(watch, at, 1);

                var extra = new CheckBox { Style = (Style)FindResource("Switch"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                extra.Click += (_, __) => _overlay.SetExtra(id, extra.IsChecked == true);
                _extra[id] = extra;
                Put(extra, at, 2);
                at++;
            }
            root.Children.Add(grid);

            var close = new Button { Content = "Close", Style = (Style)FindResource("PrimaryButton"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
            close.Click += (_, __) => Close();
            root.Children.Add(close);
            Content = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

            _overlay.AlertSettingsChanged += Refresh;
            Closed += (_, __) => _overlay.AlertSettingsChanged -= Refresh;
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
            Refresh();
        }

        private void Refresh()
        {
            var shown = _overlay.Alerts.Show == AlertShow.TrippedAndChosen ? Visibility.Visible : Visibility.Collapsed;
            _extraHeading.Visibility = shown;
            foreach (var (id, tick) in _watch) tick.IsChecked = _overlay.IsWatched(id);
            foreach (var (id, tick) in _extra)
            {
                tick.IsChecked = Array.IndexOf(_overlay.Alerts.Extra ?? Array.Empty<string>(), id) >= 0;
                tick.Visibility = shown;
            }
        }
    }
}
