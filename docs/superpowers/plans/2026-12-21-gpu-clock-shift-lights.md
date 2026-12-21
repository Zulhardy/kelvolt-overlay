# GPU Clock Shift-Light Boxes Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two Custom-layout boxes, GPU core clock and memory clock, drawn as race-dash shift lights.

**Architecture:** A new `NvmlClockSource` feeds two new fields of `GpuSensorReading` through the existing poller. `OverlayViewModel` exposes two `ClockTileViewModel`s, which the Custom layout draws with a new `DialTileTemplate` built around a small `ShiftLightArc` element.

**Tech Stack:** C#, .NET 10, WPF, xUnit, NVML (`nvml.dll`).

**Spec:** `docs/superpowers/specs/2026-12-21-gpu-clock-shift-lights-design.md`

## Global Constraints

- Ids `gpuCoreClock`, `gpuMemoryClock`; titles "GPU Core clock", "GPU Memory clock"; group `ComponentGroup.GpuTemps`; default span 4.
- Only in Custom layouts. `ComponentCatalog.Default` does not change.
- 24 segments over 240 degrees (-120 to +120, 0 = up).
- Core: max 3500 MHz, red above 3100. Memory: max 2000 MHz, red above 1800. Yellow above 72% of max.
- Lit colour: core `#26A69A`, memory `#AB47BC`; yellow `#F2C200`; red `#E5483B`; unlit `#0E1B23`.
- Unavailable: text "—", no lit segments.
- Memory MHz shown = NVML memory clock / 8.
- No new packages.

## Review Focus

- No `nvml.dll` or no NVIDIA GPU: both boxes show "—", the app keeps running (Task 1).
- A clock above the dial maximum (overclock): all 24 lit, number shows the real value (Task 2).
- Driver call fails for one poll (driver update, sleep/resume): dash for that poll, recovers on the next (Task 1).
- WireView disconnected: clock boxes keep updating (Task 2).
- Small (S) box or short overlay: dial shrinks without clipping the title (Task 3, checked by eye).

Known limit, no test: the /8 conversion is right for GDDR7 and GDDR6X. Plain GDDR6 cards would read half of GPU-Z's figure.

---

### Task 1: Read the clocks from the driver

**Files:**
- Create: `src/Wv2Overlay/Hardware/NvmlClockSource.cs`
- Modify: `src/Wv2Overlay/Hardware/GpuSensorReading.cs`, `src/Wv2Overlay/Hardware/GpuSensorPoller.cs` (`Merge`), `src/Wv2Overlay/App.xaml.cs:68`
- Test: `src/Wv2Overlay.Tests/NvmlClockSourceTests.cs`, `src/Wv2Overlay.Tests/GpuSensorPollerTests.cs`

**Interfaces:**
- Produces: `GpuSensorReading(double CoreC, double HotSpotC, double MemoryC, double CoreMHz = double.NaN, double MemoryMHz = double.NaN)`
- Produces: `public sealed class NvmlClockSource : IGpuSensorSource` with a public parameterless constructor and `NvmlClockSource(Func<int, double> readRawMHz)`; the argument is the NVML clock type (0 graphics, 2 memory), NaN means failed.

- [ ] **Step 1: Write the failing tests**

```csharp
// NvmlClockSourceTests.cs
[Fact]
public void Memory_is_divided_by_8_and_temps_stay_unavailable()
{
    var r = new NvmlClockSource(type => type == 0 ? 2850 : 14001).Read();
    Assert.Equal(2850, r.CoreMHz);
    Assert.Equal(1750.125, r.MemoryMHz);
    Assert.True(double.IsNaN(r.CoreC) && double.IsNaN(r.HotSpotC) && double.IsNaN(r.MemoryC));
}

[Fact]
public void A_failed_read_recovers_on_the_next_one()
{
    bool fail = true;
    var source = new NvmlClockSource(_ => fail ? double.NaN : 800);
    Assert.True(double.IsNaN(source.Read().CoreMHz));
    fail = false;
    Assert.Equal(800, source.Read().CoreMHz);
}

[Fact]
public void A_missing_driver_gives_NaN_and_does_not_throw()
{
    var r = new NvmlClockSource(_ => throw new DllNotFoundException()).Read();
    Assert.True(double.IsNaN(r.CoreMHz) && double.IsNaN(r.MemoryMHz));
}

// GpuSensorPollerTests.cs
[Fact]
public void Merge_carries_clocks()
{
    var merged = GpuSensorPoller.Merge(new[] { new GpuSensorReading(50, N, N), new GpuSensorReading(N, N, N, 2850, 1750) });
    Assert.Equal(new GpuSensorReading(50, N, N, 2850, 1750), merged);
}
```

