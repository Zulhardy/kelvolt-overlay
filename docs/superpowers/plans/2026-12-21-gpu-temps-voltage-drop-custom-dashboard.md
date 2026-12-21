# GPU temps, Voltage Drop and Custom dashboard Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a Voltage Drop tile, GPU Core / Hot Spot / Memory temperature tiles, remove the header totals from Power and All, and add a user-arranged Custom layout.

**Architecture:** WPF app (MVVM-lite). New pure/testable units (voltage-drop maths, NVAPI decoder, GPU-Z block parser, span layout, layout settings) feed `OverlayViewModel`; a second background poller reads GPU sensors at 1 Hz beside the existing `DevicePoller`. The Custom layout is a settings-backed ordered list of component ids rendered by a 12-column span panel, edited through a small picker window plus drag and drop.

**Tech Stack:** C# / .NET 10 (`net10.0-windows`), WPF, xUnit 2.4.2. Run tests with `dotnet test Wv2Overlay.sln`. No new NuGet packages.

**Spec:** `docs/superpowers/specs/2026-12-21-gpu-temps-voltage-drop-custom-dashboard-design.md` (mockup: `docs/mockups/custom-dashboard.html`)

## Global Constraints

- No new dependencies; exe stays a single small file. No LibreHardwareMonitorLib, no kernel driver, no unpacking GPU-Z.
- Exactly three GPU values: Core, Hot Spot, Memory. Core and Memory come from NVAPI (`nvapi64.dll`) and work without GPU-Z; Hot Spot comes from GPU-Z shared memory `GPUZShMem` (read-only) and needs GPU-Z running.
- Voltage Drop = 12.000 V − lowest WireView pin voltage; yellow strictly above 0.30 V, red strictly above 0.60 V, gauge full at 0.60 V.
- Unavailable value → tile shows `—` with an empty gauge. Nothing may throw into the UI on missing DLL, missing GPU-Z, or bad data.
- Basic layout keeps its header totals text; Power and All lose it. Custom shows it only when the Totals line is ticked, and it is never a draggable tile.
- Old `settings.json` files must load unchanged (new fields optional).
- Component-list group names verbatim: `Power connector (WVP2)`, `Onboard / external temps (WVP2)`, `GPU temps (NVIDIA driver)`, `GPU Readings (GPU-Z required)`, `Info lines`. Component names verbatim: `Totals line (Total I, Total P, Avg V) – in header`, `Fault status line (Over-Temp, Over-Current, …) – at bottom`.
- Tile order for GPU temps: Core, Hot Spot, Memory. Hot Spot tile carries sub-label `via GPU-Z`.

## Review Focus

- All pin voltages 0 or NaN (disconnected / zero frame) → Voltage Drop shows `—`, not a false red 12 V drop (Task 1).
- Pin voltages above 12.000 V (PSU idles ~12.1 V) → drop clamps to 0, tile blue, text `0.00 V` (Task 1).
- GPU-Z closed, restarted, or mid-update (`busy` flag set) → Hot Spot `—` without exceptions or stale values (Tasks 3, 4).
- No NVIDIA GPU, AMD GPU, `nvapi64.dll` missing, or non-OK NVAPI status → Core/Memory `—`, no exception, no retry storm (Task 2).
- Hostile or old `settings.json`: unknown/duplicate component ids, span 0 or 99, empty rename, 200-char rename, `Custom` missing → sane layout, never a crash (Task 5).
- Custom layout with nothing ticked, or everything ticked with spans that do not divide 12 → rows wrap, window height stays valid (Tasks 6, 7).

---

### Task 1: Voltage Drop tile and header totals rule

**Files:**
- Create: `src/Wv2Overlay/Display/VoltageDrop.cs`, `src/Wv2Overlay.Tests/VoltageDropTests.cs`
- Modify: `src/Wv2Overlay/Ui/TileViewModel.cs`, `src/Wv2Overlay/Ui/OverlayViewModel.cs`, `src/Wv2Overlay/Ui/MainWindow.xaml`, `src/Wv2Overlay.Tests/OverlayViewModelTests.cs`

