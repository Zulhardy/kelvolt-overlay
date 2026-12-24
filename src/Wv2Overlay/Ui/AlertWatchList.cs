using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The readings of the layout on show that can bring the overlay up, each with its Warning number: the same one as in the reading's options.</summary>
    public sealed class AlertWatchList : StackPanel
    {
        private sealed record Row(Border Line, BoxStyleEditor Editor, TextBlock Name, Border Square, TextBox? Number, TextBlock Note, Button Stop);

        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();
        private readonly Dictionary<string, Button> _choices = new Dictionary<string, Button>();
        private readonly StackPanel _lines = new StackPanel();
        private OverlayViewModel? _overlay;
        private string _shown = "";

        public AlertWatchList()
        {
            Note = new TextBlock { Text = "Nothing in this layout is watched, so the overlay stays visible.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 11, 0, 11) };
            AddButton = new Button { Content = "Add a reading", ToolTip = "The other readings in this layout" };
            AddButton.Click += (_, __) => Choices.Visibility = Choices.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            ResetButton = new Button { Content = "Reset to default", ToolTip = "Puts back the usual warning numbers and watched readings. Colours stay as they are." };
            ResetButton.Click += (_, __) => Reset();
            var buttons = new DockPanel { LastChildFill = false };
            var reset = InfoTip.Beside(ResetButton);
            DockPanel.SetDock(reset, Dock.Right);
            buttons.Children.Add(AddButton);
            buttons.Children.Add(reset);
            var last = new StackPanel();
            last.Children.Add(buttons);
            last.Children.Add(Choices);
            var line = new Border { Child = last };
            line.SetResourceReference(StyleProperty, "Line");
            Children.Add(Note);
            Children.Add(_lines);
            Children.Add(line);
        }

        public void Attach(OverlayViewModel overlay) => _overlay = overlay;

        /// <summary>What is watched, from the top.</summary>
        public IReadOnlyList<string> Ids { get; private set; } = Array.Empty<string>();

        /// <summary>What "Add a reading" offers.</summary>
        public IReadOnlyList<string> Offered { get; private set; } = Array.Empty<string>();

        public TextBlock Note { get; }
        public Button AddButton { get; }
        public Button ResetButton { get; }
        public WrapPanel Choices { get; } = new WrapPanel { Margin = new Thickness(0, 7, 0, 0), Visibility = Visibility.Collapsed };
        public bool HasNumber(string id) => _rows[id].Number != null;
        public TextBox LimitBox(string id) => _rows[id].Number!;
        public Button StopButton(string id) => _rows[id].Stop;
        public Button AddChoice(string id) => _choices[id];

        /// <summary>Takes every number still being typed; one that cannot be used is put back as it was.</summary>
        public void Commit()
        {
            var typed = _rows.Values.Where(r => r.Number != null).Select(r => (Row: r, r.Number!.Text)).ToArray();   // taking one shows the others as they were
            foreach (var (row, text) in typed) row.Editor.SetLimit(BoxLevel.Warning, text);
            foreach (var (row, _) in typed) row.Number!.Text = row.Editor.LimitText(BoxLevel.Warning);
        }

        /// <summary>Shows what is watched now. The lines are only made again when they are other readings, so a box that is typed in stays.</summary>
        public void Refresh()
        {
            if (_overlay == null) return;
            var all = _overlay.BoxesOnScreen();
            Ids = all.Where(_overlay.IsWatched).ToArray();
            Offered = all.Where(id => !_overlay.IsWatched(id)).ToArray();
            string now = string.Join(",", Ids) + "|" + string.Join(",", Offered);
            if (now != _shown) { _shown = now; Rebuild(); }
            foreach (var (id, row) in _rows)
            {
                row.Name.Text = row.Editor.Title;
                row.Square.Background = FaultViewModel.Frozen(row.Editor.Style.Normal);
                if (row.Number is { IsKeyboardFocused: false } number) number.Text = row.Editor.LimitText(BoxLevel.Warning);
                row.Note.Text = row.Number == null ? "" : row.Editor.OrderNote ?? "";
                row.Note.Visibility = row.Note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                AutomationProperties.SetName(row.Stop, "Stop watching " + row.Name.Text);
                if (row.Number != null) AutomationProperties.SetName(row.Number, row.Name.Text + " warning number");
            }
            foreach (var (id, choice) in _choices) choice.Content = "+ " + new BoxStyleEditor(_overlay, id).Title;
        }

        private void Rebuild()
        {
            _lines.Children.Clear();
            foreach (var gone in _rows.Keys.Except(Ids).ToArray()) _rows.Remove(gone);
            foreach (var id in Ids)
            {
                if (!_rows.TryGetValue(id, out var row)) _rows[id] = row = MakeRow(id);
                row.Line.SetResourceReference(StyleProperty, _lines.Children.Count == 0 ? "FirstLine" : "Line");
                _lines.Children.Add(row.Line);
            }
            Note.Visibility = Ids.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            _choices.Clear();
            Choices.Children.Clear();
            foreach (var id in Offered)
            {
                var choice = new Button { FontSize = 12, Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 2, 6, 4) };
                choice.Click += (_, __) => Watch(id, true, choice);
                _choices[id] = choice;
                Choices.Children.Add(choice);
            }
            AddButton.IsEnabled = Offered.Count > 0;
        }

        /// <summary>The button that was pressed disappears with its line. The keyboard focus goes to the one that takes its place; left alone it would fall back
        /// to the window, where the next Enter presses Done.</summary>
        private void Watch(string id, bool on, Button pressed)
        {
            bool focused = pressed.IsKeyboardFocused;
            int at = (on ? Offered : Ids).ToList().IndexOf(id);
            Commit();
            _overlay!.SetWatched(id, on);
            if (!focused) return;
            UpdateLayout();
            if (on && Offered.Count > 0) _choices[Offered[Math.Min(at, Offered.Count - 1)]].Focus();
            else if (on) _rows[Ids[^1]].Stop.Focus();
            else if (Ids.Count > 0) _rows[Ids[Math.Min(at, Ids.Count - 1)]].Stop.Focus();
            else AddButton.Focus();
        }

        private Row MakeRow(string id)
        {
            var editor = new BoxStyleEditor(_overlay!, id);
            var grey = FaultViewModel.Frozen("#8FA3B8");
            var square = new Border { Width = 13, Height = 13, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center };
            var name = new TextBlock { ToolTip = ComponentCatalog.Find(id)?.Tip, VerticalAlignment = VerticalAlignment.Center };
            var note = new TextBlock { Foreground = FaultViewModel.Frozen("#F2C200"), FontSize = 11, TextWrapping = TextWrapping.Wrap };
            var stop = new Button { Content = "\u2715", Padding = new Thickness(7, 2, 7, 2), ToolTip = "Stop watching", VerticalAlignment = VerticalAlignment.Center };
            stop.Click += (_, __) => Watch(id, false, stop);

            var line = new DockPanel { LastChildFill = false };
            void Put(UIElement e, Dock side) { DockPanel.SetDock(e, side); line.Children.Add(e); }
            Put(square, Dock.Left);
            Put(name, Dock.Left);
            Put(stop, Dock.Right);
            TextBox? number = null;
            if (id == "checks")
            {
                square.Visibility = Visibility.Hidden;   // its words have fixed colours
                Put(new TextBlock { Text = "when one fails", Foreground = grey, Margin = new Thickness(0, 0, 40, 0), VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
            }
            else
            {
                number = new TextBox { Width = 64, MaxLength = 8, ToolTip = "The number where the alert starts", VerticalAlignment = VerticalAlignment.Center };
                number.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
                number.LostKeyboardFocus += (_, __) => Commit();   // also when another window is clicked
                Put(new TextBlock { Text = editor.Unit, Width = 34, Margin = new Thickness(6, 0, 0, 0), Foreground = grey, VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
                Put(number, Dock.Right);
                Put(new TextBlock { Text = editor.HigherIsWorse ? "above" : "below", Margin = new Thickness(0, 0, 8, 0), Foreground = grey, VerticalAlignment = VerticalAlignment.Center }, Dock.Right);
            }
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(line);
            stack.Children.Add(note);
            return new Row(new Border { Child = stack }, editor, name, square, number, note, stop);
        }

        /// <summary>The usual warning numbers and choices for the readings of this layout; those of other layouts stay.</summary>
        private void Reset()
        {
            var here = _overlay!.BoxesOnScreen();
            foreach (var id in here.Where(id => id != "checks")) new BoxStyleEditor(_overlay, id).ResetWarningLimit();
            var alerts = _overlay.Alerts;
            var watched = (alerts.Watched ?? AlertSettings.DefaultWatched).Where(id => !here.Contains(id)).Concat(AlertSettings.DefaultWatched.Where(here.Contains));
            var extra = alerts.Show == AlertShow.TrippedAndChosen ? alerts.Extra?.Where(id => !here.Contains(id)).ToArray() : alerts.Extra;   // left alone while they are not on the page
            _overlay.Alerts = alerts with { Watched = watched.ToArray(), Extra = extra };
            foreach (var row in _rows.Values) if (row.Number != null) row.Number.Text = row.Editor.LimitText(BoxLevel.Warning);   // also where the cursor is
        }
    }
}
