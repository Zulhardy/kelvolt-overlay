using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>A line of the right-click menu: a tick or a dot, words, and a shortcut or the current value on the right. A click never closes the menu by itself.</summary>
    public sealed class MenuLine : MenuItem
    {
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(MenuLine),
            new PropertyMetadata("", (line, e) => AutomationProperties.SetName(line, (string)e.NewValue)));

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(string), typeof(MenuLine), new PropertyMetadata(""));

        public static readonly DependencyProperty DotProperty = DependencyProperty.Register(nameof(Dot), typeof(bool?), typeof(MenuLine), new PropertyMetadata(null));

        public static readonly DependencyProperty RemovableProperty = DependencyProperty.Register(nameof(Removable), typeof(bool), typeof(MenuLine), new PropertyMetadata(false));

        /// <summary>It has a small \u2715 before its name, which takes it out of the list; so does the Delete key.</summary>
        public bool Removable { get => (bool)GetValue(RemovableProperty); set => SetValue(RemovableProperty, value); }

        public event System.Action? Removed;

        public MenuLine(string key, string text = "")
        {
            (Key, Text) = (key, text);
            StaysOpenOnClick = true;
            SetResourceReference(StyleProperty, "MenuLine");
        }

        public string Key { get; }

        /// <summary>Drawn as it is: an "&amp;" or "_" in a name is no mark for an underlined letter.</summary>
        public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

        public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>For a line that only tells how something is: true is well. Null for a line without a dot.</summary>
        public bool? Dot { get => (bool?)GetValue(DotProperty); set => SetValue(DotProperty, value); }

        public bool Available { get => Visibility == Visibility.Visible; set => Visibility = value ? Visibility.Visible : Visibility.Collapsed; }

        /// <summary>It has a list, and does something of its own when it is clicked. Windows has no click for a line with a list.</summary>
        public bool ClicksToo { get; init; }

        public void Press()
        {
            if (IsEnabled) RaiseEvent(new RoutedEventArgs(ClickEvent, this));
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (GetTemplateChild("PART_Remove") is Button cross)
            {
                AutomationProperties.SetName(cross, "Remove " + Text);
                cross.Click += (_, e) => { e.Handled = true; Removed?.Invoke(); };      // the line itself is not chosen
            }
            if (GetTemplateChild("PART_Popup") is Popup list) list.Opened += (_, __) => { if (list.Child is FrameworkElement lines) Motion.SlideOpen(lines); };
        }

        // what happens to a line of the list also passes here, with that line as its source
        private bool IsForItself(RoutedEventArgs e) => ClicksToo && ReferenceEquals(e.Source, this);

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (!IsForItself(e)) { base.OnMouseLeftButtonUp(e); return; }
            e.Handled = true;
            Press();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Delete && Removable) { e.Handled = true; Removed?.Invoke(); return; }
            if (e.Key != EnterKey || !IsForItself(e)) { base.OnKeyDown(e); return; }
            e.Handled = true;
            Press();
        }

        private const Key EnterKey = System.Windows.Input.Key.Enter;
    }
}