**Interfaces:**
- Produces: `static class VoltageDrop` in `Wv2Overlay.Display` with `const double ReferenceV = 12.0, YellowAbove = 0.30, RedAbove = 0.60`; `static (double DropV, int WorstPin) Compute(IReadOnlyList<double> pinVolts)`; `static TileLevel Classify(double dropV)`; `static double Fraction(double dropV)`; `static string Format(double dropV)`.
- Produces: `TileViewModel.SubText` (`string`, settable, notifies, default `""`); `TileViewModel.Level` is now also honoured by the metric tile template; `OverlayViewModel.ShowTotalsLine` (`bool`: true when `Layout == Basic`; Task 6 extends it for Custom); `Metrics[3]` is the Voltage Drop tile.

- [ ] **Step 1: Write failing tests in `VoltageDropTests.cs`**
  - `Compute_finds_lowest_valid_pin`: `Compute(new[]{12.0,12.0,11.97,12.0,12.0,12.0})` → `DropV` ≈ 0.03 (precision 6), `WorstPin == 3`.
  - `Compute_ignores_zero_and_nan_pins`: `{0,12.0,NaN,11.9,0,0}` → drop ≈ 0.1, pin 4; all zero → `double.IsNaN(DropV)` and `WorstPin == 0`.
  - `Compute_clamps_above_reference_to_zero`: six × 12.1 → `DropV == 0`, `WorstPin == 1`.
  - `Classify_thresholds`: 0.30→Blue, 0.31→Yellow, 0.60→Yellow, 0.61→Red, NaN→Blue.
  - `Fraction`: 0.3→0.5 (precision 6), 0.6→1, 0.9→1, NaN→0, 0→0.
  - `Format`: 0.034→`"−0.03 V"` (U+2212 minus), 0.004→`"0.00 V"`, 0→`"0.00 V"`, NaN→`"—"`.
- [ ] **Step 2: Run** `dotnet test Wv2Overlay.sln --filter VoltageDropTests` — expect compile failure / FAIL.
- [ ] **Step 3: Implement `VoltageDrop`** as specified; ignore pins that are NaN or ≤ 0; ties pick the first pin.
- [ ] **Step 4: Add `SubText` to `TileViewModel`**; in `MainWindow.xaml` `MetricTileTemplate` show it as a 10 px `TextBlock` centred just above the value when non-empty, and add `DataTrigger`s on `Level` (Yellow/Red) that switch the fill to `YellowBrush`/`RedBrush` (name the fill `Rectangle` `Bar`, mirroring `TileTemplate`).
- [ ] **Step 5: Write failing VM tests** in `OverlayViewModelTests.cs`:
  - `Voltage_drop_tile_shows_worst_pin`: `Apply(Connected, frame with PinVoltageV {12,12,11.95,12,12,12})` → `Metrics[3].PinLabel == "Voltage Drop"`, `ValueText == "−0.05 V"`, `SubText == "worst: Pin 3"`, `Level == Blue`, `Fill ≈ 0.05/0.6`.
  - `Voltage_drop_red_over_0_6`: pin voltages with one 11.3 V → `Level == Red`, `Fill == 1`.
  - `Voltage_drop_is_dash_when_disconnected_or_zero_volts`: Disconnected, and a Connected frame with `new double[6]` volts → `ValueText == "—"`, `SubText == ""`, `Fill == 0`, `Level == Blue`.
  - `ShowTotalsLine_only_in_basic`: Basic true; Power false; All false.
  - Update the existing assertion on line ~115 (`TotalsText`) only if its name changes; keep `TotalsText` as is.
