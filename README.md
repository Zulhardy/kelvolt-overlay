# KelVolt Overlay

**Heat, volts and frames, in game.** A small window that stays on top of your game. It shows your graphics card's power cable, temperatures and FPS while you play on Windows.

![Gaming layout: one line with FPS, GPU, CPU, memory and power readings](https://raw.githubusercontent.com/Zulhardy/kelvolt-overlay/v1.11.1/docs/images/overlay-gaming.png)

**[Download](https://github.com/Zulhardy/kelvolt-overlay/releases)** · **[Guide for 1.11.1](https://github.com/Zulhardy/kelvolt-overlay/blob/v1.11.1/README.md)** · **[Watch what's new in 1.11](https://youtu.be/2Ntc1DZL0cg)** · **[Coming next](#coming-in-the-next-version)**

## What it does

- **Watches the power cable.** See the current in each of the six wires. The colour turns yellow above 9.5 A and red above 10 A. This needs a Thermal Grizzly WireView Pro II.
- **Works without a WireView too.** You still get FPS, graphics card, processor and memory readings. It works with NVIDIA, AMD and Intel cards.
- **Looks the way you want.** Show tiles, a slim bar or plain text, on any monitor.
- **Warns you.** The overlay can stay hidden until a reading passes the limit you set.

![WireView Pro 2 layout: six tiles with the current in each wire, above total power, total current, average voltage and imbalance](https://raw.githubusercontent.com/Zulhardy/kelvolt-overlay/v1.11.1/docs/images/overlay-wireview.png)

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
| Choose what it shows | Right-click it, then **Settings…** and **Readings** |
| Switch layout | Right-click it, then **Layout** |
| Change anything else | Right-click it, then **Settings…** |

If the overlay is locked, right-click the tray icon instead.

## Coming in the next version

We are still working on these. **They are not in the download yet.** The latest download is 1.11.1.

![A game with three overlays: FPS, 1% low and frame time at the top, graphics card readings at the left and processor readings at the right](docs/images/overlay-separate.png)

- **Up to four overlays.** Drag a tile away to make a new overlay. Drop it on another overlay to join them. Each one can be tiles, a bar or text.
- **A menu for each overlay.** Click an overlay's settings button to choose its readings and its look. Click a tile there to change just that tile.
- **Easier to arrange.** A grid can be any size, and its tiles stay where you put them. In Freeform, the other tiles make way for the one you drag.
- **Clearer tiles.** Almost every reading has 20 designs at every size, each made for what the reading shows. Medium and large tiles have larger numbers.
- **Alarms you can see and hear.** A reading can pulse when it passes its limit. You can also pick one of three gentle sounds. The sound is off until you pick one.
- **More hardware.** See the current in each wire with a WireView II, or with some ASUS ROG and Cooler Master cards ([which ones](docs/guide/readings-and-cards.md#which-wireviews-and-cards-work)). We have not tried these on real devices yet. There is also a new reading for the graphics card's fans.
- **A new look for the menus**, like the settings in Windows 11.
- **Easier help.** The Help page has a search box and moving pictures.
- **Settings is a normal window** that you can minimize and maximize, with your layouts in a list.
- **Start with Windows.** One switch in Settings, and your overlay is there when you sign in.
- **An overlay for each game.** Give a saved overlay a game. It comes up when the game starts, and you choose what you see the rest of the time.
- **A tidier title bar**, with the X at the far right as in other Windows apps.
- **Fixes.** Readings that stop come back by themselves. Overlays go back to their place on a second monitor.

## Learn more

For the version you can download now:

- [Guide for 1.11.1](https://github.com/Zulhardy/kelvolt-overlay/blob/v1.11.1/README.md): layouts, designs, alerts, hotkeys and supported cards

For the next version:

- [User guide](docs/guide/user-guide.md): layouts, separate overlays, designs, alerts and hotkeys
- [Readings and supported cards](docs/guide/readings-and-cards.md): what works with your hardware, and how to get GPU Hotspot Temp
- [Technical notes](docs/guide/technical-notes.md): how to build it, how it reads the device, known limits
- [Changelog](docs/changelog/changelog.md): every change, old and new

**Do I need the WireView2 app?** No. KelVolt reads the WireView by itself over USB. You can run both at the same time.

**Coming from WV2 Overlay?** That was the app's name up to version 1.7.0. Quit the old app, run `KelVolt.exe` and delete `Wv2Overlay.exe`. You keep your settings and layouts.

## Support the project

KelVolt Overlay is free and open source. If it is useful to you, you can [leave a tip on Ko-fi](https://ko-fi.com/zulhardy).
Tips are optional, unlock nothing, and go to the author, not to Thermal Grizzly.

## Credits

- [**RTXLens**](https://github.com/Codeh4ck/RTXLens) by **Codeh4ck** showed which graphics cards have pin sensors and how to read them, for the next version. KelVolt's code for it is its own.
- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) and [wireview-linux](https://github.com/emaspa/wireview-linux) document what the WireView models send.

## Disclaimer

This is an independent, unofficial project. It is not affiliated with, endorsed by, approved by or in any way connected to Thermal Grizzly.
"Thermal Grizzly", "WireView" and related names belong to their respective owners and are used here only to describe which device the overlay
works with. Use it at your own risk.

## License

MIT. See [LICENSE](LICENSE).
