# Changelog

## 2027-01-02

Version 2.7.1. Your settings and overlays carry over.

### Changed

- The copyright now reads 2026–2027. Nothing else changed.

Version 2.7.0. Your settings and overlays carry over.

### Added

- **Crash log:** KelVolt records crashes, and nothing else, on your PC (the last 10; nothing is sent). **Export…** under **About** saves it to a file you can attach to a problem report.
- The shortcuts that show, hide, lock or unlock now say what they did in a short note beside the overlay.
- **Do not ask again** in the **Reading removed** box, and the switch **Confirm before removing readings** under **Controls → Tips and questions**.

### Changed

- With **Settings** open on the same monitor, an overlay's settings button, the title bar gear and **Settings** in its menu open that menu inside Settings, and one click on a tile does the same. With Settings on another monitor, menus open beside their overlay.
- The title bar is as see-through as its overlay, with stronger icons and words the fainter it is.
- Average Voltage, pin voltages and pin amps follow the **Decimals** setting.
- Help pictures play each step as it is done.
- Behind-the-number graphs are dimmed a little more around the number.

## 2027-01-01

Version 2.6.1. Your settings and overlays carry over.

### Changed

- **WireView Fan:** with **Fan speed in** set to RPM, the Warning and Critical values are in RPM too, and go back to percent when you switch. 100 % is 2,000 RPM, the top speed of the Noctua Edition's fan. The ring and graph follow the same unit.

Version 2.6.0. Your settings and overlays carry over.

### Added

- **WireView Fan** shows the speed in RPM on a WireView Pro II Noctua Edition, which measures its fan. **Fan speed in** in the reading's settings switches back to percent.

Version 2.5.0. Your settings and overlays carry over.

### Added

- **CPU Temp**, a new reading: the temperature of the whole processor package, from HWiNFO, AIDA64, MSI Afterburner or GPU-Z. Windows has none to give, so one of them must be running. With Afterburner, tick **CPU temperature** under **Settings → Monitoring**.

### Changed

- **CPU Temp** and **GPU Hotspot Temp** take the first monitoring tool that has a value, so there is nothing to choose. The connector readings without a pin source do the same, and the **GPU tool** list in **Settings** is gone.
- **GPU Core Temp** is now called **GPU Temp**, and **GPU Fan Speed** is now **GPU Fan**.

## 2026-12-31

Version 2.4.0. Your settings and overlays carry over.

### Added

- **WireView Fan**, a new reading: how hard the fan of a WireView Pro II or Noctua Edition is running, in percent, with a light orange spinning fan. The Pro II sends a percentage, not RPM.

Version 2.3.0. Your settings and overlays carry over.

### Added

- A popup says when the keys chosen for a shortcut are already in use, by Windows, another program or another KelVolt action.
- After a start (after the welcome on a first start), a popup lists the shortcuts another program holds, once. Under **Controls** they are marked "In use by another program".

Version 2.2.0. Your settings and overlays carry over.

### Added

- Shortcuts for background opacity (**Ctrl+Alt+PageUp** and **PageDown**), tile opacity (the same with **Shift**), the alarm sound (**Ctrl+Alt+Shift+M**), on-screen alerts (**Ctrl+Alt+W**) and Tiles, Bar or Text line (**Ctrl+Alt+T**). With the menu of an overlay or tile open, the opacity and Tiles, Bar or Text line shortcuts change that overlay only.

### Changed

- Under **Controls**, the shortcuts are grouped under headings, and each has an on/off switch instead of the X button.

Version 2.1.0. Your settings and overlays carry over.

### Added

- **Ctrl+Alt+1** to **4** hide or show one overlay, in and out of a game. The last overlay on screen stays.
- **Ctrl+Alt+S** opens Settings, and puts it away when it is in front: back to the tray or the taskbar, wherever it was. Both shortcuts can be changed or turned off under **Controls**.
- **Turn off** an overlay, with the power button under **Overlays** or in the right-click menu. It keeps its tiles, place and games, but no game opens it. No other overlay takes its place for a game until you set one as its default.

## 2026-12-30

Versions 2.0.1 (wording and layout), 2.0.2 (menus) and 2.0.3 (a fix). Your settings and overlays carry over.

### Changed

- 2.0.2: in a tile's menu, the design pictures and **More** stay as you left them, open or folded, when you click another tile.
- 2.0.2: in an overlay's menu, **More** and the open reading category stay open when you go to another overlay.
- Clearer wording across Settings, Help, questions and messages, for example **Assign games**, **Game overlay behaviour**, **Automatically switch overlays** and **Set as desktop overlay**. "Pick" is now "Select".
- Explanations that are still useful are behind the ⓘ beside their setting.
- Opacity notes show only when an overlay or tile has its own setting.
- **Going off now** says "exceeded" or "dropped below", and "fault detected" for the WireView's checks.
- The **Reset** question says that extra overlays are removed too, when there is more than one.

### Fixed

- 2.0.3: readings on the overlay stay clickable after you leave the **Overlays** page of Settings with a tile's menu open.

### Removed

- The grey description lines under page titles and settings.

## 2026-12-29

Version 2.0.0. Settings from older versions still load; a copy of the old settings file is kept before saved designs or presets are changed.

### Added

- Click a design's name in a tile's menu to see every design as a picture with your reading.
- Right-click a tile: **Move to its own overlay**. In a Grid, drag a tile's corner or right side to make it Small, Medium or Large.
- **+ Create overlay** in the right-click menu, and double-click on the tray icon to open Settings.
- **Compact tiles** (or **Compact lines**) for one overlay, in its menu. The switch on the **Overlays** page stays the global setting.
- **At a side of the screen** (Ask, Column, Stay) on the **Controls** page.
- **Good to know** under each Help topic: questions that open on a click, with **Show me** links to the option. An **X** in the Help search box clears it.
- **Add games to overlay**: tick games installed from Steam, Epic, GOG, Ubisoft, EA, Battle.net or Xbox, or programs that are running. An overlay can hold several games; pointing at its tile lists them.
- Programs that have filled the screen while KelVolt ran stay in that list after they close. A ✕ takes a program out, and **Removed** at the bottom puts it back.

### Changed

- The overlay menu is short: **Readings** first, then **Show as**, **Arrangement** and **Background opacity**; the rest is under **More**. **Readings** opens as its own page.
- One **Alarm** switch per reading. With on-screen alerts on, the readings with their alarm on pop up; older choices are carried over. GPU Hot Spot and GPU memory temperature have it on from the start.
- One word everywhere: "overlay", no longer "layout". **Save and deploy** is now **Save and show**, and questions have buttons that say what they do.
- The title bar is always solid. A closed **Tiles** overlay has a narrower dark border.
- While a menu is open, Grid, Bar and Text line overlays get a gap around their tiles.
- Opening Settings leaves an open overlay menu where it is.
- The eye, the hide shortcut, the tray icon and the on-screen alerts bell say what to close first instead of seeming to do nothing.
- New names: **Current game or desktop**, **The shortcut cycles through**, **Sound and other alarm settings**, and **Alarms and alerts** in the right-click menu.

### Removed

- The separate **Include in on-screen alerts** switch.
- The red "No pin source" words when no reading on the overlay needs pin sensors.

## 2026-12-28

### Added

- A first start with **Create overlay** or **Load overlay**, short guided lessons, and **Show me** on the Help topics they belong to.
- An overlay for each game: give a saved overlay its games, choose what shows the rest of the time, and step through overlays with **Next overlay** (**Ctrl+Alt+N**).
- **Start with Windows**, off until you switch it on.
- **Export…** and **Import…** of all overlays and settings on the **About** page, and import on the first-start screen.
- A **Connector** drop-down above the list of readings, and download links for GPU-Z, HWiNFO64 and AIDA64.
- **Do not ask again** on the questions before removing, resetting, combining and switching to Column.
- Help topics for games and for several overlays, and moving pictures for more topics.
- A blue and pink spark shows where to rest the cursor to move an overlay.

### Changed

- **Your overlays** shows each overlay as a tile you can drag to sort. **+ Create overlay** offers **Empty**, **12VHPWR Pins**, **Left screen border**, **Right screen border** and **Top, Left and Right**.
- Clearer reading names, such as **12VHPWR Pins**, **GPU Memory Temp** and **1% Low FPS**. Names you gave yourself stay.
- **Alert mode** is now **On-screen alerts**, and the **Alerts** page is **Alarms and alerts**. Help says **pulsate**.
- The Help start page shows six categories.
- Menus and Settings stay open together. In the list of readings one category is open at a time.
- With no pin source, the list of readings says which readings need one.
- A single overlay has its title bar beside it, and can no longer be dragged so small that its readings disappear.

### Removed

- The presets **Gaming**, **WireView Pro 2** and **Temperatures**, **Restore preset**, and the ready-made **Gamer Top Bar**. A preset you changed or use stays as your own overlay.

## 2026-12-27

### Added

- The **Overlays** page is a board with a square for each overlay.
- Grids of any size, remembered when you switch format, with **Switch to Column?** at a side of the screen.
- Up to 20 designs for each reading that changes, among them **Peak**, **Against average**, **History strip**, **Blocks**, **12 V gauge** and **FPS bars**.
- Drag the corner of a reading in the alert preview, or use **Size**, to resize its alert.
- **Going off now** names every reading past a limit.
- Light menus: **Menu colours** (Dark, Light or Same as Windows) and a sun and moon button.
- **Freeform** for all overlays at once, **All tiles opacity**, and a bin beside an overlay to remove it.
- The right-click menu has pages of **Settings** and formats under **Tiles** that slide out.

### Changed

