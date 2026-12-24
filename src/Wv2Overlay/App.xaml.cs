using System;
using System.Windows;
using Wv2Overlay.Device;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;

namespace Wv2Overlay
{
    public partial class App : Application
    {
        private IDisposable? _instanceLock;
        private SerialSensorTransport? _transport;
        private DevicePoller? _poller;
        private GpuSensorPoller? _gpuPoller;
        private FpsMonitor? _fps;
        private System.Windows.Threading.DispatcherTimer? _fpsTimer;
        private OverlayController? _controller;

        /// <summary>
        /// Draws every window on the processor. On the graphics card a see-through overlay with moving graphs cost about a tenth of the GPU
        /// and some 45 MB of driver memory, for the same processor load.
        /// </summary>
        public static void UseProcessorRendering() =>
            System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            UseProcessorRendering();   // before the first window exists

            // A crash must not leave a ghost tray icon behind.
            DispatcherUnhandledException += (_, __) => { _controller?.Dispose(); _fps?.Dispose(); };   // an ETW session would otherwise outlive the app
            AppDomain.CurrentDomain.UnhandledException += (_, __) => { _controller?.Dispose(); _fps?.Dispose(); };

            if (!SingleInstance.TryAcquire(SingleInstance.DefaultName, out _instanceLock))
            {
                Shutdown(); // already running: stay quiet
                return;
            }

            var store = new SettingsStore(SettingsStore.DefaultPath);
            var settings = store.Load(new[]
            {
                new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                         SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight)
            });

            var vm = new OverlayViewModel(settings.Library(), settings.ActiveCustom, settings.BoxStyles, settings.GpuRamGB)
            {
                GpuName = GpuCards.Current?.Name ?? GpuNameProvider.Detect(),
                GpuSource = GpuSources.FirstLabel(GpuCards.Current),
                CpuName = CpuNameProvider.Detect(),
                RamKind = SystemMemory.Modules.Kind,
                PcName = DeviceNames.PcName(),
                ShowPcName = settings.ShowGpuName,   // the saved setting keeps its old name
                OverlayName = settings.OverlayName,   // after PcName, which it is compared with
                Decimals = settings.Decimals,
                Layout = settings.Layout,
                Alerts = settings.Alerts ?? new AlertSettings(),
            };

            // A saved height that is far taller than the saved layout needs means the layout was lost
            // (e.g. the file was rewritten by an older build): fall back to that layout's own height.
            bool custom = settings.Layout == OverlayLayout.Custom;
            double height = Ui.MainWindow.SensibleHeight(settings.Height, settings.Width,
                custom ? vm.Custom.DesignWidth : Ui.MainWindow.DesignWidth,
                custom ? vm.Custom.DesignHeight : Ui.MainWindow.DesignHeightFor(settings.Layout));

            var window = new MainWindow(vm)
            {
                Left = settings.Left, Top = settings.Top, Width = settings.Width, Height = height,
            };
            window.Show();
            window.EnforceOnScreen();
            _fps = new FpsMonitor();
            _controller = new OverlayController(window, vm, store, settings, _fps);

            _transport = new SerialSensorTransport();
            _poller = new DevicePoller(_transport, TimeSpan.FromMilliseconds(500));
            _poller.Updated += (state, frame) => Dispatcher.BeginInvoke(new Action(() => vm.Apply(state, frame)));
            _poller.Start();

            var hotSpot = SelectableHotSpotSource.CreateDefault(settings.HotSpot);
            _controller.HotSpotChanged += value => hotSpot.Selected = value;
            var sources = new System.Collections.Generic.List<IGpuSensorSource>(GpuSources.For(GpuCards.Current, System.IO.Path.GetDirectoryName(SettingsStore.DefaultPath)!))
            {
                new CpuSensorSource(), new SystemMemorySource(), hotSpot,
            };
            _gpuPoller = new GpuSensorPoller(sources, TimeSpan.FromSeconds(1));
            _gpuPoller.Updated += reading => Dispatcher.BeginInvoke(new Action(() => vm.ApplyGpu(reading)));
            _gpuPoller.Start();

            // Frame statistics refresh four times a second (the other readings once a second) so the FPS graphs do not move in visible steps.
            _fpsTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _fpsTimer.Tick += (_, __) => { if (vm.WantsFps) vm.ApplyFps(_fps.Read()); };
            _fpsTimer.Start();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _poller?.Dispose();
            _gpuPoller?.Dispose();
            _fpsTimer?.Stop();
            _fps?.Dispose();
            _transport?.Dispose();
            _controller?.Dispose();
            _instanceLock?.Dispose();
            base.OnExit(e);
        }
    }
}
