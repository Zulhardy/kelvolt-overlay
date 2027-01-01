# KelVolt Overlay

**Heat, volts and frames, in game.** Overlays that stays on top of your game. It shows your graphics card's power cable, temperatures and FPS while you play on Windows.

![Four overlays on a desktop: a slim bar of graphics card readings, a column of CPU and power readings, tiles with pin current, FPS, frame time and temperatures, and a line of text readings](docs/images/overlay-hero.jpg)

![The same four overlays with see-through backgrounds, so the desktop shows through the tiles](docs/images/overlay-transparent.jpg)

**[Download](https://github.com/Zulhardy/kelvolt-overlay/releases)** · **[User guide](docs/guide/user-guide.md)** · **[What's new in 2.0.0](#new-in-200)**

## What it does

- **Watches your 12VHPWR pins.** See the current in each of the six wires. The colour turns yellow above 9.5 A and red above 10 A. This needs a Thermal Grizzly WireView Pro II or Asus ASTRAL cards with built in pin sensors.
- **Works without a WireView too.** You still get FPS, graphics card, CPU and memory readings. It works with NVIDIA, AMD and Intel cards.
- **Looks the way you want.** Show tiles, a slim bar or plain text, in up to four overlays, on any monitor.
- **Changes with your game.** Tick your installed games and give them their own overlay.
- **Warns you.** A reading can pulsate or sound a chime past its limit, and the overlay can stay hidden until then.

![Six tiles with the current in each wire, above total power, total current, average voltage and imbalance](docs/images/overlay-wireview.png)

The pictures show example readings.

## Get started

1. Download `KelVolt.exe` from the [Releases page](https://github.com/Zulhardy/kelvolt-overlay/releases) and run it. You need 64-bit Windows 10 or 11.
2. If Windows asks for the **.NET Desktop Runtime**, click **Download it now** and install it. Then start KelVolt again. You only do this once.
3. If the overlay says **Set up FPS**, click it and follow the steps. Windows asks for permission once.
4. Drag the overlay where you want it. Then press **Ctrl+Alt+L** to lock it, so it doesn't move while you play.

Windows or your antivirus may warn about an unknown publisher. This is because the app is not code-signed.

**Set your game to borderless or windowed fullscreen.** The overlay cannot show on top of a game in *exclusive* fullscreen. You can also put it on a second monitor.

## Everyday use

| To | Do this |
|---|---|
| Lock or unlock | Press **Ctrl+Alt+L** |
| Show or hide | Press **Ctrl+Alt+O**, or click the tray icon |
| Hide or show one overlay | Press **Ctrl+Alt+1** to **4** |
| Open Settings | Press **Ctrl+Alt+S**, or double-click the tray icon |
| Next overlay | Press **Ctrl+Alt+N** |
| More or less see-through | Press **Ctrl+Alt+PageUp** or **PageDown**; add **Shift** for the tiles |
| Alarm sound, alerts, Tiles/Bar/Text line | Press **Ctrl+Alt+Shift+M**, **Ctrl+Alt+W** or **Ctrl+Alt+T** |
| Choose what it shows | Click the wrench beside it, then **Readings** |
| Switch to another overlay | Right-click it, then **Your overlays** |
| Change anything else | Right-click it, then **Settings…** |

If the overlay is locked, right-click the tray icon instead.

## New in 2.0.0

- **Up to four overlays**, each with its own menu. Drag a tile away to make a new one.
- **An overlay for each game.** Tick your games in the list of installed ones.
- **A new KelVolt window**, and menus like those of Windows 11, dark or light.
- **A first start, guided lessons** and a new Help with moving pictures.
- **Alarms you can see and hear**, and up to 20 designs per reading.
- **Start with Windows**, and export and import of your settings.
- **More hardware**: WireView II, the card's fans, and pin sensors on some ASUS ROG and Cooler Master cards ([which ones](docs/guide/readings-and-cards.md#which-wireviews-and-cards-work)). We have not tried these on real devices yet.

The presets of 1.11 are gone. One you changed or use stays as your own overlay.

## Learn more

- [User guide](docs/guide/user-guide.md): overlays, designs, games, alerts and hotkeys
- [Readings and supported cards](docs/guide/readings-and-cards.md): what works with your hardware, and how to get GPU Hotspot Temp
- [Technical notes](docs/guide/technical-notes.md): how to build it, how it reads the device, known limits
- [Changelog](docs/changelog/changelog.md): every change, old and new

**Do I need the WireView2 app?** No. KelVolt reads the WireView by itself over USB. You can run both at the same time.

**Coming from WV2 Overlay?** That was the app's name up to version 1.7.0. Quit the old app, run `KelVolt.exe` and delete `Wv2Overlay.exe`. You keep your settings and overlays.

## Support the project

KelVolt Overlay is free and open source. If it is useful to you, you can [leave a tip on Ko-fi](https://ko-fi.com/zulhardy).
Tips are optional, unlock nothing, and go to the author, not to Thermal Grizzly.

## Credits

- [**RTXLens**](https://github.com/Codeh4ck/RTXLens) by **Codeh4ck** showed which graphics cards have pin sensors and how to read them. KelVolt's code for it is its own.
- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) and [wireview-linux](https://github.com/emaspa/wireview-linux) document what the WireView models send.

## Disclaimer

This is an independent, unofficial project. It is not affiliated with, endorsed by, approved by or in any way connected to Thermal Grizzly.
"Thermal Grizzly", "WireView" and related names belong to their respective owners and are used here only to describe which device the overlay
works with. Use it at your own risk.

## License & Branding

The source code in this repository is licensed under the MIT License. See [LICENSE.md](LICENSE.md).

The **KelVolt** name and logo are not covered by the MIT License. Forks are welcome under the terms of the MIT License, but please use a different name and icon to avoid confusion with the official release.

*Note: The official Microsoft Store edition is built from a separate repository and may include Store-specific packaging or features.*

MIT. See [LICENSE](LICENSE).