- [ ] **Step 6: Implement in `OverlayViewModel`**: add the 4th metric tile (accent `#17A9E1`), fill it in `RenderTotals` and clear it in the disconnected branch; add `ShowTotalsLine` (raise it when `Layout` changes). In `MainWindow.xaml` bind the header totals `TextBlock.Visibility` to `ShowTotalsLine`. Power/All gauge row now has 4 tiles in the existing `UniformGrid`.
- [ ] **Step 7: Run all tests** `dotnet test Wv2Overlay.sln` — expect PASS. Manual: `dotnet run --project src/Wv2Overlay`, switch Basic/Power/All; header totals only in Basic; Voltage Drop tile in Power/All.
- [ ] **Step 8: Commit** `git add src && git commit -m "Add Voltage Drop tile; drop header totals from Power and All"`

### Task 2: GPU reading model and NVAPI Core/Memory source

**Files:**
- Create: `src/Wv2Overlay/Hardware/GpuSensorReading.cs`, `src/Wv2Overlay/Hardware/NvapiThermalSource.cs`, `src/Wv2Overlay.Tests/NvapiThermalDecoderTests.cs`

**Interfaces:**
- Produces: `readonly record struct GpuSensorReading(double CoreC, double HotSpotC, double MemoryC)` with `static GpuSensorReading Unavailable` (all NaN; never use `default`); `interface IGpuSensorSource { GpuSensorReading Read(); }` (namespace `Wv2Overlay.Hardware`).
- Produces: `static class NvapiThermalDecoder { static (double CoreC, double MemoryC) Decode(int[] raw); }` and `sealed class NvapiThermalSource : IGpuSensorSource` (HotSpotC always NaN).

- [ ] **Step 1: Write failing tests** `NvapiThermalDecoderTests`:
  - `Decodes_core_and_memory`: raw `[1]=13957` (54.5 °C ×256 → `54.5*256`), `[2]=16896` → core ≈ 54.5, memory 66.0.
  - `Invalid_marker_is_nan`: `[1] = 255*256` → core NaN; `[2] = 0`→ NaN; value outside −40..150 → NaN.
  - `Short_array_is_nan`: `new int[2]` → both NaN.
- [ ] **Step 2: Run** `--filter NvapiThermalDecoderTests` — expect FAIL.
- [ ] **Step 3: Implement `Decode`** (raw / 256.0, index 1 = Core, 2 = Memory, plausibility −40..150 else NaN).
- [ ] **Step 4: Implement `NvapiThermalSource.Read()`**: P/Invoke `nvapi64.dll` export `nvapi_QueryInterface(uint)` (cdecl) and bind delegates by id: Initialize `0x0150E828`, EnumPhysicalGPUs `0xE5AC921F`, GetThermalSensors `0x65FE3AAD`. Struct `NvThermalSensors` = `{uint Version; uint Mask; int[8] Reserved; int[32] Temperatures}` (`Pack=8`, `ByValArray`), `Version = sizeof(168) | (2 << 16)`. On first call: initialise, take GPU handle 0, find the mask by setting bit i for i in 0..31 until the call fails (use the last OK mask, as LibreHardwareMonitor does; `0xFFFFFF` worked on RTX 5090). Any non-zero status, `DllNotFoundException`, `EntryPointNotFoundException`, `BadImageFormatException`, or no GPU → remember "unavailable" and return `Unavailable` forever (no retry storm). Never throw.
- [ ] **Step 5: Run tests** `dotnet test Wv2Overlay.sln` — PASS. Manual check (RTX 5090 dev machine): a temporary `Console`-free check via the Task 4 UI; values should match GPU-Z Core/Memory Temperature within ~1 °C.
- [ ] **Step 6: Commit** `git commit -m "Add GPU reading model and NVAPI Core/Memory source"`

### Task 3: GPU-Z Hot Spot source

**Files:**
- Create: `src/Wv2Overlay/Hardware/GpuZSharedMemory.cs`, `src/Wv2Overlay.Tests/GpuZSharedMemoryTests.cs`
- Modify: `docs/superpowers/specs/2026-12-21-gpu-temps-voltage-drop-custom-dashboard-design.md` (fix: sensor record is 540 bytes in every GPU-Z version seen; the `624` in the Go library is only an oversized buffer)

