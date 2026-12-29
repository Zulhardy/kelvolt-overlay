using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>The box at the top of a reading's menu that renames it in the layout on show, with a button that puts the usual name back.</summary>
    public sealed class ReadingName : DockPanel
    {
        private readonly CustomLayoutViewModel _layout;
        private readonly string _id;

        public ReadingName(CustomLayoutViewModel layout, string id)
        {
            _layout = layout;
            _id = id;
            LastChildFill = false;
            Box = new TextBox { Width = 206, MaxLength = ComponentCatalog.MaxNameLength, ToolTip = "In this overlay. Leave it empty for the usual name.", VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(Box, "Name");
            Box.LostFocus += (_, __) => Commit();
            Box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
            ResetButton = new ResetButton("Reset name", "Reset to the usual name") { Margin = new Thickness(8, 0, 0, 0) };
            ResetButton.Click += (_, __) => ResetName();
            Note.SetResourceReference(TextBlock.ForegroundProperty, "Secondary");

            Box.Cursor = Cursors.IBeam;      // the head around it drags the menu
            ResetButton.Cursor = Cursors.Arrow;
            SetDock(Note, Dock.Bottom);
            Children.Add(Note);
            Children.Add(Box);
            Children.Add(ResetButton);
            _layout.PropertyChanged += OnLayout;
            _layout.Changed += Refresh;
            Box.Text = _layout.NameOf(_id);
            Refresh();
        }

        public TextBox Box { get; }
        public Button ResetButton { get; }

        /// <summary>What the name does where that is not plain to see; hidden when there is nothing to say.</summary>
        public TextBlock Note { get; } = new TextBlock { FontSize = 12, Margin = new Thickness(2, 3, 0, 0) };

        /// <summary>Takes the name still being typed.</summary>
        public void Commit()
        {
            _layout.SetName(_id, Box.Text);
            Box.Text = _layout.NameOf(_id);
        }

        public void ResetName() { Box.Text = ""; Commit(); }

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
            ResetButton.IsEnabled = _layout.IsRenamed(_id);
            Note.Text = _layout.FormatOf(_id).ShowAs == ShowAs.Bar && _id is not ("external1" or "external2") ? "The bar keeps its short names"
                : _id == "pins" ? $"Shown as {_layout.NameOf(_id)} 1 to 6" : "";
            Note.Visibility = Note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
