# GPU temps, voltage drop and a Custom dashboard — design

Status: DRAFT v2, awaiting approval. Mockup: `docs/mockups/custom-dashboard.html`.

## Intent
Users want to verify from the overlay that the card and its 12V-2x6 connector run healthy: GPU-Z-style
temperatures, a voltage-droop indicator, and a dashboard they can arrange themselves.

## Goals
1. Power and All layouts: remove the "Total I / Total P / Avg V" header text (the tiles already show it).
2. **Voltage Drop tile** (Power, All, Custom).
3. **GPU tiles**: Core, Memory (direct from driver); Hot Spot (needs GPU-Z running).
4. **Custom layout**: tick/untick components, drag to reorder, S/M/L width, rename External 1/2; persisted.

## Non-goals
AMD/Intel GPU temps (v1 is NVIDIA only); VRM temp; unpacking GPU-Z or kernel-driver register access; free-form pixel positioning;
history graphs.

## Findings (RTX 5090, driver 621.47, 2026-12-21)
| Value | Direct NVAPI `GetThermalSensors` (id 0x65FE3AAD) | GPU-Z shared memory | Notes |
|---|---|---|---|
| Core temp | yes, index 1 (54.5 °C) | yes | matches |
| Memory temp | yes, index 2 (66.00 °C) | yes (66.0) | matches GPU-Z exactly |
| Hot Spot | **no** | yes (59.1) | NVIDIA removed it from public NVAPI on RTX 50; others read GPU registers via a kernel driver |
| 16-pin voltage / power | no | yes (12.1 V / 49.9 W) | no public source; LHM only does ASUS Astral per-pin |
| VRM temp | no | not shown | dropped |
GPU-Z publishes a shared-memory block `GPUZShMem` (header 12 bytes, 128 key/value records of 1024 bytes, then 128 sensor
records). Sensor record size differs by GPU-Z version (540 bytes on 2.72.0, 624 in the `hotafrika/gpuz-reader` Go library).
Not used: unpacking GPU-Z, kernel-driver register access (admin, installer, can hang the GPU), LibreHardwareMonitorLib
(too heavy, doesn't give Hot Spot on Blackwell). The WireView gives per-pin voltage (`SensorFrame.PinVoltageV`, parsed, unused by UI).

## Decision (user, 2026-12-21)
Hot Spot is included and **requires GPU-Z running**; Core and Memory do not. 16-Pin Voltage/Power were dropped (user: they duplicate Avg Voltage / Total Power).

## Approaches (GPU data source)
A. LibreHardwareMonitorLib: heavy, no Hot Spot/16-pin on Blackwell. Rejected.
B. NVAPI/NVML only: tiny, no GPU-Z, but no Hot Spot or 16-pin values.
C. Kernel-driver register access (Hot Spot): admin + driver + GPU-hang risk. Rejected.
D. **Chosen:** B for Core/Memory plus GPU-Z shared memory for Hot Spot; those components live in the
   "GPU Readings (GPU-Z required)" group of the component list and carry a "via GPU-Z" tile sub-label.

## Design
- **Exactly three GPU values**, nothing else: Core temp, Memory temp, Hot Spot temp. Polled ≤1 Hz; `double.NaN` when unavailable.
  - Core and Memory: P/Invoke `nvapi64.dll` `nvapi_QueryInterface` (Initialize 0x0150E828, EnumPhysicalGPUs 0xE5AC921F,
    GetThermalSensors 0x65FE3AAD, struct version 2, size 168). Core = T[1]/256, Memory = T[2]/256. Verified on RTX 5090 only;
    other cards show "—" until verified. Value 255.0 means invalid, shown as "—".
  - Hot Spot: read from GPU-Z's shared memory `GPUZShMem` (read-only). Sensor record is 540 bytes (the 624 in the `hotafrika/gpuz-reader` Go library is only an oversized buffer);
    validate names/values; skip a frame while the `busy` flag is set; missing block = GPU-Z not running.
    Layout is unofficial: any validation failure yields "—", never a crash.
- **Tiles with no data** show "—" and an empty gauge (same as disconnected). In the component list, Hot Spot sits in its own group headed "GPU Readings (GPU-Z required)" (Core and Memory are in a separate "GPU temps (NVIDIA driver)" group). The WireView groups are headed "Power connector (WVP2)" and "Onboard / external temps (WVP2)" so users can see which device each value comes from; tiles carry a small "via GPU-Z" sub-label.
- **Voltage Drop** = 12.000 V − lowest WireView pin voltage. Shows `−0.xx V` and "worst: Pin N". Yellow > 0.30 V, red > 0.60 V,
  gauge full at 0.60 V (thresholds are proposals).
- **Layouts**: `OverlayLayout` gains `Custom`. Power/All lose the header "Total I / Total P / Avg V" text (`TotalsText` removed)
  and gain Voltage Drop (Power, All) and Core, Memory, Hot Spot (All).
- **Custom layout**: component catalogue (id, title, default span, template): 6 pins, Total Current, Total Power, Avg Voltage,
  Voltage Drop, Onboard In/Out, External 1/2 (renameable), Core, Memory, Hot Spot, Totals line (rendered in the header, right of the GPU name, as in Basic) and Fault status line (pinned to the bottom, as in All); these two are not draggable tiles and keep their original positions. Settings store `CustomLayout: [{id, span}]` (list order = order, presence = visible) and
  `ExternalNames` in `settings.json`; old files load unchanged. Rendered on a 12-column grid via a template selector.
  Editing: "Edit layout…" menu item opens a checkbox list (+ rename boxes); while editing, tiles are drag sources/targets
  (WPF `DragDrop`) with S/M/L width buttons; Done saves. Editing forces unlocked.

## Constraints
Existing behaviour kept: always-on-top, own resize handles, scale-based sizing, no exe size regression without saying so.

## Testing
Unit tests for voltage-drop calc/levels, settings round-trip (including old files), layout ordering/visibility, and
provider NaN handling via a fake `IGpuTempSource`. Manual check on hardware for GPU tiles.

## Open decisions
1. Voltage Drop thresholds (0.30 V yellow / 0.60 V red) are proposals.
2. Phasing suggestion: (1) header cleanup + Voltage Drop, (2) GPU sensors, (3) Custom layout.
3. README must state that Hot Spot and tile requires GPU-Z running, and that GPU-Z's layout is unofficial.
