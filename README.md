# wvp2-overlay

A standalone pin overlay for the Thermal Grizzly **WireView Pro II**.

A small always-on-top window showing the six per-wire currents, total current, power, voltage and temperatures, plus
GPU temperatures and clocks. It reads the device directly over USB serial, so WireView2 does not need to be running.

> **Disclaimer:** this is an independent, unofficial project. It is not affiliated with,
> endorsed by, approved by or in any way connected to Thermal Grizzly. "Thermal Grizzly",
> "WireView" and related names belong to their respective owners and are used here only to
> describe which device the overlay works with. Use it at your own risk.

## Download and run

Download `Wv2Overlay.exe` from the repository's **Releases** page and run it. It needs 64-bit Windows 10/11 and the
**.NET 10 Desktop Runtime**. The exe is not code-signed, so Windows SmartScreen or antivirus may warn about it.

- Right-click the overlay or the tray icon for layouts, appearance, hotkeys and quit.
- GPU Hot Spot temperature needs GPU-Z, HWiNFO64 or AIDA64 running (pick one under **Hot Spot source**).
- Games must run in borderless or windowed fullscreen; the overlay cannot draw over exclusive fullscreen.
- Settings are saved in `%APPDATA%\wv2-overlay\settings.json`.

## Build from source

Requires the .NET 10 SDK on Windows.

```powershell
dotnet run --project src/Wv2Overlay
```

Build the single-file exe into `dist/small/`:

```powershell
dotnet publish src/Wv2Overlay/Wv2Overlay.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o dist/small
```

Change history: [`docs/changelog/`](docs/changelog/). Licence: [MIT](LICENSE).