**Interfaces:**
- Produces: `static class GpuZSharedMemoryParser { const string MapName = "GPUZShMem"; static bool TryGetSensor(ReadOnlySpan<byte> block, string name, out double value); }` and `sealed class GpuZHotSpotSource : IGpuSensorSource` (only `HotSpotC` set).
- Layout (verified against GPU-Z 2.72.0): header 12 bytes (`uint32 version, uint32 busy, uint32 lastUpdate`), then 128 key/value records of 1024 bytes (skipped), then 128 sensor records of 540 bytes: name 256 UTF-16 chars (512 B), unit 8 UTF-16 chars (16 B), `uint32 digits`, `double value` (little-endian) at record offset 532. Total 200 204 bytes.

- [ ] **Step 1: Write failing tests** with a helper that builds a block (byte[200_204]) and writes sensor `i` (name, unit, value):
  - `Reads_hot_spot_by_exact_name`: sensor 6 `"Hot Spot"`=59.125 → true, 59.125; a sensor named `"Hot Spot #2"` alone → false.
  - `Busy_flag_set_returns_false`: busy=1 at offset 4.
  - `Missing_name_nan_or_implausible_returns_false`: absent name; value NaN; value 255; value −50.
  - `Short_or_empty_block_returns_false`: length 100, length 0.
- [ ] **Step 2: Run** `--filter GpuZSharedMemoryTests` — FAIL.
- [ ] **Step 3: Implement `TryGetSensor`** (bounds-checked, name = chars up to first NUL, ordinal-equals; accept values finite and within −40..150).
- [ ] **Step 4: Implement `GpuZHotSpotSource.Read()`**: `MemoryMappedFile.OpenExisting("GPUZShMem", MemoryMappedFileRights.Read)` per call (GPU-Z may restart), view of size 0 (whole section), copy into a `byte[]`, parse, dispose. Catch `FileNotFoundException`, `UnauthorizedAccessException`, `IOException`, `ArgumentException` → `Unavailable`. Never throw.
- [ ] **Step 5: Run tests** — PASS. Manual with GPU-Z open: Hot Spot appears (Task 4 UI); close GPU-Z → `—` within ~2 s.
- [ ] **Step 6: Commit** `git commit -m "Add GPU-Z shared-memory Hot Spot source"`

### Task 4: GPU poller, GPU tiles and wiring

**Files:**
- Create: `src/Wv2Overlay/Hardware/GpuSensorPoller.cs`, `src/Wv2Overlay.Tests/GpuSensorPollerTests.cs`
- Modify: `src/Wv2Overlay/Ui/OverlayViewModel.cs`, `src/Wv2Overlay/Ui/MainWindow.xaml`, `src/Wv2Overlay/Ui/MainWindow.xaml.cs` (`DesignHeightFor(All)` 360 → 440), `src/Wv2Overlay/App.xaml.cs`, `src/Wv2Overlay.Tests/OverlayViewModelTests.cs`

**Interfaces:**
- Consumes: `GpuSensorReading`, `IGpuSensorSource` (Tasks 2–3).
- Produces: `sealed class GpuSensorPoller : IDisposable` — ctor `(IReadOnlyList<IGpuSensorSource> sources, TimeSpan interval)`; `static GpuSensorReading Merge(IEnumerable<GpuSensorReading>)` (first non-NaN per field); `void PollOnce()`; `void Start()`; `event Action<GpuSensorReading>? Updated`.
- Produces: `OverlayViewModel.GpuTemps` (`IReadOnlyList<TileViewModel>`: `GPU Core`, `Hot Spot` with `SubText "via GPU-Z"`, `Memory`), `OverlayViewModel.ShowGpuTemps` (`Layout == All`), `void ApplyGpu(GpuSensorReading)`. Accents `#26A69A`, `#EF6C00`, `#AB47BC`; gauge max 110 °C; value text honours `Decimals` (`"63.0 °C"`).

