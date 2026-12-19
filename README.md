# wvp2-overlay

A standalone pin overlay for Wireview Pro 2.

A small always-on-top window that shows the six per-wire currents (Pin 1 – Pin 6) of a
Thermal Grizzly **WireView Pro II**, the GPU name, and the connection status.
It reads the device directly over USB serial, so **WireView2 (WV2) does not need to be
running** — but the two can run side by side.

## Download and run

Download `Wv2Overlay.exe` from the repository's **Releases** page and double-click it.
It is a single self-contained file (about 144 MB, the .NET runtime is inside): nothing to install.
It runs on 64-bit Windows 10/11.

- The first launch unpacks a few small files to your Temp folder, so it can take a second or two.
- The exe is not code-signed, so Windows SmartScreen may warn about an unknown publisher:
  choose **More info → Run anyway**.
- A tray icon appears (three small blue bars); right-click it for the menu.

## Build from source

Requires the .NET 5 SDK (or newer) on Windows.

```powershell
dotnet run --project src/Wv2Overlay
```

Build the single-file release exe into `dist/release/`:

```powershell
dotnet publish src/Wv2Overlay/Wv2Overlay.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=none -p:DebugSymbols=false -o dist/release
```

## Use

- **Move:** drag anywhere on the overlay. **Resize:** drag any edge or corner; text and tiles scale.
  The overlay always stays fully inside a monitor's working area and never snaps or maximizes.
- **Right-click** the overlay or the tray icon for the menu: hide/show, lock (click-through),
  opacity, decimals (1–3), GPU name on/off, reset position & size, quit.
- **Colours:** blue normally, **yellow above 9.5 A**, **red above 10 A** (per wire).
- **Locked** means mouse clicks pass through the overlay. Unlock it from the **tray icon** menu.
- Left-click the tray icon to hide/show.
- Settings are saved to `%APPDATA%\wv2-overlay\settings.json`. Delete that file to reset everything.

## How it works

- Device: STM32 USB CDC serial (VID_0483 / PID_5740), 115200 8N1. One command byte, fixed reply.
  The overlay sends only `0x01` (vendor data, once per connection) and `0x04` (sensor values, every 500 ms).
  It never sends configuration, calibration, flash or firmware commands.
- Sharing: each read takes WV2's shared lock (`Global\Access_USB_Sensors`), opens the port, reads, closes.
  If WV2 holds the lock the cycle is skipped; after 3 missed cycles the tiles show "—" and the status turns red.
- Only the WireView **Pro II** (vendor `0xEF`, product `5`) is supported; other devices show "Unsupported device".

## Develop

```powershell
dotnet build
dotnet test
```

- `tools/capture-frame.ps1` captures one raw sensor frame (read-only) — used for the test fixture.
- Change history: `docs/changelog/`.

## Known limits and deferred items

From the final review (all minor, none affect normal use):

- After swapping to a different GPU of the same vendor, the header may still show the old GPU name (Windows keeps stale driver entries). Hide it from the tray menu if so.
- If the tray icon is unavailable (hidden, Explorer restarted) while the overlay is **locked**, it cannot be unlocked; delete `%APPDATA%\wv2-overlay\settings.json` to reset.
- A hand-edited `settings.json` with missing fields falls back to tiny/transparent values instead of defaults.
- At very small window sizes the text can overlap neighbouring tiles.
- On mixed-DPI multi-monitor setups the overlay is bitmap-scaled on non-primary monitors.
- A non-WireView device that reuses the WireView's COM port number would receive one read-only command byte.
- On exit while the device is stalled, a background thread may throw (no data loss).
- A non-Pro-II device on the same USB ID is re-checked every 500 ms (read-only, harmless).

- Pin order is assumed to match the device's sensor order (Pin 1 = first sensor). Confirm against the physical connector.
- Hidden or minimised-to-tray WV2 is irrelevant; the overlay does not read WV2's window.
