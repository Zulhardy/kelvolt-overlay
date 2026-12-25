# KelVolt Overlay

**Heat, volts and frames, in game.** A standalone overlay for Thermal Grizzly WireViews and graphics cards with pin sensors.

**See it in action:** [What's new in 1.11, on YouTube](https://youtu.be/2Ntc1DZL0cg)

A small always-on-top window that shows the six per-wire currents (Pin 1 – Pin 6) of a
Thermal Grizzly **WireView Pro II**, or of a graphics card with pin sensors of its own, the connection status and the total current,
power and average voltage (see [Which cards work](#which-cards-work)). It reads the device directly over USB serial, so **WireView2 (WV2)
does not need to be running** — but the two can run side by side.

**Neither of them?** The overlay still works. Total power, total current and voltage can come from your graphics card
through GPU-Z, HWiNFO64 or AIDA64 (see [Without a WireView](#without-a-wireview)). The wire currents and the connector and
probe temperatures show "—", and the status says "No pin source". You can still
show FPS, GPU, CPU and memory readings, and the **Gaming** and **Temperatures** layouts need no WireView. GPU readings come from
the NVIDIA, AMD or Intel driver, or from Windows (see [GPU readings](#gpu-readings)).

> **⚠️ Important:** Lock the overlay in place so you don't accidentally move it while gaming — click the **padlock** in the title bar, or press **Ctrl+Alt+L**.

Three ready-made layouts, called presets, under **Layout** in the right-click menu. The first time it starts, the overlay shows
**WireView Pro 2** if it finds a WireView within a few seconds, otherwise **Gaming**.

**Gaming** — FPS with 1% low and a frame-time graph, GPU load, temperature and power, CPU load, GPU RAM and system RAM, on one line.
Until FPS has its one-time permission, it says **Set up FPS** there: click it.

![Gaming layout: one line with FPS, GPU, CPU, memory and power readings](docs/images/overlay-gaming.png)

**WireView Pro 2** — the six pin currents, each in a tile that fills up to 10 A, above Total Power, Total Current, Average Voltage and Imbalance.

![WireView Pro 2 layout: six filled tiles with the per-wire currents above total power, total current, average voltage and imbalance](docs/images/overlay-wireview.png)

**Temperatures** — GPU Core, Hot Spot and GPU RAM, and the WireView's onboard in and out and both probes. The WireView's four are left
out while there is no WireView.

![Temperatures layout: three graphics card temperatures above four WireView temperatures](docs/images/overlay-temperatures.png)

You can change a preset like any other layout, and **Restore preset** in Settings puts it back.

**Your own layouts** — you choose which readings to show, in what order and how wide (see [Your own layouts](#your-own-layouts)).

![Custom layout: pins, power, temperatures, an FPS graph, the GPU clock and system RAM](docs/images/overlay-custom.png)

A layout can also be shown as plain text instead of tiles (**Show as** in the **Layout** menu):

![A Custom layout shown as text: six readings under the names of their groups](docs/images/overlay-text.png)

The pictures on this page show example readings.

**Separate overlays** — a layout can be split into up to four overlays, each in its own place and size, on any monitor:

![A game with three overlays: FPS, 1% low and frame time at the top, graphics card readings at the left and processor readings at the right](docs/images/overlay-separate.png)

Under **Start from a ready-made layout** in the **Layout** menu are **Pins only**, **Gamer Top Bar**, **Gamer Left Grid**, **Gamer Right Grid** and
**Gamer 3 Overlays**, the one in the picture (see [Separate overlays](#separate-overlays)).

**Opacity** — the panel and the tiles can be faded separately (**Background opacity** and **Tile opacity** in the **Appearance** menu in Settings). These are global: single tiles and
single overlays can have their own, and the round arrow beside it uses the global setting again. Text and bars stay solid unless **Fade all tiles' text and bars** is on. A tile past its Warning or Critical limit
keeps its opacity unless its [tile alarm](#alerts) is on; in alert mode it fades to solid until the reading has been normal for five seconds. The same
layout over a bright background:

![One Custom layout over a bright landscape at three opacity settings: faded panel and tiles, faded text and bars, and a solid temperature row on an almost clear overlay](docs/images/overlay-opacity.png)

The pin fill is blue, turns yellow above 9.5 A, and the whole tile turns red above 10 A.

### GPU readings

The overlay finds the graphics card by itself and reads it from its own driver, or from Windows where the driver says
nothing. Nothing extra to install, except for Hot Spot Temp on cards that are not AMD.

| Tile | NVIDIA | AMD | Intel Arc |
|---|---|---|---|
| GPU Core Temp | NVIDIA driver | AMD driver or Windows | Intel driver or Windows |
| GPU RAM Temp | NVIDIA driver | AMD driver | Intel driver |
| GPU Power (the whole card) | NVIDIA driver | AMD driver | Intel driver |
| GPU Clock, GPU RAM Clock | NVIDIA driver | Windows | Windows |
| GPU Load, GPU RAM Used | NVIDIA driver | Windows | Windows |
| GPU Fan | NVIDIA driver | AMD driver | Intel driver |
| Hot Spot Temp | the tool you pick | AMD driver, or the tool you pick | the tool you pick |

Graphics built into a processor are used when the PC has no card; they give load and memory, and rarely a temperature or power. With several chips, the overlay
shows the card with the most memory.

If the app closes while it first calls an AMD or Intel driver, it leaves that driver alone from then on and reads the card
through Windows, until the driver or KelVolt is updated.

**GPU Fan** shows the fastest fan on the card in RPM, with its percentage under the name. If one fan stands still while the
others turn, the tile says so, for example "Fan 2 stopped". 0 RPM is normal on a cool card. Its limits start switched off.
NVIDIA drivers from before late 2024 give only the percentage. The AMD and Intel fan readings have not been tried on a real card yet.

NVIDIA does not expose the hot spot temperature of RTX 50 cards through its public driver API, so the overlay
reads it from another monitoring tool. Pick one beside **GPU tool**, in the [Readings menu](#the-readings-menu) under **Where readings come from**:

| Source | Turn on |
|---|---|
| GPU-Z (default) | just leave GPU-Z running |
| HWiNFO64 | *Settings → Shared Memory Support*, with the sensors window running. The free edition switches it off after 12 hours |
| AIDA64 | shared memory under *Preferences → External Applications*, including the GPU Hotspot sensor |

The tile shows "—" when the chosen tool isn't available. The overlay only reads shared memory: no driver, no admin, no
network. The GPU-Z and HWiNFO layouts are unofficial and may change between versions. HWMonitor is not supported
because it offers no documented way to read its values, and LibreHardwareMonitor is not supported because it reports
no hot spot on RTX 50 cards.

### Which cards work

KelVolt finds the pin source by itself. **Pin source**, in the [Readings menu](#the-readings-menu) under **Where readings come from**, says what it found:

- **WireViews connected over USB:** WireView Pro II, WireView Pro II Noctua Edition, WireView II and WireView II Phanteks Edition. The WireView II models have no probes.
- **Graphics cards with their own pin sensors:** ROG Astral RTX 5080 (also OC, White OC and Hatsune Miku OC), ROG Astral RTX 5090 (OC, White OC, LC, 5090D OC and BTF OC), ROG Matrix Platinum RTX 5090, and the Cooler Master RTX 5090 OEM.

**Only the WireView Pro II has been tried.** The others should work, but nobody has confirmed them yet. If you have one, **Report on GitHub** beside
Pin source opens a new issue with your card, its driver and what the sensor answered filled in; you read it and send it yourself. **Copy details** copies the same.

With both a WireView and such a card, a list lets you choose. **Automatic** takes the pins from the WireView, and from the card while it is unplugged. The choice
changes only the pins and their totals: a card has no board temperatures, probes or checks, so those always come from the WireView.

KelVolt recognises a card by its ID and never tries the pin sensor of a card that is not on the list. It only reads, through the NVIDIA driver.
The first WireView and WireView Pro show readings only on their own screen; a PC cannot read them.

### Without a WireView

When there is no pin source (no WireView, or one that is unplugged, unsupported or has its USB lock blocked, and no card with pin sensors), **Total Power**, **Total
Current** and **Average Voltage** come from the graphics card's 16-pin readings, through the tool picked as **GPU
tool** above. Each says **via GPU-Z** (or HWiNFO, AIDA64), and the status reads **No pin source**. Pins, Pin Max,
Imbalance and the WireView's temperatures show "—". It switches back by itself.

These figures are the card's own and can differ from the WireView's (57.9 W against 66.3 W at idle in one reading), so
a limit you set on them may trigger later. GPU-Z and HWiNFO64 current is worked out as power ÷ voltage. Only checked
on an RTX 5090; a card with no 16-pin connector shows "—".

### GPU clocks

The **GPU Clock** and **GPU RAM Clock** tiles need no other tool. Their meter ranges and yellow and red parts are for looks, not safety limits, unless you set a
Warning or Critical level. The memory clock matches GPU-Z on GDDR6X and GDDR7 cards; on plain GDDR6 cards it reads half
of GPU-Z's figure. On AMD and Intel cards it is shown as Windows gives it.

### Tile sizes and designs

A wider tile has more designs. The **◀ ▶** buttons in edit mode step through them, almost every reading has
the same ones, and each saved layout remembers the choice. Meters turn yellow and red where the reading's Warning and
Critical levels are.

| Size | Designs |
|---|---|
| S (9) | fill, shift lights, VU meter, thermometer or gauge, ring, monitor readout, trace, needle dial, plain number |
| M (16) | a full fill tile; six of the small designs beside the highest and lowest; five of them beside a graph; a graph; a large number; full-width shift lights; full-width VU meter |
| L (10) | level bar, rev strip, peak-hold meter, lying gauge, ring set, tuner dial, on-screen readout, history columns, graph and time spent, low-now-high |

**Bar** (in Settings, beside Tiles and Text line) puts every reading you have added on one line, grouped under coloured
names, much like a handheld's performance bar. With Settings open, drag a group to move it left or right.

**Groups on the bar**, in the **Layout** menu, lists the groups from left to right. Drag one up or down and the bar follows
at once; the switch beside it turns the whole group off, and on again with the readings it had. **Change** opens a group,
where you switch its readings on or off. To put them in another order, click **Set order** and then the readings one after
another. Click the square beside a group to change
its colour, on the bar and in the text line, for every layout. Every reading keeps its place when it is off. Each layout has its own order, and the tiles keep theirs.

The title bar fades away by itself, so the overlay takes less room and clicks in a game do not reach it. To keep it in sight, switch off **Hide it until I point at the overlay** in the **Controls** menu in Settings. It is one setting for every overlay.
Rest the pointer on the overlay for half a second, holding it still with no button pressed, to bring it back; until then clicks pass through to the game. The show/hide
and lock hotkeys and the tray icon work as before.

**Style** in the **Appearance** menu shades every box: **Flat** (the default), **Depth** (shaded) or **Glow** (shaded, with a soft
light around the meters and lines). Depth and Glow use somewhat more of your processor.

On the two-part M designs, **⇄** (Swap sides) in edit mode puts the halves the other way round. **Pins** has the same
designs, drawn for all six wires at once. At M and L it also has one of its own, which it starts with: a tile for each pin that fills with its current.

**GPU Fan** starts with a design of its own at each size: a spinning fan at S, every fan of the card at M, and the card with its
fans at L. They replace the gauges and, at L, the ring set. On a card with more than one fan, the M fill, the full-width M VU meter, the L level bar and
the L peak-hold meter show each fan too. The drawn fans turn faster as the real ones do, but slower than in real life.

Graphs move live and show the last minute (with [Flowing graphs](#flowing-graphs) off, the last 5 to 60 seconds, depending on how often the reading updates), with the highest and lowest readings as dashed lines. A tag on the scale shows the current value and
moves with the dot; the graph of several pins has none. Highest and lowest count from
when the overlay starts; double-click the tile to reset them (unlock the overlay first). Nothing is redrawn while the overlay is hidden.

![Medium tiles: a fill tile beside a graph, a power graph, gauges and rings beside the highest and lowest, a large number and the six pins](docs/images/overlay-designs.png)

![Large tiles: the six pins with lowest and highest, a graph with time spent, a peak-hold meter, a rev strip and a ring set](docs/images/overlay-graphs.png)

![Small tiles: pin shift lights, shift lights, a VU meter and a thermometer](docs/images/overlay-compact.png)

### Your own layouts

Right-click the overlay and choose **Settings…**. Drag the bottom edge of the window to make it taller. The sidebar has **Layout**, **Appearance**, **Alerts**, **Controls**, **Help** and **About**, and **Readings…**, which opens the [Readings menu](#the-readings-menu) beside it. While **Layout** or the Readings menu is open the overlay can be edited: it is unlocked and every tile
has an outline. Editing lasts until you close Settings; reading Help or About does not start it. Move the mouse over a tile to see its buttons: the **S / M / L** button steps through a quarter, half and full row. Drag a tile onto another to reorder.
The **◐** button at the bottom-left of a tile (it shows the current value) sets that tile's own opacity (Global, 25%, 50%, 75%, 100%; the six pins count as one tile). Click a reading on the overlay, right-click it at any time, or click its name in the Readings menu, for a small menu with three tabs: **Look** (name, size, design and colour), **See-through** (the opacity of the tile and of the overlay it is in) and **Alarm** (tile alarm and limits). Under each opacity it says whether it uses the global setting or an individual one; the link goes to the global setting. A new name counts in that layout; for the pins it is the word before the number, and the bar keeps its short names except for the two probes. Limits are global: the same in every layout. Tiles, the bar and the text line each have their own colours: picking one changes the tile's fill, or the reading's text on the bar or text line, whichever is showing. Many settings have a small **i** to click for more about them.

### The Readings menu

Point at the overlay and click the list below the wrench, or right-click it, or the tray icon, and choose **Readings…**. Settings can stay closed.
What is **On the overlay** is at the top: its switch takes a reading off, its bell watches it in alert mode, and its name opens its own menu. **More readings** has everything else in five categories; click one to open it and switch a reading on. Changes show at once; **Done** keeps them, and **Undo** puts back everything changed since the menu opened. While Settings is open they wait for **Save** there, like the rest of a layout.
With several overlays the readings are listed under each, and the numbers move one to another overlay. A new one joins the overlay whose list you clicked. With every reading off, the overlay says **Add a reading**; click that to open the menu.
**Where readings come from**, at the bottom, has the pin source, the GPU tool and **Undo FPS setup**.

![The Readings menu beside the overlay: the readings that are on at the top, the others in categories below](docs/images/readings-menu.png)

The categories:

- *Connector readings* (a WireView or the graphics card's pin sensors) — Pins, Total Current, Total Power, Average Voltage, Pin Max and Imbalance
- *WireView readings* (only a WireView) — WireView checks (the device's five fault checks in one), Onboard In Temp, Onboard Out Temp, Probe 1 Temp and Probe 2 Temp
- *GPU* (the card's own driver, or Windows) — GPU Core Temp, GPU RAM Temp, GPU Clock, GPU RAM Clock, GPU Load, GPU RAM Used, GPU Power, GPU Fan, and Hot Spot Temp (may need an external tool)
- *CPU and RAM* (Windows) — CPU Load, CPU Clock, System RAM (in use) and System RAM Clock (the speed the memory is set to, in MT/s as in Task Manager; it does not change while the PC runs)
- *Game performance* (Windows) — FPS, Frame Time, 1% Low and 0.1% Low

**Arrange**, in the **Layout** menu, puts the tiles in a **Grid**, a **Column** or a **Row**, or lets you place them anywhere and at any size with **Freeform (advanced)**. The text line has the same choices except Freeform.

You can keep as many layouts as you like. The **Layout** drop-down in the **Layout** menu switches between them,
and the buttons below it are **New**, **Duplicate** and **Delete**. **Rename** changes the name of the current one.
The three presets cannot be renamed or deleted; **Duplicate** makes a copy that can. Each saved layout remembers its own readings, order, widths and names.
To switch without opening Settings, right-click the overlay or the tray icon and pick one under **Layout**.
Everything is saved in `settings.json`; an older single Custom layout becomes "Custom 1", and Basic, Power or All becomes a layout of your own with that name if you were using it. **Undo** drops the
changes made since you last saved.

Changes to a layout are a preview until you press **Save**, in the bar at the bottom, which says when there are unsaved changes. **Done** (or closing the window) asks whether to save if
anything changed, and so does switching layouts, **New** or **Duplicate**. **Cancel** goes back, and nothing closes or changes. If the overlay is unlocked, **Done** then asks whether to lock it; tick **Do not ask again** to keep your answer, and change it later with
**When I click Done** in the **Controls** menu. Quitting the app asks too. **Delete** takes effect at once, after its own confirmation. Everything else in Settings, such as
**Appearance**, **Controls** and the **GPU tool**, is saved as you change it.

![The Settings window with its Layout menu open, beside an overlay in edit mode with the size, opacity, design and remove buttons showing on the FPS tile](docs/images/layout-editor.png)

### Separate overlays

- **Split:** with **Tiles** chosen and the **Layout** menu open, drag a tile far away from the others. It becomes an overlay of its own, up to four.
- **Combine:** drop one overlay on another by its **Move** handle and click **Yes**, or right-click and choose **Combine into one overlay**.
- **Its own look:** point at an overlay and click the wrench beside it, or right-click it and choose **Overlay 2 settings** (or whichever it is). There you change its background opacity, **Show as** and **Arrange**, so one can be a bar, another text and another tiles. What you don't change follows the global setting; the round arrows bring it back, and **Use for all** gives every overlay the same. This works with Settings closed, and **Undo** puts back what you changed since the menu opened.
- **Readings:** open **Readings** in that menu and tick what you want in the overlay. Ticking one that is in another overlay moves it. The numbers in the menu of a reading, and in the [Readings menu](#the-readings-menu), do the same. The list below the wrench opens that menu for this overlay.
- **Hide:** right-click an overlay and choose **Hide overlay 2**. It keeps its place. **Show overlay 2** in the right-click menu, or in that of the tray icon, brings it back; so does its switch under **Separate overlays**.
- **Remove:** right-click an overlay and choose **Remove overlay 2**. Its readings leave the layout with it. KelVolt asks first, and **Undo** puts it back.
- **Bar and text:** drag a group by its name beside, above or below another one. A reading moves the same way inside its own group. **Reset arrangement** undoes it.
- **Monitors:** each overlay can be on another monitor. When a monitor is switched off, its overlays come to one that is left, and go back when it returns.

### Name and decimals

The title bar shows your PC's name. Under **Text** in the **Appearance** menu you can type another **Overlay name** or hide it, and choose 1, 2 or 3 **Decimals** for the readings.

### Graph motion

**Graph motion** in the **Appearance** menu sets how often graph lines move. **Balanced** (the default) moves them about 15 times a second, and **Smooth** about 30, which uses more of your processor. **Off** moves them only when a new reading arrives. It sets the same for the spinning fans of **GPU Fan**, which stand still with **Off**.

### Flowing graphs

**Flowing graphs**, in the **Appearance** menu, shows the last minute on each line graph, with the newest readings stretched out: they move quickly as they arrive and slow down as they age. The lines are rounded and a dot marks the newest reading. It is on by default. It uses more of your processor, so turn it off there if you want the plain graphs.

Line graphs have no grid lines unless you turn on **Grid lines**, just below. It applies with Flowing graphs on or off.

The bottom left of Settings shows the overlay's own processor and memory use, updated every 2 seconds and counted the way Task Manager does.

### Alerts

There are two kinds, and only one is in use at a time.

**Tile alarm** — while the overlay is on screen, a tile past its Warning number pulses in yellow, and past Critical in red and twice as fast. Switch it on in the options of a reading,
or for all of them in the **Alerts** menu. It waits 3 seconds, pulses for 5 and rests for 10, and goes round until the reading is back to normal; **Timing** changes that for every tile, or for one in its own options.
While it rests the tile keeps its colour. Critical does not rest. Several alarms pulse together. Only the pins have it on from the start. Not for the bar and the text line.

**Alert mode** — in the **Alerts** menu, **Alert mode** keeps the overlay hidden until a watched reading reaches its Warning number. You choose
which readings to watch and at which number, how each one looks when it alerts, what appears and where, and under **Timing** how long to wait first and how long it stays. The bell beside a
reading in the **Readings** menu watches it too:

![The Alerts menu in Settings, with the watched readings and what appears](docs/images/settings-alerts.png)

> **Disclaimer:** this is an independent, unofficial project. It is not affiliated with,
> endorsed by, approved by or in any way connected to Thermal Grizzly. "Thermal Grizzly",
> "WireView" and related names belong to their respective owners and are used here only to
> describe which device the overlay works with. Use it at your own risk.

## Download and run

Download `KelVolt.exe` from the repository's **Releases** page and run it.
It is a tiny (about 1 MB) single file and needs the **.NET 10 Desktop Runtime** (64-bit Windows 10/11).
If it is missing, Windows shows "You must install .NET Desktop Runtime to run this application"
with a **Download it now** button — install it once and launch the overlay again.

- The exe is not code-signed, so AV programs may trigger and Windows SmartScreen may warn about an unknown publisher.
- A tray icon appears; right-click it (or the overlay) for the menu.
- Position, size, opacity and the other options are remembered in `%APPDATA%\wv2-overlay\settings.json`.
- **Coming from WV2 Overlay?** That was the app's name up to version 1.7.0. Quit the old app, run `KelVolt.exe` and delete `Wv2Overlay.exe`. Your settings and layouts carry over, because the settings folder keeps its old name.

## Support the project

KelVolt Overlay is free and open source. If it is useful to you, you can [leave a tip on Ko-fi](https://ko-fi.com/zulhardy).
Tips are optional, unlock nothing, and go to the author, not to Thermal Grizzly.

## Limitations

- **Games and apps must run in borderless / windowed fullscreen.** The overlay is an ordinary
  always-on-top window, so it cannot draw over a game that uses true *exclusive* fullscreen.
  Switch the game's display mode to "Borderless" or "Windowed fullscreen", or move the overlay to a
  second monitor. (Some games that Windows runs with fullscreen optimizations may still show it.)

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

## Use

- **Move:** drag anywhere on the overlay. **Resize:** drag any edge or corner; text and tiles scale.
  The overlay always stays fully inside a monitor's working area and never snaps or maximizes.
- **Right-click** the overlay or the tray icon for the menu: connection status, **Layout** (the presets, then your own), hide/show, **Lock overlay** (clicks pass through), **Alert mode**,
  **Readings…**, **Settings…**, **Help**, **Reset position and size** and **Quit**. Right-click a reading and the first line opens its own options, such as **GPU Core Temp settings…**. Everything you set once is in Settings; **About** there has the version, the author and *Check for updates* against the GitHub releases, which also shows what is new in a newer version.
  The menu stays open while you try layouts; click elsewhere or press Esc to close it.
  Switching layout keeps the text size and changes only the window height.
- **Updates:** a few seconds after the start, the app asks GitHub once whether there is a newer version, and shows **Download update?** at the bottom right of the screen if there is. **Yes** opens the download page. Turn this off with **Don't tell me again**, or with **Tell me about updates when the app starts** on the About page.
- **Colours:** blue normally, **yellow above 9.5 A**, **red above 10 A** (per wire).
- **Title bar icons:** the blue **X** closes the app in two clicks: the first turns it red, the second closes (asking first about unsaved layout changes). It stays red for 2 seconds; **Second click on X within** in the **Controls** menu in Settings changes that to anything from 1 to 10. The **bell** switches alert mode on or off (yellow when on); choose which readings it watches, and their warning numbers, under **Alerts** in Settings. While alert mode waits, clicking the small bell in the corner of the screen shows the overlay for 5 seconds (change it with **Hide again after**, under **Timing** on the same page), counted down in the header's bell. It does not count while your mouse is on the overlay, and starts 3 seconds after the mouse has left. The top row stays until it ends. The show/hide hotkey keeps the overlay up. An alert's tiles appear at the top left of the screen in the order they went off; **Where** moves them to the top center, the top right or a spot of your own. Each watched reading has its own look, chosen with the button on its line: **As in layout** (the start), a tile of size **S**, **M** or **L** in any design, a short **Bar** strip, or **Text**. **Use for all readings** copies it to the others, and the preview at the top shows them together. The round arrow beside a reading puts back its usual warning number. The looks are the same in every layout and leave your layout as it is; with **Show** set to **Everything** they are not used. Under **Timing**, **Wait before showing** (0 to 60 seconds, 0 to start with) is how long a reading must stay past its warning number before its alert appears, and **Keep showing for** (1 to 60 seconds, 5 to start with) is how long the alert stays once the reading is back to normal. The **eye** hides the overlay, leaving a small eye at the top-left of the screen; click that eye to bring the overlay back. The **padlock** locks/unlocks it: amber and closed when locked, grey and open when not. They are clickable even while the overlay is locked (click-through) — the overlay only catches the mouse while the pointer is over an icon.
- **Locked** means mouse clicks pass through the overlay. Unlock it with the padlock, the lock hotkey (below) or the **tray icon** menu.
- **Hotkeys** (work anywhere in Windows, even with a game focused): **Ctrl+Alt+O** shows/hides the overlay and **Ctrl+Alt+L** locks/unlocks it. Change them in the **Controls** menu in Settings: click the keys and press the new ones together, with Ctrl, Alt or Win. **✕** turns one off and **Reset to default** puts both back. If another program already uses them, the page says so and keeps your old ones.
- Left-click the tray icon to hide/show.
- Settings are saved to `%APPDATA%\wv2-overlay\settings.json`. Delete that file to reset everything.

## How it works

- Device: STM32 USB CDC serial (VID_0483 / PID_5740), 115200 8N1. One command byte, fixed reply.
  The overlay sends only `0x01` (vendor data, once per connection) and `0x04` (sensor values, every 500 ms).
  It never sends configuration, calibration, flash or firmware commands.
- Sharing: each read takes WV2's shared lock (`Global\Access_USB_Sensors`), opens the port, reads, closes.
  If WV2 holds the lock the cycle is skipped; after 3 missed cycles the tiles show "—" and the status turns red.
- Supported WireViews: vendor `0xEF`, products `5` to `8`; other devices show "Unsupported device".
- Pin sensors of graphics cards: one 24-byte read a second through the NVIDIA driver (`nvapi64.dll`), only on cards whose PCI subsystem ID is on the list. It never writes to the card.

## Develop

```powershell
dotnet build
```

- Change history: `docs/changelog/`.

## Known limits and deferred items

From the final review (all minor, none affect normal use):

- If the tray icon is unavailable (hidden, Explorer restarted) while the overlay is **locked**, click the padlock in the title bar or use the lock hotkey (Ctrl+Alt+L by default).
- A hand-edited `settings.json` with missing fields falls back to tiny/transparent values instead of defaults.
- At very small window sizes the text can overlap neighbouring tiles.
- On mixed-DPI multi-monitor setups the overlay is bitmap-scaled on non-primary monitors.
- A non-WireView device that reuses the WireView's COM port number would receive one read-only command byte.
- An unsupported device on the same USB ID is re-checked every 500 ms (read-only, harmless).

- Pin order is assumed to match the device's sensor order (Pin 1 = first sensor). Confirm against the physical connector.
- Hidden or minimised-to-tray WV2 is irrelevant; the overlay does not read WV2's window.

## Credits

- [**RTXLens**](https://github.com/Codeh4ck/RTXLens) by **Codeh4ck** showed which graphics cards have pin sensors and how to read them. KelVolt's code for it is its own.
- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) and [wireview-linux](https://github.com/emaspa/wireview-linux) document what the WireView models send.

## License

MIT. See [LICENSE](LICENSE).
