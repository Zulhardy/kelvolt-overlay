using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Wv2Overlay.Display;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The readings of the layout on show that can bring the overlay up, each with its Warning number: the same one as in the reading's options.</summary>
    public sealed class AlertWatchList : StackPanel
    {
        private sealed record Row(Border Line, BoxStyleEditor Editor, TextBlock Name, Border Square, TextBox? Number, SwitchBox? On, TextBlock Note, Button Stop, Button? ResetOne, Button Look, StackPanel Stack);

        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();
        private readonly Dictionary<string, Button> _choices = new Dictionary<string, Button>();
        private readonly StackPanel _lines = new StackPanel();
        private readonly SettingLine _nothing;
        private OverlayViewModel? _overlay;
        private string _shown = "";
        private string? _open;      // the reading whose looks are open
        private string? _first;     // the reading last clicked in the preview, whose line is on top

        public AlertWatchList()
        {
            Note = new TextBlock { Text = "No reading here has its alarm on, so the overlay stays visible.", TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            AddButton = new Button { Content = "Add a reading", HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "The other readings in this overlay" };
            AddButton.Click += (_, __) => Choices.Visibility = Choices.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            var last = new StackPanel();
            last.Children.Add(AddButton);
            last.Children.Add(Choices);
            var line = new SettingLine { Child = last, Icon = IconArt.List };
            Children.Add(_nothing = new SettingLine { Child = Note, Icon = IconArt.Bell });
            Children.Add(_lines);
            Children.Add(line);
        }

        public void Attach(OverlayViewModel overlay) => _overlay = overlay;

        /// <summary>What is watched, from the top.</summary>
        public IReadOnlyList<string> Ids { get; private set; } = Array.Empty<string>();

        /// <summary>The same in the order of the lines.</summary>
        public IReadOnlyList<string> Lines => Ids.OrderBy(id => id != _first).ToList();

        /// <summary>Puts the line of a reading on top, right under the preview, with its looks open.</summary>
        public void BringUp(string id)
        {
            if (!_rows.TryGetValue(id, out var row)) return;
            Commit();
            _first = id;
            if (_lines.Children.IndexOf(row.Line) > 0)
            {
                _lines.Children.Clear();
                foreach (var line in Lines) _lines.Children.Add(_rows[line].Line);
            }
            if (_open != id) OpenLooks(id);
        }

        /// <summary>What "Add a reading" offers.</summary>
        public IReadOnlyList<string> Offered { get; private set; } = Array.Empty<string>();

        public TextBlock Note { get; }
        public Button AddButton { get; }
        public WrapPanel Choices { get; } = new WrapPanel { Margin = new Thickness(0, 7, 0, 0), Visibility = Visibility.Collapsed };
        public bool HasNumber(string id) => _rows[id].Number != null;
        public TextBox LimitBox(string id) => _rows[id].Number!;
        public SwitchBox WarningSwitch(string id) => _rows[id].On!;
        public Button StopButton(string id) => _rows[id].Stop;
        public Button AddChoice(string id) => _choices[id];
        public Button? ResetOneButton(string id) => _rows[id].ResetOne;
        public Button LookButton(string id) => _rows[id].Look;

        /// <summary>The looks that are open; null when none are.</summary>
        public AlertLookPicker? Picker { get; private set; }

        /// <summary>Opens the looks of one reading, or closes them when they are open.</summary>
        private void OpenLooks(string? id)
        {
            if (Picker != null) ((Panel)Picker.Parent).Children.Remove(Picker);
            (_open, Picker) = (_open == id ? null : id, null);
            if (_open != null)
            {
                Picker = new AlertLookPicker(_overlay!, _open, change => { Commit(); change(); }, UseForAll);
                _rows[_open].Stack.Children.Add(Picker);
            }
            ShowLooks();
        }

        private void UseForAll(AlertLook? look)
        {
            Commit();
            var alerts = _overlay!.Alerts;
            foreach (var id in Ids) alerts = alerts.WithLook(id, look).WithSize(id, _overlay.Alerts.SizeOf(_open!));
            _overlay.Alerts = alerts;
        }

        private void ShowLooks()
        {
            foreach (var (id, row) in _rows)
            {
                string look = AlertLookPicker.Describe(_overlay!.Alerts.LookOf(id));
                row.Look.Content = look + (id == _open ? "  \u25B4" : "  \u25BE");
                AutomationProperties.SetName(row.Look, $"{row.Name.Text} alert look: {look}");
            }
            Picker?.Refresh();
        }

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
                if (row.On != null) (row.On.IsChecked, row.Note.Text) = (row.Editor.Style.Warning.On, Words(row.Editor));
                row.Note.Visibility = row.Note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (row.On != null) AutomationProperties.SetName(row.On, row.Name.Text + " warning");
                AutomationProperties.SetName(row.Stop, $"Turn {row.Name.Text} alarm off");
                if (row.ResetOne != null)
                {
                    row.ResetOne.IsEnabled = !row.Editor.LimitIsDefault(BoxLevel.Warning);
                    AutomationProperties.SetName(row.ResetOne, $"Reset {row.Name.Text} Warning value");
                }
                if (row.Number != null) AutomationProperties.SetName(row.Number, row.Name.Text + " Warning value");
            }
            ShowLooks();
            foreach (var (id, choice) in _choices) choice.Content = "+ " + new BoxStyleEditor(_overlay, id).Title;
        }

        /// <summary>What a reading does while its Warning is off, or that its limits are the wrong way round.</summary>
        private static string Words(BoxStyleEditor reading) => reading.Style.Warning.On ? reading.OrderNote ?? ""
            : reading.Style.Critical.On ? $"Its Warning is off, so it alerts at Critical, {reading.LimitText(BoxLevel.Critical)} {reading.Unit}" : "Its Warning is off, so it never alerts";

        private void Rebuild()
        {
            if (_open != null && !Ids.Contains(_open)) OpenLooks(null);
            _lines.Children.Clear();
            foreach (var gone in _rows.Keys.Except(Ids).ToArray()) _rows.Remove(gone);
            foreach (var id in Lines)
            {
                if (!_rows.TryGetValue(id, out var row)) _rows[id] = row = MakeRow(id);
                row.Line.SetResourceReference(StyleProperty, "Line");
                _lines.Children.Add(row.Line);
            }
            _nothing.Visibility = Note.Visibility = Ids.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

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
            int at = (on ? Offered : Lines).ToList().IndexOf(id);
            Commit();
            _overlay!.SetWatched(id, on);
            if (!focused) return;
            UpdateLayout();
            if (on && Offered.Count > 0) _choices[Offered[Math.Min(at, Offered.Count - 1)]].Focus();
            else if (on) _rows[Ids[^1]].Stop.Focus();
            else if (Ids.Count > 0) _rows[Lines[Math.Min(at, Ids.Count - 1)]].Stop.Focus();
            else AddButton.Focus();
        }

        private Row MakeRow(string id)
        {
            var editor = new BoxStyleEditor(_overlay!, id);
            var square = new Border { Width = 13, Height = 13, CornerRadius = new CornerRadius(3), Margin = new Thickness(2, 0, 17, 0), VerticalAlignment = VerticalAlignment.Center, BorderThickness = new Thickness(1) };
            square.SetResourceReference(Border.BorderBrushProperty, "KnobEdge");
            var name = new TextBlock { ToolTip = ComponentCatalog.Find(id)?.Tip, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            var note = new TextBlock { FontSize = 12, Margin = new Thickness(32, 0, 0, 0), TextWrapping = TextWrapping.Wrap }.Ink("Warning");
            var stop = new Button { Content = "\u2715", Padding = new Thickness(7, 2, 7, 2), ToolTip = "Turn its alarm off", VerticalAlignment = VerticalAlignment.Center };
            var look = new Button { Width = 98, Padding = new Thickness(6, 2, 6, 2), Margin = new Thickness(6, 0, 4, 0), FontSize = 12, ToolTip = "How this reading looks when it alerts", VerticalAlignment = VerticalAlignment.Center };
            look.Click += (_, __) => { Commit(); OpenLooks(id); };
            stop.Click += (_, __) => Watch(id, false, stop);

            var line = new DockPanel();
            void Put(UIElement e, Dock side) { DockPanel.SetDock(e, side); line.Children.Add(e); }
            Put(square, Dock.Left);
            Put(stop, Dock.Right);
            TextBox? number = null;
            Button? resetOne = null;
            SwitchBox? on = null;
            if (id == "checks")
            {
                square.Visibility = Visibility.Hidden;   // its words have fixed colours
                Put(new TextBlock { Text = "when one fails", Width = 112, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 40 + ResetButton.IconWidth + ResetGap + SwitchWidth + SwitchGap, 0), VerticalAlignment = VerticalAlignment.Center }.Ink("Secondary"), Dock.Right);
            }
            else
            {
                number = new TextBox { Width = 64, MaxLength = 8, ToolTip = "The number where the alert starts", VerticalAlignment = VerticalAlignment.Center };
                on = new SwitchBox { Width = SwitchWidth, Margin = new Thickness(0, 0, SwitchGap, 0), ToolTip = "Turn its Warning on or off", VerticalAlignment = VerticalAlignment.Center };
                on.SetResourceReference(StyleProperty, "Switch");
                on.Click += (_, __) => { Commit(); editor.SetLevelOn(BoxLevel.Warning, on.IsChecked == true); };
                Put(on, Dock.Right);
                resetOne = new ResetButton { Margin = new Thickness(0, 0, ResetGap, 0), ToolTip = "Reset to this reading's usual Warning value" };
                resetOne.Click += (_, __) => ResetNumber(id);
                Put(resetOne, Dock.Right);
                number.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
                number.LostKeyboardFocus += (_, __) => Commit();   // also when another window is clicked
                Put(new TextBlock { Text = editor.Unit, Width = 34, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }.Ink("Secondary"), Dock.Right);
                Put(number, Dock.Right);
                Put(new TextBlock { Text = editor.HigherIsWorse ? "above" : "below", Width = 40, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }.Ink("Secondary"), Dock.Right);
            }
            Put(look, Dock.Right);
            line.Children.Add(name);      // last, so a long one is cut short and not the buttons
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            stack.Children.Add(line);
            stack.Children.Add(note);
            return new Row(new Border { Child = stack }, editor, name, square, number, on, note, stop, resetOne, look, stack);
        }

        private const double ResetGap = 6, SwitchWidth = 32, SwitchGap = 10;

        /// <summary>One reading's usual Warning value again. Its button is then switched off, so the keyboard focus goes to the number.</summary>
        private void ResetNumber(string id)
        {
            var row = _rows[id];
            bool focused = row.ResetOne!.IsKeyboardFocused;
            Commit();
            row.Editor.ResetLimit(BoxLevel.Warning);
            row.Number!.Text = row.Editor.LimitText(BoxLevel.Warning);
            if (focused) row.Number.Focus();
        }
    }
}
