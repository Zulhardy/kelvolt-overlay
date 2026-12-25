using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The line that renames a reading in the layout on show, with a button that puts the usual name back.</summary>
    public sealed class ReadingName : DockPanel
    {
        private readonly CustomLayoutViewModel _layout;
        private readonly string _id;

        public ReadingName(CustomLayoutViewModel layout, string id)
        {
            _layout = layout;
            _id = id;
            LastChildFill = false;
            Box = new TextBox { Width = 140, MaxLength = ComponentCatalog.MaxNameLength, ToolTip = "In this layout. Leave it empty for the usual name.", VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(Box, "Name");
            Box.LostFocus += (_, __) => Commit();
            Box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
            ResetButton = new Button { Content = "Reset name", ToolTip = "Puts the usual name back", FontSize = 12, Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
            ResetButton.Click += (_, __) => { Box.Text = ""; Commit(); };
            Note.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");

            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(new TextBlock { Text = "Name" });
            words.Children.Add(Note);
            SetDock(Box, Dock.Right);
            SetDock(ResetButton, Dock.Right);
            Children.Add(Box);
            Children.Add(ResetButton);
            Children.Add(words);      // last, so a long name wraps instead of pushing the box away
            _layout.PropertyChanged += OnLayout;
            _layout.Changed += Refresh;
            Box.Text = _layout.NameOf(_id);
            Refresh();
        }

        public TextBox Box { get; }
        public Button ResetButton { get; }

        /// <summary>What the name does where that is not plain to see; hidden when there is nothing to say.</summary>
        public TextBlock Note { get; } = new TextBlock { FontSize = 11, TextWrapping = TextWrapping.Wrap };

        /// <summary>Takes the name still being typed.</summary>
        public void Commit()
        {
            _layout.SetName(_id, Box.Text);
            Box.Text = _layout.NameOf(_id);
        }

        /// <summary>No longer on the page.</summary>
        public void Detach()
        {
            _layout.PropertyChanged -= OnLayout;
            _layout.Changed -= Refresh;
        }

        /// <summary>A rename, an undo, or another layout: what was being typed belonged to the one before.</summary>
        private void OnLayout(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(CustomLayoutViewModel.Names)) return;
            Box.Text = _layout.NameOf(_id);
            Refresh();
        }

        private void Refresh()
        {
            ResetButton.Visibility = _layout.IsRenamed(_id) ? Visibility.Visible : Visibility.Collapsed;
            Note.Text = _layout.Bar && _id is not ("external1" or "external2") ? "The bar keeps its short names"
                : _id == "pins" ? $"Shown as {_layout.NameOf(_id)} 1 to 6" : "";
            Note.Visibility = Note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