- Settings is a normal window called **KelVolt** that can be minimized, maximized and resized. The **Layout** page is **Overlays**.
- The menus look like those of Windows 11, with icons, and move as they do. The menu of a tile is one page.
- The title bar has one size, that of a Windows title bar, with the **X** at the far right.
- While an overlay's menu is open, tiles can be dragged between all overlays.
- GPU RAM Clock on NVIDIA cards warns from 2100 MHz, not 1440.
- Each reading offers only designs that have something to show for it.

### Removed

- **Thermometer** on readings that are not temperatures.
- **Show as**, **Arrangement** and **New** on the **Overlays** page for every overlay at once; each overlay has them in its menu.

## 2026-12-26

### Added

- **Alarm sound**: **Glass chime**, **Wooden tap** or **Soft pulse**, with volume and repeat times. Off until you pick one.
- Alarms on bars and text lines, not only tiles.
- **New overlay** in the overlay menu, the right-click menu and the tray menu.
- **Swap sides** and the design's name in the menu of a tile.
- **Groups on the bar** in the menu of a bar overlay.
- Three designs for Imbalance, and every fan of the card on **GPU Fan**.

### Changed

- One menu per overlay, opened by its wrench: readings, format, arrangement and each tile.
- Designs arrange themselves for any tile size, and nothing in a tile is smaller than 10.5. Medium and large tiles have larger numbers.
- A Grid tile goes where you drop it; in Freeform the other tiles make way.
- Larger title bar, wrench and slider handles. Every side and corner of a Freeform tile sizes it.
- The README is a short start page; the details are in `docs/guide/`.

### Removed

- The small buttons on tiles (click the tile instead), the separate **Readings** menu and page, **Line up along a screen edge** and **Snap to grid**.

## 2026-12-25

Versions 2.0.0 and 1.11.1. Settings and layouts from older versions still load.

### Added