- [ ] **Step 1: Write failing tests**: poller — `Merge_takes_first_available_per_field` (A: core 50, others NaN; B: core 60, hot 70, mem 66 → 50/70/66); `PollOnce_survives_a_throwing_source` (first source throws, second fine → `Updated` raised with second's values). VM — `Gpu_tiles_show_values_and_dashes` (core 63, hot NaN, mem 69 with Decimals 1 → `"63.0 °C"`, `"—"`, `"69.0 °C"`; hot fill 0; core fill ≈ 63/110); `Decimals_change_rerenders_gpu_tiles`; `ShowGpuTemps_only_in_all`.
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement poller and VM members**; the VM remembers the last reading so `Decimals` re-renders. Add a `GpuRow` (`Height 0` except in All, `1*`) between the temps and faults rows in `MainWindow.xaml` and set it in `ShowLayout`.
- [ ] **Step 4: Wire in `App.OnStartup`**: `new GpuSensorPoller(new IGpuSensorSource[]{ new NvapiThermalSource(), new GpuZHotSpotSource() }, TimeSpan.FromSeconds(1))`, dispatch `ApplyGpu` to the UI thread, dispose in `OnExit`.
- [ ] **Step 5: Run all tests** — PASS. Manual (All layout on the RTX 5090 machine): Core and Memory match GPU-Z; Hot Spot `—` without GPU-Z, value with it.
- [ ] **Step 6: Commit** `git commit -m "Add GPU Core/Hot Spot/Memory tiles to the All layout"`

### Task 5: Custom layout settings and component catalogue

**Files:**
- Create: `src/Wv2Overlay/Settings/CustomLayoutSettings.cs`, `src/Wv2Overlay.Tests/CustomLayoutSettingsTests.cs`
- Modify: `src/Wv2Overlay/Settings/OverlaySettings.cs`, `src/Wv2Overlay/Settings/SettingsStore.cs`

**Interfaces:**
- Produces (namespace `Wv2Overlay.Settings`): `enum OverlayLayout { Basic, Power, All, Custom = 3 }`; `record LayoutItem(string Id, int Span)`; `record CustomLayoutSettings(LayoutItem[] Items, string External1Name, string External2Name)`; `OverlaySettings` gains last parameter `CustomLayoutSettings? Custom = null`.
- Produces: `enum ComponentGroup { WvpPower, WvpTemps, GpuTemps, GpuZReadings, InfoLines }`; `record ComponentInfo(string Id, string Title, ComponentGroup Group, int DefaultSpan)`; `static class ComponentCatalog { IReadOnlyList<ComponentInfo> All; ComponentInfo? Find(string id); string GroupTitle(ComponentGroup); CustomLayoutSettings Default; CustomLayoutSettings Sanitize(CustomLayoutSettings?) }`.
- Component ids (exact) and default spans: `pins`(12), `totalCurrent`(4), `totalPower`(4), `avgVoltage`(4), `voltageDrop`(4), `onboardIn`(3), `onboardOut`(3), `external1`(3), `external2`(3), `gpuCore`(4), `gpuMemory`(4), `gpuHotSpot`(4), `totalsLine`(12), `faultLine`(12); catalogue order follows the groups in Global Constraints (Hot Spot alone in `GpuZReadings`). `Default` = `pins, totalCurrent, totalPower, avgVoltage, gpuCore, gpuMemory`, names `External 1` / `External 2`.

- [ ] **Step 1: Write failing tests** (`CustomLayoutSettingsTests`; compare fields, not record equality, because arrays compare by reference):
  - `Catalog_has_14_unique_ids_and_exact_group_titles`.
  - `Sanitize_drops_unknown_and_duplicate_ids_keeping_first`; `Sanitize_clamps_span_to_1_12` (0→1, 99→12); `Sanitize_keeps_empty_list_empty`; `Sanitize_null_gives_default`.
  - `Sanitize_names`: empty/whitespace → `External 1`/`External 2`; trimmed; 200 chars → cut to 16.
  - Store: `Custom_round_trips` (save/load via `SettingsStore`, ids, spans, names preserved); `Old_file_without_custom_loads` (JSON lacking `Custom` → `Custom == null`, other fields intact); `Layout_value_3_is_valid_custom`.
- [ ] **Step 2: Run** `--filter CustomLayoutSettingsTests` — FAIL.
- [ ] **Step 3: Implement** the types; `SettingsStore.Sanitize` applies `ComponentCatalog.Sanitize` when `Custom != null`.
- [ ] **Step 4: Run all tests** (existing `Round_trips` must still pass) — PASS.
- [ ] **Step 5: Commit** `git commit -m "Add Custom layout settings and component catalogue"`

### Task 6: Span layout maths and Custom layout view-model

**Files:**
- Create: `src/Wv2Overlay/Ui/SpanLayout.cs`, `src/Wv2Overlay/Ui/CustomLayoutViewModel.cs`, `src/Wv2Overlay.Tests/SpanLayoutTests.cs`, `src/Wv2Overlay.Tests/CustomLayoutViewModelTests.cs`
- Modify: `src/Wv2Overlay/Ui/TileViewModel.cs` (`PinLabel` becomes settable with change notification), `src/Wv2Overlay/Ui/OverlayViewModel.cs`

**Interfaces:**
- Produces: `static class SpanLayout { const int Columns = 12; static IReadOnlyList<(int Row, int Column, int Span)> Place(IReadOnlyList<int> spans); static int RowCount(IReadOnlyList<int> spans); }` — greedy left-to-right, wrap when the next span does not fit; spans clamped to 1..12.
- Produces: `CustomItemViewModel : ObservableBase` (`string Id`, `string Title`, `int Span` settable, `TileViewModel? Tile`); `CustomLayoutViewModel : ObservableBase` — ctor `(CustomLayoutSettings initial, Func<string, TileViewModel?> resolveTile)`; `ObservableCollection<CustomItemViewModel> Tiles` (tile components only, in order); `bool ShowTotalsLine`, `bool ShowFaultLine`; `string External1Name/External2Name` (settable, sanitised like Task 5, updates the matching tile's `PinLabel` in all layouts); `bool IsEnabled(string id)`; `void SetEnabled(string id, bool on)` (append at end when enabled); `void Move(int from, int to)`; `void SetSpan(string id, int span)`; `void Reset()`; `CustomLayoutSettings ToSettings()` (info lines stored in the item list too, after tiles, order irrelevant); `event Action? Changed`.
- Produces: `OverlayViewModel.Custom` (`CustomLayoutViewModel`, resolves ids to the existing tile instances: `pins` → no tile (the pins block is rendered as one item bound to `Tiles`), `totalCurrent/totalPower/avgVoltage/voltageDrop` → `Metrics`, `onboardIn/Out`, `external1/2` → `Temps`, `gpu*` → `GpuTemps`); constructor argument `CustomLayoutSettings?` (null → default); `ShowTotalsLine` is now `Layout == Basic || (Layout == Custom && Custom.ShowTotalsLine)`.

- [ ] **Step 1: Write failing tests**:
  - `SpanLayoutTests`: `{12,4,4,4}` → rows 0,1,1,1 cols 0,0,4,8; `{4,4,4,4}` → row count 2 and 4th at row 1 col 0; `{6,6,12}` → rows 0,0,1; `{0,99}` → spans clamped to 1 and 12 on rows 0 and 1; empty → `RowCount == 0`.
  - `CustomLayoutViewModelTests`: ctor with default → tile ids `pins,totalCurrent,totalPower,avgVoltage,gpuCore,gpuMemory`, both info lines off; `SetEnabled("voltageDrop", true)` appends and raises `Changed`; disabling removes; `SetEnabled("totalsLine", true)` sets `ShowTotalsLine` and does not add to `Tiles`; `Move(0, 2)` reorders; `Move` with out-of-range indices is ignored; `SetSpan("pins", 6)`; `Reset()` restores default and names; renaming `External1Name = " Cooler "` → `"Cooler"` and `OverlayViewModel.Temps[2].PinLabel == "Cooler"`; empty rename → `External 1`; `ToSettings()` → `ComponentCatalog.Sanitize` leaves it unchanged (round trip).
  - VM: `ShowTotalsLine` true in Custom only when ticked; false in Power/All.
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement** `SpanLayout`, the VMs and the `OverlayViewModel.Custom` wiring (`Custom.Changed` raises `PropertyChanged` for `ShowTotalsLine`/`ShowFaultLine`).
- [ ] **Step 4: Run all tests** — PASS.
- [ ] **Step 5: Commit** `git commit -m "Add span layout maths and Custom layout view-model"`

### Task 7: Render the Custom layout and persist it

**Files:**
- Create: `src/Wv2Overlay/Ui/SpanPanel.cs`
- Modify: `src/Wv2Overlay/Ui/MainWindow.xaml`, `src/Wv2Overlay/Ui/MainWindow.xaml.cs`, `src/Wv2Overlay/Ui/OverlayController.cs`, `src/Wv2Overlay/App.xaml.cs`, `src/Wv2Overlay.Tests/PlacementMathTests.cs` (or a new `DesignHeightTests.cs`)

**Interfaces:**
- Consumes: `SpanLayout`, `OverlayViewModel.Custom`, `OverlaySettings.Custom`, `OverlayLayout.Custom`.
- Produces: `SpanPanel : Panel` (arranges children by `SpanLayout.Place`, each row `RowHeight` px tall, attached property `SpanPanel.Span` set from `CustomItemViewModel.Span` through `ItemContainerStyle`); `MainWindow.DesignHeightFor(OverlayLayout layout, int customRows = 0, bool customFaultLine = false)` → for Custom: `40 + customRows * 78 + (customFaultLine ? 26 : 0) + 8` (min 150 so an empty layout keeps a usable window).

- [ ] **Step 1: Write failing tests** `DesignHeightFor`: Basic 150, Power 240, All 440, Custom with 0 rows → 150, 3 rows no fault line → 282, 3 rows + fault line → 308.
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement `DesignHeightFor`** (update `ShowLayout` to call it with `vm.Custom` rows/fault line and subscribe to `Custom.Changed` → `ShowLayout(resize: true)`).
- [ ] **Step 4: Implement `SpanPanel` and the Custom region in `MainWindow.xaml`**: a `Grid` region visible only when `Layout == Custom`, replacing the pins/metrics/temps/GPU rows: an `ItemsControl` over `Custom.Tiles` using `SpanPanel`; the `pins` item template shows the six `Tiles` with the existing `TileTemplate` in a `UniformGrid Rows=1`; every other item uses `MetricTileTemplate`; below it the fault line row (`Visibility` = `Custom.ShowFaultLine`) reusing `Faults` and `FaultTemplate`. The header totals `TextBlock` already follows `ShowTotalsLine`.
- [ ] **Step 5: Persistence**: `OverlayController.Snapshot()` passes `_vm.Custom.ToSettings()`; `Custom.Changed` → `SaveNow()`; add `OverlayLayout.Custom` to the layout menu items (text `Custom`); `App.xaml.cs` passes `settings.Custom` into the `OverlayViewModel` constructor and uses `DesignHeightFor(layout, rows, faultLine)` for the saved-height sanity check.
- [ ] **Step 6: Run all tests** — PASS. Manual: choose Custom from the menu → default six tiles; resize keeps proportions; restart restores Custom. Ticking is done in Task 8, so temporarily edit `settings.json` to try spans and the fault line.
- [ ] **Step 7: Commit** `git commit -m "Render and persist the Custom layout"`

### Task 8: Layout editor (picker, drag and drop, size buttons, rename)

**Files:**
- Create: `src/Wv2Overlay/Ui/LayoutEditorWindow.xaml`, `src/Wv2Overlay/Ui/LayoutEditorWindow.xaml.cs`
- Modify: `src/Wv2Overlay/Ui/MainWindow.xaml`, `src/Wv2Overlay/Ui/MainWindow.xaml.cs`, `src/Wv2Overlay/Ui/OverlayController.cs`, `src/Wv2Overlay/Ui/OverlayViewModel.cs`, `src/Wv2Overlay.Tests/CustomLayoutViewModelTests.cs`

**Interfaces:**
- Consumes: `CustomLayoutViewModel` API from Task 6, `ComponentCatalog.All/GroupTitle`.
- Produces: `OverlayViewModel.IsEditing` (`bool`, settable); menu item `Edit layout…` (switches to Custom first); `LayoutEditorWindow(CustomLayoutViewModel vm)`.

- [ ] **Step 1: Write failing VM tests**: `Editing_flag_raises_property_changed`; `Grouped_catalogue_lists_groups_in_order` (a pure helper `ComponentCatalog.Groups()` returning `(ComponentGroup, IReadOnlyList<ComponentInfo>)` in the order of Global Constraints, Hot Spot alone in `GpuZReadings`).
- [ ] **Step 2: Run** — FAIL.
- [ ] **Step 3: Implement `LayoutEditorWindow`**: dark, small, topmost tool window; one section per group (header text = `GroupTitle`, small caps style), a `CheckBox` per component bound through `IsEnabled/SetEnabled`, a `TextBox` instead of the label for External 1/2 (bound to `External1Name/External2Name`), `Reset` and `Done` buttons. `Done` (or closing) sets `IsEditing = false`. Opened by `Edit layout…`; sets `IsEditing = true`, forces unlock (`ClickThrough.Set(window, false)`) and restores the user's previous lock state on Done.
- [ ] **Step 4: Drag and drop and size buttons in `MainWindow`**: while `IsEditing`, each Custom item shows a dashed outline and small S / M / L buttons (`SetSpan` 3 / 6 / 12); mouse-move with left button starts `DragDrop.DoDragDrop` carrying the item's index; `Drop` on another item calls `Move(from, to)`. `OnPanelMouseDown` (window drag) must be skipped when the press starts on a Custom item while editing. Info lines are not in `Tiles`, so they cannot be dragged.
- [ ] **Step 5: Run all tests** — PASS. Manual: Edit layout… opens the picker; tick/untick updates the overlay live; drag a tile onto another reorders; S/M/L resize; rename External 1 shows in the tile and in the All layout; Totals line appears in the header and Fault line at the bottom; Done saves; restart restores.
- [ ] **Step 6: Commit** `git commit -m "Add Custom layout editor with drag and drop"`

### Task 9: Docs

**Files:**
- Modify: `README.md`, `docs/changelog/changelog.md`

- [ ] **Step 1: README**: describe the new Voltage Drop tile (reference 12.000 V, thresholds), the GPU tiles (Core and Memory need no extra software; **Hot Spot requires GPU-Z to be running**, and GPU-Z's shared-memory layout is unofficial), the Custom layout and editor, and that Power/All no longer show the header totals. Add screenshots after a manual run (file names `overlay-custom.png`, updated `overlay-power.png`/`overlay-all.png`).
- [ ] **Step 2: Changelog**: add an entry in the existing format of `docs/changelog/changelog.md`.
- [ ] **Step 3: Run all tests** `dotnet test Wv2Overlay.sln` — PASS; build the single-file exe with the README's `dotnet publish` command and confirm it is still a single small file.
- [ ] **Step 4: Commit** `git commit -m "Document new tiles and Custom layout"`
