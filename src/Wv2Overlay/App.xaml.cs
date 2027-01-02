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
        private OverlaySettings? _imported;      // replaces the settings once nothing can save over them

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

            // A crash is noted, and must not leave a ghost tray icon behind.
            var crashes = new CrashLog(CrashLog.Beside(SettingsStore.DefaultPath));
            DispatcherUnhandledException += (_, crash) => { Note(crashes, crash.Exception); _controller?.Dispose(); _fps?.Dispose(); };   // an ETW session would otherwise outlive the app
            AppDomain.CurrentDomain.UnhandledException += (_, crash) => { Note(crashes, crash.ExceptionObject as Exception); _controller?.Dispose(); _fps?.Dispose(); };

            if (!SingleInstance.TryAcquire(SingleInstance.DefaultName, out _instanceLock))
            {
                Shutdown(); // already running: stay quiet
                return;
            }

            var startup = WindowsStartup.ForThisApp();
            startup?.Repair();      // a moved exe is found again when it is next opened

            var store = new SettingsStore(SettingsStore.DefaultPath);
            var settings = store.Load();

            var vm = new OverlayViewModel(settings.Library(), settings.ActiveCustom, settings.BoxStyles, settings.GpuRamGB, settings.GroupColours)
            {
                GpuName = GpuCards.Current?.Name ?? GpuNameProvider.Detect(),
                Card = GpuCards.Current,
                GpuSource = GpuSources.FirstLabel(GpuCards.Current),
                CpuName = CpuNameProvider.Detect(),
                RamKind = SystemMemory.Modules.Kind,
                FpsInGroup = FpsSetup.InGroup(),
                PcName = DeviceNames.PcName(),
                ShowPcName = settings.ShowGpuName,   // the saved setting keeps its old name
                OverlayName = settings.OverlayName,   // after PcName, which it is compared with
                Decimals = settings.Decimals,
                Alerts = settings.Alerts ?? new AlertSettings(),
            };

            _fps = new FpsMonitor();
            var window = OverlayController.CreateWindow(vm, _fps, settings);
            window.Show();
            window.EnforceOnScreen();
            _controller = new OverlayController(window, vm, store, settings, _fps, new WindowsColours());
            _controller.Startup = startup;      // before a first run opens the window
            _controller.Installed = () => Games.InstalledGames.Find(new Games.StoreRecords());
            _controller.Programs = new Games.WindowsPrograms();      // before the overlay is first shown, so a game already running counts
            _controller.ImportChosen += imported => _imported = imported;
            if (settings.FirstRunPending) _controller.BeginFirstRun();      // before anything of the overlay is drawn
            _controller.TellTakenHotkeys();      // after the welcome, on a first start

            _controller.WatchForUpdate(TimeSpan.FromSeconds(5), Updates.UpdateChecker.CheckAsync, AboutView.Open);

            _transport = new SerialSensorTransport();
            _poller = new DevicePoller(_transport, TimeSpan.FromMilliseconds(500));
            _poller.Updated += (state, frame) => Dispatcher.BeginInvoke(new Action(() => vm.Apply(state, frame)));
            _poller.Start();

            var sources = new System.Collections.Generic.List<IGpuSensorSource>(GpuSources.For(GpuCards.Current, System.IO.Path.GetDirectoryName(SettingsStore.DefaultPath)!))
            {
                new CpuSensorSource(), new SystemMemorySource(),
                GpuToolsSource.CreateDefault(), CpuTempSource.CreateDefault(),
            };
            _gpuPoller = new GpuSensorPoller(sources, TimeSpan.FromSeconds(1));
            _gpuPoller.Updated += reading => Dispatcher.BeginInvoke(new Action(() => vm.ApplyGpu(reading)));
            _gpuPoller.Start();

            // Frame statistics refresh four times a second (the other readings once a second) so the FPS graphs do not move in visible steps.
            _fpsTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _fpsTimer.Tick += (_, __) => { if (vm.WantsFps) vm.ApplyFps(_fps.Read()); };
            _fpsTimer.Start();
        }

        private static void Note(CrashLog crashes, Exception? crash)
        {
            if (crash == null) return;
            string? card = null;
            try { card = GpuCards.Current?.Name ?? GpuNameProvider.Detect(); }
            catch (Exception) { }      // the crash may have come from there
            crashes.Record(crash, DateTime.Now, card);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _poller?.Dispose();
            _gpuPoller?.Dispose();
            _fpsTimer?.Stop();
            _fps?.Dispose();
            _transport?.Dispose();
            _controller?.Dispose();
            bool restart = _imported != null && Import(_imported);
            _instanceLock?.Dispose();      // before the new one looks for it
            if (restart) StartAgain();
            base.OnExit(e);
        }

        private static void StartAgain()
        {
            if (Environment.ProcessPath is not { } app) return;
            var start = new System.Diagnostics.ProcessStartInfo(app);
            if (System.IO.Path.GetFileNameWithoutExtension(app).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(Environment.GetCommandLineArgs()[0]);      // from the source: dotnet needs to be told what to run
            System.Diagnostics.Process.Start(start);
        }

        private static bool Import(OverlaySettings imported)
        {
            try { SettingsTransfer.Apply(imported, SettingsStore.DefaultPath); }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("The settings could not be imported: " + ex.Message, "KelVolt");
            }
            return true;      // with the old ones, if that failed
        }
    }
}
