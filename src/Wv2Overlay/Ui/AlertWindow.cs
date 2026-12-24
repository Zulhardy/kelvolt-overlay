using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wv2Overlay.Display;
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
        private readonly Dictionary<string, (BoxStyleEditor Editor, TextBox Number, TextBlock Note)> _limits = new Dictionary<string, (BoxStyleEditor, TextBox, TextBlock)>();

        public CheckBox WatchTick(string id) => _watch[id];
        public CheckBox ExtraTick(string id) => _extra[id];

        /// <summary>A box's Warning number: the same one "Colours and limits" shows.</summary>
        public TextBox LimitBox(string id) => _limits[id].Number;

        /// <summary>Takes what was typed; a number that cannot be used is put back as it was.</summary>
        public void CommitLimit(string id)
        {
            _limits[id].Editor.SetLimit(BoxLevel.Warning, _limits[id].Number.Text);
            Refresh();
        }

        public AlertWindow(OverlayViewModel overlay)
        {
            _overlay = overlay;
            Title = "Alert mode \u2013 readings";
            Width = 540; SizeToContent = SizeToContent.Height; MaxHeight = 720;
            Topmost = true; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = FaultViewModel.Frozen("#161F29"); Foreground = FaultViewModel.Frozen("#DFE7EF");
            Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/KelVolt;component/Ui/DarkTheme.xaml", UriKind.Relative) });
            var grey = FaultViewModel.Frozen("#8FA3B8");

            var root = new StackPanel { Margin = new Thickness(14, 12, 14, 12) };
            root.Children.Add(new TextBlock
            {
                Text = "A watched reading brings the overlay up when it passes its warning number. The number is the same one as in the reading's Colours and limits.",
                Foreground = grey, FontSize = 11, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8),
            });

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            void Put(UIElement element, int row, int column) { Grid.SetRow(element, row); Grid.SetColumn(element, column); grid.Children.Add(element); }

            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Put(new TextBlock { Text = "Warning number", FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 8, 4) }, 0, 1);
            Put(new TextBlock { Text = "Watch", FontWeight = FontWeights.SemiBold, Margin = new Thickness(8, 0, 0, 4) }, 0, 2);
            _extraHeading = new TextBlock { Text = "Also show", FontWeight = FontWeights.SemiBold, Margin = new Thickness(14, 0, 0, 4) };
            Put(_extraHeading, 0, 3);

            int at = 1;
            foreach (var id in overlay.BoxesOnScreen())
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var editor = new BoxStyleEditor(overlay, id);
                var name = new StackPanel { Margin = new Thickness(0, 4, 0, 4), VerticalAlignment = VerticalAlignment.Center };
                name.Children.Add(InfoTip.Beside(new TextBlock { Text = editor.Title, ToolTip = ComponentCatalog.Find(id)?.Tip, TextWrapping = TextWrapping.Wrap }));
                var note = new TextBlock { Foreground = FaultViewModel.Frozen("#F2C200"), FontSize = 11, TextWrapping = TextWrapping.Wrap };
                name.Children.Add(note);
                Put(name, at, 0);

                if (id == "checks") Put(new TextBlock { Text = "when one fails", Foreground = grey, Margin = new Thickness(8, 4, 8, 4), VerticalAlignment = VerticalAlignment.Center }, at, 1);
                else Put(LimitLine(id, editor, note, grey), at, 1);

                var watch = new SwitchBox { Style = (Style)FindResource("Switch"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                watch.Click += (_, __) => _overlay.SetWatched(id, watch.IsChecked == true);
                _watch[id] = watch;
                Put(watch, at, 2);

                var extra = new SwitchBox { Style = (Style)FindResource("Switch"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
                extra.Click += (_, __) => _overlay.SetExtra(id, extra.IsChecked == true);
                _extra[id] = extra;
                Put(extra, at, 3);
                at++;
            }
            root.Children.Add(grid);

            var close = new Button { Content = "Close", Style = (Style)FindResource("PrimaryButton") };
            close.Click += (_, __) => Close();
            DockPanel.SetDock(close, Dock.Right);
            ResetButton = new Button { Content = "Reset to default", ToolTip = "Puts back the usual warning numbers and watched readings. Colours stay as they are." };
            ResetButton.Click += (_, __) => Reset();
            var footer = new DockPanel { Margin = new Thickness(0, 10, 0, 0), LastChildFill = false };
            footer.Children.Add(close);
            footer.Children.Add(InfoTip.Beside(ResetButton));
            root.Children.Add(footer);
            Content = new ScrollViewer { Content = root, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

            _overlay.AlertSettingsChanged += Refresh;
            _overlay.StylesChanged += Refresh;
            Closing += (_, __) => { foreach (var (editor, number, _) in _limits.Values) editor.SetLimit(BoxLevel.Warning, number.Text); };
            Closed += (_, __) => { _overlay.AlertSettingsChanged -= Refresh; _overlay.StylesChanged -= Refresh; };
            PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
            Refresh();
        }

        /// <summary>"above 80 °C", with the number to type in.</summary>
        private UIElement LimitLine(string id, BoxStyleEditor editor, TextBlock note, Brush grey)
        {
            var number = new TextBox { Width = 64, MaxLength = 8, ToolTip = "Type a number", VerticalAlignment = VerticalAlignment.Center };
            number.KeyDown += (_, e) => { if (e.Key == Key.Enter) { CommitLimit(id); e.Handled = true; } };
            number.LostKeyboardFocus += (_, __) => CommitLimit(id);   // also when another window is clicked
            _limits[id] = (editor, number, note);
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 4, 8, 4), VerticalAlignment = VerticalAlignment.Center };
            line.Children.Add(new TextBlock { Text = editor.HigherIsWorse ? "above" : "below", Width = 42, Foreground = grey, VerticalAlignment = VerticalAlignment.Center });
            line.Children.Add(number);
            line.Children.Add(new TextBlock { Text = editor.Unit, Width = 34, Margin = new Thickness(6, 0, 0, 0), Foreground = grey, VerticalAlignment = VerticalAlignment.Center });
            return line;
        }

        public Button ResetButton { get; }

        /// <summary>The usual warning numbers and choices for the boxes listed here. They are the same settings "Colours and limits" shows, so they change there too.</summary>
        private void Reset()
        {
            foreach (var (editor, _, _) in _limits.Values) editor.ResetWarningLimit();
            var alerts = _overlay.Alerts;
            var watched = (alerts.Watched ?? AlertSettings.DefaultWatched).Where(id => !_watch.ContainsKey(id)).Concat(AlertSettings.DefaultWatched.Where(_watch.ContainsKey));
            var extra = alerts.Show == AlertShow.TrippedAndChosen ? alerts.Extra?.Where(id => !_extra.ContainsKey(id)).ToArray() : alerts.Extra;   // left alone while its column is hidden
            _overlay.Alerts = alerts with { Watched = watched.ToArray(), Extra = extra };
        }

        private void Refresh()
        {
            var shown = _overlay.Alerts.Show == AlertShow.TrippedAndChosen ? Visibility.Visible : Visibility.Collapsed;
            _extraHeading.Visibility = shown;
            foreach (var (editor, number, note) in _limits.Values)
            {
                number.Text = editor.LimitText(BoxLevel.Warning);
                note.Text = editor.OrderNote ?? "";
                note.Visibility = editor.OrderNote == null ? Visibility.Collapsed : Visibility.Visible;
            }
            foreach (var (id, tick) in _watch) tick.IsChecked = _overlay.IsWatched(id);
            foreach (var (id, tick) in _extra)
            {
                tick.IsChecked = Array.IndexOf(_overlay.Alerts.Extra ?? Array.Empty<string>(), id) >= 0;
                tick.Visibility = shown;
            }
        }
    }
}
