# KelVolt Overlay

**Heat, volts and frames, in game.** A small always-on-top window for Windows that shows your graphics card's power cable, temperatures and FPS while you play.

![Gaming layout: one line with FPS, GPU, CPU, memory and power readings](docs/images/overlay-gaming.png)

**[Download](https://github.com/Zulhardy/kelvolt-overlay/releases)** · **[User guide](docs/guide/user-guide.md)** · **[Watch what's new in 1.11](https://youtu.be/2Ntc1DZL0cg)**

## What it does

- **Watches the power connector.** See the current in each of the six wires. A tile turns yellow above 9.5 A and red above 10 A. This needs a Thermal Grizzly WireView II or Pro II, or a graphics card with pin sensors of its own ([which ones work](docs/guide/readings-and-cards.md#which-wireviews-and-cards-work)). Only the WireView Pro II has been tried so far.
- **Works without a WireView too.** FPS, graphics card, processor and memory readings work on NVIDIA, AMD and Intel cards ([what comes from where](docs/guide/readings-and-cards.md)).
- **Looks the way you want.** Show tiles, a slim bar or plain text, in one overlay or up to four, on any monitor.
- **Warns you.** A reading can pulse when it gets too high, or the overlay can stay hidden until one does.

![WireView Pro 2 layout: six filled tiles with the per-wire currents above total power, total current, average voltage and imbalance](docs/images/overlay-wireview.png)

![A game with three overlays: FPS, 1% low and frame time at the top, graphics card readings at the left and processor readings at the right](docs/images/overlay-separate.png)

The pictures show example readings.

## Get started

1. Download `KelVolt.exe` from the [Releases page](https://github.com/Zulhardy/kelvolt-overlay/releases) and run it. It needs 64-bit Windows 10 or 11.
2. If Windows says you must install the **.NET Desktop Runtime** (version 10), click **Download it now**, install it once and start KelVolt again.
3. If the overlay says **Set up FPS**, click it to give the one-time permission FPS needs.
4. Drag the overlay where you want it, then press **Ctrl+Alt+L** to lock it, so you don't move it while gaming.

Windows or your antivirus may warn about an unknown publisher, because the app is not code-signed.

**Set your game to borderless or windowed fullscreen.** The overlay cannot draw over true *exclusive* fullscreen. You can also put it on a second monitor.

## Everyday use

| To | Do this |
|---|---|
| Lock or unlock | **Ctrl+Alt+L** |
| Show or hide | **Ctrl+Alt+O**, or click the tray icon |
| Choose what it shows | Click the wrench beside it, then **Readings** |
| Switch layout | Right-click it, then **Layout** |
| Change anything else | Right-click it, then **Settings…** |

If the overlay is locked, right-click the tray icon instead.

## Learn more

- [User guide](docs/guide/user-guide.md): layouts, separate overlays, designs, alerts and hotkeys
- [Readings and supported cards](docs/guide/readings-and-cards.md): what works with your hardware, and how to get Hot Spot Temp
- [Technical notes](docs/guide/technical-notes.md): build it yourself, how it reads the device, known limits
- [Changelog](docs/changelog/changelog.md)

**Do I need the WireView2 app?** No. KelVolt reads the device directly over USB, and the two can run side by side.

**Coming from WV2 Overlay?** That was the app's name up to version 1.7.0. Quit the old app, run `KelVolt.exe` and delete `Wv2Overlay.exe`. Your settings and layouts carry over.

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

## License

MIT. See [LICENSE](LICENSE).
