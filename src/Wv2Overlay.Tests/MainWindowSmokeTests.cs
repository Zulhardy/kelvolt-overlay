using System;
using System.Threading;
using System.Windows.Threading;
using Wv2Overlay.Device;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    /// <summary>Loads the real window XAML for every layout so template/binding mistakes fail here, not at runtime.</summary>
    public class MainWindowSmokeTests
    {
        private static void RunSta(Action body)
        {
            Exception? error = null;
            var t = new Thread(() => { try { body(); } catch (Exception ex) { error = ex; } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            Assert.True(t.Join(TimeSpan.FromSeconds(30)), "smoke test timed out");
            if (error != null) throw new Xunit.Sdk.XunitException("Window smoke test failed: " + error);
        }

        [Fact]
        public void Window_shows_every_layout_with_data()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel();
                var window = new MainWindow(vm) { Left = 0, Top = 0, Width = 520, Height = 150 };
                window.Show();
                foreach (var id in new[] { "onboardIn", "gpuHotSpot", "external1", "totalsLine", "faultLine" }) vm.Custom.SetEnabled(id, true);
                var frame = new SensorFrame(new[] { 1.0, 1.1, 1.0, 1.0, 1.1, 1.0 }, new[] { 12.0, 12.0, 11.7, 12.0, 12.0, 12.0 },
                    6.2, 12.03, 74.8, new[] { 39.0, 46.0, 33.0, 33.0 });
                foreach (var layout in (OverlayLayout[])Enum.GetValues(typeof(OverlayLayout)))
                {
                    vm.Layout = layout;
                    vm.Apply(LinkState.Connected, frame);
                    window.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
                    window.UpdateLayout();
                }
                window.Close();
            });
        }
    
        [Fact]
        public void Custom_clock_boxes_draw_as_shift_lights()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel { Layout = OverlayLayout.Custom };
                var window = new MainWindow(vm) { Left = 0, Top = 0, Width = 520, Height = 300 };
                window.Show();
                vm.Custom.SetEnabled("gpuCoreClock", true);
                vm.Custom.SetEnabled("gpuMemoryClock", true);
                vm.ApplyGpu(new Wv2Overlay.Hardware.GpuSensorReading(60, double.NaN, 70, 2850, 1750));
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
                window.UpdateLayout();
                var arcs = Descendants<ShiftLightArc>(window);
                Assert.Equal(new[] { 2850.0, 1750.0 }, arcs.ConvertAll(a => a.Value));
                Assert.All(arcs, a => Assert.True(a.ActualWidth > 0 && a.IsVisible));

                vm.Custom.ToggleStyle("gpuCoreClock");
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
                window.UpdateLayout();
                var meter = Assert.Single(Descendants<VuMeter>(window));
                Assert.Equal(2850.0, meter.Value);
                Assert.True(meter.ActualWidth > 0 && meter.IsVisible);
                Assert.Equal(1750.0, Assert.Single(Descendants<ShiftLightArc>(window)).Value);
                window.Close();
            });
        }

        private static System.Collections.Generic.List<T> Descendants<T>(System.Windows.DependencyObject root) where T : System.Windows.DependencyObject
        {
            var found = new System.Collections.Generic.List<T>();
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match) found.Add(match);
                found.AddRange(Descendants<T>(child));
            }
            return found;
        }

        [Fact]
        public void Every_box_design_draws_at_every_size()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel { Layout = OverlayLayout.Custom };
                var window = new MainWindow(vm) { Left = 0, Top = 0, Width = 700, Height = 700 };
                window.Show();
                var ids = new[] { "pins", "totalPower", "avgVoltage", "gpuCore", "gpuHotSpot", "gpuCoreClock", "external1" };
                foreach (var id in ids) vm.Custom.SetEnabled(id, true);
                foreach (var span in new[] { 3, 6, 12 })
                    foreach (var alt in new[] { false, true })
                    {
                        foreach (var item in vm.Custom.Tiles) { vm.Custom.SetSpan(item.Id, span); item.IsAlt = alt; }
                        vm.ApplyGpu(new Wv2Overlay.Hardware.GpuSensorReading(60, 70, 66, 2500, 1750));
                        vm.Apply(LinkState.Connected, new SensorFrame(new[] { 1.0, 1, 1, 1, 9.7, 1 }, new[] { 12.0, 12, 12, 12, 11.8, 12 }, 14.7, 11.9, 170, new[] { 39.0, 46, 33, 32 }));
                        window.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
                        window.UpdateLayout();
                        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(700, 700, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                        bitmap.Render((System.Windows.Media.Visual)window.Content);
                        int expected = 0;
                        foreach (var item in vm.Custom.Tiles) if (BoxDesigns.UsesBoxArt(item.Design)) expected++;
                        Assert.Equal(expected, Descendants<BoxArt>(window).FindAll(b => b.IsVisible && b.ActualWidth > 0).Count);
                    }
                vm.IsEditing = true;
                window.UpdateLayout();
                window.Close();
            });
        }

        [Fact]
        public void Editor_window_and_edit_mode_load()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel { Layout = OverlayLayout.Custom };
                var window = new MainWindow(vm) { Left = 0, Top = 0, Width = 520, Height = 300 };
                window.Show();
                vm.IsEditing = true;
                var editor = new LayoutEditorWindow(vm.Custom) { AskSave = _ => false };
                editor.Show();
                vm.Custom.SetEnabled("onboardIn", true);   // editor checkboxes must follow VM changes
                vm.Custom.Reset();
                vm.Custom.New(); vm.Custom.Rename("Game"); vm.Custom.Duplicate(); vm.Custom.SwitchTo(0); vm.Custom.DeleteActive();   // editor combo must follow
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.Loaded);
                editor.UpdateLayout(); window.UpdateLayout();
                editor.Close();
                window.Close();
            });
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Closing_the_editor_with_unsaved_changes_asks_and_obeys_the_answer(bool save)
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel();
                var asked = new System.Collections.Generic.List<string>();
                var editor = new LayoutEditorWindow(vm.Custom) { AskSave = q => { asked.Add(q); return save; } };
                editor.Show();
                vm.Custom.SetEnabled("onboardIn", true);
                editor.Close();
                Assert.Equal(new[] { "Do you want to save your layout?" }, asked);
                Assert.Equal(save, vm.Custom.IsEnabled("onboardIn"));
            });
        }

        [Fact]
        public void Closing_the_editor_with_nothing_changed_does_not_ask()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel();
                var editor = new LayoutEditorWindow(vm.Custom) { AskSave = _ => throw new InvalidOperationException("asked") };
                editor.Show();
                editor.Close();
            });
        }

        [Fact]
        public void Switching_layout_with_unsaved_changes_asks_first()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel();
                vm.Custom.New(); vm.Custom.SwitchTo(0);
                var asked = new System.Collections.Generic.List<string>();
                var editor = new LayoutEditorWindow(vm.Custom) { AskSave = q => { asked.Add(q); return false; } };
                editor.Show();
                vm.Custom.SetEnabled("onboardIn", true);
                editor.SwitchLayout(1);
                Assert.Equal(new[] { "Save your changes to \"Custom 1\" first?" }, asked);
                Assert.Equal(1, vm.Custom.ActiveIndex);
                editor.SwitchLayout(0);
                Assert.False(vm.Custom.IsEnabled("onboardIn"));
                editor.Close();
            });
        }

        [Fact]
        public void Hotkeys_window_loads_and_reports_apply_results()
        {
            RunSta(() =>
            {
                string? seen = null;
                var w = new HotkeysWindow("Ctrl+Alt+O", "", (v, l) => { seen = v + "|" + l; return (true, false); });
                w.Show();
                w.UpdateLayout();
                w.Close();
                Assert.Null(seen);   // nothing is applied until Apply is pressed
            });
        }

        [Fact]
        public void About_window_shows_version_and_author_and_reports_the_update_result()
        {
            RunSta(() =>
            {
                var w = new AboutWindow(v => System.Threading.Tasks.Task.FromResult(new Wv2Overlay.Updates.UpdateStatus(Wv2Overlay.Updates.UpdateState.Available, "Version 9.9.9 is available.", "https://github.com/Zulhardy/wvp2-overlay/releases")));
                w.Show(); w.UpdateLayout();
                Assert.Contains(AboutInfo.Version, ((System.Windows.Controls.TextBlock)w.FindName("VersionText")).Text);
                Assert.Equal("Zulhardy", ((System.Windows.Controls.TextBlock)w.FindName("AuthorText")).Text);
                Assert.Equal(System.Windows.Visibility.Collapsed, ((System.Windows.UIElement)w.FindName("DownloadLine")).Visibility);
                w.RunCheckAsync().GetAwaiter().GetResult();
                Assert.Contains("9.9.9", ((System.Windows.Controls.TextBlock)w.FindName("StatusText")).Text);
                Assert.Equal(System.Windows.Visibility.Visible, ((System.Windows.UIElement)w.FindName("DownloadLine")).Visibility);
                Assert.True(((System.Windows.Controls.Button)w.FindName("CheckButton")).IsEnabled);
                w.Close();
            });
        }

        [Fact]
        public void Editor_has_a_hot_spot_source_dropdown_that_stays_in_step()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel { HotSpotProvider = Wv2Overlay.Settings.HotSpotProvider.HwInfo };
                var picked = new System.Collections.Generic.List<Wv2Overlay.Settings.HotSpotProvider>();
                var editor = new LayoutEditorWindow(vm.Custom, vm, p => { picked.Add(p); vm.HotSpotProvider = p; });
                editor.Show(); editor.UpdateLayout();
                var box = editor.HotSpotBox!;
                Assert.Equal(3, box.Items.Count);
                Assert.Equal((int)Wv2Overlay.Settings.HotSpotProvider.HwInfo, box.SelectedIndex);
                Assert.Empty(picked);                                                   // showing the current value is not a choice
                box.SelectedIndex = (int)Wv2Overlay.Settings.HotSpotProvider.Aida64;    // the user picks
                Assert.Equal(new[] { Wv2Overlay.Settings.HotSpotProvider.Aida64 }, picked);
                vm.HotSpotProvider = Wv2Overlay.Settings.HotSpotProvider.GpuZ;          // changed from the right-click menu
                Assert.Equal(0, box.SelectedIndex);
                Assert.Single(picked);
                editor.Close();
                vm.HotSpotProvider = Wv2Overlay.Settings.HotSpotProvider.HwInfo;        // closed editor no longer follows
                Assert.Equal(0, box.SelectedIndex);
            });
        }

        [Fact]
        public void About_close_button_closes_the_window_when_it_is_not_a_dialog()
        {
            RunSta(() =>
            {
                var w = new AboutWindow();
                bool closed = false; w.Closed += (_, __) => closed = true;
                w.Show(); w.UpdateLayout();                       // shown the same way the menu shows it
                var close = (System.Windows.Controls.Button)w.FindName("CloseButton");
                ((System.Windows.Automation.Provider.IInvokeProvider)new System.Windows.Automation.Peers.ButtonAutomationPeer(close)).Invoke();
                w.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                Assert.True(closed);
            });
        }

        private static void Click(System.Windows.UIElement element)
        {
            element.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
            { RoutedEvent = System.Windows.UIElement.MouseLeftButtonDownEvent });
            element.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
            { RoutedEvent = System.Windows.UIElement.MouseLeftButtonUpEvent });
        }

        [Fact]
        public void Header_icons_raise_their_requests_and_report_screen_hotspots()
        {
            RunSta(() =>
            {
                var vm = new OverlayViewModel();
                var window = new MainWindow(vm) { Left = 0, Top = 0, Width = 520, Height = 150 };
                int lockClicks = 0, hideClicks = 0;
                window.LockToggleRequested += () => lockClicks++;
                window.HideRequested += () => hideClicks++;
                window.Show();
                window.UpdateLayout();
                Click((System.Windows.UIElement)window.FindName("LockIcon"));
                Click((System.Windows.UIElement)window.FindName("HideIcon"));
                Assert.Equal(1, lockClicks);
                Assert.Equal(1, hideClicks);
                var spots = window.HotspotsOnScreen();
                Assert.Equal(2, spots.Count);
                Assert.All(spots, r => Assert.True(r.Width > 4 && r.Height > 4));
                window.Close();
            });
        }

        [Fact]
        public void Eye_window_raises_Clicked()
        {
            RunSta(() =>
            {
                var eye = new HiddenEyeWindow();
                int clicks = 0;
                eye.Clicked += () => clicks++;
                eye.Show();
                Click(eye);
                Assert.Equal(1, clicks);
                eye.Close();
            });
        }
}
}
