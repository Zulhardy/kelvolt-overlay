using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;
using Wv2Overlay.Device;
using Wv2Overlay.Display;
using Wv2Overlay.Hardware;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Ui
{
    /// <summary>What gives the pins and their totals right now. With None, the totals come from a monitoring tool.</summary>
    public enum PinsFrom { None, WireView, Card }

    public sealed partial class OverlayViewModel : ObservableBase
    {
        private const string Dash = "—", NoSource = "No pin source";
        private string? _gpuName, _cpuName, _pcName;
        private bool _showPcName = true;
        private string _statusText = NoSource;
        private bool _statusOk;
        private int _decimals = 1;
        private LinkState _state = LinkState.Disconnected;
        private SensorFrame? _frame;
        private GpuSensorReading _gpu = GpuSensorReading.Unavailable;
        private const double MaxGpuTempC = 110;
        private bool _isEditing;

        // Gauge ranges for the non-pin tiles: 600 W cable rating, 600 W / 12 V = 50 A, 14 V, 100 °C.
        private const double MaxCurrentA = 50, MaxPowerW = 600, MaxVoltageV = 14, MaxTempC = 100;
        private static readonly string[] FaultLabels =
            { "Sensor temp", "Current", "Wire current", "Power", "Imbalance" };

        public OverlayViewModel(CustomLayoutSettings? custom = null)
            : this(custom == null ? null : new[] { new NamedCustomLayout("Custom 1", custom) }, 0) { }

        public OverlayViewModel(System.Collections.Generic.IReadOnlyList<NamedCustomLayout>? customLayouts, int activeCustom,
            IReadOnlyDictionary<string, BoxStyle>? styles = null, double gpuRamGB = 0, IReadOnlyDictionary<string, string>? groupColours = null)
        {
            if (groupColours != null)
                foreach (var (group, colour) in groupColours) Keep(group, colour);
            GpuRamGB = gpuRamGB;
            if (styles != null)
                foreach (var (id, style) in styles)
                    if (ComponentCatalog.Find(id) != null && BoxStyles.Clean(id, BoxStyles.Upgrade(id, style), GpuRamGB) is var clean && clean != DefaultStyle(id)) _styleOverrides[id] = clean;
            var tiles = new TileViewModel[SensorParser.PinCount];
            for (int i = 0; i < tiles.Length; i++) tiles[i] = new TileViewModel($"Pin {i + 1}");
            Tiles = tiles;

            Metrics = new[]
            {
                new TileViewModel("Total Current", FaultViewModel.Frozen("#00A8E8")),
                new TileViewModel("Total Power", FaultViewModel.Frozen("#7E4AC8")),
                new TileViewModel("Average Voltage", FaultViewModel.Frozen("#2ECC71")),
            };
            Temps = new[]
            {
                new TileViewModel("Onboard In Temp", FaultViewModel.Frozen("#2196F3")),
                new TileViewModel("Onboard Out Temp", FaultViewModel.Frozen("#43A047")),
                new TileViewModel(ComponentCatalog.DefaultExternal1, FaultViewModel.Frozen("#FB8C00")),
                new TileViewModel(ComponentCatalog.DefaultExternal2, FaultViewModel.Frozen("#E5483B")),
            };
            GpuTemps = new[]
            {
                new TileViewModel("GPU Temp", FaultViewModel.Frozen("#26A69A")),
                new TileViewModel("GPU Hotspot Temp", FaultViewModel.Frozen("#EF6C00")) { SubText = "" },
                new TileViewModel("GPU Memory Temp", FaultViewModel.Frozen("#AB47BC")),
            };
            var (memoryTop, _, memoryRed) = BoxStyles.MemoryClockRange(GpuCards.Current?.Brand ?? GpuBrand.Nvidia);
            Clocks = new[]
            {
                new ClockTileViewModel("GPU Clock", FaultViewModel.Frozen("#26A69A"), 3500, 3100),
                new ClockTileViewModel("GPU Memory Clock", FaultViewModel.Frozen("#AB47BC"), memoryTop, memoryRed),
            };
            Performance = new[]
            {
                new TileViewModel("GPU Load", FaultViewModel.Frozen("#29B6F6")),
                new TileViewModel("GPU Memory Used", FaultViewModel.Frozen("#4FC3F7")),
                new TileViewModel("CPU Load", FaultViewModel.Frozen("#66BB6A")),
            };
            GpuPower = new TileViewModel("GPU Power", FaultViewModel.Frozen("#FF8A65"));
            WireViewFan = new TileViewModel("WireView Fan", FaultViewModel.Frozen("#FFB74D"));
            GpuFan = new TileViewModel("GPU Fan", FaultViewModel.Frozen("#4DD0E1"));
            CpuTemp = new TileViewModel("CPU Temp", FaultViewModel.Frozen("#FF7B72")) ;
            CpuClock = new ClockTileViewModel("CPU Clock", FaultViewModel.Frozen("#66BB6A"), 6000, 5500);
            RamUsed = new TileViewModel("RAM Usage", FaultViewModel.Frozen("#5C9DED"));
            RamClock = new ClockTileViewModel("RAM Clock", FaultViewModel.Frozen("#5C9DED"), 10000, 9000) { Unit = "MT/s" };
            Fps = new[]
            {
                new TileViewModel("FPS", FaultViewModel.Frozen("#2ECC71")),
                new TileViewModel("Frame Time", FaultViewModel.Frozen("#FFA000")),
                new TileViewModel("1% Low FPS", FaultViewModel.Frozen("#2ECC71")),
                new TileViewModel("0.1% Low FPS", FaultViewModel.Frozen("#2ECC71")),
            };
            PinMax = new TileViewModel("Max Pin Current", FaultViewModel.Frozen("#FFA726"));
            PinImbalance = new TileViewModel("Pin Imbalance", FaultViewModel.Frozen("#EC407A"));
            Trend(Performance[0], "%", 0, 100, "#5BC8FA");
            Trend(Performance[1], "GB", 0, 16, "#7FD4FB");
            Trend(Performance[2], "%", 0, 100, "#8BD48F");
            Trend(GpuPower, "W", 0, MaxPowerW, "#FFAB91");
            Trend(GpuFan, "RPM", 0, MaxFanRpm, "#80DEEA");
            Trend(WireViewFan, "%", 0, 100, "#FFCC80");
            _fanPercent = WireViewFan.Trend!;
            Trend(CpuClock, "MHz", 0, 6000, "#8BD48F");
            Trend(CpuTemp, "\u00B0C", 20, 100, "#FF9C95");
            Trend(RamUsed, "GB", 0, 32, "#8DBBF5");
            Trend(RamClock, "MT/s", 0, 10000, "#8DBBF5");
            Trend(Fps[0], "FPS", 0, 240, "#2ECC71");
            Trend(Fps[1], "ms", 0, 50, "#FFB74D");
            Trend(Fps[2], "FPS", 0, 240, "#8BE8B0");
            Trend(Fps[3], "FPS", 0, 240, "#B8F2CF");
            foreach (var f in Fps) f.Trend!.AutoScale = true;   // 20-40 FPS on a 0-240 axis is a flat line
            Fps[1].Trend!.ZeroFloor = true;
            Fps[1].Trend!.SpikeFloor = 50;
            Fps[0].Trend!.Secondary = Fps[2].Trend;
            FrameAverage = new ReadingTrend("ms", 0, 50, "#FFE0B2");
            Fps[1].Trend!.Secondary = FrameAverage;
            Trend(PinMax, "A", 0, 12, "#FFC266");
            Trend(PinImbalance, "A", 0, 3, "#F2709C");
            Trend(Metrics[0], "A", 0, MaxCurrentA, "#35C8F5");
            Trend(Metrics[1], "W", 0, MaxPowerW, "#B58CFF");
            Trend(Metrics[2], "V", 11.6, 12.2, "#2ECC71", 11.4, 12.6);
            Trend(Temps[0], "\u00B0C", 20, 80, "#5AB6FF");
            Trend(Temps[1], "\u00B0C", 20, 80, "#6FD675");
            Trend(Temps[2], "\u00B0C", 20, 80, "#FFB02E");
            Trend(Temps[3], "\u00B0C", 20, 80, "#FF6E66");
            Trend(GpuTemps[0], "\u00B0C", 20, 100, "#3FE0C5");
            Trend(GpuTemps[1], "\u00B0C", 20, 110, "#FF7A3D");
            Trend(GpuTemps[2], "\u00B0C", 20, 100, "#D97BEA");
            Trend(Clocks[0], "MHz", 0, 3500, "#3FE0C5");
            Trend(Clocks[1], "MHz", 0, memoryTop, "#D97BEA");
            // Readings that sit in a narrow band of a wide fixed scale draw as a flat line; these fit their scale to the last minute too.
            // MinSpan keeps small wobbles from looking like swings. Percentages, voltage, VRAM and the pin readings keep fixed scales: their limits matter.
            FitToData(Clocks[0], 200); FitToData(Clocks[1], 200); FitToData(CpuClock, 400); FitToData(RamClock, 400);
            foreach (var t in GpuTemps) FitToData(t, 15);
            FitToData(CpuTemp, 15);
            foreach (var t in Temps) FitToData(t, 10);
            FitToData(Metrics[0], 5, zeroFloor: true);       // total current, A
            FitToData(Metrics[1], 50, zeroFloor: true);      // total power, W
            FitToData(GpuPower, 50, zeroFloor: true);
            FitToData(GpuFan, 300, zeroFloor: true);
            var faults = new FaultViewModel[FaultLabels.Length];
            for (int i = 0; i < faults.Length; i++) faults[i] = new FaultViewModel(FaultLabels[i]);
            Faults = faults;
            Checks = new TileViewModel("WireView checks");
            Trend(Checks, "", 0, FaultLabels.Length, "#2ECC71");
            Custom = new CustomLayoutViewModel(customLayouts, activeCustom, ResolveTile) { WithoutWireView = true };
            Custom.BarSize = () => BarLayout.WholeSize(BarModel.Build(this), Custom.StripRows(0));
            Custom.FullBarSize = () => BarLayout.WholeSize(BarModel.BuildFull(this), Custom.StripRows(0, all: true));
            Custom.StripSize = piece => Custom.FormatOf(piece).ShowAs == ShowAs.Bar ? BarLayout.WindowSize(BarModel.Build(this, piece), Custom.StripStands(piece), Custom.StripRows(piece)) : TextLineLayout.PieceSize(TextLineLayout.Plan(this, piece));
            Custom.TextSize = () => TextSizeOf(Custom.Tiles, Custom.StripRows(0));
            Custom.FullTextSize = () => TextSizeOf(Custom.AllTiles(), Custom.StripRows(0, all: true));
            Custom.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(CustomLayoutViewModel.Names)) NamePins(); };
            NamePins();
            Custom.Changed += ApplyBoxOpacity;
            Custom.Changed += () => { Raise(nameof(HeaderName)); Raise(nameof(PcHeaderVisible)); Raise(nameof(ShowCustomTiles)); Raise(nameof(ShowCustomText)); Raise(nameof(ShowCustomBar)); Repaint(); };
            Custom.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(CustomLayoutViewModel.MarkedGroup) or nameof(CustomLayoutViewModel.ChosenReading) or nameof(CustomLayoutViewModel.MarkedPiece)) Repaint(); };
            Custom.Changed += UpdateWantsFps;
            Custom.Tiles.CollectionChanged += (_, _) => UpdateWantsFps();   // switching to another saved layout reloads the boxes without a Changed
            Custom.Changed += UpdateAlerts;
            Custom.Changed += UpdateStatusShown;
            Custom.Tiles.CollectionChanged += (_, _) => UpdateStatusShown();
            Custom.Tiles.CollectionChanged += (_, _) => UpdateAlerts();
            Render();
            Restyle();
        }

        // ---- On-screen alerts: stay hidden until a watched box reaches its Warning number ----

        private readonly AlertMonitor _monitor = new AlertMonitor();
        private AlertSettings _alerts = new AlertSettings();
        private string _alertState = "";

        public AlertSettings Alerts
        {
            get => _alerts;
            set
            {
                var clean = (value ?? new AlertSettings()).Clean();
                _alerts = clean;
                _monitor.Delay = TimeSpan.FromSeconds(clean.DelaySeconds);
                _monitor.Stay = TimeSpan.FromSeconds(clean.StaySeconds);
                (_chimeTiming.WarningEvery, _chimeTiming.CriticalEvery) = (TimeSpan.FromSeconds(clean.WarningRepeat), TimeSpan.FromSeconds(clean.CriticalRepeat));
                if (!clean.On) _monitor.Reset();
                UpdateWantsFps();
                UpdateAlerts();
                Restyle();
                Repaint();
                Raise(nameof(AlertsOn));
                AlertSettingsChanged?.Invoke();
            }
        }

        public bool AlertsOn => _alerts.On;

        private int _hideIn;

        /// <summary>Seconds until the overlay hides again, shown in the header's bell; 0 when it is not counting.</summary>
        public int HideIn
        {
            get => _hideIn;
            set { if (_hideIn == value) return; _hideIn = value; Raise(nameof(HideIn)); Raise(nameof(HidingSoon)); }
        }

        public bool HidingSoon => _hideIn > 0;

        /// <summary>The user changed an alert setting.</summary>
        public event Action? AlertSettingsChanged;

        private (double Scale, System.Windows.Size Room) _alertScreen = (1, new System.Windows.Size(1920, 1040));

        /// <summary>The size of alerts without one of their own, which is the main overlay's, and the screen they appear on.</summary>
        public (double Scale, System.Windows.Size Room) AlertScreen
        {
            get => _alertScreen;
            set { if (_alertScreen == value) return; _alertScreen = value; AlertScreenChanged?.Invoke(); }
        }
        public event Action? AlertScreenChanged;

        /// <summary>A link to a global setting was clicked; Settings goes there.</summary>
        public event Action<GlobalSetting>? SettingWanted;
        public void OpenSetting(GlobalSetting setting) => SettingWanted?.Invoke(setting);

        /// <summary>The name of a reading was clicked in Settings; its own menu opens in place of it.</summary>
        public event Action<string>? ReadingWanted;
        public void OpenReading(string id) => ReadingWanted?.Invoke(id);

        /// <summary>The design pictures of a tile menu are folded out; the next tile's menu opens the same way. Not saved.</summary>
        internal bool DesignsOpen { get; set; }

        /// <summary>More is folded open in a tile menu; kept the same way.</summary>
        internal bool MoreOpen { get; set; }

        /// <summary>Alert mode or what it shows changed.</summary>
        public event Action? AlertStateChanged;

        public bool IsWatched(string id) => _alerts.AlarmOn(id);

        public void SetWatched(string id, bool on)
        {
            Alerts = _alerts.WithAlarm(id, _alerts.AlarmOf(id) with { On = on });
            var style = StyleOf(id);
            if (on && id != "checks" && !style.Warning.On && !style.Critical.On) SetStyle(id, style with { Warning = style.Warning with { On = true } });      // asked for just now
        }

        public void SetExtra(string id, bool on)
        {
            var list = (_alerts.Extra ?? Array.Empty<string>()).Where(i => i != id).ToList();
            if (on) list.Add(id);
            Alerts = _alerts with { Extra = list.ToArray() };
        }

        /// <summary>The boxes of the layout that is showing; only these can raise an alert, so whatever trips is there to be seen.</summary>
        public System.Collections.Generic.IReadOnlyList<string> BoxesOnScreen() => Custom.Tiles.Select(t => t.Id).ToList();

        public int WatchedOnScreen => BoxesOnScreen().Count(IsWatched);

        /// <summary>On-screen alerts are on and something on screen is watched; with nothing watched the overlay stays up.</summary>
        public bool AlertActive => _alerts.On && WatchedOnScreen > 0;

        public bool AlertShowing => AlertActive && _monitor.Showing;

        /// <summary>True while an alert shows only its own boxes, apart from the overlay's layout.</summary>
        public bool AlertBoxesOnly => AlertShowing && !_isEditing && !_keepShown && _alerts.Show != AlertShow.Everything;

        /// <summary>An alert that shows the whole overlay is about a reading in this piece, so it is shown even when the user hid it.</summary>
        public bool AlertIn(int piece) => AlertShowing && _alerts.Show == AlertShow.Everything && _monitor.Ids.Any(id => Custom.PieceOf(id) == piece);

        /// <summary>The boxes of the alert: the ones that tripped, in that order, then the chosen ones. They stay after the alert clears, so they
        /// can fade away as they were.</summary>
        public System.Collections.ObjectModel.ObservableCollection<CustomItemViewModel> AlertBoxes { get; } = new();

        private string _alertBoxesKey = "";

        private void FillAlertBoxes()
        {
            var onScreen = BoxesOnScreen();
            var ids = _monitor.Ids.Where(onScreen.Contains).ToList();
            if (_alerts.Show == AlertShow.TrippedAndChosen) ids.AddRange(onScreen.Where(i => (_alerts.Extra?.Contains(i) ?? false) && !ids.Contains(i)));
            static string Key(CustomItemViewModel b) => $"{b.Id} {b.Span} {b.Variant} {b.Swapped} {b.Opacity} {b.Box.Width:0.#}x{b.Box.Height:0.#} {b.IsText} {b.IsBar} {b.Ink} {b.SizedByBox}";
            // a box that is already up stays the same object, so only the others fade in or out
            var boxes = ids.Select(id => AlertBox(id, _alerts.LookOf(id))).Select(b => AlertBoxes.FirstOrDefault(up => Key(up) == Key(b)) ?? b).ToList();
            string key = string.Join("|", boxes.Select(Key));
            if (key == _alertBoxesKey) return;
            _alertBoxesKey = key;
            AlertBoxes.Clear();
            foreach (var box in boxes) AlertBoxes.Add(box);
        }

        /// <summary>The box of a reading's alert in a look, or as the layout shows it for null. It shows <paramref name="readings"/> instead of this overlay's when given.</summary>
        public CustomItemViewModel AlertBox(string id, AlertLook? look, OverlayViewModel? readings = null)
        {
            var source = readings ?? this;
            var info = ComponentCatalog.Find(id)!;
            var own = Custom.Tiles.FirstOrDefault(t => t.Id == id);
            int span = own?.Shown ?? info.DefaultSpan;
            var size = new System.Windows.Size(span * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.RoomyRow);
            var format = Custom.FormatOf(own?.Piece ?? 0);
            if (own != null && format.IsFree && own.Free is System.Windows.Rect free) size = free.Size;
            else if (own != null && format.ShowAs == ShowAs.Tiles) size.Height = format.Roomy ? ShapeLayout.RoomyRow : ShapeLayout.CompactRow;
            bool text = look == null ? format.ShowAs != ShowAs.Tiles : look.Shape == AlertShape.Text, bar = look?.Shape == AlertShape.Bar;
            int variant = own?.Variant ?? 0;
            if (look is { IsTile: true })
            {
                (span, variant) = (look.Span, look.Variant(id));
                size = new System.Windows.Size(span * ShapeLayout.DesignWidthUnits / SpanLayout.Columns, ShapeLayout.RoomyRow);
            }
            else if (text) size = TextLineLayout.AlertSize(TextReadings.Count(new[] { id }), format.Roomy);
            else if (bar) size = AlertBarArt.SizeOf(source, id);
            return new CustomItemViewModel(id, info.Title, span, source.ResolveTile(id), own?.Opacity, variant, look == null && (own?.Swapped ?? false))
            {
                IsText = text, IsBar = bar, Free = new System.Windows.Rect(size), SizedByBox = look == null && own != null && format.IsFree,
                Ink = bar || (look == null && format.ShowAs == ShowAs.Bar) ? ReadingView.Bar : ReadingView.Text,
            };
        }

        /// <summary>Whether a reading is in an overlay that is not hidden, so its alarm can be seen there. What cannot be seen is not heard either.</summary>
        private bool HasPlace(string id) => !Custom.IsHidden(Custom.PieceOf(id));

        /// <summary>The watched readings with a limit that is on: a level that is off never alerts.</summary>
        private System.Collections.Generic.IEnumerable<AlertReading> WatchedReadings()
        {
            foreach (var id in BoxesOnScreen().Where(IsWatched))
            {
                if (id != "checks" && FirstLimit(id) == null) continue;
                var style = StyleOf(id);
                double value = id == "pins"
                    ? Tiles.Select(t => t.Value).Where(v => !double.IsNaN(v)).DefaultIfEmpty(double.NaN).Max()
                    : ResolveTile(id)?.Trend?.Value ?? double.NaN;
                yield return new AlertReading(id, value, FirstLimit(id) ?? style.Warning.Limit, style.HigherIsWorse, UnitOf(id));
            }
        }

        private void UpdateAlerts()
        {
            if (_alerts.On)
            {
                _monitor.Update(WatchedReadings().ToList(), Now());
                _watchedCritical.Update(WatchedReadings().Where(r => StyleOf(r.Id).Critical.On).Select(r => r with { Limit = StyleOf(r.Id).Critical.Limit }).ToList(), Now());
            }
            if (AlertBoxesOnly) FillAlertBoxes();
            if (_alerts.On) ShowAlarms();
            TellAlertState();
            UpdateSound();      // last: what is on screen can have changed
        }

        private void TellAlertState()
        {
            string state = $"{AlertActive} {AlertShowing} {AlertBoxesOnly} {_alertBoxesKey} {string.Join(",", Enumerable.Range(0, Custom.PieceCount).Where(p => Custom.IsHidden(p) && AlertIn(p)))}";
            if (state == _alertState) return;
            _alertState = state;
            AlertStateChanged?.Invoke();
        }

        private static void FitToData(TileViewModel tile, double minSpan, bool zeroFloor = false)
        {
            tile.Trend!.AutoScale = true;
            tile.Trend.MinSpan = minSpan;
            tile.Trend.ZeroFloor = zeroFloor;
        }

        /// <summary>One history per connector pin (current in amps), so the Pin lines design can draw how each pin moved over the last minute.</summary>
        public IReadOnlyList<ReadingTrend> PinTrends { get; } = new[] { "#4FC3F7", "#81C784", "#FFB74D", "#BA68C8", "#F06292", "#FFF176" }
            .Select(color => new ReadingTrend("A", 0, 12, color) { AutoScale = true, ZeroFloor = true, MinSpan = 4 }).ToArray();

        private static void Trend(TileViewModel tile, string unit, double low, double high, string color, double? meterLow = null, double? meterHigh = null)
            => tile.Trend = new ReadingTrend(unit, low, high, color, meterLow, meterHigh);

        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private Func<TimeSpan>? _now;

        /// <summary>Time stamp for history samples.</summary>
        public Func<TimeSpan> Now { get => _now ??= () => _clock.Elapsed; set => _now = value; }

        /// <summary>Hot Spot minus GPU Core.</summary>
        public ReadingHistory HotSpotGap { get; } = new ReadingHistory();

        private int _revision;
        private bool _visible = true;

        /// <summary>Bumped when the painted boxes must repaint; stands still while the overlay is hidden.</summary>
        public int Revision { get => _revision; private set => Set(ref _revision, value); }

        public bool IsOverlayVisible { get => _visible; set { if (Set(ref _visible, value) && value) Repaint(); } }

        private bool _stripVisible;

        /// <summary>True while the alert's own boxes are on screen; they are painted like the overlay's.</summary>
        public bool IsAlertStripVisible { get => _stripVisible; set { if (Set(ref _stripVisible, value) && value) Repaint(); } }

        private void Repaint() { if (_visible || _stripVisible) Revision++; }

        private Settings.BoxLook _look;

        /// <summary>Flat, Depth or Glow, for every box.</summary>
        public Settings.BoxLook Look { get => _look; set { if (Set(ref _look, value)) Repaint(); } }

        private bool _graphGrid;

        /// <summary>Grid lines behind the line graphs.</summary>
        public bool GraphGrid { get => _graphGrid; set { if (Set(ref _graphGrid, value)) Repaint(); } }

        private bool _flowingGraphs;

        /// <summary>Line graphs show a minute with the newest readings stretched out, as smooth lines.</summary>
        public bool FlowingGraphs { get => _flowingGraphs; set { if (Set(ref _flowingGraphs, value)) Repaint(); } }

        /// <summary>True while a box on screen shows a graph that should glide, or a turning fan: in the Custom layout or in an alert.</summary>
        public bool NeedsGlide => (_visible && Custom.Tiles.Any(t => Custom.FormatOf(t.Piece).ShowAs == ShowAs.Tiles && Moves(BoxDesigns.At(t.Design, t.Shown), t.Id)))
            || (_stripVisible && AlertBoxes.Any(t => !t.IsText && !t.IsBar && Moves(BoxDesigns.At(t.Design, t.Shown), t.Id)));

        private bool Moves(TileDesign design, string id) => BoxDesigns.ShowsGraph(design) || (BoxDesigns.ShowsFans(design) && FanTurns(id))
            || (FlowingGraphs && BoxDesigns.Flows(design) && id != "ramClock");

        private bool FanTurns(string id) => id == "wvFan" ? WireViewFan.Trend!.Value > 0 : FanTrends.Any(f => f.Value > 0);

        /// <summary>Counts FPS readings: four a second, so only their own boxes redraw on them.</summary>
        public int FpsRevision { get => _fpsRevision; private set => Set(ref _fpsRevision, value); }
        private int _fpsRevision;

        public static bool IsFps(string id) => id is "fps" or "frameTime" or "fpsLow1" or "fpsLow01";

        /// <summary>Counts glide frames; only the boxes that show a graph redraw on it (see <see cref="BoxArt.GlideRevision"/>).</summary>
        public int GlideRevision { get => _glideRevision; private set => Set(ref _glideRevision, value); }
        private int _glideRevision;

        /// <summary>One frame of the glide: each graph moves on a little between readings. The other boxes do not redraw.</summary>
        public void Glide() { if (NeedsGlide) GlideRevision++; }

        /// <summary>Starts highest and lowest again for one reading (and the Hot Spot gap with Hot Spot).</summary>
        public void ResetExtremes(ReadingTrend trend)
        {
            trend.History.Reset();
            if (trend == GpuTemps[1].Trend) HotSpotGap.Reset();
            if (trend == GpuFan.Trend) foreach (var fan in FanTrends) fan.History.Reset();
            Repaint();
        }

        private void Record(TileViewModel tile, double value) => Record(tile.Trend!, value);

        private void Record(ReadingTrend trend, double value)
        {
            trend.History.Add(Now(), value);
            trend.UpdateScale(Now().TotalSeconds, FlowingGraphs);   // does nothing unless the graph fits its scale to the data
        }

        /// <summary>The WireView's fan keeps a history in each unit; its tile shows one of the two.</summary>
        private ReadingTrend _fanPercent = null!;
        private readonly ReadingTrend _fanSpeed = new ReadingTrend("RPM", 0, WireViewFanTopRpm, "#FFCC80");

        private TileViewModel? ResolveTile(string id) => id switch
        {
            "totalCurrent" => Metrics[0],
            "totalPower" => Metrics[1],
            "avgVoltage" => Metrics[2],
            "onboardIn" => Temps[0],
            "onboardOut" => Temps[1],
            "external1" => Temps[2],
            "external2" => Temps[3],
            "gpuCore" => GpuTemps[0],
            "gpuHotSpot" => GpuTemps[1],
            "gpuMemory" => GpuTemps[2],
            "gpuCoreClock" => Clocks[0],
            "gpuMemoryClock" => Clocks[1],
            "gpuLoad" => Performance[0],
            "vramUsed" => Performance[1],
            "gpuPower" => GpuPower,
            "gpuFan" => GpuFan,
            "wvFan" => WireViewFan,
            "cpuLoad" => Performance[2],
            "cpuTemp" => CpuTemp,
            "cpuClock" => CpuClock,
            "ramUsed" => RamUsed,
            "ramClock" => RamClock,
            "fps" => Fps[0],
            "frameTime" => Fps[1],
            "fpsLow1" => Fps[2],
            "fpsLow01" => Fps[3],
            "pinMax" => PinMax,
            "pinImbalance" => PinImbalance,
            "checks" => Checks,
            _ => null, // pins render from Tiles; info lines are not tiles
        };

        public CustomLayoutViewModel Custom { get; }

        // ---- Colours and limits ----
        private readonly Dictionary<string, BoxStyle> _styleOverrides = new Dictionary<string, BoxStyle>();
        private static readonly Dictionary<string, Brush> BrushCache = new Dictionary<string, Brush>();
        private static readonly Brush DarkText = FaultViewModel.Frozen("#1A1A1A");

        /// <summary>Only the boxes whose colours or limits differ from the default.</summary>
        public IReadOnlyDictionary<string, BoxStyle> StyleOverrides => _styleOverrides;

        public event Action? StylesChanged;

        private readonly Dictionary<string, string> _groupColours = new Dictionary<string, string>();

        /// <summary>Only the groups whose colour differs from the one they start with.</summary>
        public IReadOnlyDictionary<string, string> GroupColours => _groupColours;

        /// <summary>The colour of a group's name on the bar and in the text line.</summary>
        public string GroupColourOf(string group) => _groupColours.TryGetValue(group, out var own) ? own : BarModel.DefaultColourOf(group);

        /// <summary>Changes a group's colour in every layout; text that is not a colour changes nothing.</summary>
        public void SetGroupColour(string group, string text)
        {
            if (!Keep(group, text)) return;
            StylesChanged?.Invoke();
            Repaint();
        }

        private bool Keep(string group, string text)
        {
            if (!BoxStyles.TryParseColor(text, out var hex)) return false;
            if (hex == BarModel.DefaultColourOf(group)) _groupColours.Remove(group); else _groupColours[group] = hex;
            return true;
        }

        public TileViewModel? TileOf(string id) => ResolveTile(id);

        public ReadingTrend? TrendOf(string id) => ResolveTile(id)?.Trend;

        public BoxStyle StyleOf(string id) => _styleOverrides.TryGetValue(id, out var s) ? Scaled(s, UnitScale(id)) : DefaultStyle(id);

        /// <summary>The unit of a reading's value and limits.</summary>
        public string UnitOf(string id) => id == "wvFan" && FanInRpm ? "RPM" : BoxStyles.UnitOf(id);

        /// <summary>The top speed of the Noctua Edition's fan.</summary>
        private const double WireViewFanTopRpm = 2000;

        /// <summary>The WireView's fan is shown as a speed: it is measured, and percent has not been chosen.</summary>
        private bool FanInRpm => FanSpeedKnown && !(_styleOverrides.TryGetValue("wvFan", out var s) && s.Percent);

        /// <summary>The fan's limits are kept in percent, so a switch of unit carries them over; this turns them into the unit that is shown.</summary>
        private double UnitScale(string id) => id == "wvFan" && FanInRpm ? WireViewFanTopRpm / 100 : 1;

        private static BoxStyle Scaled(BoxStyle style, double by) => by == 1 ? style : style with
        {
            Warning = style.Warning with { Limit = System.Math.Round(style.Warning.Limit * by, 6) },
            Critical = style.Critical with { Limit = System.Math.Round(style.Critical.Limit * by, 6) },
        };

        /// <summary>What the overlay with a reading shows it as.</summary>
        public ReadingView ViewOf(string id) => Custom.FormatOf(id).ShowAs switch { ShowAs.Bar => ReadingView.Bar, ShowAs.Text => ReadingView.Text, _ => ReadingView.Tiles };

        /// <summary>The style with the colours of what the layout shows.</summary>
        public BoxStyle ShownStyleOf(string id) => BoxStyles.In(ViewOf(id), id, StyleOf(id));

        /// <summary>The colour of a reading at a level, on the bar or in the text line.</summary>
        public Brush InkOf(ReadingView view, string id, BoxLevel level) => Solid(BoxStyles.ColorFor(BoxStyles.In(view, id, StyleOf(id)), level));

        /// <summary>The graphics card's memory in whole GB, as it is sold; 0 until the driver has told (or last session's, from the settings).</summary>
        public double GpuRamGB { get; private set; }

        /// <summary>The style a box starts with on this PC.</summary>
        public BoxStyle DefaultStyle(string id) => Scaled(BoxStyles.Default(id, GpuRamGB), UnitScale(id));

        /// <summary>
        /// Sets the GPU RAM limits for the card that is in the PC. A number the user typed stays; one that is still the old card's own (or the one used before
        /// a card was read) moves to the new card's.
        /// </summary>
        private void FitToCard(double totalMiB)
        {
            const string id = "vramUsed";
            double gb = System.Math.Max(1, System.Math.Round(totalMiB / 1024));      // drivers report a little less than the size on the box
            if (gb == GpuRamGB) return;
            var before = DefaultStyle(id);
            GpuRamGB = gb;
            var now = DefaultStyle(id);
            if (_styleOverrides.TryGetValue(id, out var own))
            {
                if (own.Warning.Limit == before.Warning.Limit) own = own with { Warning = own.Warning with { Limit = now.Warning.Limit } };
                if (own.Critical.Limit == before.Critical.Limit) own = own with { Critical = own.Critical with { Limit = now.Critical.Limit } };
                if (own == now) _styleOverrides.Remove(id); else _styleOverrides[id] = own;
            }
            StylesChanged?.Invoke();      // open windows show the new numbers, and they are saved
        }

        public void SetStyle(string id, BoxStyle style)
        {
            if (ComponentCatalog.Find(id) == null) return;
            var clean = BoxStyles.Clean(id, Scaled(style, 1 / UnitScale(id)), GpuRamGB);
            if (clean == BoxStyles.Default(id, GpuRamGB)) _styleOverrides.Remove(id); else _styleOverrides[id] = clean;
            if (id == "wvFan") RenderBoard("0." + new string('0', _decimals));      // its unit is part of its style
            Restyle();
            StylesChanged?.Invoke();
            Repaint();
        }

        /// <summary>Puts the colours, group colours, limits and alert settings back as they were.</summary>
        public void RestoreStyles(IReadOnlyDictionary<string, BoxStyle> styles, AlertSettings alerts, IReadOnlyDictionary<string, string> groupColours)
        {
            _groupColours.Clear();
            foreach (var (group, colour) in groupColours) _groupColours[group] = colour;
            _styleOverrides.Clear();
            foreach (var (id, style) in styles) _styleOverrides[id] = style;
            Alerts = alerts;      // which paints everything again
            StylesChanged?.Invoke();
        }

        public void ResetStyle(string id) => SetStyle(id, DefaultStyle(id));

        private static string Hex(Brush brush) => brush is SolidColorBrush s ? $"#{s.Color.R:X2}{s.Color.G:X2}{s.Color.B:X2}" : "";

        private static Brush Solid(string hex)
        {
            lock (BrushCache)
            {
                if (!BrushCache.TryGetValue(hex, out var brush)) BrushCache[hex] = brush = FaultViewModel.Frozen(hex);
                return brush;
            }
        }

        /// <summary>Text on a fill: dark when the fill is light (yellow, amber, light blue), white otherwise.</summary>
        private static Brush TextOn(string hex)
        {
            int Channel(int at) => int.Parse(hex.Substring(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            double luminance = 0.299 * Channel(1) + 0.587 * Channel(3) + 0.114 * Channel(5);
            return luminance > 150 ? DarkText : Brushes.White;
        }

        private void Paint(string id, TileViewModel tile, BoxStyle style, double value)
        {
            if (_alerts.On && !style.Warning.On && IsWatched(id)) style = style with { Warning = style.Warning with { On = true } };
            var level = BoxStyles.Classify(style, value);
            string hex = tile.ColourByLevel ? BoxStyles.ColorFor(style, level) : style.Normal;
            tile.Level = level;
            tile.Accent = Solid(hex);
            tile.OnAccent = TextOn(hex);
            if (tile.Trend is { } trend)                   // a box in its own colour keeps its built-in line colour; any other colour gets a lighter line
            {
                string line = style.Normal == BoxStyles.Default(id).Normal ? trend.DefaultLineColor : BoxStyles.Lighten(style.Normal);
                if (Hex(trend.Line) != line) trend.SetLine(line);
            }
            if (tile is ClockTileViewModel clock)          // a dial shows its limits as zones, not by recolouring the lit segments
            {
                clock.YellowAbove = style.Warning.On ? style.Warning.Limit : ClockTileViewModel.DefaultYellowFraction * clock.Max;
                clock.RedAbove = style.Critical.On ? style.Critical.Limit : clock.DefaultRedAbove;
                clock.WarningBrush = Solid(style.Warning.Color);
                clock.CriticalBrush = Solid(style.Critical.Color);
            }
        }

        /// <summary>Gives every box the colour of the level its reading is in. Runs after each batch of readings and after a style changes.</summary>
        private void Restyle()
        {
            foreach (var info in ComponentCatalog.All)
            {
                var style = StyleOf(info.Id);
                if (info.Id == "pins")
                {
                    foreach (var pin in Tiles) Paint(info.Id, pin, style, pin.Value);
                    continue;
                }
                if (ResolveTile(info.Id) is { } tile) Paint(info.Id, tile, style, tile.Trend?.Value ?? double.NaN);
            }
            FadeTiles();
        }

        private void NamePins()
        {
            for (int i = 0; i < Tiles.Count; i++) Tiles[i].PinLabel = $"{Custom.NameOf("pins")} {i + 1}";
            CaptionPins();
        }

        /// <summary>Names the pin behind the highest and, for the imbalance, the lowest reading.</summary>
        private void CaptionPins()
        {
            if (PinFrame is not { } frame) return;
            var stats = PinStats.Of(frame.PinCurrentA);
            PinMax.SubText = stats.MaxIndex < 0 ? "" : Tiles[stats.MaxIndex].PinLabel;
            PinImbalance.SubText = stats.MaxIndex < 0 ? "" : $"{Tiles[stats.MaxIndex].PinLabel} vs {Tiles[stats.MinIndex].PinLabel}";
        }

        private double _tileOpacity = 1.0;
        private bool _fadeContent;

        /// <summary>When on, the box opacity also fades each box's text and fill bar.</summary>
        public bool FadeBoxContent { get => _fadeContent; set { if (Set(ref _fadeContent, value)) ApplyBoxOpacity(); } }

        /// <summary>Global box-background opacity (the Box opacity menu); Custom boxes may override it individually.</summary>
        public double TileOpacity
        {
            get => _tileOpacity;
            set { if (Set(ref _tileOpacity, Math.Min(1.0, Math.Max(OverlaySettings.MinBoxOpacity, value)))) ApplyBoxOpacity(); }
        }

        private void ApplyBoxOpacity()
        {
            FadeTiles();
            Repaint();
        }

        /// <summary>Which tiles are solid because they warn. A reading that hovers around its limit would make its tile flicker, so it has to be back for a while first.</summary>
        private readonly AlertMonitor _solid = new AlertMonitor { Delay = TimeSpan.Zero, Stay = TimeSpan.FromSeconds(5) };

        /// <summary>
        /// Only in alert mode; without it a tile's own alarm shows a warning. The WireView checks have no number for an alarm, so a fault always makes theirs solid. How fast a game runs and how busy the processors are pass their limits
        /// in normal use, so those tiles are solid only for an alert the user asked for.
        /// </summary>
        private bool TurnsSolid(string id, TileViewModel tile) =>
            id == "checks" || AlertsOn && (IsWatched(id) || tile.ColourByLevel && (id == "wvFan" || BoxStyles.UnitOf(id) is not ("FPS" or "ms" or "%")));

        private TileViewModel[] TilesOf(string id) => id == "pins" ? Tiles.ToArray() : ResolveTile(id) is { } one ? new[] { one } : Array.Empty<TileViewModel>();

        /// <summary>The limit is part of the name, so a new one counts at once.</summary>
        private static string SolidKey(string id, int at, double limit) => FormattableString.Invariant($"{id} {at} {limit}");

        /// <summary>The number a reading's tile warns from; null when neither limit is on.</summary>
        private double? FirstLimit(string id)
        {
            var style = StyleOf(id);
            var on = new[] { style.Warning, style.Critical }.Where(r => r.On).Select(r => r.Limit).ToList();
            return on.Count == 0 ? null : style.HigherIsWorse ? on.Min() : on.Max();
        }

        private void UpdateSolid()
        {
            var readings = new List<AlertReading>();
            foreach (var info in ComponentCatalog.All)
            {
                if (FirstLimit(info.Id) is not { } limit) continue;
                var tiles = TilesOf(info.Id);
                for (int i = 0; i < tiles.Length; i++)
                    if (TurnsSolid(info.Id, tiles[i]))
                        readings.Add(new AlertReading(SolidKey(info.Id, i, limit), info.Id == "pins" ? tiles[i].Value : tiles[i].Trend?.Value ?? double.NaN,
                            limit, StyleOf(info.Id).HigherIsWorse, UnitOf(info.Id)));
            }
            _solid.Update(readings, Now());
        }

        /// <summary>Global values for every tile, or the layout's own values for it; solid while it warns, so a warning can always be seen.</summary>
        private void FadeTiles()
        {
            UpdateSolid();
            UpdateAlarms();
            var solid = _solid.Ids.ToHashSet();
            bool easing = false;
            foreach (var info in ComponentCatalog.All)
            {
                var own = Custom.Tiles.FirstOrDefault(t => t.Id == info.Id);
                double faded = own?.Opacity ?? _tileOpacity;
                bool content = own?.Fade ?? _fadeContent;
                double limit = FirstLimit(info.Id) ?? double.NaN;
                var tiles = TilesOf(info.Id);
                for (int i = 0; i < tiles.Length; i++)
                {
                    var tile = tiles[i];
                    tile.Solid = solid.Contains(SolidKey(info.Id, i, limit));
                    double goal = tile.Solid ? 1 : 0;
                    bool seen = own != null && _visible && Custom.FormatOf(own.Piece).ShowAs == ShowAs.Tiles || _stripVisible;
                    if (!EasesFade || !seen || faded >= 1) tile.Solidness = goal;
                    else if (tile.Solidness != goal) easing = true;
                    double s = tile.Solidness;
                    tile.BoxOpacity = faded + (1 - faded) * s * s * (3 - 2 * s);      // starts and ends gently
                    ShowContent(tile, content);
                }
            }
            if (easing) FadeStarted?.Invoke();
        }

        /// <summary>How many steps a tile takes between see-through and solid.</summary>
        public const int FadeSteps = 13;

        /// <summary>True when somebody calls <see cref="StepFade"/>, so tiles can turn solid and back gently; otherwise they do it at once.</summary>
        public bool EasesFade { get; set; }

        /// <summary>A tile is on its way to solid or back. Can be raised again while it is.</summary>
        public event Action? FadeStarted;

        /// <summary>One step of the fade; false when every tile has arrived.</summary>
        public bool StepFade()
        {
            bool left = false;
            foreach (var tile in ComponentCatalog.All.SelectMany(i => TilesOf(i.Id)))
            {
                double step = tile.Solid ? 1.0 / FadeSteps : -1.0 / FadeSteps, next = Math.Clamp(tile.Solidness + step, 0, 1);
                if (tile.Solid ? next > 1 - 1e-6 : next < 1e-6) next = tile.Solid ? 1 : 0;
                tile.Solidness = next;
                left |= next != (tile.Solid ? 1 : 0);
            }
            ApplyBoxOpacity();
            return left;
        }

        /// <summary>A clock's limits are zones on its dial, not a warning, unless the user asked for an alert on it.</summary>
        public bool ShowsWarning(string id, TileViewModel tile) => tile.Level != BoxLevel.Normal && (tile.ColourByLevel || AlertsOn && IsWatched(id));

        /// <summary>How solid a tile's background and its text and bars are drawn; null for the pins as one tile, which is as solid as the most solid of them.</summary>
        public (double Box, double Content) FadeOf(TileViewModel? tile) =>
            tile != null ? (tile.BoxOpacity, tile.ContentOpacity) : (Tiles.Max(t => t.BoxOpacity), Tiles.Max(t => t.ContentOpacity));

        public System.Collections.Generic.IReadOnlyList<TileViewModel> Tiles { get; }
        public System.Collections.Generic.IReadOnlyList<TileViewModel> Metrics { get; }
        public System.Collections.Generic.IReadOnlyList<TileViewModel> Temps { get; }
        public System.Collections.Generic.IReadOnlyList<TileViewModel> GpuTemps { get; }
        public System.Collections.Generic.IReadOnlyList<ClockTileViewModel> Clocks { get; }

        /// <summary>GPU Load, VRAM used and CPU Load, in that order.</summary>
        public System.Collections.Generic.IReadOnlyList<TileViewModel> Performance { get; }
        public TileViewModel GpuPower { get; }

        /// <summary>The fastest fan of the graphics card; <see cref="FanTrends"/> has each of them.</summary>
        public TileViewModel GpuFan { get; }

        private const double MaxFanRpm = 3500;

        /// <summary>The fan on the WireView itself, in percent.</summary>
        public TileViewModel WireViewFan { get; }

        /// <summary>One history per fan of the graphics card, as many as its driver reports; empty until it has.</summary>
        public IReadOnlyList<ReadingTrend> FanTrends { get; private set; } = Array.Empty<ReadingTrend>();

        private void RecordFans(GpuSensorReading reading)
        {
            var speeds = reading.FanRpms;
            if (speeds != null && speeds.Count != FanTrends.Count)
                FanTrends = speeds.Select(_ => new ReadingTrend("RPM", 0, GpuFan.Trend!.MeterHigh, "#80DEEA")).ToArray();
            for (int i = 0; i < FanTrends.Count; i++) FanTrends[i].History.Add(Now(), speeds?[i] ?? double.NaN);
            Record(GpuFan, reading.FastestFanRpm);
            if (!(reading.FastestFanRpm > GpuFan.Trend!.MeterHigh)) return;
            double top = System.Math.Ceiling(reading.FastestFanRpm / 500) * 500;      // a card with faster fans than most gets a longer scale
            foreach (var trend in FanTrends.Append(GpuFan.Trend)) trend.SetTop(top);
        }

        /// <summary>What stands under the name: a fan that stands still while others turn, or else the percentage.</summary>
        /// <summary>A fan stands still while others turn, which the caption then says.</summary>
        public bool FanStopped => FanTrends.Any(f => f.Value == 0) && FanTrends.Any(f => f.Value > 0);

        private static string FanNote(GpuSensorReading reading)
        {
            var speeds = reading.FanRpms ?? Array.Empty<double>();
            int stopped = speeds.Count(rpm => rpm == 0);
            if (stopped > 0 && stopped < speeds.Count)
                return stopped > 1 ? $"{stopped} fans stopped" : $"Fan {speeds.TakeWhile(rpm => rpm != 0).Count() + 1} stopped";
            return double.IsNaN(reading.FanPct) ? "" : Num(reading.FanPct, "0", "%");
        }
        public TileViewModel CpuTemp { get; }
        public ClockTileViewModel CpuClock { get; }

        /// <summary>Whether Afterburner is giving a CPU temperature.</summary>
        public bool CpuTempKnown => !double.IsNaN(_gpu.CpuTempC);
        public TileViewModel RamUsed { get; }
        public ClockTileViewModel RamClock { get; }

        /// <summary>The kind of memory ("DDR5"), the caption of the RAM clock.</summary>
        public string RamKind { get => RamClock.SubText; set => RamClock.SubText = value; }

        /// <summary>FPS, Frame time (slowest frame of the last second), 1% low and 0.1% low, in that order.</summary>
        public System.Collections.Generic.IReadOnlyList<TileViewModel> Fps { get; }

        /// <summary>The average frame time of the last second, drawn behind the slowest frame on the Frame time graph (not a box of its own).</summary>
        public ReadingTrend FrameAverage { get; }

        private SetupStatus _fpsStatus = SetupStatus.Ready;

        /// <summary>Why the FPS boxes are empty, if they are: shown as their small caption and in the editor.</summary>
        public SetupStatus FpsStatus { get => _fpsStatus; set { if (!Set(ref _fpsStatus, value)) return; RenderFps(); if (ShowCustomBar) Custom.Remeasure(); } }      // the bar has a button there instead

        private bool _fpsSetupRequested;

        /// <summary>True once the user pressed Set up FPS (saved in the settings); lets the editor offer Undo and say "sign out and in".</summary>
        public bool FpsSetupRequested { get => _fpsSetupRequested; set => Set(ref _fpsSetupRequested, value); }

        /// <summary>True when Windows signed this account in with the FPS permission, whether or not this app asked for it: then it can be undone here.</summary>
        public bool FpsInGroup { get; init; }

        private FpsChange _fpsChange;

        /// <summary>How the last Set up FPS or Undo ended; not saved.</summary>
        public FpsChange FpsChange { get => _fpsChange; set => Set(ref _fpsChange, value); }

        private bool _wantsFps;

        /// <summary>True while the layout has an FPS box: only then does the app listen for frame events.</summary>
        public bool WantsFps => _wantsFps;

        private static readonly string[] FpsIds = { "fps", "frameTime", "fpsLow1", "fpsLow01" };

        private void UpdateWantsFps()
        {
            bool wants = Custom.Tiles.Any(t => FpsIds.Contains(t.Id));
            if (wants != _wantsFps) { _wantsFps = wants; Raise(nameof(WantsFps)); }
        }
        public TileViewModel PinMax { get; }
        public TileViewModel PinImbalance { get; }
        public System.Collections.Generic.IReadOnlyList<FaultViewModel> Faults { get; }

        /// <summary>The five checks as one reading. Its history counts how many are failing.</summary>
        public TileViewModel Checks { get; }

        /// <summary>The colour of that reading's word while nothing is failing.</summary>
        public Brush ChecksBrush => (Faults.FirstOrDefault(f => f.StateText == "LOGGED") ?? Faults[0]).StateBrush;

        /// <summary>One word for the five, and the check's name when it is about one of them.</summary>
        private void SumUpChecks()
        {
            var failing = Faults.Where(f => f.StateText == "FAULT").ToList();
            var logged = Faults.Where(f => f.StateText == "LOGGED").ToList();
            var about = failing.Count > 0 ? failing : logged;
            Checks.ValueText = failing.Count == 1 ? "1 fault" : failing.Count > 1 ? $"{failing.Count} faults" : logged.Count > 0 ? "Logged" : _frame == null ? Dash : "OK";
            Checks.SubText = about.Count == 1 ? about[0].Label : "";
        }

        /// <summary>The layout as boxes, as a text line or as a bar; never two of them.</summary>
        // whether any overlay of the layout is that
        public bool ShowCustomTiles => Custom.AnyShows(ShowAs.Tiles);
        public bool ShowCustomText => Custom.AnyShows(ShowAs.Text);
        public bool ShowCustomBar => Custom.AnyShows(ShowAs.Bar);

        /// <summary>True while the overlay is click-through; shown in the header so it is clear why clicks do nothing.</summary>
        public bool IsLocked { get => _isLocked; set { if (Set(ref _isLocked, value)) Raise(nameof(CanMove)); } }
        private bool _isLocked;

        /// <summary>The overlay can be dragged, so its title bar has the handle for it.</summary>
        public bool CanMove => IsEditing || !IsLocked;

        /// <summary>The tiles of this overlay can be dragged and changed on the screen: its menu is open, or that of another one, so readings can go from one to the other. A hidden one stays away, and an overlay still to be made is about nothing else.</summary>
        public bool Edits(int piece) => IsEditing && (Custom.MarkedPiece is not { } marked || marked == piece || (marked < Custom.PieceCount && !Custom.IsHidden(piece)));

        /// <summary>True while the menu of an overlay is open, or of a reading that was clicked there.</summary>
        public bool IsEditing { get => _isEditing; set { if (Set(ref _isEditing, value)) { Raise(nameof(CanMove)); UpdateAlerts(); if (ShowCustomBar) Repaint(); } } }

        private bool _keepShown;

        /// <summary>Settings, or the menu of a tile or an overlay, is open on something that shows on the overlay, so all of it stays in sight, whatever hides it otherwise.</summary>
        public bool KeepShown { get => _keepShown; set { if (Set(ref _keepShown, value)) UpdateAlerts(); } }

        /// <summary>The graphics card's full name; its short form captions the GPU clock boxes and the editor's GPU card names it.</summary>
        public string? GpuName
        {
            get => _gpuName;
            set { if (Set(ref _gpuName, value)) CaptionClocks(); }
        }

        private string _gpuSource = "NVIDIA driver";

        /// <summary>Where the graphics readings come from, on the editor's GPU card: what the app expects at start, then the driver that answered.</summary>
        public string GpuSource { get => _gpuSource; set => Set(ref _gpuSource, value); }

        /// <summary>The processor's full name; its short form captions the CPU clock box.</summary>
        public string? CpuName
        {
            get => _cpuName;
            set { if (Set(ref _cpuName, value)) CaptionClocks(); }
        }

        /// <summary>This computer's name, shown at the left of the header unless the user named the overlay.</summary>
        public string? PcName
        {
            get => _pcName;
            set { if (Set(ref _pcName, value)) { Raise(nameof(HeaderName)); Raise(nameof(PcHeaderVisible)); } }
        }

        private string? _overlayName;

        /// <summary>The user's own name for the overlay; null (also for blank, or what the header shows anyway) means it follows the layout or the PC.</summary>
        public string? OverlayName
        {
            get => _overlayName;
            set
            {
                var name = OverlaySettings.CleanOverlayName(value);
                if (name == FollowedName) name = null;
                if (Set(ref _overlayName, name)) { Raise(nameof(HeaderName)); Raise(nameof(PcHeaderVisible)); }
            }
        }

        /// <summary>The "Show overlay name" menu setting (saved as ShowGpuName, the name the setting had when it showed the graphics card).</summary>
        public bool ShowPcName
        {
            get => _showPcName;
            set { if (Set(ref _showPcName, value)) Raise(nameof(PcHeaderVisible)); }
        }

        public string? HeaderName => _overlayName ?? FollowedName;

        /// <summary>What the title bar shows without a name of one's own.</summary>
        private string? FollowedName => Custom.ActiveName;

        public bool PcHeaderVisible => _showPcName && !string.IsNullOrWhiteSpace(HeaderName);

        private void CaptionClocks()
        {
            string gpu = DeviceNames.ShortGpu(_gpuName);
            Clocks[0].SubText = gpu;
            Clocks[1].SubText = gpu;
            CpuClock.SubText = DeviceNames.ShortCpu(_cpuName);
        }
        public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
        public bool StatusOk { get => _statusOk; private set => Set(ref _statusOk, value); }

        /// <summary>Whether the pin status is worth showing: a PC without pin sensors gets no red warning unless an overlay has a reading only they can feed.</summary>
        public bool StatusShown { get => _statusShown; private set => Set(ref _statusShown, value); }
        private bool _statusShown;

        private static readonly string[] PinOnly = { "pins", "pinImbalance", "pinMax", "checks", "external1", "external2", "onboardIn", "onboardOut", "wvFan" };

        private void UpdateStatusShown() => StatusShown = StatusOk || StatusText != NoSource || PinOnly.Any(Custom.IsEnabled);

        public int Decimals
        {
            get => _decimals;
            set
            {
                if (!Set(ref _decimals, System.Math.Min(3, System.Math.Max(1, value)))) return;
                Render(); Repaint();
                if (ShowCustomBar || ShowCustomText) Custom.Remeasure();     // longer numbers take wider places
            }
        }

        public bool WireViewConnected => _state == LinkState.Connected;

        /// <summary>The connected WireView's name; null without one.</summary>
        public string? WireViewModel => WireViewConnected ? _frame?.Model : null;

        /// <summary>Why there is no WireView.</summary>
        public string WireViewProblem => _state switch
        {
            LinkState.Unsupported => "Unsupported device",
            LinkState.LockDenied => "USB lock blocked (WireView2 runs as another user?)",
            _ => "not found",
        };

        /// <summary>The graphics card of this PC; null when Windows does not say.</summary>
        public GpuCard? Card
        {
            get => _card;
            set { _card = value; PinCard = PinSensorCards.Find(value); }
        }
        private GpuCard? _card;

        /// <summary>The same card, when it is one with pin sensors this app can read.</summary>
        public PinSensorCard? PinCard { get; private set; }

        public bool CardPinsWork => PinCard != null && _gpu.CardPins != null;

        private PinSource _pinSource;

        /// <summary>The user's choice for a PC with a WireView and a card with pin sensors.</summary>
        public PinSource PinSource
        {
            get => _pinSource;
            set
            {
                if (!Set(ref _pinSource, value)) return;
                Render();
                Restyle();
                UpdateAlerts();
                Repaint();
                TellPinsFrom();
            }
        }

        public PinsFrom PinsFrom
        {
            get
            {
                var choice = PinCard == null ? PinSource.Automatic : _pinSource;      // a choice from before the card was changed
                if (choice != PinSource.Card && WireViewConnected) return PinsFrom.WireView;
                return choice != PinSource.WireView && CardPinsWork ? PinsFrom.Card : PinsFrom.None;
            }
        }

        // ---- How the connector's readings are named and grouped ------------------------------------------

        /// <summary>Whose connector readings these are: the card's when it was picked, or is the only one there; else the WireView's, which wins when both are.
        /// None with neither, also while their numbers come from a monitoring tool.</summary>
        public PinsFrom Connector =>
            PinCard != null && (_pinSource == PinSource.Card || _pinSource == PinSource.Automatic && !WireViewConnected) ? PinsFrom.Card
            : PinCard != null || WireViewConnected ? PinsFrom.WireView : PinsFrom.None;

        /// <summary>The group a reading is listed under. With a WireView for the connector, all it has is one group.</summary>
        public ComponentGroup CardOf(ComponentInfo reading) =>
            ComponentCatalog.CardOf(reading) is var usual && usual == ComponentGroup.WvpTemps && Connector == PinsFrom.WireView ? ComponentGroup.WvpPower : usual;

        public string CardTitle(ComponentGroup group) => group == ComponentGroup.WvpPower && Connector != PinsFrom.None
            ? Connector == PinsFrom.Card ? PinCard!.Name : ComponentCatalog.GroupTitle(ComponentGroup.WvpTemps)
            : ComponentCatalog.GroupTitle(group);

        private SensorFrame? PinFrame => PinsFrom switch { PinsFrom.WireView => _frame, PinsFrom.Card => _gpu.CardPins, _ => null };

        private (PinsFrom, bool, string?) _toldPinsFrom;

        /// <summary>Tells Settings, but only when something is different: this is asked with every reading.</summary>
        private void TellPinsFrom()
        {
            var now = (PinsFrom, CardPinsWork, WireViewModel);
            if (now == _toldPinsFrom) return;
            _toldPinsFrom = now;
            Raise(nameof(PinsFrom));
        }

        private string? _totalsSource;   // what supplied the last value the three totals recorded
        private PinsFrom _pinsRecorded;   // and the last pins

        /// <summary>One source's highest and lowest are not another's; a drop that brings no other source keeps them.</summary>
        private void NoteTotalsSource(SensorFrame? f)
        {
            string? source = f != null ? PinsFrom.ToString()
                : PinsFrom == PinsFrom.None && !(double.IsNaN(_gpu.ConnectorA) && double.IsNaN(_gpu.ConnectorW) && double.IsNaN(_gpu.ConnectorV)) ? _gpu.ConnectorFrom : null;
            if (source == null) return;
            if (_totalsSource != null && _totalsSource != source) ResetConnectorExtremes();
            _totalsSource = source;
            if (f == null || _pinsRecorded == PinsFrom) return;
            if (_pinsRecorded != PinsFrom.None)
            {
                foreach (var t in new[] { PinMax, PinImbalance }) { Record(t, double.NaN); ResetExtremes(t.Trend!); }
                foreach (var pin in PinTrends) { pin.History.Add(Now(), double.NaN); ResetExtremes(pin); }
            }
            _pinsRecorded = PinsFrom;
        }

        private void ResetConnectorExtremes()
        {
            foreach (var t in Metrics)
            {
                Record(t, double.NaN);   // a gap: highest and lowest start again from the newest sample, which was the other source's
                ResetExtremes(t.Trend!);
            }
        }

        /// <summary>The three totals from the chosen tool's 16-pin readings, each naming the tool; a dash, unnamed, without one.</summary>
        private void RenderFallback(string format)
        {
            Fallback(Metrics[0], _gpu.ConnectorA, MaxCurrentA, format, "A");
            Fallback(Metrics[1], _gpu.ConnectorW, MaxPowerW, format, "W");
            Fallback(Metrics[2], _gpu.ConnectorV, MaxVoltageV, "0.000", "V");
        }

        private void Fallback(TileViewModel t, double v, double max, string format, string unit)
        {
            Show(t, v, max, format, unit);
            Name(t, double.IsNaN(v) ? "" : Via(_gpu.ConnectorFrom));
        }

        private System.Windows.Size TextSizeOf(IEnumerable<CustomItemViewModel> tiles, IReadOnlyList<IReadOnlyList<StripBlock>>? rows) => TextLineLayout.DesignSize(
            rows != null ? TextLineLayout.Arranged(TextLineLayout.Items(this, tiles, LayoutShape.Grid), rows, Custom.FormatOf(0).Roomy, TextLineLayout.LeastWidth - TextLineLayout.SidePadding)
            : TextLineLayout.Plan(Custom.FormatOf(0).Shape, TextLineLayout.Items(this, tiles, Custom.FormatOf(0).Shape), Custom.FormatOf(0).Roomy));

        /// <summary>A name coming or going changes how wide the bar or the text line is.</summary>
        private void Name(TileViewModel t, string source)
        {
            if ((t.SubText ?? "") == source) return;
            t.SubText = source;
            if (ShowCustomBar || ShowCustomText) Custom.Remeasure();
        }

        /// <summary>GPU temperatures arrive independently of the WireView link; NaN shows as a dash.</summary>
        public void ApplyGpu(GpuSensorReading reading)
        {
            bool cpuTempKnown = CpuTempKnown;
            _gpu = reading;
            if (CpuTempKnown != cpuTempKnown) Raise(nameof(CpuTempKnown));
            NoteMissingWireView();
            if (reading.GpuDriver.Length > 0) GpuSource = reading.GpuDriver;
            RenderGpu();
            if (PinsFrom != PinsFrom.WireView) RenderPins();
            Record(GpuTemps[0], reading.CoreC);
            Record(GpuTemps[1], reading.HotSpotC);
            Record(GpuTemps[2], reading.MemoryC);
            Record(Clocks[0], reading.CoreMHz);
            Record(Clocks[1], reading.MemoryMHz);
            Record(Performance[0], reading.GpuLoadPct);
            if (reading.VramTotalMiB > 0)
            {
                FitToCard(reading.VramTotalMiB);
                Performance[1].Trend!.SetTop(reading.VramTotalMiB / 1024);
            }
            Record(Performance[1], reading.VramUsedMiB / 1024);
            Record(GpuPower, reading.GpuPowerW);
            RecordFans(reading);
            Record(Performance[2], reading.CpuLoadPct);
            Record(CpuClock, reading.CpuMHz);
            Record(CpuTemp, reading.CpuTempC);
            if (reading.RamTotalMiB > 0) RamUsed.Trend!.SetTop(reading.RamTotalMiB / 1024);
            Record(RamUsed, reading.RamUsedMiB / 1024);
            Record(RamClock, reading.RamSpeedMTs);
            HotSpotGap.Add(Now(), reading.HotSpotC - reading.CoreC);
            // A lost WireView link is reported only once; keep recording gaps so its graphs keep moving.
            if (_frame == null) RecordBoard(null);
            if (_frame == null || PinsFrom != PinsFrom.WireView) RecordPins(PinFrame);
            TellPinsFrom();
            Restyle();
            UpdateAlerts();
            Repaint();
        }

        private static string Via(string from) => from.Length > 0 ? "via " + from : "";

        private void RenderGpu()
        {
            string format = "0." + new string('0', _decimals);
            Show(GpuTemps[0], _gpu.CoreC, MaxGpuTempC, format, "°C");
            Show(GpuTemps[1], _gpu.HotSpotC, MaxGpuTempC, format, "°C");
            GpuTemps[1].SubText = Via(_gpu.HotSpotFromDriver ? _gpu.GpuDriver : _gpu.HotSpotFrom);
            Show(GpuTemps[2], _gpu.MemoryC, MaxGpuTempC, format, "°C");
            ShowClock(Clocks[0], _gpu.CoreMHz);
            ShowClock(Clocks[1], _gpu.MemoryMHz);
            Show(Performance[0], _gpu.GpuLoadPct, 100, "0", "%");
            Show(Performance[2], _gpu.CpuLoadPct, 100, "0", "%");
            ShowUsed(Performance[1], _gpu.VramUsedMiB, _gpu.VramTotalMiB, format);
            Show(GpuPower, _gpu.GpuPowerW, MaxPowerW, format, "W");
            Show(GpuFan, _gpu.FastestFanRpm, GpuFan.Trend!.MeterHigh, "0", "RPM");
            GpuFan.SubText = FanNote(_gpu);
            ShowClock(CpuClock, _gpu.CpuMHz);
            Show(CpuTemp, _gpu.CpuTempC, MaxGpuTempC, format, "°C");
            CpuTemp.SubText = Via(_gpu.CpuTempFrom);
            ShowUsed(RamUsed, _gpu.RamUsedMiB, _gpu.RamTotalMiB, format);
            ShowClock(RamClock, _gpu.RamSpeedMTs);
        }

        private GpuSensorReading _fpsReading = GpuSensorReading.Unavailable;

        /// <summary>Frame statistics arrive on their own, faster clock than the other readings (several times a second), so the FPS graphs move smoothly.</summary>
        public void ApplyFps(GpuSensorReading reading)
        {
            _fpsReading = reading;
            RenderFps();
            Record(Fps[0], reading.Fps);
            Record(Fps[1], reading.FrameTimeMs);
            Record(Fps[2], reading.FpsLow1);
            Record(Fps[3], reading.FpsLow01);
            FrameAverage.History.Add(Now(), reading.FrameAvgMs);
            foreach (var f in Fps) f.Trend!.UpdateScale(Now().TotalSeconds, FlowingGraphs);
            Restyle();
            UpdateAlerts();
            if (_stripVisible || ShowCustomText || ShowCustomBar) Repaint();        // text lines are drawn as one
            else if (_visible) FpsRevision++;
        }

        private void RenderFps()
        {
            string format = "0." + new string('0', _decimals);
            string why = _fpsStatus switch { SetupStatus.NeedsSetup => "needs setup", SetupStatus.NeedsSignOut => "sign out and in", SetupStatus.Unavailable => "unavailable", _ => "" };
            Show(Fps[0], _fpsReading.Fps, 240, "0", "FPS");
            Show(Fps[1], _fpsReading.FrameTimeMs, 50, format, "ms");
            Show(Fps[2], _fpsReading.FpsLow1, 240, "0", "FPS");
            Show(Fps[3], _fpsReading.FpsLow01, 240, "0", "FPS");
            var fpsValues = new[] { _fpsReading.Fps, _fpsReading.FrameTimeMs, _fpsReading.FpsLow1, _fpsReading.FpsLow01 };
            for (int i = 0; i < Fps.Count; i++)
                Fps[i].SubText = double.IsNaN(fpsValues[i]) ? why : i == 1 ? "slowest of 1 s" : "";
        }

        private static void ShowUsed(TileViewModel t, double usedMiB, double totalMiB, string format)
        {
            t.ValueText = Num(usedMiB / 1024, format, "GB");
            t.SubText = double.IsNaN(totalMiB) || totalMiB <= 0 ? "" : "of " + Num(totalMiB / 1024, format, "GB");
            t.Fill = double.IsNaN(usedMiB) || double.IsNaN(totalMiB) || usedMiB <= 0 || totalMiB <= 0 ? 0 : System.Math.Min(1, usedMiB / totalMiB);
        }

        private static void ShowClock(ClockTileViewModel t, double mhz)
        {
            t.MHz = mhz;
            t.ValueText = double.IsNaN(mhz) ? Dash : mhz.ToString("0", CultureInfo.InvariantCulture);
        }

        /// <summary>The connected WireView measures the speed of its fan, so there is a choice between that and the percentage.</summary>
        public bool FanSpeedKnown => _frame != null && !double.IsNaN(_frame.FanRpm);
        public event Action? FanSpeedKnownChanged;

        public void Apply(LinkState state, SensorFrame? frame)
        {
            bool was = WireViewConnected;
            _state = state;
            bool speedWas = FanSpeedKnown;
            _frame = state == LinkState.Connected ? frame : null;
            Render();
            RecordBoard(_frame);
            if (_frame == null || PinsFrom == PinsFrom.WireView) RecordPins(PinFrame);
            Restyle();
            UpdateAlerts();
            Repaint();
            if (FanSpeedKnown != speedWas)      // the fan's unit, and with it its limits
            {
                FanSpeedKnownChanged?.Invoke();
                StylesChanged?.Invoke();
            }
            if (was != WireViewConnected) Raise(nameof(WireViewConnected));
            TellPinsFrom();
            if (was && !WireViewConnected) _wireViewLost = Now();
            NoteMissingWireView();
        }

        private static readonly TimeSpan MissingAfter = TimeSpan.FromSeconds(10);
        private TimeSpan _wireViewLost = -MissingAfter;

        /// <summary>A short break in the link does not take tiles away: that needs it gone for a while, or not found yet.</summary>
        private void NoteMissingWireView() => Custom.WithoutWireView = !WireViewConnected && Now() - _wireViewLost >= MissingAfter;

        /// <summary>The pins and what is made of them; without a pin source a monitoring tool's totals.</summary>
        private void RecordPins(SensorFrame? f)
        {
            bool tool = PinsFrom == PinsFrom.None;
            NoteTotalsSource(f);
            Record(Metrics[0], f?.TotalCurrentA ?? (tool ? _gpu.ConnectorA : double.NaN));
            Record(Metrics[1], f?.TotalPowerW ?? (tool ? _gpu.ConnectorW : double.NaN));
            Record(Metrics[2], f?.AvgVoltageV ?? (tool ? _gpu.ConnectorV : double.NaN));
            var pins = f == null ? new PinStats(-1, double.NaN, -1, double.NaN) : PinStats.Of(f.PinCurrentA);
            Record(PinMax, pins.MaxA);
            Record(PinImbalance, pins.ImbalanceA);
            for (int i = 0; i < PinTrends.Count; i++)
            {
                PinTrends[i].History.Add(Now(), f != null && i < f.PinCurrentA.Length ? f.PinCurrentA[i] : double.NaN);
                PinTrends[i].UpdateScale(Now().TotalSeconds, FlowingGraphs);
            }
        }

        /// <summary>What only a WireView has.</summary>
        private void RecordBoard(SensorFrame? f)
        {
            Record(Checks, f == null ? double.NaN : Faults.Count(c => c.StateText == "FAULT"));
            Record(_fanPercent, f?.FanPct ?? double.NaN);
            Record(_fanSpeed, f?.FanRpm ?? double.NaN);
            for (int i = 0; i < Temps.Count; i++)
                Record(Temps[i], f?.TemperaturesC != null && i < f.TemperaturesC.Length ? f.TemperaturesC[i] : double.NaN);
        }

        private static string Num(double v, string format, string unit) =>
            double.IsNaN(v) ? Dash : v.ToString(format, CultureInfo.InvariantCulture) + " " + unit;

        private static void Show(TileViewModel t, double v, double max, string format, string unit)
        {
            t.ValueText = Num(v, format, unit);
            t.Fill = double.IsNaN(v) || v <= 0 ? 0 : System.Math.Min(1, v / max);
        }

        private void RenderTotals(SensorFrame f, string format)
        {
            foreach (var t in Metrics) Name(t, "");
            Show(Metrics[0], f.TotalCurrentA, MaxCurrentA, format, "A");
            Show(Metrics[1], f.TotalPowerW, MaxPowerW, format, "W");
            Show(Metrics[2], f.AvgVoltageV, MaxVoltageV, "0.000", "V"); // voltage always at full precision
        }

        /// <summary>What only a WireView has: its temperatures, its fan and its own checks.</summary>
        private void RenderBoard(string format)
        {
            for (int i = 0; i < Temps.Count; i++)
                Show(Temps[i], _frame?.TemperaturesC is { } temps && i < temps.Length ? temps[i] : double.NaN, MaxTempC, format, "°C");
            bool speed = FanInRpm;      // the number, the meter, the graph and the limits all go by one unit
            WireViewFan.Trend = speed ? _fanSpeed : _fanPercent;
            Show(WireViewFan, (speed ? _frame?.FanRpm : _frame?.FanPct) ?? double.NaN, speed ? WireViewFanTopRpm : 100, "0", speed ? "RPM" : "%");
            for (int i = 0; i < Faults.Count; i++)
                Faults[i].Show(_frame == null ? null : (_frame.FaultStatus & (1 << i)) != 0, _frame != null && (_frame.FaultLog & (1 << i)) != 0);
            SumUpChecks();
        }

        private void Render()
        {
            RenderGpu();
            RenderFps();
            RenderBoard("0." + new string('0', _decimals));
            RenderPins();
        }

        private void RenderPins()
        {
            string format = "0." + new string('0', _decimals);
            StatusOk = PinsFrom != PinsFrom.None;
            StatusText = PinsFrom switch
            {
                PinsFrom.Card => PinCard!.Name + " connected",
                PinsFrom.WireView => (WireViewModel ?? "WireView") + " connected",
                _ => _state is LinkState.Unsupported or LinkState.LockDenied ? WireViewProblem : NoSource,
            };
            UpdateStatusShown();
            if (PinFrame is { } frame)
            {
                for (int i = 0; i < Tiles.Count; i++)
                {
                    double a = frame.PinCurrentA[i];
                    Tiles[i].ValueText = a.ToString(format, CultureInfo.InvariantCulture) + " A";
                    Tiles[i].Fill = TileClassifier.Fraction(a);
                    Tiles[i].Value = a;
                    double v = i < frame.PinVoltageV.Length ? frame.PinVoltageV[i] : double.NaN;
                    Tiles[i].SubText = Num(v, "0.00", "V");
                }
                var stats = PinStats.Of(frame.PinCurrentA);
                PinMax.ValueText = Num(stats.MaxA, format, "A");
                PinMax.Fill = TileClassifier.Fraction(stats.MaxA);
                PinImbalance.ValueText = Num(stats.ImbalanceA, format, "A");
                CaptionPins();
                PinImbalance.Fill = double.IsNaN(stats.ImbalanceA) ? 0 : System.Math.Min(1, stats.ImbalanceA / 3);
                RenderTotals(frame, format);
                return;
            }
            foreach (var t in Tiles) { t.ValueText = Dash; t.Level = BoxLevel.Normal; t.Fill = 0; t.Value = double.NaN; t.SubText = Dash; }
            foreach (var t in new[] { PinMax, PinImbalance }) { t.ValueText = Dash; t.SubText = ""; t.Fill = 0; }
            if (PinsFrom == PinsFrom.None) RenderFallback(format);
        }
    }
}
