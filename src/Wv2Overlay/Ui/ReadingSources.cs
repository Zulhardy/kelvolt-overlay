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
    /// <summary>Where the readings come from, in Settings: the pin source, the driver of the graphics card, the GPU tool, and the way back out of the FPS setup.</summary>
    public sealed class ReadingSources : StackPanel
    {
        private OverlayViewModel? _overlay;
        private bool _syncing;

        public ReadingSources()
        {
            HotSpotBox = new ComboBox
            {
                Width = 130, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, ItemsSource = new[] { "GPU-Z", "HWiNFO64", "AIDA64" },
                ToolTip = "For power readings when there is no pin source. GPU-Z: keep it running. HWiNFO64: switch on Shared Memory Support. AIDA64: switch on shared memory.",
            };
            AutomationProperties.SetName(HotSpotBox, "GPU tool");
            HotSpotBox.SelectionChanged += (_, __) => { if (!_syncing && HotSpotBox.SelectedIndex >= 0) ChooseHotSpot?.Invoke((HotSpotProvider)HotSpotBox.SelectedIndex); };
            FpsUndoButton = new Button { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            FpsUndoButton.Click += (_, __) => UndoFpsSetup?.Invoke();
            var undo = new DockPanel();
            DockPanel.SetDock(FpsUndoButton, Dock.Right);
            undo.Children.Add(FpsUndoButton);
            undo.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new StackPanel { Orientation = Orientation.Horizontal, Children = { FpsUndoText, FpsUndoInfo } }, FpsUndoNote } });
            FpsUndoLine = new SettingLine { Child = undo, Icon = IconArt.Lock };
            Children.Add(PinPanel);
            Children.Add(SideMenu.Line("GPU readings", GpuSourceText, icon: IconArt.Chip));
            Children.Add(SideMenu.Line("GPU tool", HotSpotBox, icon: IconArt.Chip, info: HotSpotBox));
            var get = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            get.Inlines.Add("No program yet? Download one: ");
            foreach (var (name, url, cost) in new[] { ("GPU-Z", "https://www.techpowerup.com/gpuz/", " (free), "), ("HWiNFO64", "https://www.hwinfo.com/download/", " (free, sharing stops after 12 hours) or "),
                ("AIDA64", "https://www.aida64.com/downloads", " (paid).") })
            {
                var link = Link(name, url);
                ToolLinks.Add(link);
                get.Inlines.Add(link);
                get.Inlines.Add(cost);
            }
            Children.Add(new SettingLine { Child = get, Icon = IconArt.Info });
            var cpu = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
            cpu.Inlines.Add("CPU Temp and GPU Hotspot Temp need no choice: they come from the first of HWiNFO64, AIDA64, MSI Afterburner (CPU Temp only; tick CPU temperature under its Monitoring settings) and GPU-Z that is running and sharing them. Download ");
            AfterburnerLink = Link("MSI Afterburner", "https://www.msi.com/Landing/afterburner");
            cpu.Inlines.Add(AfterburnerLink);
            cpu.Inlines.Add(" (free).");
            Children.Add(new SettingLine { Child = cpu, Icon = IconArt.Info });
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

        public Action<HotSpotProvider>? ChooseHotSpot { get; set; }
        public Action? UndoFpsSetup { get; set; }

        public PinSourcePanel PinPanel { get; } = new PinSourcePanel();
        public ComboBox HotSpotBox { get; }

        /// <summary>Where to download each GPU tool; the address is in the tag.</summary>
        public List<Hyperlink> ToolLinks { get; } = new();

        /// <summary>Where to download Afterburner, which CPU Temp comes from; the address is in the tag.</summary>
        public Hyperlink AfterburnerLink { get; }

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
            if (e.PropertyName is nameof(OverlayViewModel.HotSpotProvider) or nameof(OverlayViewModel.GpuSource)) ShowSources();
        }

        private void ShowSources()
        {
            _syncing = true;
            HotSpotBox.SelectedIndex = (int)_overlay!.HotSpotProvider;
            _syncing = false;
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