- [ ] **Step 2:** Run `dotnet test Wv2Overlay.sln`. Expected: build FAILS, `NvmlClockSource` not found.
- [ ] **Step 3: Implement.** The public constructor binds `nvmlInit_v2`, `nvmlDeviceGetHandleByIndex_v2` (index 0) and `nvmlDeviceGetClockInfo` from `nvml.dll`, initialising lazily on first read and returning NaN on a non-zero status. `Read` catches the same interop exceptions as `NvapiThermalSource.Read` and, after one, stays unavailable. Add the two fields to `Merge`. Add `new NvmlClockSource()` to the poller's source array.
- [ ] **Step 4:** Run `dotnet test Wv2Overlay.sln`. Expected: all PASS.
- [ ] **Step 5:** Commit: `Read GPU core and memory clocks from the NVIDIA driver`

### Task 2: Catalogue entries and view models

**Files:**
- Create: `src/Wv2Overlay/Ui/ClockTileViewModel.cs`
- Modify: `src/Wv2Overlay/Ui/TileViewModel.cs` (unseal), `src/Wv2Overlay/Ui/OverlayViewModel.cs`, `src/Wv2Overlay/Settings/CustomLayoutSettings.cs`
- Test: `src/Wv2Overlay.Tests/OverlayViewModelTests.cs`, `src/Wv2Overlay.Tests/CustomLayoutSettingsTests.cs`

**Interfaces:**
- Consumes: `GpuSensorReading.CoreMHz`, `.MemoryMHz`
- Produces: `public sealed class ClockTileViewModel : TileViewModel` with `ClockTileViewModel(string title, Brush accent, double max, double redAbove)`, `double Max`, `double RedAbove`, `double MHz` (notifying, NaN initially). `ValueText` is the whole number without unit, or "—".
- Produces: `OverlayViewModel.Clocks` (`IReadOnlyList<ClockTileViewModel>`, core then memory).

- [ ] **Step 1: Write the failing tests**

```csharp
// OverlayViewModelTests.cs
[Fact]
public void Clocks_show_whole_MHz_even_when_disconnected()
{
    var vm = new OverlayViewModel();
    vm.ApplyGpu(new GpuSensorReading(double.NaN, double.NaN, double.NaN, 3600, 1750.125));
    vm.Apply(LinkState.Disconnected, null);
    Assert.Equal("3600", vm.Clocks[0].ValueText);
    Assert.Equal(3600, vm.Clocks[0].MHz);
    Assert.Equal("1750", vm.Clocks[1].ValueText);
    vm.ApplyGpu(GpuSensorReading.Unavailable);
    Assert.Equal("—", vm.Clocks[0].ValueText);
    Assert.True(double.IsNaN(vm.Clocks[0].MHz));
}

[Fact]
public void Clock_boxes_follow_box_opacity_and_overrides()
{
    var vm = new OverlayViewModel(new CustomLayoutSettings(new[] { new LayoutItem("gpuCoreClock", 4, 0.25) }, "a", "b")) { TileOpacity = 0.5 };
    Assert.Equal(0.5, vm.Clocks[0].BoxOpacity);
    vm.Layout = OverlayLayout.Custom;
    Assert.Equal(0.25, vm.Clocks[0].BoxOpacity);
    Assert.Equal(0.5, vm.Clocks[1].BoxOpacity);
    Assert.Same(vm.Clocks[0], vm.Custom.Tiles[0].Tile);
}
```

