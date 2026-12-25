# Technical notes

For anyone who wants to build KelVolt, or know exactly what it does with the hardware.

## Build from source

Requires the .NET 10 SDK on Windows.

```powershell
dotnet run --project src/Wv2Overlay
```

The repository holds a placeholder app icon, so your own build looks a little different from the released app.

Build the single-file exe into `dist/small/`:

```powershell
dotnet publish src/Wv2Overlay/Wv2Overlay.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o dist/small
```

To ship one exe that needs no runtime at all, use `--self-contained true` with
`-p:IncludeNativeLibrariesForSelfExtract=true` (about 150 MB).

## How it works

- **Device:** STM32 USB CDC serial (VID_0483 / PID_5740), 115200 8N1. One command byte, fixed reply.
  The overlay sends only `0x01` (vendor data, once per connection) and `0x04` (sensor values, every 500 ms).
  It never sends configuration, calibration, flash or firmware commands.
- **Sharing with WireView2 (WV2):** each read takes WV2's shared lock (`Global\Access_USB_Sensors`), opens the port, reads, closes.
  If WV2 holds the lock the cycle is skipped; after 3 missed cycles the tiles show "—" and the status turns red.
  Whether WV2's window is hidden or minimised does not matter; the overlay does not read it.
- **Supported WireViews:** vendor `0xEF`, products `5` to `8`; other devices show "Unsupported device".
- **Pin sensors of graphics cards:** one 24-byte read a second through the NVIDIA driver (`nvapi64.dll`), only on cards whose PCI subsystem ID is on the list. It never writes to the card.
- **Drawing:** nothing is redrawn while the overlay is hidden.

## Known limits

All minor; none affect normal use.

- If the tray icon is unavailable (hidden, Explorer restarted) while the overlay is **locked**, click the padlock in the title bar or use the lock hotkey (Ctrl+Alt+L by default).
- A hand-edited `settings.json` with missing fields falls back to tiny/transparent values instead of defaults.
- At very small window sizes the text can overlap neighbouring tiles.
- On mixed-DPI multi-monitor setups the overlay is bitmap-scaled on non-primary monitors.
- A non-WireView device that reuses the WireView's COM port number would receive one read-only command byte.
- An unsupported device on the same USB ID is re-checked every 500 ms (read-only, harmless).
- Pin order is assumed to match the device's sensor order (Pin 1 = first sensor). Confirm against the physical connector.

## Change history

See the [changelog](../changelog/changelog.md) and [bug fixes](../changelog/bugfixes.md).
