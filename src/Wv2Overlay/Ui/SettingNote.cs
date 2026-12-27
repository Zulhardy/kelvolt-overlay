using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The settings a menu beside the overlay has a link to, and where they are in Settings.</summary>
    public enum GlobalSetting { BackgroundOpacity, TileOpacity, FadeTiles, AlarmTiming, Alarms, ReadingSources }

    /// <summary>
    /// The small line under a setting that says whether the global one is used or one of its own. The name of the menu in it is a link that opens Settings right there.
    /// </summary>
    public sealed class SettingNote : TextBlock
    {
        private readonly string _own;
        private readonly Action? _open;
        private readonly string _menu;
        private bool? _shown;

        /// <param name="of">What has its own: "this tile" or "this overlay".</param>
        /// <param name="open">Opens the global setting; null where that is on the same page.</param>
        public SettingNote(string of, Action? open = null, string menu = "Appearance menu")
        {
            _own = of;
            _open = open;
            _menu = menu;
            FontSize = 12;
            TextWrapping = TextWrapping.Wrap;
            SetResourceReference(ForegroundProperty, "Secondary");
            Show(false);
        }

        public bool IsOwn => _shown == true;

        /// <summary>The link; null while there is none.</summary>
        public Hyperlink? Link { get; private set; }

        /// <summary>All of it as one text.</summary>
        public string Words => IsOwn ? "Individual setting for " + _own : _open == null ? "Global setting" : "Global setting in " + _menu;

        public void Show(bool own)
        {
            if (_shown == own) return;      // a link being pressed stays the same one
            _shown = own;
            Link = null;
            Inlines.Clear();
            if (own)
            {
                Inlines.Add(new Run("Individual setting").Ink("Warning"));
                Inlines.Add(new Run(" for " + _own));
            }
            else if (_open == null) Inlines.Add(new Run("Global setting"));
            else
            {
                Link = new Hyperlink(new Run(_menu)) { ToolTip = "Open the global setting" };
                Link.Click += (_, e) => { e.Handled = true; _open(); };
                Inlines.Add(new Run("Global setting in "));
                Inlines.Add(Link);
            }
            AutomationProperties.SetName(this, Words);
        }
    }

    /// <summary>A line with an opacity slider for one tile or overlay: it follows the global setting until it is moved, and the round arrow lets it follow again.</summary>
    public sealed class OpacityLine : SettingLine
    {
        private bool _showing;

        /// <param name="chosen">The user picked a value; null for the global setting again.</param>
        /// <param name="after">One more button behind the value.</param>
        public OpacityLine(string name, double least, string of, Action<double?> chosen, Action? open = null, double width = 130, Button? after = null, string? warning = null)
        {
            Slider = new Slider { Minimum = least, Maximum = 1, TickFrequency = 0.05, IsSnapToTickEnabled = true };
            Slider.SetResourceReference(StyleProperty, "ThinSlider");
            Slider.Width = width;
            // showing a value is not a choice, so only the user's moves are passed on
            Slider.ValueChanged += (_, e) => { if (!_showing) chosen(Math.Round(e.NewValue, 2)); };
            Reset = new ResetButton("Reset " + name, Again) { Margin = new Thickness(0, 0, 10, 0), IsEnabled = false };
            Reset.Click += (_, __) => chosen(null);
            Note = new SettingNote(of, open);

            var value = new TextBlock();
            value.SetResourceReference(StyleProperty, "SliderValue");
            value.SetBinding(TextBlock.TextProperty, new Binding(nameof(Slider.Value)) { Source = Slider, StringFormat = "{0:0%}" });
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Reset);
            row.Children.Add(Slider);
            row.Children.Add(value);
            if (after != null) row.Children.Add(after);
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { _name } };
            var dock = new DockPanel();
            DockPanel.SetDock(row, Dock.Right);
            dock.Children.Add(row);
            dock.Children.Add(words);
            if (after == null) words.Children.Add(Note);
            if (warning != null)
            {
                Warning = SideMenu.Small(warning);
                words.Children.Add(Warning);
            }
            Child = after == null ? dock : new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { dock, Note } };      // under all of it: beside so much the note has no room
            Icon = IconArt.Drop;
            Name = name;
        }

        /// <summary>The tip of every arrow that goes back to a global setting.</summary>
        public const string Again = "Use the global setting again";

        private readonly TextBlock _name = new TextBlock { TextWrapping = TextWrapping.Wrap };
        public new string Name
        {
            get => _name.Text;
            set { _name.Text = value; AutomationProperties.SetName(Slider, value); AutomationProperties.SetName(Reset, "Reset " + value); }
        }

        public Slider Slider { get; }
        public Button Reset { get; }
        public SettingNote Note { get; }
        /// <summary>What a change here does beyond the line itself; null when nothing.</summary>
        public TextBlock? Warning { get; }

        /// <param name="canBeOwn">False for the only overlay, which has just the global setting.</param>
        public void Show(double value, bool own, bool canBeOwn = true)
        {
            _showing = true;
            Slider.Value = value;
            _showing = false;
            Note.Show(own);
            Reset.IsEnabled = own;
            Reset.Visibility = Note.Visibility = canBeOwn ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