In `CustomLayoutSettingsTests`: rename the count test to `Catalog_has_15_unique_ids_and_exact_group_titles`, change both 13s to 15, change the `GpuTemps` title to `"GPU temps and clocks (NVIDIA driver)"`.

- [ ] **Step 2:** Run `dotnet test Wv2Overlay.sln`. Expected: build FAILS, `Clocks` not found.
- [ ] **Step 3: Implement.** Titles on the tiles are "GPU Clock" and "Memory Clock". Resolve the two ids in `ResolveTile`, include `Clocks` in all of `ApplyBoxOpacity`, render them in `RenderGpu`.
- [ ] **Step 4:** Run `dotnet test Wv2Overlay.sln`. Expected: all PASS.
- [ ] **Step 5:** Commit: `Add core and memory clock components`

### Task 3: Draw the shift lights

**Files:**
- Create: `src/Wv2Overlay/Ui/ShiftLightArc.cs`
- Modify: `src/Wv2Overlay/Ui/MainWindow.xaml`, `docs/changelog/changelog.md`
- Test: `src/Wv2Overlay.Tests/ShiftLightArcTests.cs`, `src/Wv2Overlay.Tests/MainWindowSmokeTests.cs`

**Interfaces:**
- Consumes: `ClockTileViewModel.MHz`, `.Max`, `.RedAbove`, `.Accent`, `.ValueText`
- Produces: `public sealed class ShiftLightArc : FrameworkElement` with render-affecting dependency properties `Value`, `Max`, `RedAbove` (double) and `LitBrush` (Brush); `enum SegmentState { Off, Lit, Yellow, Red }`; `static SegmentState Segment(int index, double value, double max, double redAbove)`; `const int Segments = 24`.

- [ ] **Step 1: Write the failing tests**

```csharp
[Theory]
[InlineData(0, 3500, SegmentState.Lit)]      // first segment at full scale
[InlineData(17, 3500, SegmentState.Yellow)]  // 18/24 = 0.75
[InlineData(23, 3500, SegmentState.Red)]     // 24/24 above 3100/3500
[InlineData(23, 5000, SegmentState.Red)]     // past the maximum
[InlineData(12, 1750, SegmentState.Off)]     // half scale lights 0..11
[InlineData(11, 1750, SegmentState.Lit)]
[InlineData(0, double.NaN, SegmentState.Off)]
public void Segment_states(int index, double value, SegmentState expected)
    => Assert.Equal(expected, ShiftLightArc.Segment(index, value, 3500, 3100));
```

Lit count is `round(24 * clamp(value / max, 0, 1))`; colour of segment `i` depends on `f = (i + 1) / 24`: red if `f > redAbove / max`, else yellow if `f > 0.72`, else lit.

Smoke test: following `MainWindowSmokeTests`, show a Custom layout containing `gpuCoreClock` and `gpuMemoryClock`, apply a reading, and assert two `ShiftLightArc` elements exist in the visual tree.

- [ ] **Step 2:** Run `dotnet test Wv2Overlay.sln`. Expected: build FAILS, `ShiftLightArc` not found.
- [ ] **Step 3: Implement.** `OnRender` draws 24 stroked arcs with a 3 degree gap, design radius 66 and thickness 12 (as the mockup). `DialTileTemplate` in `MainWindow.xaml`: same box, background opacity, content opacity and edit-mode margins as `MetricTileTemplate`; title at the top; below it a `Viewbox` (Uniform) holding the arc with the number (32, bold italic) and "MHz" (11, `#B9C9D9`) in its centre. In the Custom item template, a `DataTrigger` for `Tile` being a `ClockTileViewModel` (expose `bool IsDial` on `TileViewModel`) switches `OneTile.ContentTemplate` to `DialTileTemplate`. Add one changelog line.
- [ ] **Step 4:** Run `dotnet test Wv2Overlay.sln`. Expected: all PASS.
- [ ] **Step 5: Check by eye.** Run the app, tick both boxes, screenshot at S, M and L and in edit mode. Expected: matches mockup B, no clipped title or number; memory clock agrees with GPU-Z if it is open.
- [ ] **Step 6:** Commit: `Draw the clock boxes as shift lights`
