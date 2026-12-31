# User guide

How to set up and change the overlay. New here? Start with the [README](../../README.md).

- [Moving, locking and hiding](#moving-locking-and-hiding)
- [Hotkeys](#hotkeys)
- [Your overlays](#your-overlays)
- [Choosing readings](#choosing-readings)
- [Changing a tile](#changing-a-tile)
- [Bar and text line](#bar-and-text-line)
- [Separate overlays](#separate-overlays)
- [Appearance](#appearance)
- [Tile designs](#tile-designs)
- [Alerts](#alerts)
- [Updates and settings file](#updates-and-settings-file)

The pictures show example readings.

## Moving, locking and hiding

- **Move:** drag anywhere on the overlay.
- **Resize:** drag any edge or corner; text and tiles scale. It stops at half the usual size, so the readings stay visible. The overlay always stays inside the screen.
- **Lock:** click the padlock, or press **Ctrl+Alt+L**. Clicks then pass through to the game. Unlock it the same way, or from the tray icon.
- **Hide or show:** left-click the tray icon, or press **Ctrl+Alt+O**.
- **Settings:** double-click the tray icon, or press **Ctrl+Alt+S**.
- **Menu:** right-click the overlay or the tray icon. It has the connection status, **Your overlays** (with **+ Create overlay**), hide/show, **Lock overlay**, **On-screen alerts**, **Readings…**, **Settings**, **Help**, **Reset position and size** and **Quit**. Mouse over **Settings** and its pages slide out: **Overlays**, **Appearance**, **Alarms and alerts** and **Controls**. Under **Show as**, mouse over **Tiles** to choose **Grid**, **Column**, **Row** or **Freeform**, also when the overlay is a bar or text now. It stays open while you try formats; click elsewhere or press **Esc** to close it.

### The title bar

The title bar stands beside the overlay and stays the same size, however small the overlay is. It fades away by itself and does not catch clicks in a game. Rest the cursor on the overlay
for half a second, without moving it or pressing a button, to bring it back. To keep it in sight, switch off
**Hide it until I mouse over the overlay** in the **Controls** menu in Settings. This is one setting for every overlay.

Drag **Move** at its left end to move the overlay. It is there whenever the overlay is unlocked or its menu is open.

At its right end are the buttons, with the **X** at the far right. They work even while the overlay is locked:

| Icon | What it does |
|---|---|
| **Gear** | Opens the [KelVolt window](#the-kelvolt-window) |
| **Bell** | Switches [on-screen alerts](#on-screen-alerts) on or off. Filled yellow is on |
| **Eye** | Hides the overlay. A small eye stays at the top left of the screen; click it to bring the overlay back |
| **Padlock** | Locks or unlocks. Solid red and closed is locked, blue and open is not |
| **X** | Closes the app in two clicks: the first turns it red, the second closes. It asks first if an overlay has unsaved changes |

The X stays red for 2 seconds. **Second click on X within**, in the **Controls** menu, changes that to anything from 1 to 10.

## Turning an overlay off

In **Overlays**, click an overlay and then **Turn off**, the power button. The right-click menu has **Turn off** for the overlay on screen. It keeps its tiles, place and games, but no game opens it and **Ctrl+Alt+N** passes it by. If it is the one a game opens, the game opens no other in its place: make another its default with **Set as default game overlay** for that. Turn it on with the same button, or pick it under **Your overlays**. One overlay is always on.

While the selected overlay is off, the bottom button reads **Save and close**: it stays off.

## Hotkeys

| Keys | What they do |
|---|---|
| **Ctrl+Alt+O** | Show or hide the overlay |
| **Ctrl+Alt+L** | Lock or unlock it |
| **Ctrl+Alt+N** | Switch to the next overlay; its name shows beside it for a moment. While a game is open it steps through that game's overlays, otherwise through those with no game. A game with one overlay steps between it and those with no game. To go through every overlay, choose **All my overlays** under **The shortcut cycles through** |
| **Ctrl+Alt+1** to **4** | Hide or show one overlay, by its number. The last one on screen stays. When all are hidden, a number brings them back |
| **Ctrl+Alt+S** | Open Settings, or put the window away when it is in front: back to the tray or the taskbar, wherever it was |
| **Ctrl+Alt+PageUp** and **PageDown** | Background opacity up or down, 10% a press, on every overlay; with the menu of an overlay or of one of its tiles open, on that overlay only |
| **Ctrl+Alt+Shift+PageUp** and **PageDown** | Tile opacity up or down, the same way |
| **Ctrl+Alt+Shift+M** | Alarm sound off, or back on with the sound you last selected (**Glass chime** if none) |
| **Ctrl+Alt+W** | On-screen alerts on or off |
| **Ctrl+Alt+T** | Show every overlay as **Tiles**, **Bar** or **Text line**, one step a press, each overlay from the one it shows; with the menu of an overlay open, that overlay only |

They work anywhere in Windows, also inside a game. To change one, open the **Controls** menu in Settings, click the keys and press
the new ones together, with Ctrl, Alt or Win. The switch beside one turns it off or on, and **Reset to default** puts them all back. If another program
already uses the keys, the page says so and keeps your old ones. The four number keys are one setting: press your keys with a number from 1 to 4, and all four
take the same Ctrl, Alt, Shift or Win. On some keyboards **AltGr** counts as Ctrl+Alt, so choose other keys if you cannot type @ or a similar sign.

## Start with Windows

Open the **Controls** menu in Settings and switch on **Start with Windows**. When you sign in, your overlay appears, with the
KelVolt icon in the system tray and no window. It is off until you switch it on, and Task Manager lists it under its startup
apps. If you turn it off there, the switch says so, and switching it on allows it again. If you move `KelVolt.exe`, open it once
from its new place. After downloading a newer version, delete the old file first, or switch this off and on in the new
one: an old copy that is still there keeps starting. Before you delete KelVolt, switch this off.

## Your overlays

An overlay is a set of readings with their order, sizes and names. You can save as many as you like, and each can be split into up to four on screen.

The first time KelVolt starts, it opens its window and offers **Create overlay** or **Load overlay**. **Create overlay** asks for a name
and opens an empty board; **Import settings from a file** brings over your settings from another PC ([Updates and settings file](#updates-and-settings-file)). **Load overlay** opens the board with the ready-made overlays showing. Nothing is on the screen until you click
**Save and show**. If you close the window after adding readings, it asks whether to save them. **Skip**, or closing an empty one, shows **12VHPWR Pins** if a WireView is found within a few seconds, otherwise **Left screen border**.

**Switch** by right-clicking the overlay or the tray icon and picking one under **Your overlays**. The text size stays the same.

### Making your own

Right-click the overlay and choose **Settings**, or click the gear. The **Overlays** page lists your overlays, with a tick by the one in use. Click another to switch to it.

- **Your overlays** shows each overlay as a tile. The buttons above the tiles are for the one in use: **Rename** (pencil), **Duplicate** (two pages) and **Delete** (bin). Rest the mouse on one to see its name.
- To sort, drag a tile (a closed hand carries a copy of it, a line shows where it will land, and Esc puts it back), or press **Alt** with an arrow key to move the overlay in use. The tray and right-click menus use the same order. New overlays and copies go to the end.
- Changing to another overlay with unsaved changes asks whether to save them. Tick **Do not ask again** and click **Save**, and from then on they are saved without asking; **Ask to save before changing overlays**, under **Tips and questions** in the **Controls** menu, brings the question back. Closing Settings always asks.
- **+ Create overlay**, above the tiles, offers what a new overlay starts from: **Empty**, **12VHPWR Pins**, **Left screen border**, **Right screen border** and **Top, Left and Right**. For **Empty**, type a name and press Enter, or Esc to cancel. Left empty, it is called **My overlay #1**, then **#2** and so on. To be asked on a full screen instead, switch on **Show the name screen for a new overlay** under **Tips and questions** in the **Controls** menu.
- Below it is the **board**: four squares, one for each part the overlay can have, each with a small picture of it. Click a square to open its menu beside the board. A **+** starts another overlay.
- **Save and show**, at the bottom, saves and shows the overlays. A new overlay comes to the middle of the screen, and a small moving picture shows how to move it: rest the cursor on it while two sparks close in, a bar appears, drag the bar. **Reset** beside it empties the board, after asking, and offers the ready-made ones to start again from; **Undo** brings the old one back.

![An overlay with pins, power, temperatures, an FPS graph, the GPU clock and system RAM](../images/overlay-custom.png)

### Arranging the tiles

Mouse over an overlay and click the overlay's settings button beside it, or right-click it and choose its settings. With several overlays the button is on
the overlay's number: click the number. The **bin** 🗑️ below removes that overlay, after asking. While that menu is open, the tiles of
every overlay have an outline and can be moved on the screen, also when the overlay is locked. The blue frame shows which overlay the menu is about.

![The menu of an overlay beside it: every tile has an outline, and the menu has Show as, Arrangement and Readings](../images/layout-editor.png)

- Drag a tile to move it, or onto another overlay to move it there. In a column a blue line shows where it goes.
- Drag a tile from another overlay into this one to bring it here. Click a tile in another overlay and the menu goes there.
- In a grid, drag the corner of a tile to make it **Small**, **Medium** or **Large**.
- Drag a tile past the side of a grid and the grid grows. Further away it becomes its own overlay.
- **Show as** and **Arrangement** in the menu are for this overlay only. **Freeform** lets you place its tiles anywhere and drag any side or corner of a tile for any size. Drag a tile between or over others and they make way for it; move on and they go back. In a **Grid** a tile stays where you let it go, also below another or with a gap beside it; let go on another tile, the two change places. A grid is remembered while the overlay is something else, and comes back when you choose **Grid** again. While the menu is open there is extra room around the tiles, so a tile is easy to take hold of; drag the corner of the overlay itself, further out, to size all of it.
- Move tiles that are beside each other, in a **Grid**, **Row** or **Freeform**, to the left or right side of the screen and KelVolt asks **Switch to Column?** Move them away and they are as before. Tick **Do not ask again** to keep your answer; **At a side of the screen** in the menu of an overlay (**Ask**, **Column** or **Stay**, for every overlay) changes it.
- Click a tile for its own menu. **‹ Back** returns.
- **Settings**, at the bottom of the menu, opens the settings for all overlays, as the gear in the title bar does.

Changes are saved at once. **Undo** puts back everything changed since the menu opened, and **Done** closes it.

### The KelVolt window

Settings opens as a normal window, called **KelVolt**. It is in the taskbar, and you can minimize, maximize and resize it. Its **X** closes only the window; the app stays by the clock.
While it is minimized it does not hold the overlay on screen, so **On-screen alerts** can hide the overlay again.

To take a reading off an overlay with the keyboard, click the overlay's settings button, click the tile, and press **Del**. **Undo** puts it back.

### Saving

- In Settings, changes to an overlay are a preview until you press **Save** or **Save and show**, at the bottom. **Save** keeps them and leaves you where you are; **Save and show**, on the **Overlays** page, also puts the overlay on your screen. **Undo** drops the changes made since you last saved.
- **Done**, closing the window, switching overlays, **+ Create overlay**, **Duplicate** and quitting the app all ask first if anything is unsaved. **Cancel** goes back.
- The questions before removing an overlay, resetting the board and combining two overlays have **Do not ask again**. To have them asked again, or to switch the moving picture off, use **Tips and questions** in the **Controls** menu.
- If the overlay is unlocked, **Done** also asks whether to lock it. Tick **Do not ask again** to keep your answer; **When I click Done** in the **Controls** menu changes it later.
- **Delete** takes effect at once, after asking.
- Everything else, such as **Appearance** and **Controls**, is saved as you change it.

## An overlay for each game

![The Overlays page: two overlays, each marked with its game, and below them the choice "Automatically switch overlays" with four small pictures of what you will see](../images/games.png)

1. In Settings, open the **Overlays** page and click the overlay for your game. 
2. Click **Assign games**, tick the games that use this overlay and click **Continue**. The list has the games installed from Steam, Epic, GOG, Ubisoft, EA, Battle.net and the Xbox app, the programs now running, and programs that have filled the whole screen while KelVolt was running. So a game from anywhere else appears once you have played it in full screen or borderless, and stays after you quit it. **Browse…** picks its `.exe` file instead, also when Windows does not let KelVolt see where the game runs from. One overlay can have several games; untick a game to take it off. In **Your overlays** the game is written under the overlay's name, with **+1** and so on for more; rest the mouse on the tile to see them all. A new overlay you have not named takes the name of its first game. KelVolt remembers the folder too, so two games with the same file name stay apart; after moving or reinstalling a game that is not from a store, tick it again. Web browsers and game launchers are not listed as running programs.
3. Under **Game overlay behaviour**, select what happens. It is one choice for all your games.

| Choice | No game open | Game open, you are elsewhere | In the game |
|---|---|---|---|
| **Automatically switch overlays** | Your desktop overlay | The game's overlay | The game's overlay |
| **Show while the game is running** | Nothing | The game's overlay | The game's overlay |
| **Show only when the game is active** | Nothing | Nothing | The game's overlay |

A game you chose before stays in the list, running or not; the **✕** beside a program that is from no store takes it out of the list; **Removed** at the bottom of the list shows those programs, each with **Restore**. Several overlays can have the same game, and **Duplicate** copies an overlay's games with it. The one it opens has a yellow label with **▶**, the others a grey one; to change it, click another and then **Set as default game overlay**. While you play, right-click the overlay or use the tray icon to switch to one of the others.

The **desktop** overlay is marked in the list. **Set as desktop overlay** is the house button on a row, and **Set as default game overlay** the **▶** button. To use another one, click it and then **Set as desktop overlay**. The other two choices have no desktop overlay, so the button is greyed and a line under the choice says why.

- Click **Save and show** to keep the changes. Nothing changes on screen while the KelVolt window is open.
- An overlay you show, hide or select by hand stays that way until a game starts or closes. With the third choice, showing or selecting by hand also ends when you switch into or out of the game; an overlay you hide stays hidden.
- Play in **Borderless** or **Windowed fullscreen**. Nothing can show over a game in exclusive fullscreen.
- With **On-screen alerts** on, an alert still comes up while the choice keeps the overlay off the screen.
- KelVolt reads only the names of running programs and their window titles. Nothing is added to the game.

## Choosing readings

Mouse over the overlay, click the overlay's settings button and then **Readings**. Or right-click the overlay or the tray icon and choose
**Readings…**, which opens the same menu with the list already open. The list has the menu to itself; **‹ Back** returns to the rest.

![The menu beside the overlay with Readings open: the readings that are on at the top, the others in categories below](../images/readings-menu.png)

- **Connector**, at the very top, says whose connector readings you see: your WireView's or your graphics card's. With both, the WireView is used until you pick the card. The choice is kept.
- **On this overlay** has the readings it shows. The switch takes one off, the bell is its [alarm](#alarm), and the reading's own settings button, or its name, opens its menu. Beside the name is its category: switch it off and that category opens, with the reading lit up in it. The last reading stays.
- **More readings** has the rest in five categories. Click one to open it and switch a reading on. With several overlays, a reading that is in another one says so, and switching it on moves it here.
- **Where readings come from**, at the bottom, is a link to the **Controls** menu in Settings, with the pin source, download links for the monitoring tools and **Undo FPS setup**.

Changes show at once. **Done** keeps them, and **Undo** puts back everything changed since the menu opened. An overlay
without any reading says **Add a reading**; click that to open the list.

What each reading is and where it comes from is in [Readings and supported cards](readings-and-cards.md).

## Changing a tile

Click a reading while the menu of its overlay is open, right-click it at any time, or click its name under **Readings** in the menu of its overlay. Everything is on one page. You type its name at the top. Below that are:

- **Look:** size, design, sides and colour.
- **Alarm:** the [alarm](#alarm) switch, and the Warning and Critical limits. **Sound and other alarm settings** beside it opens **Alarms and alerts** in Settings.
- **Opacity:** how solid the tile is. **Use for all** gives it to every tile in the same overlay. That of the overlay is in the menu of the overlay.

The six pins count as one tile. **Swap sides**, under **Look**, puts the picture on the other side of the words; it is grey while they are not beside each other. To remove a tile, click **Remove** in its menu or switch it off under **Readings**.

What counts where:

- **Names** belong to one saved overlay. For the pins it is the word before the number. The bar keeps its short names, except for the two probes.
- **Limits** are the same in every overlay.
- **Colours** are separate for tiles, the bar and the text line. Picking one changes whichever is showing.

## Bar and text line

**Bar** puts every reading on one line, grouped under coloured names, much like a handheld's performance bar. **Text line** shows them as plain text.

![An overlay shown as text: six readings under the names of their groups](../images/overlay-text.png)

**Groups on the bar**, in the menu of an overlay that is a bar, lists the groups from left to right:

- Drag a group up or down to move it. You can also drag it on the bar itself.
- The switch turns the whole group off, and on again with the readings it had.
- **Change** opens a group, to switch single readings on or off. For another order, click **Set order** and then the readings one after another.
- The coloured square changes the group's colour, on the bar and in the text line, in every overlay.

Each overlay has its own order, and the tiles keep theirs.

To arrange a bar or text by hand, open the menu of its overlay and drag a group by its name beside, above or below another one. A reading moves the same way inside
its own group. **Reset arrangement** undoes it.

Drag a group away from the overlay to make a new overlay of it, or onto another overlay to add it there. An overlay can have up to four.

## Separate overlays

An overlay can be split into up to four, each in its own place and size, on any monitor.

![A game with three overlays: FPS, 1% low and frame time at the top, graphics card readings at the left and CPU readings at the right](../images/overlay-separate.png)

- **New overlay:** click an overlay's settings button and then **New overlay**, or right-click it or the tray icon and choose **New overlay…**. A box shows where it goes. Switch on the readings you want in it; one from another overlay moves over. Without any reading, no overlay is made.
- **Move a tile out:** right-click it and choose **Move to its own overlay**.
- **Split by dragging:** open the menu of the overlay with its settings button and drag a tile far away from the others. It becomes an overlay of its own.
- **Combine:** drop one overlay on another by its **Move** handle and click **Combine**. It takes the look of the one it lands on. Or right-click and choose **Combine into one overlay**.
- **Move a reading:** open the menu of the overlay you want it in, click **Readings** and switch it on there. Or use the numbers in the menu of the reading.
- **Hide:** right-click an overlay and choose **Hide overlay 2**, or press **Ctrl+Alt+2**. It keeps its place. **Show overlay 2**, in the same menu or that of the tray icon, brings it back.
- **Remove:** right-click and choose **Remove overlay 2**. Its readings leave with it. **Hide** and **Remove** are also at the top of the menu of an overlay. KelVolt asks first, and **Undo** puts it back.
- **Monitors:** when a monitor is switched off, its overlays come to one that is left, and go back when it returns.

**Its own look:** click an overlay's settings button, or right-click it and choose **Overlay 2 settings**. There you change its
background opacity, **Show as**, **Arrangement** and **Use compact tiles**, so one can be a bar, another text and another tiles.
**Use compact tiles** on the **Overlays** page of Settings is for all of them; one with its own keeps it, and the round arrow goes back.

## Appearance

All of these are in the **Appearance** menu in Settings.

- **Menu colours** makes the menus **Dark** or **Light**. **Same as Windows** (the default) follows the colour Windows has for apps, also when you change it there. The sun or moon at the top right of Settings switches between light and dark in one click. The overlay itself stays dark. The menus move as those of Windows 11 do; to stop that, turn off **Animation effects** in Windows, under **Accessibility**, **Visual effects**.
- **Background opacity** and **Tile opacity** fade the panel and the tiles separately. They are global; a single tile or overlay can have its own, and the round arrow beside it goes back to the global setting.
- **Fade all text and bars** fades those too. Without it they stay solid.
- **Style** shades every box: **Flat** (the default), **Depth** (shaded) or **Glow** (shaded, with a soft light around meters and lines).
- **Graph motion** sets how smoothly graph lines and drawn fans move: **Balanced** (the default, about 15 times a second), **Smooth** (about 30) or **Off** (graphs move only when a new reading arrives, and fans stand still).
- **Flowing graphs** (on by default) shows the last minute with the newest readings stretched out, so they move quickly as they arrive and slow down as they age.
- **Grid lines** adds lines behind the graphs.
- **Overlay name** replaces your PC's name in the title bar, or hides it.
- **Decimals** can be 1, 2 or 3.

Depth, Glow, Smooth and Flowing graphs use somewhat more of your CPU. The bottom left of Settings shows what the overlay uses,
updated every 2 seconds and counted the way Task Manager does.

The same overlay over a bright background, at three opacity settings:

![One overlay over a bright landscape at three opacity settings: faded panel and tiles, faded text and bars, and a solid temperature row on an almost clear overlay](../images/overlay-opacity.png)

A tile past its Warning or Critical limit keeps its opacity unless its [alarm](#alarm) is on. With on-screen alerts on it turns solid until
the reading has been normal for five seconds.

## Tile designs

Each reading has 20 designs, and each one fits every size: S, M, L and Freeform. Make a tile larger or smaller and it keeps its design. The words and
the picture move beside or under each other, and what has no room is left out, so nothing becomes too small to read. Each saved overlay remembers your choice.
Pictures turn yellow and red at the reading's Warning and Critical limits. A reading is offered only the designs that have something of it to show.

| Design | What it shows |
|---|---|
| Fill | The tile fills up as the reading rises |
| Number | The name and a large number |
| Outline | The frame of the tile fills up |
| Segments | A row of blocks |
| Marker | A dot on a line, with the limits marked |
| Headroom | A bar for how much is left before the Warning limit. Past the limit the whole bar turns yellow or red, and larger tiles say by how much |
| Ring | A round meter |
| Lights | A round meter of small lights |
| Needle | A gauge with a needle |
| Lowest, now, highest | The number between the lowest and the highest |
| Flow | A graph of the last minute. In a small tile: an arrow that shows if it rises or falls |
| Wakes up | Columns: small and grey while the reading is calm, coloured when it moves towards its limits. In a small tile: steps that fill up |
| Limit in sight | A white line with your Warning and Critical zones always in view. In a small tile: a traffic light |
| Behind the number | A graph behind the number, through the whole tile |
| Peak | A bar with a mark at the highest so far |
| Against average | How far the reading is above or below its average |
| Change | How much the reading rose or fell in the last 15 seconds |
| History strip | The last minute as a strip of colour, with no graph to read |
| Colour tile | The whole tile in the reading's colour, turning yellow and red at the limits |

That is 19. The twentieth depends on the reading:

| Reading | Design | What it shows |
|---|---|---|
| Temperatures | Thermometer | A tube with a bulb |
| GPU Load, CPU Load, GPU Memory Used, RAM Usage | Blocks | A wall of blocks that fills up |
| Average Voltage | 12 V gauge | How far the voltage is from 12 V |
| Total Current, Highest Pin, Total Power, GPU Power | Cable | A cable with the current running through it |
| GPU Clock, GPU Memory Clock, CPU Clock | Square wave | A clock signal with its waves closer together as the clock rises |
| FPS, 1% low, 0.1% low | FPS bars | FPS now, 1% low and 0.1% low side by side |
| Frame Time | Frame bars | The same three, in milliseconds |

The cable and the square wave move while **Flowing graphs** is on.

**RAM Clock** never changes while the computer runs, so it has only Number, Square wave and Colour tile, and they stand still.

![Small tiles: the six pins with outlines, lights, headroom and a thermometer](../images/overlay-compact.png)

![Medium tiles: a ring, a graph, a thermometer, blocks, a needle, lowest and highest, the six pins as rings, and a graph behind the FPS](../images/overlay-designs.png)

![Large tiles: the six pins, a temperature graph, a power graph, the scales of Pin Imbalance and the three fans of a card](../images/overlay-graphs.png)

Three readings have designs of their own, which come first:

- **Pins:** **Six tiles** is a tile for each pin that fills with its current. The other designs show all six pins too, except History strip and the graphs. In the graphs the highest pin has the number and the other five are faint lines (Wakes up shows only the highest pin). A very small Freeform tile shows only the highest pin.
- **Pin Imbalance** has none of the last five in the table above. It has six of its own. **Balance** is a pair of scales with the highest and the lowest pin, **Spread** puts the six pins on a line, and **Ribbon** shows the highest and the lowest over the last minute with the gap filled in. **Six bars** is a bar for each pin with the highest and the lowest lit, **Two pins** is those two side by side with the gap between them, and **Connector** is the plug seen face-on, each pin coloured by its current.
- **WireView Fan:** **Spinning fans** shows one fan that turns faster as the percentage rises and stands still at 0 %, also when the number is in RPM.
- **GPU Fan:** **Spinning fans** shows every fan of your card, each with its own speed. Small tiles show the fastest. They turn faster as the real fans do, but slower than in real life. If one fan stands still while others turn, the tile says so in place of its name.

The menu of a tile shows the name of its design, such as "Ring · 8 of 20".

**Small tiles** have no room for the graphs of Flow, Wakes up and Limit in sight, so they show an arrow, steps and a traffic light. The arrow points up or down when the reading rose or fell in the last 15 seconds, and is grey when it is steady. Any design shows a smaller picture, or just a thin bar, when you make its tile very small.

**Graphs** have a line at the right with a tag for the current value, and the number at the top changes with the scale. FPS and Frame Time have a faint second line for the 1% low and the average in Flow and Limit in sight.
A graph shows the last minute. With Flowing graphs off, it shows the last 5 to 60 seconds, depending on how often the reading updates.

Highest and lowest count from when the overlay starts; unlock the overlay and double-click a tile to reset them.

## Alarms and alerts

What you hear, you also see: a reading that sets off a sound pulsates on the overlay. The top of the **Alarms and alerts** menu names it under **Going off now**; click the name to open its menu.
A **Warning** or **Critical** that is switched off never alerts and makes no sound.

Each reading has one **Alarm** switch. It works in one of two ways, as **On-screen alerts** is off or on. Both can have an [alarm sound](#alarm-sound).

### Alarm

While the overlay is on screen, a reading past its Warning value pulsates in yellow. Past Critical it pulsates in red, twice as fast.
With tiles the whole tile pulsates; on a bar or text line, a block of colour behind the number does.

- Switch it on in the menu of a reading, or for all of them in the **Alarms and alerts** menu. The pins, GPU Hot Spot and GPU memory temperature have it on from the start.
- It waits 3 seconds, pulsates for 5 and rests for 10, until the reading is back to normal. It keeps its colour while it rests. Critical does not rest.
- **Timing** changes that for every reading, or for one in its own menu.
- On a bar the pins pulsate together. In text only the pin that is past its limit does.

### On-screen alerts

On-screen alerts keep the overlay hidden until a reading with its alarm on reaches its Warning value, or its Critical one when Warning is off. Switch it on with the bell in the title bar, in the right-click menu or in the **Alarms and alerts** menu in Settings.

![The Alarms and alerts menu in Settings, with the readings that have an alarm and what appears](../images/settings-alerts.png)

- **What pops up:** the readings with their alarm on. Choose them and their numbers in the **Alarms and alerts** menu. The bell beside a reading in the menu of its overlay does the same. The round arrow puts back the usual number, and the switch turns its Warning off or on.
- **How it looks:** each reading can alert **As in overlay** (the start), as a tile of size **S**, **M** or **L** in any design, as a short **Bar** strip, or as **Text**. **Use for all readings** copies one look and its size to the others, and the preview shows them together. The looks are the same in every overlay. With **Show** set to **Everything** they are not used.
- **Find a reading:** click it in the preview. Its line comes to the top of the list, with its look open.
- **How large it is:** the preview shows the alerts at their real size. Mouse over a reading in it and drag its corner, or use the **Size** slider under its look. The tiles in your overlays do not change. An alert you never resized is as large as your overlay, and the round arrow beside the slider puts that back. Alerts that do not fit on the screen together shrink until they do.
- **Where:** alerts appear at the top left of the screen, in the order they went off. **Where** moves them to the top center, the top right or a spot of your own.
- **Wait before showing** (0 to 60 seconds, 0 at the start) is how long a reading must stay past its number first.
- **Alarm for** (5 seconds at the start) and **Then rest for** (10) are how long the alert pulsates and rests. They are the same times as those of the [alarm](#alarm). At Critical it does not rest.
- **Keep showing for** (1 to 60 seconds, 5 at the start) is how long the alert stays once the reading is back to normal.

**To peek while it waits,** click the small bell in the corner of the screen. The overlay shows for 5 seconds, counted down in the bell; **Hide again after**, under **Timing**, changes that.
It does not count while your cursor is on the overlay, and starts 3 seconds after the cursor has left. The show/hide hotkey keeps the overlay up.

### Alarm sound

Select **Glass chime**, **Wooden tap** or **Soft pulse** beside **Alarm sound** in the **Alarms and alerts** menu. It is off until you do. The button beside it plays the Warning sound and then the Critical one.

- It repeats until the reading is back to normal, with one sound for Warning and another for Critical. With **Timing** set to **Don't repeat**, Warning stops when the pulsating does.
- It follows the alerts you have: the readings with their alarm on, or with on-screen alerts on, the ones that pop up.
- While you have hidden the overlay it is silent. With several overlays, a hidden one is.
- **Repeat** opens two sliders that set how often each of them repeats, from 1 to 10 seconds (2 at the start). Let go of one to hear its sound twice, that far apart; the timeline below shows both. The round arrow puts back the usual times.
- **Volume** changes only this sound. Try it with a game running.

## Updates and settings file

- **Updates:** a few seconds after it starts, the app asks GitHub once whether there is a newer version. If there is, it shows **Download update?** at the bottom right of the screen, and **Download** opens the download page. Turn this off with **Don't tell me again**, or with **Tell me about updates when the app starts** on the **About** page. *Check for updates* there also shows what is new.
- **Export and import:** **Export…** under **Your settings** on the **About** page saves all overlays and settings to one file. **Import…** replaces yours with those in such a file: it asks first, keeps a copy of your settings next to the settings file (`settings.before-import-….json`), and restarts KelVolt. A damaged file, or one from a newer version, changes nothing.
- **Settings file:** everything is saved in `%APPDATA%\wv2-overlay\settings.json`. Delete that file to reset everything.
- **Coming from an older version?** A single Custom layout becomes "Custom 1". Basic, Power or All becomes an overlay of your own with that name, if you were using it.