- Up to four separate overlays, each with its own format, size and place; drag a tile away to make one.
- A menu for each overlay and for each reading, opened by the wrench beside it.
- A new **Help** page with search and moving pictures.
- Alarms that pulsate a tile past its limits, with their own timing.
- Pins of ASUS ROG and Cooler Master cards with pin sensors, known from [RTXLens](https://github.com/Codeh4ck/RTXLens) by **Codeh4ck**, and WireView II variants. Not yet tried on real hardware.
- **GPU Fan**, a new reading.
- Every reading can be renamed, and a tile can have its own opacity.
- **Why is this required?** in the FPS setup explains in a few lines what the Windows permission is for.
- When the Windows question is declined or the change fails, the setup and the undo say so and offer **Try again**.
- After **Undo FPS setup**, a line says that FPS stops working once you sign out of Windows.
- The README links the 1.11 video and the license, and describes **Arrange**, **Overlay name** and **Decimals**.

### Changed

- The README pictures of graphs show **Flowing graphs** on, as the app starts: the last minute, with rounded lines.
- The FPS setup is a yellow card at the top of the **Readings** page, above **GPU tool**, with its two steps: allow it in Windows, then sign out and back in. It shows while a game performance reading is switched on and FPS is not set up, and goes away once FPS works. Before, it was in the **Game performance** group at the bottom of the page.
- **Undo FPS setup** is the last line of **Game performance**. It shows whenever your Windows account has the permission, also if the app's settings were reset or another program set it up; before, only if this app's settings remembered the setup. While FPS is not set up, that line has a button that goes up to the card.
- The old name, WV2 Overlay, is only mentioned under "Download and run", so the README no longer seems to be about version 1.7.0.
- Corrected in the README: what the top row shows, how much time a graph covers, the name of the **Pins** reading, and how to unlock without the tray icon.

### Removed

- A known limit in the README that was fixed in v1.1.1 (an error on exit while the device is stalled).

## 2026-12-24

Versions 1.11.0, 1.10.1 and 1.10.0. Settings and layouts from older versions still load, and the old settings file is copied before it is changed. Basic, Power or All becomes a layout of your own if you were using it, saved tiles move to the closest new design, and alerts set to **As text instead of a tile** stay text.

### Added

- Each watched reading on the **Alerts** page has a button for how its alert looks: **As in layout**, a tile of size **S**, **M** or **L** in any design, a short **Bar** strip, or **Text**. **Use for all readings** gives every reading in the list the same look.
- Each watched reading has a reset button, left of its ✕, that puts back its usual warning number. It is greyed out while the number is the usual one.
- A preview at the top of the **Alerts** page shows the watched readings together, each at its warning number.
- **Pins** at size M and L has the filled tiles from v1.9.0 again: a tile for each pin, with its name at the top, its current at the bottom and a fill that rises behind them, full at 10 A. The fill takes the colours of Warning and Critical, and follows **Style**. It is the first design in the list.
- While Settings is open, click a reading on the overlay and its options open beside the overlay: colour, Warning and Critical, alert, and **Remove from overlay**. A tile also has its size and design there. It works on tiles, the bar and the text line. The reading is outlined while its options are open.
- Drag the options by the name at the top, or by any empty part, to move them. The next reading you click opens in the same place, until Settings closes.
- The click works from every page of Settings, and starts editing the layout if that page did not. A locked overlay passes clicks through until editing starts, so open **Layout** or **Readings** first. With Settings closed, a click does nothing new.
- As before, size, design and removing a reading wait for **Save**; colours and limits are saved straight away.
- Help has a new topic, "Change one reading".
- A graph with **Limit lines** on marks a limit that is out of its view, such as **▲ Warning 2520 MHz** at its top edge. Graphs zoom in on the last minute, so a limit far from the reading has no line, and the switch seemed to do nothing.
- A graph in a tile shows its reading's current value in a small tag on the scale, which moves up and down with the dot. It has the colour of the line, and shows the same number as the title, without the unit. A number of the scale hides while the tag is over it. The graph of several pins has no tags: they would cover each other.
- Under **Groups on the bar**, each group has a coloured square. Click it to pick another colour, type one with **Other…**, or click **Default** to go back. The group's name changes colour at once, on the bar and in the text line's Grid and Column.
- Group colours are saved straight away and are the same in every layout. They change only the names; each reading keeps its own colour.
- Each group under **Groups on the bar** has a **Set order** button. Click it, then click the readings one after another: each gets its number, and the bar follows. The switches are away while you do this and come back once every reading has a number, or when you click **Finish**.
- **Groups on the bar**, on the **Layout** page when a layout is shown as a Bar: drag groups up and down to put them in order, switch a whole group off and on, and click **Change** to order its readings by clicking their names, with a preview. Up and down arrow keys move a group too.
- Help has a new topic, "Arrange the bar".
- When **Check for updates** finds a newer version, the About page shows what is new in it, with the size of the download and its date. The text comes from the release page on GitHub, in the same answer as before, so nothing more is asked or sent.
- About 5 seconds after the app starts, it asks GitHub once whether there is a newer version. If there is, a small window at the bottom right of the main screen asks **Download update?** **Yes** opens the download page, **No** asks again at the next start, and **Don't tell me again** turns this off. It never takes the keyboard from a game. Without a connection or a newer version, nothing is shown.
- **Tell me about updates when the app starts** on the About page turns this on or off. It is on to start with, also for settings saved by an earlier version. The request says nothing about you or your PC's readings.
- A bell beside every reading on the Readings page. It is yellow when the reading is watched, and only an outline while that reading is switched off: only readings on the overlay can alert.
- **Controls** page: hotkeys, locking, the overlay's top row, and **Reset position and size**. To change a hotkey, click it and press the new keys. There is no separate Hotkeys window any more.
- **GPU tool** at the top of the Readings page.
- The Layout page shows **Tiles**, **Bar** and **Text line** as small pictures.
- Three ready-made layouts: **Gaming** (the Bar, with FPS, GPU, CPU, memory and power), **WireView Pro 2** (the six pins, power, current, voltage and imbalance) and **Temperatures**. They can be changed like any other layout, and **Restore preset** in Settings puts one back. They cannot be renamed or deleted.
- The first start shows WireView Pro 2 if a WireView is found within a few seconds, otherwise Gaming. It is chosen once.
- **WireView checks**: the WireView's five fault checks as one reading that any layout can have, and that alerts can watch.
- On the Bar, **Set up FPS** stands where the frame rate would be until its one-time permission is given. Clicking it opens Settings where FPS is set up.
- Graphics readings on AMD and Intel cards, with nothing extra to install: temperatures and power from the card's own driver, load, memory, clocks and a core temperature from Windows.
- **GPU Power**: the whole graphics card's power, on every brand. On the Bar it sits in the power group.
- On an AMD card, Hot Spot Temp comes from the driver, without GPU-Z, HWiNFO64 or AIDA64.
- If the app closes while it first calls an AMD or Intel driver, it does not call that driver again until the driver or KelVolt is updated. Windows still gives the other readings.
- When no WireView is detected, Total Power, Total Current and Avg Voltage come from GPU-Z, HWiNFO64 or AIDA64 (the card's 16-pin readings), marked with the tool's name.
- The Readings page says where each connector reading comes from.
- While Settings is open, drag a group along the Bar. Pointing at a group boxes it and shows the move cursor, and a line marks where it will land.
- **Bar** beside Tiles and Text line: every reading you have added on one line, in coloured groups (FPS with a frame-time graph, GPU, CPU, VRAM, RAM, power, the six pins, temperatures). It shrinks to fit a narrower screen, and follows the Box style.
- **Hide the top row until I point at the overlay** (Settings, off by default). The name, close, status, settings, alert, hide and lock row fades away and the overlay takes less room. Rest the pointer on the overlay, still and with no button pressed, for half a second (0.5 to 3, adjustable) to bring it back; a line along the bottom fills while you wait, and clicks go to the game until then. It fades again 2 seconds after you leave. A small red dot shows while the row is hidden and the WireView is disconnected.

### Changed

- A clock (GPU, GPU RAM, CPU or System RAM) that is watched while alert mode is on takes its Warning and Critical colours on the bar, in the text line and in **Bar** and **Text** alerts. Any other clock keeps its everyday colour there, as before.
- **Pins** at size M and L starts with the filled tiles, also in the **WireView Pro 2** preset. Saved Pins tiles still on the first design (bars) change to them; any other design you picked stays. The bars are now the second design.
- Updating from v1.9.0 or older keeps the filled pin tiles at size M and L. Version 1.10.0 changed them to bars.
- **Tiles, the bar and the text line each have their own colours.** With **Bar** or **Text line** showing, picking a reading's colour changes its text there; with tiles showing, it changes the tile's fill. Each keeps its own, and so do the colours of Warning and Critical. The limits themselves are still shared. The text stays white until you pick a colour.
- On the bar and the text line, a clock past its Warning number no longer turns into its tile's colour. It keeps the colour picked there.
- **Limit lines**, **Stats strip** and **Status timeline** show in a reading's options only when its tile has a design that draws them, here and on the Readings page. Before, they were always there and did nothing on most designs. The line is now called **On the graph**.
- A Freeform tile starts to move once the mouse has gone a few pixels, so a click with an unsteady hand no longer shifts it.
- **Row:** each value sits right beside its own name, with a line between readings, and each reading takes only the width it needs. Before, all had the same width, so a value was often closer to the next reading's name than to its own.
- **Grid** and **Column:** the readings are gathered in blocks, each a small list under its group's name: FPS, GPU, CPU, VRAM, RAM, PWR, PINS and TEMP. Grid has up to three columns, Column one. Names, colours and order are the bar's. Before, readings came in the order they were switched on, so CPU Clock could be far from CPU Load. To change the order, set it on the bar.
- Under a group's name a reading has a short name, such as **Load** in place of GPU Load. The probes keep the names you gave them.
- The six pins are one line of six values. Each value still takes its own warning colour.
- All names are the same size, and so are all values. Long names used to be shrunk one by one. Units are small and grey, and FPS has none, as its name says it.
- A Row too wide for the screen shrinks to fit it, as the bar does.
- The size follows the readings that are on, so a saved text line can open larger or smaller than before. It still does not change as the values do.
- With alert mode on, closing Settings no longer hides the overlay at once. The countdown to hiding starts 3 seconds after you click **Done**, and is as long as the one after a click on the corner bell. It waits while your mouse is on the overlay.
- The same goes for starting the app with alert mode on: the overlay stays up, and its countdown to hiding starts 3 seconds later.
- Clicking a reading's name no longer changes the order unless **Set order** is on. The names beside the switches did not look like something to click, so the order seemed impossible to change.
- Dragging a group moves it on the bar straight away, instead of when it is let go. This goes for dragging on the overlay too.
- Readings on the bar start in a fixed order, the most important first. Bars saved before keep the order of their groups; the readings inside each group move to the new starting order.
- The bar has an order of its own, saved with each layout. Arranging it no longer changes the order of the tiles.
- After a click on the small bell in the corner, the overlay does not count down to hiding while your mouse is on it. The countdown starts from the top once the mouse has been away for more than 3 seconds. A mouse pointer that a game has hidden does not count.
- The top row, which shows the countdown, stays until the countdown ends, also with **Hide it until I point at the overlay** switched on.
- Clicking a reading's name opens its options below it: colour, Warning and Critical, alert, what a Large tile shows, and the ready-made colours. One reading is open at a time.
- Probe 1 Temp and Probe 2 Temp are renamed in their options.
- The Alerts page lists the watched readings with their warning numbers. **Add a reading** adds one and ✕ stops watching one. **Reset to default** works as before.
- Enter flips a switch in Settings, as the space bar does. Before, it pressed **Done**.
- The times on the Alerts page are folded under **Timing**, which names their current values.
- The right-click menu has nine lines instead of twelve and one list instead of four. It keeps what is used while playing: layout, hide, lock, alert mode, Settings, reset, Help and Quit.
- **Settings…** in the menu opens Settings.
- Editing the overlay starts with the Layout or Readings page and lasts until Settings closes. The other pages do not start it. **Settings…** and the gear open on Layout.
- The Layout page shows only the options that work with the choice made. New, Duplicate and Delete are behind **⋯**.
- Arrange offers Grid, Column, Row and **Freeform** (before: Free).
- Appearance is grouped into See-through, Tiles and graphs, and Text, and says that it is for every layout and saved straight away.
- **Undo** and **Save** (before: Revert and Save) are in the bar at the bottom and show only while a layout has unsaved changes.
- "Lock and hotkeys" is now "Controls", "GPU tool source" is "GPU tool", and "Time to confirm closing" is "Second click on X within".
- The menu has one **Layout** list: the presets, then your own layouts.
- Temperatures leaves out its four WireView tiles while there is no WireView. A break in the link shorter than 10 seconds moves nothing.
- Settings from an older version are copied once to `settings.json.presets.bak` before they are changed.
- The GPU card on the Readings page names the source in use: NVIDIA driver, AMD driver, Intel driver or Windows.
- With several graphics chips, a graphics card comes before the processor's own graphics, then the one with the most memory.
- GPU RAM Clock has a wider scale on AMD and Intel cards, where about 2500 MHz is normal.
- The status reads "WVP2 connected" or "WVP2 not detected".
- "Hot Spot source" in the menu is now "GPU tool source".
- The Bar's groups and readings now run left to right in the order you added them, not in a fixed order.
- The FPS group's 1% and 0.1% lows no longer repeat "FPS".
- Settings says which of its choices do not affect the Bar.
- With the Bar showing, the top row hides until you point at the overlay, unless you have set that switch yourself.

### Fixed

- In a Freeform layout, tiles no longer end up on top of each other after a group is switched off on the bar, the tiles are rearranged, and the group is switched on again. A reading keeps its old place if that is still free, and otherwise gets a new one.
- A damaged settings file with an impossible alert position no longer closes the app. That position is forgotten, and alerts appear at the top left until you pick a spot again.
- FPS no longer sticks at 0, or at an old number, when the Windows clock is corrected or set while the overlay runs. Before, it could stay wrong until the overlay was restarted.
- GPU Core Temp and RAM Temp of NVIDIA cards come back by themselves after the graphics driver restarts, or when the driver was not ready yet as the overlay started. Before, they could stay blank until the overlay was restarted, and their alerts stayed silent.
- A reading, or a whole group, switched off and on again went to the end. It now goes back to its place.
- Pins starts at size S when it is added, like every other reading.

### Removed

- **Reset to default** on the **Alerts** page. One click also replaced the watched readings you had picked. The reset button beside each reading puts back its warning number.
- **As text instead of a tile** on the **Alerts** page. If it was on, every reading now has the look **Text**. If it was off in a layout shown as Bar or Text line, that layout's readings keep a tile of their size and design.
- The separate windows for colours and limits and for choosing the readings to watch. Everything in them is on the Readings and Alerts pages.
- The setup guide on the Alerts page. The steps are in Help.
- Appearance, GPU tool source, Hotkeys, Edit layout and About in the right-click menu. All are in Settings.
- **Cancel** and **Lock overlay and finish** in Settings.
- The fixed layouts Basic, Power and All. If you were using one, it is now a layout of your own with the same name and readings.

## 2026-12-23

Versions 1.9.0, 1.8.1 and 1.8.0. Settings and layouts from older versions still load.

### Security

- **Set up FPS** now starts Windows' own `net.exe` by its full path. Before, a file with that name in the folder the app was started from could have run as administrator instead.

### Added

- A **Box style** choice in Settings: Flat (the default and the look so far), Depth (shaded boxes and meters) or Glow (shaded, with a soft light around what is lit). One choice for every box, applied at once.
- Ten designs for Large boxes, the same for every reading: level bar, rev strip, peak-hold meter, lying gauge, ring set, tuner dial, on-screen readout, history columns, graph and time spent, low-now-high. Pins has its own drawing of each.
- A Medium box of every reading now offers the same sixteen designs: a full fill box, six Small designs beside the highest and lowest, five beside a graph, a graph, a large number, and full-width shift lights and VU meter.
- A **Swap sides** button (⇄) in edit mode on the two-half designs.
- A Small box of every reading now offers the same nine designs: Fill box, Shift lights, VU meter, Side gauge, Ring, Afterburner style, Trace, Needle and Plain. Meters follow each box's Warning and Critical numbers and move smoothly.
- A **Graph grid** switch under **Flowing graphs**, off by default. It shows or hides the grid lines of every line graph, flowing or not. On a flowing graph the upright lines move with the readings.
- A **Flowing graphs** switch on the **Appearance** page, off by default. Line graphs then show the last minute with the newest 12 seconds taking half the width, so readings move quickly as they arrive and slow down as they age. Lines are rounded, never rising above or falling below the real readings, and a dot on the Y axis marks the newest one. These graphs have no grid lines, and a scale that fits itself to the data covers the whole minute, so a peak stays on the graph until it leaves it.
- It applies to the graphs, the pin lines and the faint graph behind a big number (which has no dot). With the switch off, graphs look as before.
- It uses more processor time: with 18 Large graphs on screen, about 52% of one core against 39%.
- A **Support the author** line on the **About** page opens the author's Ko-fi page in your browser. Tips are optional and unlock nothing, and the app never asks for them.
- The README has a **Support the project** section, and `.github/FUNDING.yml` adds the same page to GitHub's **Sponsor** button.
- The app icon is at the top left of the overlay, just before the name. It stays when the name is switched off, and is left out of very narrow layouts, where the buttons need the room.
- **This app is using**, at the bottom left of Settings: the overlay's own processor and memory use, updated every 2 seconds. Processor is a share of the whole processor, as in Task Manager.
- **Graph motion** on the **Appearance** page: **Smooth** moves the graph lines about 30 times a second, **Balanced** (the default) about 15, and **Off** only when a new reading arrives.
- A Help topic, **The overlay uses a lot of my processor**.
- Screen readers now see the buttons at the top of the overlay as buttons, with a name and what a click does.
- **Do not ask again** in the question that **Done** asks about locking the overlay. It keeps your answer: Yes locks the overlay each time, No leaves it unlocked. **When I click Done** on the **Lock and hotkeys** page changes it or brings the question back (**Ask me**).
- Two readings, in the group now called **CPU and RAM**: **System RAM** (memory in use, with the total) and **System RAM Clock** (the speed the memory is set to, in MT/s, with its kind such as DDR5). They have the same Small, Medium and Large designs as **VRAM used** and the GPU clocks. System RAM's starting limits are 85 % and 95 % of your own memory.
- A small **i** beside the name of each setting that has a hover tip, in Settings (except the **Readings** page), **Colours and limits** and **Choose readings…**. Click it to read the tip; click anywhere to close it. Beside a row of choices it explains each one.
- **Reset to default** in the **Choose readings…** window puts back the usual warning numbers and watched boxes for the boxes listed (and clears **Also show** when that column is there). **Colours and limits** shows the same numbers, so they change there too; colours and Critical stay as they are.
- **Alerts appear as text** on the **Alerts** page: an alert is written as a line of text on a dark strip instead of its box. Until you click it, it matches **Show as** on the **Layout** page; after that it keeps your choice, and neither setting changes the other. With **Everything** chosen it is not shown, as the whole overlay appears in its own style.
- **Time to confirm closing** on the **Appearance** page: how long the header's **X** stays red waiting for the second click, from 1 to 10 seconds (2 to start with, as before).
- **Wait before showing** on the **Alerts** page: how long a reading must stay past its Warning number before its alert appears, from 0 to 60 seconds. It starts at 0, which shows it right away as before. If the reading drops back during the wait, the wait starts again.
- **Keep showing for** on the same page: how long an alert stays on screen after its reading is back to normal, from 1 to 60 seconds (5 to start with).

### Changed

- Saved Large boxes move to the closest new design; the settings file is backed up first.
- Saved Medium boxes move to the closest new design the first time the new version starts, keeping the graph on the side it was. A copy of the old settings file is kept beside it.
- Saved Small boxes move to the closest new design the first time the new version starts. A copy of the old settings file is kept beside it as `settings.json.designs1.bak`.
- FPS, 1% Low, 0.1% Low and Avg Voltage start green. A colour you chose stays.
- **Flowing graphs** is now on unless it has been switched off. Settings from v1.8.1 and earlier load with it on. The v1.9.0 release was replaced with this build under the same number.
- The README now says that the overlay also works without a WireView Pro II, and which readings are missing then.
- The repository now holds a plain placeholder app icon: three grey bars. The real icon is kept out of it, in a local `branding` folder that git ignores, and a build uses it when that folder is there.
- The README pictures show the placeholder.
- Limits can be typed with a decimal comma, such as `9,2`. A comma before exactly three digits, such as `2,700`, is still ignored because it could mean two things.
- Locking the overlay while Settings is open for editing takes effect when Settings closes, so the tiles can still be clicked.
- Choosing **Basic**, **Power** or **All** in the menu while Settings is open for editing now closes Settings first, and asks about unsaved changes. Before, Settings went on editing a custom layout you could no longer see.
- While Settings asks a question, choosing a layout in the menu brings the question forward instead. **Quit** waits for the answer, then closes the app.
- KelVolt Overlay has a new icon: a **K** whose upright is a yellow lightning bolt. It replaces the six blue pins on the program file, in the tray and on the windows. The smallest sizes have their own bolder drawing, and a thin edge keeps the dark square visible on a dark taskbar. The drawings are `app.svg` and `app-small.svg`, beside `app.ico`.
- The README pictures show the new icon, and **Basic** without its totals text.
- The **Warning** and **Critical** numbers of **GPU RAM Used** now follow your graphics card's memory: 7 and 7.5 GB on an 8 GB card, 14 and 15 on 16 GB, 21 and 22.5 on 24 GB, and 28 and 30 on 32 GB. They were always 28 and 30, which a smaller card could never reach. Numbers you typed yourself stay, and if you change cards the others move to the new card's.
- The app is now called **KelVolt Overlay** instead of **WV2 Overlay**: on the About page, the tray icon, its notifications and the window titles.
- The program file is now `KelVolt.exe` instead of `Wv2Overlay.exe`. A shortcut to the old file has to be made again.
- The project on GitHub is now `Zulhardy/kelvolt-overlay`. The About page and **Check for updates** use the new address; GitHub sends the old one on to it.
- Settings and layouts carry over: they stay in `%APPDATA%\wv2-overlay`. The old and the new app still cannot run at the same time.
- The overlay uses far less processor time when it shows graphs. Only the moving lines are drawn again between readings, not the whole tile, and they move about 15 times a second instead of about 50. A new FPS reading redraws only the FPS tiles, and the small tiles' fill no longer moves at the screen's full rate. In a test with 18 graphs full of readings, it went from about 140% of one processor core to about 33% (about 50% with **Smooth**, 19% with **Off**).
- **VRAM used** is now **GPU RAM Used**. **Pin max**, **Frame time**, **1% low** and **0.1% low** are now **Pin Max**, **Frame Time**, **1% Low** and **0.1% Low**.
- A Large **System RAM Clock** tile starts as a plain number, because that speed does not change while the PC runs. The graph designs are still there under ◀ ▶.
- **Help** and **About** show one **Close** button when nothing is being edited, instead of **Cancel** and **Done**.
- **Quit** in the right-click menu asks about unsaved layout changes when Settings is open, as the **X** already did.
- The README has new pictures of the current app, a short **Alerts** section, and matches the current edit buttons and graphs.
- The **Power connector** group on the **Readings** page is now **Connector readings**.
- Every built-in temperature reading now ends in **Temp**: **Onboard In Temp**, **Onboard Out Temp**, **GPU Core Temp**, **GPU RAM Temp** and **Hot Spot Temp**. **External 1** and **External 2** are now **Probe 1 Temp** and **Probe 2 Temp**; you can still rename them, and names you typed yourself stay.
- **Memory** is now **GPU RAM Temp** and **Memory Clock** is **GPU RAM Clock**, on the tiles and in every menu.
- The first line of the right-click menu, with the connection status, is now called **Overlay** instead of **WV2 Overlay**.
- What the overlay shows is now called a **reading**, and its shape on screen a **tile**; both used to be "box". The **Boxes** page is now **Readings**, **Choose boxes…** is **Choose readings…**, **Compact boxes** is **Compact tiles**, and **Box opacity** is **Tile opacity**. Help and the README use the same words. Your settings are kept.
- Settings, **Choose readings…** and **Colours and limits** now call each box by the name it shows on the overlay: **Pins**, **Avg Voltage**, **Pin max**, **Imbalance**, **Onboard In Temp**, **Onboard Out Temp**, **GPU Core Temp**, **GPU RAM Temp**, **GPU Clock**, **GPU RAM Clock** and **Hot Spot Temp**. Hover a shortened name for what it measures.
- In **Colours and limits**, **Show the overlay when this is reached** is now **Alert me at this number**.
- The **Help** page names your own times (closing with the X, alert wait, alert stay and the corner bell) and updates as soon as you change them in Settings.
- On the **Alerts** page, the line with the number of watched boxes and **Choose readings…** is now right under the main switch.
- An alert now stays for that time after its reading is back to normal, each box by itself. Before, it stayed at least 5 seconds from when it appeared, and could go the moment the reading was normal. A box you stop watching goes at once.
- Titles, values and captions now have the same size in every box: Small, Medium and Large, in every design. Text in Small boxes follows the box's height, so it is smaller in compact rows; in the fixed layouts the values are a little larger. **Headline** keeps its big number, and the number inside a dial still fits the dial.
- A box with a caption, such as Frame time (slowest of 1 s), shows it on its own line beside a graph too, instead of shrinking the title.
- The pin graph's legend gets shorter in a narrow box ("3: 10.2", then "3") instead of too small to read.

### Fixed

- A **Free** layout without tiles can be resized by dragging its edges. It keeps that size when it is saved, when the first tile is added, and when the last one is removed.
- Saved layouts are no longer lost when the settings file is damaged or in use as the app starts. The app tries again, and keeps a copy named `settings.unread-<date>.json` before it saves new settings.
- The bell and the eye appear on the same monitor as the overlay when Windows display scaling is on.
- Turning FPS readings off can no longer freeze the app for two seconds.
- FPS readings use far less processor time in games running at several hundred FPS or more.
- Dragging a tile saves the layout once afterwards instead of at every step, which could make the drag stutter.
- Dragging a large **Free** layout very short no longer closes the app.
- Quitting while Settings asks **Do you want to save your layout?** no longer crashes.
- **Delete** always deletes the layout named in the question, even if another one is picked in the menu before answering.
- **Alerts appear as text** shows the right state when the layout changes while Settings is open.
- Choosing a saved **Free** layout no longer sometimes counts as an unsaved change.
- Very wide **Free** layouts, such as every reading at Large in one row, keep their width when saved.
- The app no longer closes when a layout with many tiles changes to **Row** while **Pins** uses the design that shows the volts of each pin.
- Switches such as **Show overlay name**, **Compact tiles** and **Hide until something needs attention** now change the setting when a screen reader or voice control flips them. Before, only the switch itself moved.
- The overlay's name no longer disappears from **Basic** when the overlay is made small. At the very smallest sizes the word **Connected** makes way for it; the coloured dot stays.
- The app no longer crashes when you quit it, or sign out of Windows, while Settings is open.
- Text on a light fill can be read: it is now dark on every light colour, such as the yellow of **FPS**, **Frame Time** and **1% Low** and the light blue of **GPU RAM Used**. In a tile with a graph beside it, only the part of the text over the fill turns dark.
- One very long frame no longer flattens the **Frame Time** graph. The spike runs off the top, and the title still gives the highest value.
- In **Basic**, the padlock is no longer cut off when a heavy load makes the totals in the header longer. The totals shrink to fit.
- Long names such as **Onboard Out Temp** no longer touch the edges of a Small tile.
- **Choose readings…** and **Colours and limits** show the names you gave the two probes.
- The pins' numbers no longer run past the edges of their boxes in a Medium or Small pins box.
- In a narrow pin graph, the "drifting" note no longer covers the time labels.

### Removed

- The old Large designs, including the Hot Spot gap view and the pin tiles with volts per pin, and the drawing code only they used.
- The old Medium list, including the Large layouts a Medium box could also show, and the Dial beside the highest (shift lights with highest and lowest replaces it).
- The **Total I**, **Total P** and **Avg V** text at the top of **Basic**. The totals are still boxes in **Power** and **All**, and can be added to a **Custom** layout.

## 2026-12-22

### Added

- A **Help** page in Settings, above **About**, and **Help** in the right-click menu. It has short step-by-step topics in three groups: **Get started**, **How to** and **Fix a problem**. The steps name your own hotkeys, and most how-to topics link to the page they are about. Reading it leaves the overlay as it is.
- **Where it appears** on the **Alerts** page: **Top left** (the default), **Top center**, **Top right** or **My spot**. My spot shows a marker on the screen to drag to where alerts should appear.
- **Hide again after** on the **Alerts** page sets how long that countdown is, from 3 to 60 seconds (5 to start with).
- The **Alerts** page in Settings now has a five-step guide to setting up alerts.
- The **Choose boxes…** window has each box's warning number beside it, and you can change it there. It is the same number as in the box's **Colours and limits**: changing it in one place changes it in the other. The **Watch** switch is shared in the same way.
- A blue **X** button in the overlay header, left of **Connected**, closes the app in two clicks: the first turns it red, the second closes. Left alone for 2 seconds it goes back to blue. It also works while the overlay is locked. If you are editing a layout with unsaved changes, it asks whether to save them first.
- A gear button in the overlay header, between **Connected** and **!**, opens the Edit layout window. It also works while the overlay is locked.
- Clicking **Done** in the Edit layout window now asks whether to lock the overlay (Yes/No), after any question about unsaved changes. It does not ask when the overlay is already locked.
- The **Lock and hotkeys** card in the Edit layout window and the tooltip on the header lock icon now say why to lock: so the overlay is not clicked or dragged by accident while gaming.
- A **!** button in the overlay header, between the connection status and the eye. It is yellow while alert mode is on; clicking it turns alert mode on or off, the same setting as in the tray menu and the Edit layout window.
- While alert mode is waiting, a small **!** button sits in the top-left corner of the screen. Click it to show the overlay; hide it again with the eye in the overlay header or the show/hide key. The eye button in the corner still means you hid the overlay yourself.
- **Alert mode**: the overlay stays hidden until a watched box reaches its Warning number, then fades in. It stays at least 5 seconds and hides again once the reading is a little inside the limit. Turn it on from the tray menu or the **Alert mode** card in the Edit layout window.
- Choose what appears: everything, only the box that needs attention, or that box plus boxes you pick. **Choose boxes...** lists the layout's boxes; the Colours and limits window has the same switch for one box. The 6-pin block, Pin max, Imbalance, Hot Spot and GPU Memory are watched to start with.
- Only boxes in the layout that is showing are watched; with none watched the overlay stays visible. The show/hide hotkey still works: it shows the overlay while waiting, and hides an alert until you show the overlay again.
- **Overlay name** on the Appearance card: the name shown at the top left of the overlay. It starts as the PC name; clear it to go back to that. Naming the overlay turns the name on if it was hidden.
- The Edit layout window has an **Appearance** card (background and box see-through sliders, fade box content, show PC name, decimals) and a **Lock and hotkeys** card (the two hotkeys, a button to change them, and **Lock overlay and finish**). The tray menu keeps the same settings. They apply to every layout and are saved at once, so Cancel does not undo them.
- A **Bottom row** and a **Right column** starting shape.
- A fourth layout shape, **Free**: put every box anywhere, at any size. Switching to Free starts with the boxes exactly where they were. In the editor, drag a box to move it and drag its right side, bottom or corner to resize it; drag the overlay's edge for more room.
- **Snap to grid** (on by default) and **Start from a shape**.
- Outside the editor a Free layout has no panel behind the boxes, and clicks in the gaps go through to what is underneath. The header keeps its own background so the lock and hide icons stay visible.
- A box offers the Small, Medium or Large designs according to its width. Text line and Compact boxes do not apply to Free.
- Each saved Custom layout has a **Show as** choice in the layout editor: **Tiles** (boxes, as before) or **Text line**. A text line shows every ticked reading as plain text, a label with its value, in a fixed-width cell so the window does not change size as numbers change. It follows the layout's shape: a **Grid** flows three readings to a line, a **Row** puts them all on one line, a **Column** lists them one per line. The pin box shows its six pins as six readings. A reading past its Warning or Critical limit shows its value in that level's colour. Compact boxes make the lines shorter.
- The design buttons do nothing in a text line, because there are no boxes to restyle; switch back to Tiles to change designs.
- Layouts saved before this open as Tiles.
- Each saved Custom layout now has a **Shape** in the layout editor: **Grid** (the 12-column layout used so far, still the default), **Row** (every box in one line, each as wide as its size) and **Column** (every box in one stack, all as wide as the widest box in it). A box's S / M / L size still decides which designs it offers; in a Column the widest box sets the width for the whole stack, so its designs follow.
- A **Compact boxes** switch in the editor makes the boxes shorter so more fit on screen. Off keeps today's height.
- The overlay window resizes to fit the shape when it changes (a Row is wide and short, a Column narrow and tall), keeping the text size.
- Two more Medium designs for every box except the pin box: the solid bar and the graph split about 25/75, with the bar on the left or on the right. The bar takes the same share of the box as the VU meter does in the VU-and-graph designs. The existing solid bar and graph designs stay 50/50 on Medium. The new ones come last in each Medium list, so saved choices keep their place; Large boxes already have a narrow bar and do not need them.
- The clock boxes (GPU, Memory and CPU Clock) on Medium and Large offer the solid bar design too: the solid bar with the value on it beside the graph (bar on the left, bar on the right) and on its own. The bar rises with the clock speed up to the dial's full scale. They come last in the clocks' lists, so saved choices keep their place. Small clock boxes still offer the dial and the VU meter.
- **Pin lines**, a new last design for the Large pin block: all six pin currents as six lines over the last minute, each in its own colour, with the live value of every pin in the legend above. When one pin carries clearly more than the rest (at least 1.5 A over the average of the others, with at least three pins reading), its line is drawn thicker and named under the graph, for example "Pin 3 drifting: 9.3 A". The graph scale fits the data and starts at zero.
- **Pin bars with graph (right and left)**, two more Large pin designs that put the six pin bars and the "Max … · Pin n" line in a narrow panel beside the Pin lines graph, with the panel on the left or on the right, like the medium graph-right and graph-left designs.
- The two bars-with-graph pin designs are also offered on the Medium pin box (after the pin columns), with the same panel beside the graph.
- Every pin now keeps a one-minute history of its own, so the lines are drawn from the moment the overlay starts. A lost device leaves a gap in all six lines.
- **Several readings** on every Large box except the pin block (press the box's ⇄ button): one graph with up to four lines, each in its reading's own colour, and a legend of coloured names with their live values. Readings that share a unit share a scale. Purpose: compare readings (for example the GPU Core, Hot Spot and Memory temperatures) on one graph instead of three boxes.
- **FPS + frame time** is drawn on two scales, FPS on the left and frame time on the right, each in its own colour. It is the one mixed-unit set allowed. A Several readings box that includes FPS readings also turns on the frame monitor, as an FPS box does.
- **Choosing the readings:** a collapsed **Several readings** section in the **Colours and limits** window (the coloured button on each layout-editor row) has four presets (GPU temperatures, GPU + Memory clock, CPU + GPU load, FPS + frame time) and a tick for every reading, grouped by device. Up to four. Ticking a reading in another unit starts a new graph in that unit (its tooltip says so); the last reading cannot be removed. The choice is saved per box and shared by all saved layouts; the default is the GPU temperatures. An "all six pins" preset comes with the pin lines (L3), because pins keep no history yet.
- **Big headline number** on every Large box except the pin block: one large value, readable from across the room, with a faint graph of the last minute behind it and the highest and lowest below. Both designs are added at the end of each Large list, so saved layouts keep the design they had.
- A Large box now offers all the designs its smaller sizes have, after its own, on the same ⇄ button: the fill-bar box, the reading with highest and lowest, the reading with a graph on the right and on the left, and Hot Spot's gap over GPU Core. Large clocks (GPU Clock, Memory Clock, CPU Clock) also offer the dial with highest and lowest, the VU meter with highest and lowest, and the graph with the dial or VU meter on either side, plus the small dial and VU meter. The Large pin block also offers the column and bar layouts.
- Purpose: a reading that can be shown a certain way in a Small or Medium box can be shown that way in a Large one too. Constraints: the choices are added at the end of each list, so layouts you saved keep the design they had.
- A Large box's graph can now show three extras, set per box in **Colours and limits** under a collapsed **Graph extras** section (not on the overlay itself): **Limit lines** (the Warning and Critical numbers drawn as dashed lines in their colours, with the zone beyond each lightly tinted), a **Stats strip** (now, average, highest, lowest and, when Warning is on, how many seconds the last minute spent over it) and a **Status timeline** (a thin band under the graph showing Normal, Warning and Critical over the last minute).
- Purpose: let people who like numbers see where a reading sits against its limits without opening anything. Constraints: they show on Large boxes only; the strip and timeline need a graph wide enough for text, so they are left out beside a Large clock's dial or VU meter; a limit outside the graph's scale draws no line; the timeline uses the box's current limits for the whole minute.
- Every box row in the layout editor has a small coloured button. It opens **Colours and limits** for that box: a **Normal** colour, and a **Warning** and a **Critical** level, each with its own colour and an on/off switch. The number where a level starts is already filled in, so turning a level on is one click. Colours come from 12 swatches or a typed hex code (`#RGB` or `#RRGGBB`). Changes show on the overlay straight away, are saved on their own and are not part of the layout's Save or Cancel.
- Quick buttons in that window: **Default colours**, **Colour-blind safe** (blue, orange and magenta) and **One colour**. Temperature boxes also get **Use these limits on all temperature boxes**, which copies the two levels and leaves each box's own colour alone. **Reset to default** undoes everything for that box.
- Boxes where lower is worse (FPS, the 1% and 0.1% lows, average voltage) turn Warning or Critical when the reading falls below the number. A box with no reading, such as an unplugged device, always stays in its Normal colour.
- Colours and limits are one set per box and apply to every saved layout.
- Medium GPU Clock, Memory Clock and CPU Clock boxes have two more designs, after the existing ones: the **VU meter with the graph on the right**, and the **graph on the left with the VU meter on the right**. They sit beside the dial-and-graph designs, so a clock can use either a speedometer or a VU meter next to its graph. The designs are added at the end of each clock's list, so choices already saved in layouts do not change.
- Purpose: the dial had a graph beside it but the VU meter did not. Constraints: in a narrow box the VU meter shrinks so the graph keeps some room.
- Medium boxes have two more designs, reached with the existing switch-design button after the current ones: the reading with a small graph **on the right**, and the same with the graph **on the left** (handy when the overlay sits at the right edge of the screen). The graph keeps the dashed highest and lowest lines and shows "max" and "min" above it. Clock boxes keep their dial beside the graph; every other box keeps its fill bar and value.
- The two designs are new positions at the end of each box's list, so designs already chosen in saved layouts do not change.
- The layout editor now groups readings by the device they belong to: **Power connector** (pins, totals, board temps), **GPU** (temps, clocks, load, VRAM and Hot Spot), **CPU** (load, clock), **Game performance** (FPS, frame time, lows) and **Info lines**. Each card has a coloured label saying where its readings come from: WireView Pro II, NVIDIA driver or Windows. The GPU and CPU cards also show the full name of the chip.
- The GPU Clock and Memory Clock boxes show the graphics card's short name (e.g. "RTX 5090") and the CPU Clock box the processor's (e.g. "Core i7-14700K") under their titles, in the Dial and Bar designs. The Graph design already shows it in its title.
- Four boxes for the Custom layout, off until ticked in the layout editor's Performance card: **FPS**, **Frame time**, **1% low** and **0.1% low**. They follow the usual S / M / L sizes, designs, graphs and per-box opacity. **Frame time shows the slowest frame of the last second**, so a stutter stands out; its large graph also draws the average frame time as a thin dashed line, and the FPS graph draws the 1% low the same way.
- The numbers come from the frame events Windows itself records for every program that draws with DirectX (the same source PresentMon uses). No RTSS, no overlay hooks and no extra software are needed. The overlay follows the program you are using, or the busiest one if it has stopped drawing, and ignores itself and the Windows desktop.
- A one-time **Set up FPS** button appears in the Performance card when Windows does not yet allow the app to read those events. It asks Windows for permission once and adds your account to the "Performance Log Users" group; after signing out of Windows and back in once, FPS works. **Undo FPS setup** removes it again. Until then the FPS boxes show a dash with "needs setup", and every other box works as before. Nothing is read while no FPS box is on the screen.
- Purpose: show game performance next to the power connector without installing anything. Constraints: both lows need about 100 frames of the last minute before they show a number, and with fewer than 1000 frames the 0.1% low is the single slowest frame; the FPS boxes update four times a second (the other readings once a second) and trail the game by one to three seconds because Windows delivers the events in batches; games using Vulkan or OpenGL may show a dash because they may not raise these events; browsers and video players count as programs too, so FPS shows them when one is in front. The FPS graphs fit their vertical scale to the last minute (the lowest and highest values, rounded to round numbers) instead of always showing 0 to 240: the scale is re-checked every 15 seconds and eases to the new range over a few seconds, and it widens at once if a value goes outside it. The first 15 seconds use the fixed scale. When the game in front stops drawing for more than 2 seconds (compiling shaders, loading), FPS reads 0 and the frame time grows with the freeze, so the graphs keep drawing instead of breaking into dashes; after ten seconds of silence the boxes go blank again. The same self-fitting graph scale is used for the GPU, memory and CPU clocks, the GPU and connector temperatures, and total power and current (power and current keep zero at the bottom); each has a minimum range so small wobbles do not look like swings. Loads, voltage, VRAM and the pin readings keep fixed scales. Medium-sized clock boxes and the GPU hot spot box now offer a graph as a third design: the style button cycles through the designs (dial with peak, VU meter with peak, graph; and high/low, gap over the GPU core, graph for the hot spot).
- Six boxes for the Custom layout, off until ticked in the layout editor: **GPU Load**, **VRAM used**, **CPU Load**, **CPU Clock**, **Pin max** (highest pin and its number) and **Pin imbalance** (highest minus lowest pin, naming both). They follow the usual S / M / L sizes, the ⇄ designs, last-minute graphs with highest and lowest, and per-box opacity. CPU Clock is drawn as a dial like the GPU clocks.
- GPU Load and VRAM used are read from the NVIDIA driver; CPU Load and CPU Clock from Windows. None needs administrator rights or other software. The layout editor has a new "Performance" card.
- Purpose: show more than the power connector without installing anything extra. Constraints: a value shows a dash when its source is missing (no NVIDIA driver, WireView unplugged); CPU Clock may show a dash on a Windows that is not set to English, because its counters have English names; GPU readings follow the first NVIDIA GPU. FPS, 1% lows and frame time are a later step.
- The README opens with an important note: lock the overlay (lock icon at the top right, or Ctrl+Alt+L) so it is not moved by accident while gaming.
- Purpose: stop the overlay being dragged during play. Behavior: documentation only; the lock icon and hotkey already existed.

### Changed

- With **The warning** or **Plus chosen**, an alert no longer appears where its boxes sit in the overlay. Its boxes appear at the chosen place, side by side in the order they went off, with the chosen boxes after them; at the top right they line up from right to left. When a row is full they go on below it. The overlay itself stays hidden.
- This now works with every layout, including the fixed ones and Text line, which used to bring up the whole overlay.
- The bell stays in the corner of the screen during an alert, and clicking it shows the whole overlay. Alerts at the top left start right beside it.
- Every alert box fades in and out by itself, also while others are showing, and the others slide to close or open the gap. Going from the overlay to the alerts fades too.
- Mouse clicks go through an alert's boxes. If the overlay is already up when an alert comes, it stays as it is.
- **Show PC name** is now called **Show overlay name**, in Settings and in the right-click menu.
- In alert mode, clicking the button in the corner of the screen now shows the overlay for a short time. The header's bell counts down, then the overlay hides again, unless a watched box needs attention. The show/hide hotkey and the tray icon still keep it up. With alert mode off, the overlay stays up as before.
- The Edit layout window is now called **Settings**, with a sidebar: **Layout**, **Boxes**, **Appearance**, **Alerts**, **Lock and hotkeys** and **About**. Every setting is still there, one per line, and the opacity sliders show their percentage.
- **Reset** is now called **Revert**. While a layout has unsaved changes, **Revert** and **Save** also appear in the bar at the bottom of every page.
- **About** is now a page in that window instead of a window of its own. **About** in the right-click menu opens it there, and reading it leaves your overlay as it is.
- Alert mode's **!** is now a bell, in the overlay header and in the corner of the screen while the overlay waits.
- The author is now shown as **Zulhardy Rahim** in the About window, the app's file details and the licence.
- The overlay is now drawn by the processor instead of the graphics card. It uses almost none of your GPU and less memory, with about the same CPU use and the same graph smoothness.
- **Warning** and **Critical** are now switched on for every box by default, at the numbers already filled in. Boxes you have changed keep your settings.
- In the Edit layout window, **New**, **Duplicate**, **Delete**, **Reset** and **Save** now sit directly under the layout name, above **Shape**.
- The alert **!**, hide and lock icons in the overlay header are now matching buttons with a solid dark background and a coloured border: **!** yellow while alert mode is on, lock blue when unlocked and amber when locked. They stay clear when the panel or box opacity is turned down.
- An alert now **fades in** and **fades out** instead of snapping on and off. It keeps showing only its box while it fades away. Showing or hiding the overlay yourself is still immediate.
- Closing the **Edit layout** window with alert mode on goes back to waiting, so nothing is on screen until an alert, even if the overlay had been shown by hand earlier.
- When an alert triggers, **only the box that needs attention** now appears unless you choose otherwise. A saved choice is kept.
- Graphs have the Y axis and its numbers on the right, beside the newest reading. On a graph with two scales (FPS with frame time) the first reading's scale is on the right and the second's on the left.
- The overlay no longer takes keyboard focus when it appears.
- Choosing a starting shape gives every box the same size (the one most boxes have) and moves the overlay to that edge of the screen, shrinking it in proportion if it would not fit. The sizes used by the Grid, Row and Column shapes are kept.
- The Edit layout window is now two columns: the layout settings on the left, and the box list on the right using the whole height. It is taller (as far as the screen allows) and has more space around its contents.
- The "Colours and limits" window stays on screen when there is no room to the right of the editor.
- In the Free shape a box no longer stays on top of another. It can pass over others while being dragged; on release it snaps to the nearest free spot beside a box or an edge. A box resized into its neighbour stops at the neighbour's side, and a size-button change that would cover a neighbour moves the box clear. When there is no room, the box goes underneath and the overlay grows.
- The two solid-bar-and-graph designs at the end of a Medium box's list (bar on the left or on the right) are now drawn exactly like a Large box's bar and graph: the same narrow bar, the title inside the graph, and the limit lines. Before, they used the VU meter's wider panel, which looked almost like the 50/50 designs. A Medium box in a Grid now shows the same thing a box shows in a Column.
- In a Text line layout the labels (Pin 1, GPU Core and so on) are now a light grey instead of the muted blue-grey, and all the text has a soft dark shadow, so it stays readable when the panel opacity is turned down and a bright background shows through.
- The three S / M / L buttons on each box in edit mode are now one button showing the box's size (S, M or L). Each click steps Small, Medium, Large and back round, so any size is at most three clicks away, and a Small box has room for all its editing controls.
- Layouts saved before this open as a roomy Grid, exactly as they looked.
- Not yet: a Column does not add a second stack when the window is wide; Free placement, Text line display and edge snapping come in the next parts of this phase.
- In the layout editor, the single design-switch button (⇄) on each box is now a pair of arrows: ◀ goes to the previous design and ▶ to the next, wrapping round at either end. With so many designs, a user who steps past one they liked can go straight back instead of cycling through the whole list. The hint in the box style window now points to the arrows.
- A Medium box (6 to 11 columns) now offers every design a Large box offers, after its own, so a layout saved earlier keeps the design it had. Medium reading boxes gain the VU meter with value, the plain fill bar, the VU meter beside a graph (both ways round), Several readings and the big headline number; Medium clocks gain the dial, the VU meter, Several readings and the headline number; the Medium pin box gains the pin volts, pin bars and Pin lines.
- The graph extras (limit lines, stats strip, status timeline) stay on Large boxes only.
- The graph lines now redraw once per display frame (up to about 60 a second) instead of about 15 a second, so a fast-moving line looks continuous and no longer stutters. Only boxes that show a graph redraw on these frames.
- Laid-out label text is cached between redraws, which cut the cost of drawing all twelve Large graphs from about 5.5 ms to about 2 ms a frame.
- Every graph now covers only as much time as its reading can fill, so the line travels across the graph quickly, as in MSI Afterburner. The span is about 15 readings wide and picked automatically from how often the reading updates: the WireView readings (twice a second) show 10 seconds, most GPU and CPU readings (once a second) show 15 seconds, FPS (four times a second) shows 5 seconds, and slower readings 30 or 60. Nothing to choose; the left label reads "10 s ago", "15 s ago" and so on.
- The scale fit, the stats strip (average, seconds over Warning) and the status timeline follow the same span. Highest and lowest still run since start-up or reset.
- Several readings and Pin lines use the slowest of their readings' spans.
- With FPS and frame time on one graph, the legend points each name at its own scale with an arrow, and the right-hand line is dashed, because the two colours are close.
- **Graph lines now glide.** Readings arrive about once a second, so a graph used to step left once a second. The graphs now redraw about 15 times a second from a point just behind the newest reading (about 1.4 sample intervals), so the line slides continuously and its newest point is worked out between two real readings. Only the Custom layout redraws this way, and only while a box shows a graph and the overlay is visible. The cost is that a graph shows the data about a second late; a reading that stops arriving holds the graph still.
- The status timeline under a Large graph now uses the same one-minute axis as the graph above it, so the two line up and slide together. Before, it stretched the readings it had over the full width, so it did not line up until a full minute had passed.
- On a Large box, the fill-bar panel beside a graph (and beside highest and lowest) is now **narrow, like the clocks' dial and VU meter**, instead of taking half the box, so the graph gets the room and also shows the stats strip. Medium boxes keep their half-and-half split.
- Large reading boxes also offer the **VU meter with the graph on either side**, as the clocks do, and the Large clock designs with the graph on the left now draw the limit lines too.
- The bars of a reading box's VU meter now turn yellow and red at that box's own Warning and Critical numbers (from **Colours and limits**) instead of at fixed 72 % and 90 % of the scale. With both levels off the bars stay in the box colour. Clocks are unchanged, and a lower-is-worse box (FPS, voltage) has no zones because its meter fills upwards.
- **All three extras are on by default.** Every Large graph now shows its limit lines (for a box with a Warning or Critical level on), the stats strip and the status timeline. Untick any of them in **Colours and limits** under **Graph extras**. Saved layouts with Large boxes will look different until you do. Medium and Small boxes are unchanged.
- The three extras are saved with the box's colours and limits, apply to every saved layout, and are undone by **Reset to default**.
- The pin boxes and Pin max use the same system: Warning above 9.5 A and Critical above 10 A are now just the default limits, and can be changed or switched off. Their fills are flat colours instead of the earlier soft gradient.
- The clock dials (GPU Clock, Memory Clock, CPU Clock) show their limits as zones: the yellow segments start at the Warning number and the red segments at the Critical number, in the chosen colours. With the levels off they keep the built-in zones, so the dials look as before until you change them. The zones are for looks only.
- A graph line is drawn in a lighter shade of the box's colour once you change that colour, and keeps its own colour until then.
- Text on a box turns dark when the fill is light (for example yellow) and stays white otherwise.
- Purpose: let people see at a glance what matters to them, with limits that suit their own card. Constraints: the limits colour the overlay only; they do not send alerts yet.
- **New** in the layout editor now starts with an empty layout (no boxes) instead of a copy of the default arrangement, so you tick only what you want. **Reset** still restores the default arrangement.
- Purpose: starting from the default meant unticking boxes first. Constraints: an empty layout shows only the header until a box is ticked; saved layouts are unaffected.
- The overlay header now shows this computer's name instead of the graphics card's name. The menu item is now "Show PC name"; the saved setting keeps its old name, so nobody has to switch it on again.
- GPU Load and VRAM used moved to the GPU card, CPU Load and CPU Clock to the CPU card. Saved layouts are unaffected because the box ids did not change.

### Fixed

- A limit typed in **Colours and limits** is now kept when you click into another window or close it with the title bar's X.
- In a narrow layout, such as a Column of Small boxes, the header buttons no longer run off the edge. They shrink to fit, and the status shows as its coloured dot only (hover it for the words).
- A newly added box now starts at the real **S** size, a quarter of the row. Most boxes started a little wider while their button already said S. The first layout a new user gets uses the same size. Boxes already in your layouts keep their size.
- The **VRAM used** graph and meter now run from 0 to your graphics card's memory. Before, they stopped at 16 GB whatever the card.
- Short graphs, such as Medium boxes with compact boxes on, had no numbers on the Y axis. They now show the bottom and top of the scale.
- A **Free** layout now has the same panel behind its boxes as the other layouts, at your panel opacity. Before, it had none outside the editor, so the window edges could not be seen to resize it. While unlocked, the gaps between boxes now move the overlay instead of letting clicks through; lock it to click through.
- **Reset** in the Edit layout window put the starter boxes in place of your layout. It now undoes the changes made since you last saved, and is greyed out when there is nothing to undo.
- With a Row layout as wide as the screen, the layout editor opened off the right edge, so editing could not be finished. The editor now opens beside the overlay when there is room, otherwise below it, above it, or in the screen corner, on the overlay's own monitor. Choosing Edit layout again while it is open brings a lost editor back.
- Graph lines now leave through the left edge smoothly instead of disappearing in once-a-second steps. Recorded in `bugfixes.md`.
- The value on a fill-bar box (for example 0.1% low in its light yellow) was drawn in dark text on the dark box while the fill was only a thin strip below it. It is now dark only once the fill has risen behind the text, and white until then. The pin bars follow the same rule for each of their lines. Recorded in `bugfixes.md`.
- Saved layouts forgot every Large design past the third when they were loaded again (a leftover limit of three designs per box). All positions are kept now. Recorded in `bugfixes.md`.
- While editing a Custom layout, the S / M / L, switch, remove and opacity buttons now appear only while the mouse is over a box. Before, they sat on top of titles and values all the time (Total Current, Total Power, Avg Voltage, Hot Spot and others). Boxes keep their full-size text and designs while editing, and the dashed outline still shows which boxes can be edited. Details in `bugfixes.md`.
- Purpose: the buttons hid readings while arranging boxes. Constraints: nothing changes outside edit mode; while the mouse is over a box its buttons can cover part of that one box.
- While editing a Custom layout, the S / M / L, switch, remove and opacity buttons no longer sit on top of box titles and values. Boxes keep a button strip along the top and bottom, rows are taller while the editor is open, and text shrinks to fit between the strips. The graph and two-part designs (such as Hot Spot) are drawn smaller between the strips. Details in `bugfixes.md`.
- Purpose: the buttons hid readings such as Total Current, Total Power, Avg Voltage and Hot Spot while arranging boxes. Constraints: nothing changes outside edit mode; the overlay is taller while the editor is open and returns to its size when it closes. Windows narrower than about 300 px are still too small to fit text between the strips.

### Removed

- The **Several readings** design (several readings on one graph) is gone from Large and Medium boxes, with its section in **Colours and limits**, its presets and the FPS with frame time two-scale graph. It was more than most people need. **Pin lines** (the six pins on one graph) stays.
- A box that showed Several readings now shows the plain graph. Other boxes keep the design they had. Saved reading choices are dropped from `settings.json` the next time it is saved.
- The Triangle and Diagonal steps starting shapes.
- The two "Info lines" (the Total I / Total P / Avg V line in the header and the Fault status line at the bottom) are no longer options in the custom layout editor, and the editor's "Info lines" card is gone. Saved custom layouts that had them ticked simply load without them. The Basic and All layouts keep their totals and fault lines.

### Not built

- The 5 and 15 minute graph windows and the "All six pins" preset of Several readings were planned for this step and left out for now.

## 2026-12-21

Versions 1.7.0 to 1.3.0.

### Added

- **Save** and **Cancel** buttons in the layout editor, with an "Unsaved changes" note.
- Purpose: stop saved layouts being changed by accident. Constraints: Delete and the Hot Spot source still apply at once.
- Tests: 308.
- Medium and large boxes now show more: highest and lowest, live 1-minute graphs, VU meters, and the Hot Spot gap over GPU Core. The **⇄** button switches design.
- Pin layouts for each size, including volts per pin. Today's six boxes remain the default.
- **GPU Core clock** and **GPU Memory clock** boxes for Custom layouts, drawn as shift lights or, via the **⇄** button in edit mode, as a VU meter. Read from the NVIDIA driver, so no other tool is needed. Memory clock matches GPU-Z on GDDR6X and GDDR7 cards.
- Purpose: make the larger box sizes worth using. Constraints: graphs hold one minute; highest and lowest are not saved between runs; plain GDDR6 cards show half the memory clock; NVIDIA only for clocks.
- Tests: 297.
- **Hot Spot source** menu: GPU-Z (default), HWiNFO64 or AIDA64. The same choice is a dropdown beside *GPU Hot Spot temp* in the layout editor. The tile names the tool in use. All three have been checked against running copies on an RTX 5090.
- Tests: 244.
- **GPU Core and Memory temperature** tiles in the All layout, read from the NVIDIA driver (NVAPI) with no extra software.
- **GPU Hot Spot** tile, read from GPU-Z's shared memory. GPU-Z must be running; otherwise the tile shows "—".
- **Custom** layout and an **Edit layout…** window: tick the components to show, drag tiles to reorder, S/M/L widths, rename External 1/2, remove a tile with its ✕. Saved in `settings.json`.
- **About** window (right-click menu → *About*): version (1.3.0, now set in the project file), author, licence, link to the source, and a **Check for updates** button that asks GitHub for the latest release. It only contacts GitHub when you click the button.
- **Box opacity**: a menu setting (25–100%) for the box backgrounds only (text and fill bars stay solid unless you tick *Also fade text and bars*), next to the panel's own opacity (now called *Panel opacity*). In the Custom editor each box also has a **◐** button for its own opacity (Auto follows the menu setting).
- **Header icons**: an eye hides the overlay down to a small eye at the top-left of the screen (click it to restore), and a padlock shows and toggles the lock. Both work while the overlay is locked.
- **Global hotkeys**: Ctrl+Alt+O shows/hides the overlay and Ctrl+Alt+L locks/unlocks it, even while a game has focus. Both are changeable (or can be turned off) under **Hotkeys…** in the menu; shown next to the menu items.
- **Several saved Custom layouts**: a drop-down in the editor (New / Duplicate / Delete / rename) and a **Custom** submenu in the right-click and tray menus. An existing Custom layout becomes "Custom 1".

### Changed

- The README's opacity image shows the current app over a game at three labelled settings, with its description updated to match.
- Purpose: the old image came from an earlier version and did not say which settings it showed.
- The right-click menu and the Edit layout panel have a dark style that matches the overlay.
- The menu is shorter and grouped: a status line, a **Layout** heading, and **Appearance** and **Settings** submenus. Items with a choice show the current value.
- The menu stays open while settings are changed. Edit layout, Hotkeys, About and Quit still close it.
- The editor's groups are collapsible cards with an "n of m" count, tick boxes look like switches, and Hot Spot sits with the other GPU readings. "Components" is now headed "Edit layout".
- Purpose: a more professional look. Constraints: saving works as before; About, Hotkeys and message boxes are not restyled.
- Editor changes are a preview until saved. Done, closing the window, switching layouts, New and Duplicate ask "save?" when something changed.
- Reset moved next to New, Duplicate and Delete.
- In saved Custom layouts, medium and large temperature, current, power and voltage boxes now show the new designs instead of a wider fill bar. Small boxes and the six tall pin boxes look as before.
- The Power and All layouts no longer show the Total I / Total P / Avg V text in the header (the tiles already show them). Basic keeps it.
- The All layout is taller to fit the GPU temperature row.
- README screenshots updated; new `overlay-custom.png`.
- Tests: 229.

### Fixed

- Settings changes are no longer silently lost when antivirus or a search indexer is briefly holding `settings.json`. Details in `bugfixes.md`.
- Tests: 333.
- The NVIDIA driver libraries (`nvapi64.dll`, `nvml.dll`) are now loaded only from Windows' System32 folder.
- While editing a Custom layout, the values now sit above the opacity button instead of behind it.
- The **Close** button in the About window now works.

### Removed

- Tests, design documents, the mockup and `tools/capture-frame.ps1` are no longer in the repository; they are kept locally and ignored by git. The test project is out of the solution.
- Purpose: the repository holds what is needed to build and run the app. The changelogs, README, its screenshots and the licence stay.

## 2026-12-20

Versions 1.2.1 to 1.1.0.

### Added

- Three layouts, selectable from the right-click menu and remembered in `settings.json`: **Basic** (pins), **Power** (adds Total Current, Total Power, Avg Voltage tiles) and **All** (adds Onboard In/Out and External 1/2 temperatures plus the five fault statuses).
- Total I / Total P / Avg V in the header of every layout.
- The parser now reads the four temperatures (offsets 0-7, 0.1 °C) and total power (offset 84, mW); both are checked against the captured frame. The fault words (offsets 94/96) are an unconfirmed assumption until a frame with an active fault is captured.
- Tests for the gauge fill in the view model and for the lock-denied state (73 tests).
- `TileClassifier.Fraction` (+ tests), `TileViewModel.Fill`, `GaugeBehavior` (rounded clip and animated fill).
- App icon (exe + tray): six blue pills on a dark rounded square.
- Solution `Wv2Overlay.sln` with `src/Wv2Overlay` (WPF, net5.0-windows) and `src/Wv2Overlay.Tests` (xUnit, dev-only).
- `tools/capture-frame.ps1` (read-only sensor frame capture) and a real Pro II frame fixture.
- `nuget.config` (project-local nuget.org source; none was configured on this PC).
- Dependency: `System.IO.Ports` 5.0.1 (Microsoft; serial access is not in the .NET 5 shared framework — the design assumed it was built in).
- **Purpose:** show only the six per-wire currents of a WireView Pro II in a small always-on-top overlay.
- **Behaviour:** reads the device directly (command `0x04`, 100-byte frame) every 500 ms under WV2's shared lock; tiles labelled Pin 1–6,
  blue / yellow (> 9.5 A) / red (> 10 A); GPU name (discrete GPU preferred) and a permanent status line (green "Connected · WireView Pro II" / red "Disconnected" / "Unsupported device");
  drag to move, edge/corner resize with scaling text; tray + right-click menu (hide/show, lock click-through, opacity, decimals, GPU name, reset, quit);
  settings in `%APPDATA%\wv2-overlay\settings.json`; second launch exits quietly.
- **Constraints:** read-only commands `0x01`/`0x04` only; Pro II only; a busy device is skipped for up to 3 cycles before showing "—"; implausible values (≥ 100 A) are rejected.
- Tests: 48 unit tests (parser incl. a real captured frame, colour thresholds, settings, poller state machine, GPU choice, view models, single instance).

### Changed

- The connection status reads just "Connected" (the device name is no longer repeated).
- Switching layout keeps the text size and changes only the window height.
- README screenshots show the three layouts.
- Tests: 78.
- Pin tiles are now gauges: the pin name is at the top and the amps at the bottom of one box, and the box fills from the bottom (amps / 10 A, animated ~300 ms). Fill is yellow above 9.5 A; above 10 A the whole box is red. Box size never changes.
- README screenshot updated.
- Retargeted from .NET 5 (out of support) to **.NET 10 (LTS)**; `System.IO.Ports` 10.0.0, test SDK 17.14.1 (clears a vulnerable-package warning in the test project).
- Release exe is now framework-dependent single-file (under 1 MB). Windows prompts to download the .NET Desktop Runtime if it is missing.

### Fixed

- If the saved window height is far taller than the saved layout needs (seen once after a PC restart: Basic layout at layout-3 height), startup now uses that layout's normal height instead of stretching the gauge tiles.
- The overlay no longer assumes the first `0483:5740` COM port is the WireView (that ID is shared by other STM32 boards): it asks each candidate port for its identity and reads only the one that answers as a WireView.
- Quitting while a serial call is stalled can no longer crash with an unhandled `ObjectDisposedException`.
- If the shared WireView2 USB lock belongs to another user/elevation, the status now says "USB lock blocked" instead of a bare "Disconnected" (the existing lock is opened first).
- Unexpected poll errors are written to `Trace` and kept in `DevicePoller.LastError` instead of being silently swallowed.
