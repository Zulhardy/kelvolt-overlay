# wvp2-overlay

A standalone pin overlay for Wireview Pro 2.

A small always-on-top window that shows the six per-wire currents (Pin 1 – Pin 6) of a
Thermal Grizzly **WireView Pro II**, the GPU name, and the connection status.
It reads the device directly over USB serial, so **WireView2 (WV2) does not need to be
running** — but the two can run side by side.

## Run

```powershell
dotnet run --project src/Wv2Overlay
```

or build and start `src/Wv2Overlay/bin/Release/net5.0-windows/Wv2Overlay.exe`.

Requires Windows and the .NET 5 desktop runtime.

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
