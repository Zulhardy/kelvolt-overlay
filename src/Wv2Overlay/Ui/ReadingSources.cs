using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>Where the readings come from, in Settings: the pin source, the driver of the graphics card, the monitoring tools, and the way back out of the FPS setup.</summary>
    public sealed class ReadingSources : StackPanel
    {
        private OverlayViewModel? _overlay;

        public ReadingSources()
        {
            FpsUndoButton = new Button { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            FpsUndoButton.Click += (_, __) => UndoFpsSetup?.Invoke();
            var undo = new DockPanel();
            DockPanel.SetDock(FpsUndoButton, Dock.Right);
            undo.Children.Add(FpsUndoButton);
            undo.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new StackPanel { Orientation = Orientation.Horizontal, Children = { FpsUndoText, FpsUndoInfo } }, FpsUndoNote } });
            FpsUndoLine = new SettingLine { Child = undo, Icon = IconArt.Lock };
            Children.Add(PinPanel);
            Children.Add(SideMenu.Line("GPU readings", GpuSourceText, icon: IconArt.Chip));
            var tools = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            void Say(string words) => tools.Inlines.Add(words);
            void Strong(string words) => tools.Inlines.Add(new Bold(new Run(words)));
            Strong("Monitoring tools: ");
            foreach (var (name, url, after) in new[] { ("HWiNFO64", "https://www.hwinfo.com/download/", " (free, sharing stops after 12 hours), "),
                ("AIDA64", "https://www.aida64.com/downloads", " (paid), "), ("MSI Afterburner", "https://www.msi.com/Landing/afterburner", " (free) or "),
                ("GPU-Z", "https://www.techpowerup.com/gpuz/", " (free).") })
            {
                var link = Link(name, url);
                ToolLinks.Add(link);
                tools.Inlines.Add(link);
                Say(after);
            }
            tools.Inlines.Add(new LineBreak());
            tools.Inlines.Add(new LineBreak());
            Strong("No selection needed: ");
            Say("CPU Temp, GPU Hotspot Temp and, without a pin source, Total Power, Total Current and Average Voltage come from the first running tool, in the order above, that shares them. MSI Afterburner gives CPU Temp only: under ");
            Strong("Settings \u2192 Monitoring");
            Say(", tick ");
            Strong("CPU temperature");
            Say(". In HWiNFO64 and AIDA64, turn on shared memory.");
            Children.Add(new SettingLine { Child = tools, Icon = IconArt.Info });
            Children.Add(FpsUndoLine);
        }

        private static Hyperlink Link(string name, string url)
        {
            var link = new Hyperlink(new Run(name)) { Tag = url, ToolTip = url };
            link.Click += (_, __) => { try { Process.Start(new ProcessStartInfo((string)link.Tag) { UseShellExecute = true }); } catch { } };
            return link;
        }

        public void Attach(OverlayViewModel overlay)
        {
            _overlay = overlay;
            PinPanel.Attach(overlay);
            ShowSources();
            ShowFps();
            overlay.PropertyChanged += OnOverlayChanged;
        }

        /// <summary>Settings closed.</summary>
        public void Stop() { if (_overlay != null) _overlay.PropertyChanged -= OnOverlayChanged; }

        public Action? UndoFpsSetup { get; set; }

        public PinSourcePanel PinPanel { get; } = new PinSourcePanel();

        /// <summary>Where to download each monitoring tool, in the order they are tried; the address is in the tag.</summary>
        public List<Hyperlink> ToolLinks { get; } = new();

        /// <summary>The driver the GPU readings come from, or Windows.</summary>
        public TextBlock GpuSourceText { get; } = new TextBlock { VerticalAlignment = VerticalAlignment.Center };

        /// <summary>The way back out of the FPS setup.</summary>
        public Border FpsUndoLine { get; }
        public TextBlock FpsUndoText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap };
        public TextBlock FpsUndoNote { get; } = SideMenu.Small();

        /// <summary>Who else may use the permission, behind an (i).</summary>
        public InfoTip FpsUndoInfo { get; } = new InfoTip();
        public Button FpsUndoButton { get; }

        private void OnOverlayChanged(object? sender, PropertyChangedEventArgs e)
        {
            PinPanel.OnOverlayChanged(e);
            if (e.PropertyName is nameof(OverlayViewModel.FpsStatus) or nameof(OverlayViewModel.FpsSetupRequested) or nameof(OverlayViewModel.FpsChange)) ShowFps();
            if (e.PropertyName is nameof(OverlayViewModel.GpuSource)) ShowSources();
        }

        private void ShowSources()
        {
            GpuSourceText.Text = _overlay.GpuSource;
        }

        private void ShowFps()
        {
            var status = _overlay!.FpsStatus;
            bool failed = _overlay.FpsChange == FpsChange.Failed;
            bool allowed = _overlay.FpsSetupRequested || _overlay.FpsInGroup;
            var (text, note, button) = status != SetupStatus.Ready ? ("", "", "")
                : _overlay.FpsChange == FpsChange.Undone ? ("FPS permission removed", "FPS reading stops working after you sign out of Windows", "")
                : !allowed ? ("", "", "")
                : failed ? ("FPS permission is on", "That didn't go through. Try again and choose Yes. Already undone? Sign out of Windows and back in.", "Try again")
                : ("FPS permission is on", "", "Undo FPS setup");
            FpsUndoLine.Visibility = text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            FpsUndoText.Text = text;
            FpsUndoNote.Text = note;
            FpsUndoNote.Visibility = note.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            bool explain = button.Length > 0 && !failed;
            FpsUndoInfo.Of = explain ? FpsUndoText : null;
            FpsUndoInfo.Visibility = explain ? Visibility.Visible : Visibility.Collapsed;
            FpsUndoText.ToolTip = explain ? $"Your account is in {FpsSetup.GroupName()}. Other FPS tools may use this too." : null;
            FpsUndoNote.Ink(failed && status == SetupStatus.Ready ? "Danger" : "Secondary");
            FpsUndoButton.Content = button;
            FpsUndoButton.Visibility = button.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
