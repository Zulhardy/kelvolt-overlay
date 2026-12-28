# Changelog

## 2026-12-28 — Clearer reading names

### Changed
- New names: **12VHPWR Pins**, **Pin Imbalance**, **Max Pin Current**, **GPU Memory Clock**, **GPU Memory Temp**, **GPU Hotspot Temp**, **GPU Memory Used**, **GPU Fan Speed**, **RAM Usage**, **RAM Clock**, **1% Low FPS** and **0.1% Low FPS**. Names you gave yourself stay.
- A new order of the readings in the lists under **Readings**. Your overlays stay as they are.
- A tile too small for a full name shows the short one, such as **Hot Spot** or **RAM**; on **Max Pin Current** it still says which pin.

## 2026-12-28 — An overlay for each game

### Added
- **Game ▾** on the **Overlays** page: give a saved overlay a game, from the programs that are running or by browsing for its `.exe`.
- **With your games**, under the list: **Change overlay with the game** (default), **Show only while the game is open** or **Show only while I am in the game**, with four small pictures of the chosen one.
- An **Everyday** mark and **Make everyday**: the overlay you see when no game is on.
- The Help topic **Give each game its own overlay**.

## 2026-12-28 — Start with Windows

### Added
- **Start with Windows** at the top of the **Controls** menu in Settings, off until you switch it on. At sign-in only the overlay and the icon in the system tray appear.
- If it is turned off in Task Manager or Windows Settings, the switch says so. A moved or renamed `KelVolt.exe` is found again the next time you open it.

## 2026-12-28 — Export and import settings

### Added
- **Export…** and **Import…** under **Your settings** on the **About** page: all overlays and settings as one file, to keep a copy or to move to another PC. Importing asks first, keeps a copy of your settings, and restarts KelVolt. A file that cannot be used changes nothing.
- **Import settings from a file** on the first-start screen.

## 2026-12-28 — Help: moving pictures and clearer wording

### Changed
- The moving pictures under **How to** show the app's own title bar, settings button and menus, in place of drawn look-alikes.
- The user guide, the alerts and reading settings (tips and screen reader names) and one caption say "Warning value" and "Mouse over", as Help does.
- "Rest the pointer" is now "Rest the cursor" in Help, the title bar setting and the Move tutorial, and the countdown setting and user guide say "cursor" too.
- Help uses one name for each thing: "Warning value", "the KelVolt icon in the system tray", "Alarms and alerts" on its button, and matching captions and titles ("FPS shows no number", "Hear a sound when alarms go off").
- The "See-through" heading in Appearance and in the menu of a reading is now "Opacity".
- More Help topics and picture captions reworded. The alarm picture names the waiting time set in Timing.
- Help says "Mouse over the overlay" where it said "Point at", and so does the setting "Hide it until I mouse over the overlay".
- Clearer wording in Help on moving tiles, opacity, undoing changes and locking; two topics are now "Lock the overlay in place" (also the tutorial) and "Adjust overlay opacity".

### Added
- Eight topics under **More** in Help have a moving picture, with the app's own menus drawn close up where a step is done in one: alarm pulse, alarm sound, ready-made layout, change one overlay, hide or remove an overlay, how a reading looks, keyboard and see-through.

## 2026-12-28 — Guided tutorials

### Added
- After the first **Save and deploy** of a first start, a small card offers three short lessons: **Lock it for your game**, **Change a reading** and **Add a reading**. You do each step on your own overlay; a blue and pink ring marks what to click. It is offered once.
- **Show me** on the Help topics **Lock it for your game**, **Choose readings** and **Change how a reading looks** starts the same lessons at any time.
- A lesson rings what its words name, with a ring that zooms in again and again, names the line to choose, has **Back to lesson** (only **Close** when started from Help). The card glides aside for a right-click menu.
- Help draws the buttons it speaks of.
- **Reset lessons** on the card of the lessons.
- A lesson **Set an alarm**, from Help's **Make a reading pulse when it is too high**: it sets the alarm on a reading and tries **On-screen alerts**.
- **Show the starter lesson** in Help brings the card back.
- The card stands by the overlay you moved first (else the first overlay), and the title bar shows there; another overlay in the card's place makes way and goes back afterwards.

### Changed
- The Help topic **Change one reading** is now **Change how a reading looks**, as its lesson.
- The small eye and bell in the corner of the screen are solid with a white edge, and the eye and padlock in the title bar are brighter and larger.
- With one overlay, its wrench shows only while you point at it or its menu is open, also while Settings is open.
- New names: **Alert mode** is **On-screen alerts**, the **Alerts** page is **Alarms and alerts**, **Watch in alert mode** is **Include in on-screen alerts**, **Watch these readings** is **Readings in on-screen alerts**, and the alarm in a reading's menu carries its name (**FPS Alarm**). Nothing else changes and saved settings stay.
- A lesson asks to mouse over the overlay when the title bar is away, instead of keeping it up.
- A locked overlay is described as **locked in place**, in the lesson and in Help.
- A new overlay on the board shows the readings with every group closed.
- The list of readings has no **More readings** heading.

### Fixed
- Help said the locked padlock turns yellow; it turns red.

## 2026-12-28 — Sparks, questions and fixes

### Added
- While you rest the pointer on an overlay, a blue and a pink spark close in around it and flash as the bar appears. The move picture shows the same.
- **Do not ask again** on the questions before removing an overlay, resetting the board and combining two overlays. **Tips and questions** in the **Controls** menu brings them back and can switch the move picture off.
- Download links for GPU-Z, HWiNFO64 and AIDA64 in the **Controls** menu.

### Changed
- With no WireView or pin sensors, the list of readings says which readings need one of those programs, and which need a WireView or a supported card.
- The move picture shows only for a new layout.
- A single overlay has its title bar beside it, as several overlays do. It stays the size of a Windows title bar however small the overlay is, and showing it no longer changes the overlay's size.
- The note about moving tiles, beside the board, is reworded and has a picture of the overlay's settings button. The move picture says "settings button" instead of "wrench".

## 2026-12-28 — The move hint, the connector and columns

### Added
- A **Connector** drop-down at the top of the list of readings: the WireView or the graphics card, the same choice as **Pin source**. It can be picked when you have both.
- **Switch to Column?** has **Do not ask again**. **At a side of the screen** in the menu of an overlay (**Ask**, **Column**, **Stay**) changes the answer.

### Changed
- After **Save and deploy**, a small moving picture shows that you rest the pointer on the overlay, a bar appears, and you drag it.
- With a WireView in use, its readings and the connector's are one group, **WireView readings**. With the card as the source, the group carries the card's name.
- **Switch to Column?** is asked for tiles in **Row** and **Freeform** too, and for a layout of one overlay.

## 2026-12-27 — First run and the board

### Added
- A first start: a splash, then **Create overlay** or **Load overlay**. Creating asks for a name and opens an empty board. **Skip**, or closing the window, shows the ready-made overlay as before; closing after adding readings asks first.
- The **Overlays** page is a board of four squares, one for each overlay of the layout, with a small picture of each. A click opens that overlay's menu beside it.
- **Save and deploy** shows the overlays. A new one comes to the middle of the screen with "Drag it where you want it".
- **Reset** empties the board, after asking.

### Changed
- The menu beside the board says that tiles are moved on the overlay after **Save and deploy**, and why.
- **+ Create** asks for a name first. The title bar shows the layout's own name.
- The ready-made layouts are offered while the board is empty.

### Removed
- **Show as**, **Arrange** and **New** for every overlay at once, on the **Overlays** page. Each overlay has these in its own menu.

## 2026-12-27 — Designs that match the reading

### Added
- Five new designs for every reading that changes, except Imbalance: **Peak**, **Against average**, **Change**, **History strip** and **Colour tile**.
- A design made for the kind of reading: **Blocks** for loads and memory used, **12 V gauge** for the voltage, **Cable** for current and power, **Square wave** for clocks, **FPS bars** and **Frame bars**.
- **Two pins** and **Connector** for Imbalance.

### Changed
- Each reading offers its own list of 20 designs. A design is offered only where the reading has something to show in it.
- **RAM Clock**, which never changes, offers three: **Number**, **Square wave** and **Colour tile**.

### Removed
- **Thermometer** on readings that are not temperatures. A tile saved with it takes the design that fits its reading.

## 2026-12-27 — The KelVolt window

### Changed
- The **Layout** page of Settings is now **Overlays**.
- **Arrange** on that page also has **Freeform**, for all overlays at once.
- Settings is now a normal window called **KelVolt**: it is in the taskbar, can be minimized, maximized and resized, and no longer stays on top of everything. Minimized, it no longer holds the overlay on screen, so **Alert mode** can hide it.
- The overlay’s title bar has flat, wider buttons as in Windows, with the **X** at the far right. It still takes two clicks.

### Added
- The menu of an overlay has **All tiles opacity**, for all its tiles at once.
- A **bin** below the wrench beside an overlay removes that overlay, after asking.
- The notes under a setting in the menus are shorter: a blue **Global setting** link, or **Individual setting**.
- **Enter** in Settings (after a Help search, on a list or a slider) no longer presses **Done** and closes it.
- The padlock of a locked overlay is solid red, in place of a dark outline on a yellow block.
- With several overlays, the number beside each is now also its wrench: one button, with a small wrench on it.
- The bell in the title bar is filled yellow while **Alert mode** is on, and the title bar's buttons are spaced as in a Windows title bar.
- **Del** takes a reading off the layout while its menu is open, the same as **Remove**, with **Undo** offered.
- Your saved layouts are a list instead of a drop-down. The loaded one has a tick, with **Rename**, **Duplicate** and **Delete** in its row. **New** and the ready-made layouts are under **Create overlay**.

## 2026-12-27 — Title bar size and Undo

### Fixed
- The title bar inside a large overlay stays the usual size, as high as that of a Windows 11 window. It used to grow with the overlay.
- **Undo** in the menu of an overlay also brings back the colour of a group on a bar or in text.

## 2026-12-27 — Menus that move like those of Windows 11

### Changed
- The right-click menu and its lists slide open. A page of Settings rises into place while the blue mark glides to its name. The menu beside an overlay grows open, and the menu of a reading comes in from the right.
- What you fold open slides out from under its line, switches and choices glide, and changing between dark and light fades over.
- What you click counts at once; nothing waits for a movement. With **Animation effects** off in Windows, nothing moves.

## 2026-12-27 — Resize the alerts in their preview

### Added
- In the **Alerts** menu, drag the corner of a reading in the preview to make its alert larger or smaller, in every look: **As in layout**, **Small**, **Medium**, **Large**, **Bar** and **Text**. The tiles in your overlays stay as they are.
- A **Size** slider under the look of each reading sets the same size in percent. The round arrow lets the alert follow the size of the overlay again.
- Click a reading in the preview and its line comes to the top of **Watch these readings**, with its look and size open.

### Changed
- The preview shows the alerts as large as they are on the screen, and scrolls when they do not fit.
- **Use for all readings** also copies the size.

## 2026-12-27 — New right-click menu

### Added
- Point at **Settings** in the right-click menu and its pages slide out: **Layout**, **Appearance**, **Alerts** and **Controls**. A click on **Settings** itself opens Settings as before.
- Point at **Tiles** under **Show as** in that menu to choose **Grid**, **Column**, **Row** or **Freeform**. It works from a bar or text too, in one click.

### Changed
- The right-click menu, also that of the tray icon, has the look of the other menus and is dark or light as they are.
- The layout in use has a tick instead of a dot.

## 2026-12-27 — Light menus

### Added
- **Menu colours** in the **Appearance** menu: **Dark**, **Light** or **Same as Windows**. All open menus change at once. The overlay stays dark.
- A sun or moon at the top right of Settings switches the menus to light or dark in one click.

### Changed
- The menus follow the colour Windows has for apps, unless you choose one yourself. If your Windows is light, they are light after the update.
- A reading chosen under **Also show** has a blue edge, so it is easier to tell from the others.

### Fixed
- The note under **Volume** is no longer cut off.

## 2026-12-27 — You always see what sets off the sound

### Added
- **Going off now** at the top of the **Alerts** menu names every reading that is past a limit. Click its name to open its menu.
- **All alarm settings** in the menu of a tile opens the **Alerts** menu in one click.
- **Timing** in alert mode also has the pulse and the rest, so you no longer have to leave alert mode to change them.
- Every reading under **Watch these readings** has a switch for its Warning, and says so when it is off.

### Changed
- In alert mode the reading that alerts pulses and rests as an alarm does, as a tile, a **Bar** or **Text**, also while a menu or Settings is open.
- **Use for all** beside the opacity of a tile changes only the tiles in the same overlay.
- GPU RAM Clock on NVIDIA cards warns from 2100 MHz instead of 1440, so a card at its usual speed does not. The old usual limits change with it; other numbers you typed stay.

### Fixed
- A Warning or Critical that is switched off no longer alerts or makes a sound in alert mode.
- A reading in a hidden overlay makes no sound while another overlay is on screen.

## 2026-12-27 — New look for the menus

### Added
- An icon in front of almost every setting, in Settings and in the menus beside the overlay.

### Changed
- Every menu and question has the look of the Windows 11 settings: each setting in a card of its own, larger notes, one style for buttons, switches and boxes. The right-click menu follows later.
- The menu of a tile is one page, without tabs: **Look**, **Alarm** and **See-through** are below each other. You type its name at the top, and **Use for all** is beside the slider. Click another tile and its menu opens scrolled to the same place.

### Removed
- **Overlay background** in the menu of a tile. It is in the menu of the overlay, with the wrench.

## 2026-12-27 — Small medium tiles show the design you picked

### Fixed
- **Pins**: a medium or large tile shows all six pins in the smallest overlay too. It used to show only the highest pin, also with **Six tiles**. Where there is no room for the names, the six stand in order, pin 1 on the left. In the lowest tiles **Lowest, now, highest** still shows the highest pin alone.
- **Flow**, **Wakes up** and **Limit in sight** are graphs in every medium and large tile. In a small overlay most readings had a small sign instead. The graph now goes under the name and number there.
- **Lowest, now, highest** shows both numbers in every medium and large tile.
- **Outline** goes round the tile for GPU RAM Temp and GPU RAM Clock too, and in low tiles these two show the picture of every other design instead of a thin line.

## 2026-12-27 — The README says what is coming

### Added
- **Coming in the next version** in the README: a short list of what is new since 1.11.1 and not in the download yet, with the picture of three overlays.

### Changed
- The rest of the README describes 1.11.1, the version people can download, with the pictures and the guide of that version. It described features that are not released yet as if they were. The wording is simpler too.

## 2026-12-27 — A crash with very small tiles

### Fixed
- KelVolt could stop while you dragged an overlay very small, switched its layout or changed overlays. For a moment a tile had almost no height or width, and some designs could not be drawn that small. Such a tile now shows only its background. All other tiles look as before.

## 2026-12-27 — Drag readings between overlays from either side

### Changed
- While the menu of an overlay is open, the tiles of every overlay can be dragged, so you can bring a reading in from another overlay. Before, only the tiles of the overlay itself could be dragged. Bars and text work the same way.
- The blue frame still shows which overlay the menu is about. Click a tile in another overlay and the menu goes there. Hidden overlays stay hidden.

### Fixed
- The title bar beside an overlay has one size, as high as that of a Windows 11 window, and its buttons are as large as before beside a small overlay. It used to grow with the overlay: beside a wide bar or text line it could be more than twice as large as beside a grid.

## 2026-12-27 — A grid of any size

### Added
- A grid is remembered. Make the overlay a Column, a Row, Freeform, a Bar or Text and choose **Grid** again: every tile is back in its place, also after a restart.
- **Switch to Column?** With several overlays, KelVolt asks this when you move a grid to the left or right side of the screen. **Yes** puts the tiles below each other, row by row; away from the side the grid comes back. **No** keeps the grid. Before, it became a column without asking.

### Changed
- A **Grid** is no longer always four small tiles wide. Drag a tile past any side and the grid grows there; the larger panel shows before you let go. Drag it back and the grid shrinks. The other tiles stay where they are and keep their size. Further away the tile still becomes its own overlay.
- A grid is as wide as its tiles, without an empty strip beside them, and one with a single row is lower than before.
- A grid with only large tiles is a real grid: a tile can go beside another.
- In a column at the side of the screen, a tile dragged beside another makes it a grid.

## 2026-12-26 — Larger numbers in medium and large tiles

### Changed
- **Fill**, **Number** and **Outline**: in medium and large tiles the highest and lowest are beside the number instead of under it, so the number is no longer smaller than in a small tile.
- **Ring**, **Lights** and **Needle** use the whole width of a large tile: a larger number, the picture in the middle, and the highest and lowest on the other side. **Swap sides** changes the two outer parts.
- Both work in a smaller overlay too. Only in the lowest tiles, which hardly hold the name and the number, are the highest and lowest left out.

## 2026-12-26 — Tiles in a grid stay where you put them

### Changed
- In a Grid a tile goes where you let it go: beside, below or in a gap. A blue frame shows the place. The other tiles stay where they are, also when that leaves a gap.
- Let go on another tile, the two change places. A tile that does not fit there goes down instead.
- A layout you never rearranged looks as before.

## 2026-12-26 — The blue line in a column

### Fixed
- While you drag a tile in a column, the blue line lies above or below a tile instead of beside it, and the upper or lower half of the tile under the pointer decides where yours goes.

## 2026-12-26 — Tiles make way for the one you hold

### Changed
- In Freeform the other tiles step aside for the tile you drag, so it fits between two others however close they stand. They are back in their places when you move on. In a row or column tiles change places the same way. Esc puts everything back.

## 2026-12-26 — Tiles that are easier to tell apart

### Added
- **Design** in the menu of a tile shows the name of the design beside its number, such as "Ring · 8 of 15". The pictures of the alert designs have their name as a tip.

### Changed
- **Wakes up** is drawn as columns: small and grey while the reading is calm, coloured when it moves towards its limits. It shows no second line; for the pins it shows the highest one.
- **Limit in sight** is a white line with the Warning and Critical zones always in view. Before, the limit only showed when the reading got near it. A reading without limits shows the line alone.
- Small tiles have a simple sign in place of these three graphs, which need more room: an arrow for where the reading is going (**Flow**), steps for how high it is (**Wakes up**) and a traffic light for its limits (**Limit in sight**). Medium and large tiles keep the graphs. Every size still has at least 15 designs.
- A tile too small for the picture of its design shows a small version of it beside the number, and a thin bar where only a line has room. Before, it showed only the number.
- **Headroom** past the Warning limit fills the whole bar in yellow or red and says by how much, such as "4.0 °C over". It was empty, the same as with no reading.
- The short names in small tiles say which reading it is: "VRAM", "VRAM Temp", "VRAM Clock", "Sys RAM" and "RAM Clock" were all "RAM", and "GPU Load", "CPU Load", "GPU Power", "In Temp" and others had lost a word too.

### Fixed
- Many designs showed only the name and the number when the overlay was made smaller or a Freeform tile was made very small.
- Medium tiles lost the axis of their graph, with its arrow and top number, when the overlay was a little smaller than usual.
- Segments and Lights could still be all in the normal colour when the number was already yellow or red. The last light now has the colour of the reading.
- Headroom with Glow drew spikes beside the bar when little was left.
- Numbers of 10 A and more nearly touched in **Pins**, long numbers nearly touched the axis in **Behind the number**, the value beside a low graph touched the number above it, and the name nearly touched the edge in a low **Outline** tile.
- In small tiles with the name and the number on one line, the name could be larger than the number.

## 2026-12-26 — A larger title bar, and tiles without buttons

### Added
- **Swap sides**, under **Look** in the menu of a tile, puts the picture on the other side of the words.

### Changed
- The buttons in the title bar are larger, and the title bar beside an overlay is taller. On a small overlay they no longer shrink below 28 pixels. The title bar on top of an overlay keeps its height, so no saved overlay changes size; a very narrow one still has smaller buttons.
- The wrench beside an overlay, and the number above it, are larger too: 34 pixels instead of 24.
- The help picture about moving and resizing tiles shows the menu of a tile.

### Removed
- The small buttons on a tile (size, design, opacity, swap and remove). Click the tile: its menu has all of them.

## 2026-12-26 — Easier to take hold of a tile

### Added
- **Settings**, at the bottom of the menu of an overlay, opens the settings for all overlays.

### Changed
- In Freeform the panel gives the tiles extra room while the menu of the overlay is open, and hugs them closely again when it closes. No tile moves on the screen.
- Every side and corner of a Freeform tile sizes it; before, only the right side, the bottom and the corner between them did. The corners turn blue on the tile you point at.

### Fixed
- Dragging the corner of a Freeform tile often sized the whole overlay instead.

## 2026-12-26 — Tile designs that fit every size

### Added
- One list of 15 designs for every reading, the same at S, M, L and Freeform. New among them are **Outline**, **Marker**, **Headroom**, **Wakes up**, **Limit in sight** and **Behind the number**.
- **Imbalance** has three designs of its own: **Balance** (a pair of scales), **Spread** (the six pins on a line) and **Ribbon** (the gap between the highest and the lowest pin over time).
- **GPU Fan** shows every fan of the card with its own speed.
- A very small Freeform **Pins** tile shows the highest pin, in the design you picked.
- If one fan stands still while others turn, the GPU Fan tile says so in place of its name, in every design.

### Changed
- A tile keeps its design when you resize it, and arranges itself for its new shape. Nothing in a tile is smaller than 10.5; what has no room is left out.
- Saved overlays and alert tiles move to the closest new design the first time you start this version. A copy of the old settings file is kept beside it (its name ends in `.designs5.bak`). The six pin tiles look as before.
- Graphs no longer have a zero at the bottom of the scale.
- The names of the five WireView checks are shorter.
- The button that swaps the two halves of a tile shows only where the words and the picture are beside each other.

### Removed
- The designs that put two others in one tile, such as a ring beside the highest and lowest.
- The switches **Limit lines**, **Stats strip** and **Status timeline** in the menu of a reading.
- The small second line in a tile, such as "via GPU-Z", "of 24 GB" or the name of the processor. It stays where it says why there is no number, and which check fails.

## 2026-12-26 — Slider handles are easier to grab

### Changed
- The handle of every slider is a wide pill, twice as wide as the small circle it was. A click just beside it still grabs it, and it turns light blue under the mouse.

## 2026-12-26 — New overlay button

### Added
- **New overlay**, at the top of the menu of an overlay and in the right-click and tray menus. A box shows where the new overlay goes, and its menu opens with the readings ready to switch on. One that is in another overlay moves over. The new overlay looks like the one you made it from. Close the menu without choosing a reading and nothing changes; **Undo** takes the overlay away again. With four overlays the button is grey. Dragging a tile far away still works.

## 2026-12-26 — One menu per overlay

### Added
- Each reading under **On this overlay** says which category it belongs to. Switch it off and that category opens, with the reading lit up in yellow for a few seconds, so you can find it again. The category closes when you switch off one from another category.
- A small wrench beside each reading opens its own menu, the same as clicking its name.

### Changed
- The wrench opens the one menu of an overlay, and **Readings** in it now holds the full list: **On this overlay** at the top with a bell and a switch, and **More readings** in five categories below. It replaces the plain list of ticks.
- With several overlays, each menu is about its own overlay. A reading that is in another one says so, and switching it on moves it here. The last reading of an overlay stays.
- **Readings…** in the right-click and tray menus, **Add a reading** and **Set up FPS** open the same menu with **Readings** open. The yellow FPS card is at the top of the list.
- **Where readings come from** (pin source, GPU readings, GPU tool and **Undo FPS setup**) is in the **Controls** menu in Settings, since it goes for all overlays. A link below the list opens it.
- **Remove** and **Hide** are at the top of the menu, beside the name of the overlay. **Remove** asks **Remove Overlay 2?** with **Yes** and **Cancel**.
- The frame around the line, button or switch you used last is yellow in every menu, the same as the one Settings shows when a link takes you to a setting. It was blue in some places and white in others.

### Removed
- The list icon below the wrench, and the separate Readings menu it opened. With it went the list of all overlays at once and the number buttons beside each reading; the menu of a reading still has those numbers.

## 2026-12-26 — Arrange tiles from the overlay's own menu

### Added
- **Groups on the bar** is in the menu of an overlay that is a bar: put its groups in order, switch them on or off, and change their colours and readings.
- Click a tile while the menu of its overlay is open for the menu of that tile. **‹ Back** goes back to the overlay's menu.
- In the right-click menu, **Show overlay 2 as** changes the overlay you clicked. From the tray icon, **Show all overlays as** changes all of them.

### Changed
- Tiles are arranged from the menu of their overlay: click the wrench beside it, then drag, resize or change its tiles. The groups of a bar and a text line move the same way. Tiles of the other overlays stay put. Dropping a tile on another overlay, or far away to make a new one, works as before.
- Settings is for all overlays at once. **Show as** and **Arrange** in the **Layout** menu now change every overlay, also those that had their own. When the overlays differ, Settings says so, and **Undo** puts back what they had.
- Settings and the menu beside an overlay are no longer open together: opening one closes the other. Settings asks first when there is something to save.
- A hidden overlay shows faintly only while its own menu, or the menu of a reading in it, is open.
- A group dragged away from a bar or text becomes an overlay of its own, and dropped on another overlay it joins that one, the same as a tile.
- The padlock in the title bar is solid yellow while the overlay is locked, so it stands out.
- Freeform tiles always snap to the grid and to each other.

### Fixed
- Clicking the wrench or the list of another overlay moves the menu beside that overlay, also after you dragged the menu.
- The **Move** handle is in the title bar whenever the overlay can be moved, not only while its menu is open.

### Removed
- From Settings: **Readings…** in the sidebar, **Separate overlays**, **Groups on the bar** and **Freeform (advanced)**. Each is in the menu of an overlay or a click away beside it.
- **Use for all**, and the round arrows beside **Show as** and **Arrange**, in the menu of an overlay. Settings does this for all of them.
- **Line up along a screen edge** and the **Snap to grid** switch.

## 2026-12-26 — The alarm sound keeps going

### Added
- **Repeat** below **Volume** in the **Alerts** menu opens two sliders: how often the Warning and the Critical sound repeat, from 1 to 10 seconds. Both start at 2. A timeline shows both rhythms, and letting go of a slider plays its sound twice, that far apart.

### Changed
- The **alarm sound** now repeats until the reading is back to normal, at Warning as well as Critical. Before, Warning sounded only once and Critical every 10 seconds, which was easy to miss. A reading that turns Critical is heard at once. With **Timing** set to **Don't repeat**, Warning stops when the pulsing does.

## 2026-12-26 — Bars and text pulse too

### Added
- The alarm now works on a bar and a text line: past its limit, a reading's number pulses on a block of colour, yellow for Warning and red for Critical. On a bar the pins pulse together; in text only the pin that is past its limit does.
- It has the same switch, **Timing** and rhythm as on tiles, and uses the colours chosen for the bar or the text.

### Changed
- **Tile alarm** is now called **Alarm**. A reading that has it on pulses in every format, so the pins, which have it on from the start, now also pulse on a bar and in text.
- The **alarm sound** plays for a bar and text as well, without **Alert mode**.

## 2026-12-26 — A sound with the alerts

### Added
- **Alarm sound** in the **Alerts** menu in Settings: **Glass chime**, **Wooden tap** or **Soft pulse**. It is **Off** until you pick one. Picking one plays it, and so does the button beside it: first the Warning sound, then the Critical one.
- It sounds once when a reading goes past Warning and about every 10 seconds while one is past Critical. Readings that go off together make one sound, and one that hovers around its limit is not heard each time.
- It goes with the alerts on screen: a tile that pulses, or with **Alert mode** on, the readings it watches, also in a bar or text. While you have hidden the overlay it is silent.
- **Volume**, from 5 to 100%, for this sound only.

## 2026-12-26 — A shorter README

### Changed
- The README is now a short start page: what KelVolt does, how to get started and the everyday controls. The details moved to three pages in `docs/guide/`: **User guide**, **Readings and supported cards** and **Technical notes**.

## 2026-12-26 — The Readings menu is on its own

### Added
- A **Readings** menu that opens beside the overlay, without Settings. What is on the overlay is at the top, and everything else is below it in five categories that open with a click. **Done** keeps the changes and **Undo** puts back everything changed since the menu opened.
- Ways to open it: the list icon below the wrench, which comes and goes with the title bar; **Readings…** in the right-click menu and that of the tray icon; and **Readings…** in the sidebar of Settings, which leaves the open page as it is.
- With every reading off, the overlay says **Add a reading**. Clicking that opens the menu, also while the overlay is locked.
- Click the name of a reading in the list for its own menu, the same one its tile has. **‹ Back** goes back to the list.

### Changed
- A new reading joins the overlay whose list icon was clicked.
- **Set up FPS** on the overlay opens the Readings menu instead of Settings. The pin source, the GPU tool and **Undo FPS setup** are at its bottom, under **Where readings come from**.

### Removed
- The Readings page in Settings, with **New readings go to** and the source and device names on its groups. The driver the GPU readings come from is under **Where readings come from**.

## 2026-12-26 — Small overlays keep their size and place

### Fixed
- An overlay made much taller or wider by dragging a side keeps that size after a restart. Before, it came back at no more than four times its own size.
- A small bar at the bottom of the screen no longer reaches a few pixels below it while its title bar shows.

## 2026-12-25 — The title bar hides from the start

### Changed
- **Hide it until I point at the overlay** is now on by default for every overlay, whether it shows tiles, a bar or text. Before, only a bar started that way. While the title bar is hidden, clicks go to the game. It is one setting for all overlays, and anyone who has set it keeps their choice; for everyone else the title bar now fades away.
- The first time KelVolt starts, the title bar stays up for about 10 seconds, so its buttons are seen.

## 2026-12-25 — Several overlays in one layout

### Added
- A layout can be in up to four separate overlays, each anywhere on the screen. With Settings open, drag a tile well away from the overlay and it becomes an overlay of its own; drag it onto another one and it joins that. A Grid overlay at the left or right side of the screen stacks its tiles.
- A dragged tile follows the pointer over the whole screen. A line shows where it will land; with a panel around it, it will become an overlay of its own. **Esc** puts it back.
- The title bar shows beside the overlay you point at, so no reading moves, and its buttons work on all of them. It stands above whenever there is room, moves a little to the side for another overlay there, and is only below while neither works.
- While you edit, a **Move** handle in the title bar moves the overlay, or the one it stands beside; the pointer stays on it when the title bar changes sides at the edge of the screen. Dragging a reading still moves only that reading.
- Settings opens close to the pointer, and clear of the pointer, the overlays and the title bar when the screen has room for that.
- All overlays hide, lock and fade together. Each has its own size, and one at the edge of the screen stays there. The layout remembers where they are and how large.
- **Freeform** has a panel that follows its tiles, whatever shape they make, and clicks go through the gaps. Drag a tile anywhere: a blue frame shows where it will land against the others, and far away it becomes an overlay of its own. Drag its right side, bottom or corner to any size the screen has room for; the tiles beside it make room or come along. With **Snap to grid** a side also lines up with other tiles.
- Right-click menu: **Show as** switches between **Tiles**, **Bar** and **Text line**; a Freeform layout is Freeform again when it goes back to tiles, also in Settings. **Combine into one overlay** is there while the overlay is split.
- With **Bar** or **Text line**, every overlay is a bar or text of its own, with only its own readings. At the top or bottom of the screen it runs across; at the left or right side it stands up, with its groups below each other. It changes when you let go of it. In a corner or in the middle it follows the shape its tiles have. Text in a **Row** is always one line, and in a **Column** always a stack. Any side or corner of it resizes it, and it shrinks to stay on the screen. Back in **Tiles**, overlays you did not move are where they were.
- Each overlay can have its own **Show as** and **Arrange**: one a bar, another text and another tiles in a Grid, Row, Column or Freeform. Until you change one it uses the global setting in the **Layout** menu, which says which overlays have their own; the round arrow there makes them all follow again. A tile can be dragged from any format to any other, a new overlay starts like the one it came from, and combined overlays look like the one you dropped them on.
- A wrench beside the overlay you point at opens its menu, and with several overlays its number is above it. All of them show while Settings or a menu is open. With one overlay there is just the wrench.
- The menu of an overlay and that of a reading open on their own, without Settings. Changes show at once; **Done** keeps them, and **Undo** puts back everything changed since the menu opened. The overlay or tile you are changing has a blue outline.
- **Readings** in the menu of an overlay: tick a reading to add it, or to move it here from another overlay, and untick it to take it out.
- A link to a setting puts a bright yellow frame around it for a few seconds, instead of a faint blue tint.
- **Use for all** in the menu of an overlay gives every overlay its opacity, **Show as** and **Arrange**. In the menu of a tile it gives every tile the same opacity.
- Move a reading to another overlay with the numbers in its menu, or beside it in the **Readings** menu in Settings. **New readings go to**, at the top there, picks the overlay for readings you switch on.
- A reading removed from its own menu can be brought back with **Undo** in a small box.
- **Start from a ready-made layout** in the **Layout** menu: **Pins only**, **Gamer Top Bar**, **Gamer Left Grid**, **Gamer Right Grid** and **Gamer 3 Overlays**. Clicking one makes a new layout and puts it in its place on the monitor the overlay is on; the other layouts stay as they are. It remembers where it belongs, so switching between them moves the overlay.
- Arrange a **Bar** or **Text line** by hand, with Settings open. Drag a group by its name to put it left or right of another, or in a row of its own above or below, so a standing bar can be made to run across. Drag a reading to do the same inside its own group; it never leaves the group. A blue line shows where it will go, and **Esc** cancels. A bar or text you arranged keeps its shape wherever you put it; **Reset arrangement** in the **Layout** menu lets it arrange itself again.
- Text at the top or bottom has the name of each group in front of its readings.
- Every corner of a Freeform overlay resizes it, also the inner corners of an L or a gap.
- Drop one overlay on another and KelVolt asks **Do you want to combine both overlays?** A blue frame shows which one it would join. **Yes** puts them together, in Freeform with both arrangements kept; **No** leaves them separate. After combining, also from the menu, a small box offers **Undo**, with Settings open or closed; it puts them back where they were. It goes away after 15 seconds or with the next change.
- Help has **Split into several overlays, or combine them**.
- An empty Freeform layout says **Add a reading**.
- Each overlay can have its own **Background opacity**. The slider in the **Appearance** menu moves every overlay that has none of its own. An overlay's own is kept with the layout.
- Right-click an overlay and choose **Overlay 2 settings…** (or **Overlay settings…** when there is one) for its background opacity, **Show as**, **Arrange**, its readings, and a **Reset** of its place and size.
- Hide one of several overlays: right-click it and choose **Hide overlay 2**, or use **Hide** in its settings or its switch under **Separate overlays** in the **Layout** menu. It keeps its place, size and number, also after a restart, and each layout remembers its own. **Show overlay 2** is in the right-click menu and in that of the tray icon. While you edit the layout, a hidden overlay shows faintly with **Hidden** beside its number. The last one on screen stays on.
- An alert that shows the whole overlay also brings up a hidden overlay while one of its readings is the cause.
- Remove one of several overlays with its readings: right-click it and choose **Remove overlay 2…**, or use **Remove** in its settings. A question beside the overlay names the readings first, and **Undo** in the box that follows puts it back. The other overlays stay where they are, and other layouts do not change.
- **Separate overlays** in the **Layout** menu lists each overlay with its readings, what it has of its own, and a wrench that opens its menu.
- In the **Appearance** menu, round arrows beside **Background opacity** and **Tile opacity** make every overlay or tile of the layout use the global setting again, and a line says which ones have their own.
- **Separate overlays** in the **Layout** menu shows with two pictures how to split and combine, and how many overlays are on screen now, such as "2 overlays on screen". **Show me how** opens the steps in Help.
- While you drag, a label says what letting go will do: **Let go to make a new overlay** or **Let go to combine**. In a **Grid** or **Column** it also says whether the tiles go first or last, which depends on whether you hold the overlay higher or lower than the other one; in a **Row**, on left or right. A thick blue line is on that side, and the question says it too.

### Changed
- With several overlays, the menu says **Hide all overlays** and **Show all overlays**. Showing them again leaves out the ones you hid one by one.
- While Settings keeps the overlay on screen, that line in the menu is grey and says **(close Settings first)**. Before, clicking it seemed to do nothing.
- The menu of a tile has three tabs, **Look**, **See-through** and **Alarm**, and stays the same height. **Remove**, **Reset to default** and **Done** are at the bottom, as in Settings. **Reset to default** now also puts back the name and the global opacity. What is used less is under **More** on the **Alarm** tab.
- **Whole overlay** is gone from that menu: **See-through** has the background of the overlay the tile is in, and **Fade all tiles' text and bars** is in the **Appearance** menu.
- Settings that follow another one say **Global setting in Appearance menu**, and the link opens it there. Once you change one it says **Individual setting**, and the round arrow beside it uses the global setting again. This replaces **Follows Appearance** and **Auto**.
- **Show as** in the right-click menu changes the global setting, or only the overlay you clicked when that has its own; it then says **Show this overlay as**.
- The parts of Settings are called menus everywhere, no longer pages.
- The questions whether to save or delete a layout are dark, like the rest of KelVolt, and say what each answer does. **Delete** is in red.
- The question about unsaved changes has a **Cancel** button. It keeps KelVolt, Settings and your changes as they are, also when you were quitting, switching layouts or making a new one.
- **Freeform** is marked **(advanced)** in Settings.
- A group dragged on the bar moves when you let go, not while you drag; a blue line shows where.
- **New**, **Duplicate** and **Delete** in the **Layout** menu are always in sight, and so is **Restore preset** for a preset. The **⋯** button is gone.
- The look of an alert, in the **Alerts** menu, says **Small**, **Medium** and **Large** instead of S, M and L. Times in Settings are in seconds, not s, and **Avg Voltage** is now **Average Voltage**; a name you gave it yourself stays.
- The title bar no longer says **WVP2 connected**. A glowing green dot means pin readings are coming in; point at it, or open the menu, to see from which WireView or graphics card. Without one the dot is red and says why.
- Everything in Settings that opens has the same blue arrow button in front of it, and its line lights up when you point at it: groups and readings in the **Readings** menu, **More**, **Timing** and **Attributions**.
- **Top row of the overlay** in the **Controls** menu is now **Title bar**, as it can stand above or below an overlay. Help and Settings say title bar everywhere, and **Position** there is now **Position and size**.
- The title bar of a Freeform layout stands beside it, so no tile moves when it shows or hides.
- A Freeform layout from an earlier version opens with its tiles where they were, without the empty panel around them. Tiles with a gap between them stay apart until you change the layout; then they close up.

### Fixed
- An overlay stays on a second monitor that was just switched on. Windows could move it to the main screen a moment after KelVolt had put it back.
- The menu of an overlay or a reading stops at the edge of the screen while you drag it, as the overlays do. It used to go past the edge and be pulled back when you let go.
- Overlays on a second monitor go there when that monitor is switched on after KelVolt was started. They used to stay on the screen that was left, and changing the layout meanwhile made KelVolt forget their place.
- An overlay as tall as the screen, or a very small one at the bottom, stays on the screen when its title bar comes back.
- Resizing an overlay with more tiles than fit the screen no longer pushes it past the edge.

### Removed
- Dragging the edge of a Freeform layout no longer adds empty room; the panel follows the tiles. Its corners still change its size.

## 2026-12-25 — Tile alarms

### Added
- **Tile alarm** in the options of every reading: while the overlay is on screen, the tile pulses in yellow past its Warning number, and in red and twice as fast past Critical. The coloured tile shows the reading's name and number in large. It works without alert mode; with alert mode on, its alerts are used instead. The pins, Pin Max and Imbalance have it on from the start, the others off.
- **Timing** for these alarms: how long a reading must be past its limit first (3 seconds), how long the tile pulses (5) and how long it rests before it pulses again (10), with a picture of one round. The **Alerts** page sets it for every tile, and a reading's options for that one; the round arrow beside it follows the Alerts page again.
- **All on** and **All off** for tile alarms on the **Alerts** page.
- Several alarms pulse and rest together.

### Changed
- With alert mode off, a tile past its limit keeps the opacity you chose and shows its warning colours, unless its alarm is on. Before, it turned solid. **WireView checks** still turns solid on a fault.
- **Alert me at the warning number** is now called **Watch in alert mode**, because it only does something there.
- **Reset colours and limits** in a reading's options is now **Reset to default** at the bottom, where it can be seen without opening **Limits**. It also resets the tile alarm and **Watch in alert mode**. The name, size and opacity stay.
- Everything that puts something back looks the same: a round arrow. Beside a single value it stands alone, grey while there is nothing to put back; with words it puts back several things. It replaces **↺ Auto**, **Reset name**, **Default** and **Defaults**.
- **Warning** and **Critical** in a reading's options each have that arrow, as the warning numbers on the **Alerts** page already did. So do both **Timing** lines there.
- **Default colours** in a reading's options is now the arrow beside **Colour**. It puts back the normal, Warning and Critical colours.
- The same thing has the same name everywhere: **Background opacity** and **Tile opacity** on the **Appearance** page, as in a tile's own settings; **Remove from layout** in both places; and **Fade all tiles' text and bars** for the whole overlay, so it is not mistaken for the tile's own **Fade text and bars too**.
- A tile's own settings window is slightly wider.

### Fixed
- An overlay on a monitor that is switched off or unplugged goes back to its place when the monitor returns. The same after a game used a lower screen resolution. It used to stay where Windows had moved it.
- The page no longer jumps when a reset is clicked.

## 2026-12-25 — Tiles no longer flicker between see-through and solid

### Changed
- FPS, 1% and 0.1% lows, Frame Time, GPU Load and CPU Load follow the opacity you chose also when they are past a limit, as the clocks already did. They turn solid only while alert mode is on and watches them. Their warning colours stay.
- A tile that warns fades to solid and back instead of switching at once.

### Fixed
- A tile whose reading hovered around its Warning number, such as FPS around 60, kept switching between see-through and solid. It now stays solid until the reading has been a little inside its limit for five seconds.

## 2026-12-25 — A new Help page with moving pictures

### Added
- **Help** starts with picture cards for the most common things, and a search box that finds topics by any word in them.
- Eight topics, and **I can't click or move the overlay**, have a moving picture that shows each step. Click a step to see it, or **Pause** to stop it. The app draws the pictures itself with sample numbers, so your own overlay is not touched. They stop when Help is out of sight, and stand still when animations are switched off in Windows.
- A button under a topic opens the page of Settings it is about.

### Changed
- The steps in **Help** are shorter. Details moved to a note below them.

## 2026-12-25 — Pins from more cards and WireViews

### Added
- The pins of graphics cards that have their own pin sensors: the ROG Astral RTX 5080 and 5090 models, the ROG Matrix Platinum RTX 5090 and the Cooler Master RTX 5090 OEM. KelVolt recognises the card by itself. Not tried on a real card yet. The list of cards and the way to read them are known from [RTXLens](https://github.com/Codeh4ck/RTXLens) by **Codeh4ck**, who is credited in the README and on the **About** page, under **Attributions**.
- WireView Pro II Noctua Edition, WireView II and WireView II Phanteks Edition. Not tried on a real one yet.
- **Pin source** on the **Readings** page says what was found. With both a WireView and such a card there is a choice; **Automatic** uses the WireView, and the card while it is unplugged.
- **Which cards work?**, **Copy details** and **Report on GitHub** beside it. The report holds the card, its driver, what the sensor answered and the WireView model, and nothing about you. You send it yourself.

### Changed
- The **About** page is in clear parts: what the app is, buttons for **Report a problem**, **Source code** and **Leave a tip**, updates, and at the bottom **Attributions**, which opens with a click.
- **WireView readings** is a group of its own on the **Readings** page: the checks, both onboard temperatures and both probes. On the bar the checks stay with the pins.
- Without a WireView or a card with pin sensors, the status says **No pin source** instead of **WVP2 not detected**.

## 2026-12-25 — WireView checks

### Fixed
- **WireView checks** could show a fault that was not there with a power supply or cable rated below 600 W, and showed a real fault only as "Logged".

## 2026-12-25 — Small menu and Settings improvements

### Added
- Right-clicking a reading on the overlay puts its own line first in the menu, such as **GPU Core Temp settings…**. It opens that reading's options, and Settings with them.
- **✓ Saved** shows at the bottom of Settings for a few seconds after a change is saved.
- The Settings window can be made taller by dragging its bottom edge. It opens at the same size as before.
- **Report a problem or suggest something**, on the **About** page and at the end of **Help**, opens the project's Issues page on GitHub.

### Changed
- In the right-click menu, **Reset position and size** stands by itself below **Help**, away from **Settings…**.
- The switch on the **Alerts** page is called **Alert mode**, as in the menu. Before, it was called **Hide until something needs attention**.

## 2026-12-25 — GPU Fan

### Added
- **GPU Fan**, a new reading: the fastest fan on the graphics card in RPM, from the card's own driver, with the percentage under its name. When one fan stands still while the others turn, the tile says so ("Fan 2 stopped"). Its limits start switched off. Read on an RTX 5090 with three fans; not yet tried on a real AMD or Intel card.
- Spinning fans as its first design: one at Small, every fan with the highest and lowest at Medium, and the graphics card with its fans at Large. They turn faster as the real ones do, and stand still at 0 RPM or with **Graph motion** off.
- On a card with more than one fan, the Medium fill, the full-width Medium VU meter, the Large level bar and the Large peak-hold meter show each fan.

## 2026-12-25 — Names, opacity and readings that recover

### Added
- Every reading can be renamed, not only the two probes: on the **Readings** page, or in the window that opens when you click a reading on the overlay. Each layout has its own names, and **Reset name** puts the usual one back. For the pins the word before the number changes. The bar keeps its short names, except for the probes.
- The window of a clicked reading has **Tile opacity** and **Fade text and bars too** for that tile alone. Changing one gives the tile its own value, and **↺ Auto** makes it follow the **Appearance** page again. Under **Whole overlay** it also has **Background opacity** and the **Fade text and bars too** of every tile, the same settings as on that page.
- FPS comes back by itself, usually within a few seconds, when another program ends the Windows trace it is read from.
- Readings whose source is lost come back by themselves. One that has worked is asked for again as long as the app runs. One that this PC does not have is left alone.

### Changed
- A tile over its Warning or Critical limit is drawn solid until its reading is back to normal, whatever its opacity.
- In that window the limits and the alert are folded into one line. Click **Limits** to open them.
- **Reset** in a reading's options is called **Reset colours and limits**. It leaves the name and the opacity alone.

### Fixed
- FPS stayed blank until a restart after its Windows trace was ended from outside.
- CPU Clock stayed blank until a restart after one failed read.
- The clocks, load, RAM used and power of NVIDIA cards could stay blank after the graphics driver restarted.
- GPU load and RAM used of AMD and Intel cards could stay blank when Windows' counters were not ready as the overlay started.
- A tile's own opacity was not applied after a start while **Tiles** on the **Appearance** page was at 100%.

## 2026-12-25 (v1.11.1 — an easier FPS setup)

Version 1.11.1 has everything below down to v1.11.0. Settings and layouts from v1.11.0 and older still load.

## 2026-12-25 (README pictures with Flowing graphs)

### Changed
- The README pictures of graphs show **Flowing graphs** on, as the app starts: the last minute, with rounded lines.

## 2026-12-25 — FPS setup at the top of Readings

### Added
- **Why is this required?** in the FPS setup explains in a few lines what the Windows permission is for.
- When the Windows question is declined or the change fails, the setup and the undo say so and offer **Try again**.
- After **Undo FPS setup**, a line says that FPS stops working once you sign out of Windows.

### Changed
- The FPS setup is a yellow card at the top of the **Readings** page, above **GPU tool**, with its two steps: allow it in Windows, then sign out and back in. It shows while a game performance reading is switched on and FPS is not set up, and goes away once FPS works. Before, it was in the **Game performance** group at the bottom of the page.
- **Undo FPS setup** is the last line of **Game performance**. It shows whenever your Windows account has the permission, also if the app's settings were reset or another program set it up; before, only if this app's settings remembered the setup. While FPS is not set up, that line has a button that goes up to the card.

## 2026-12-25 (README brought up to date)

### Added
- The README links the 1.11 video and the license, and describes **Arrange**, **Overlay name** and **Decimals**.

### Changed
- The old name, WV2 Overlay, is only mentioned under "Download and run", so the README no longer seems to be about version 1.7.0.
- Corrected in the README: what the top row shows, how much time a graph covers, the name of the **Pins** reading, and how to unlock without the tray icon.

### Removed
- A known limit in the README that was fixed in v1.1.1 (an error on exit while the device is stalled).

## 2026-12-24 (v1.11.0 — a look for each alert)

Version 1.11.0 has everything below down to v1.10.1. Settings and layouts from v1.10.1 and older still load. If you used **As text instead of a tile**, your alerts stay text.

## 2026-12-24 — A look for each alert

### Added
- Each watched reading on the **Alerts** page has a button for how its alert looks: **As in layout**, a tile of size **S**, **M** or **L** in any design, a short **Bar** strip, or **Text**. **Use for all readings** gives every reading in the list the same look.
- Each watched reading has a reset button, left of its ✕, that puts back its usual warning number. It is greyed out while the number is the usual one.
- A preview at the top of the **Alerts** page shows the watched readings together, each at its warning number.

### Changed
- A clock (GPU, GPU RAM, CPU or System RAM) that is watched while alert mode is on takes its Warning and Critical colours on the bar, in the text line and in **Bar** and **Text** alerts. Any other clock keeps its everyday colour there, as before.

### Removed
- **Reset to default** on the **Alerts** page. One click also replaced the watched readings you had picked. The reset button beside each reading puts back its warning number.
- **As text instead of a tile** on the **Alerts** page. If it was on, every reading now has the look **Text**. If it was off in a layout shown as Bar or Text line, that layout's readings keep a tile of their size and design.

## 2026-12-24 (v1.10.1 — the pin tiles are back)

Version 1.10.1 has everything below down to v1.10.0. Settings and layouts from v1.10.0 and older still load, and the old settings file is copied before it is changed.

## 2026-12-24 — The six pin tiles are back

### Added
- **Pins** at size M and L has the filled tiles from v1.9.0 again: a tile for each pin, with its name at the top, its current at the bottom and a fill that rises behind them, full at 10 A. The fill takes the colours of Warning and Critical, and follows **Style**. It is the first design in the list.

### Changed
- **Pins** at size M and L starts with the filled tiles, also in the **WireView Pro 2** preset. Saved Pins tiles still on the first design (bars) change to them; any other design you picked stays. The bars are now the second design.
- Updating from v1.9.0 or older keeps the filled pin tiles at size M and L. Version 1.10.0 changed them to bars.

## 2026-12-24 (v1.10.0 — any graphics card, the Bar, presets and simpler Settings)

Version 1.10.0 has everything below down to v1.9.0. Settings and layouts from v1.9.0 still load, and the old settings file is copied before it is changed. Basic, Power or All becomes a layout of your own if you were using it, and saved tiles move to the closest new design.

## 2026-12-24 — Two bugs found by clicking through the app at random

### Fixed
- In a Freeform layout, tiles no longer end up on top of each other after a group is switched off on the bar, the tiles are rearranged, and the group is switched on again. A reading keeps its old place if that is still free, and otherwise gets a new one.
- A damaged settings file with an impossible alert position no longer closes the app. That position is forgotten, and alerts appear at the top left until you pick a spot again.

## 2026-12-24 — FPS and NVIDIA temperatures recover by themselves

### Fixed
- FPS no longer sticks at 0, or at an old number, when the Windows clock is corrected or set while the overlay runs. Before, it could stay wrong until the overlay was restarted.
- GPU Core Temp and RAM Temp of NVIDIA cards come back by themselves after the graphics driver restarts, or when the driver was not ready yet as the overlay started. Before, they could stay blank until the overlay was restarted, and their alerts stayed silent.

## 2026-12-24 — Click a reading to change it

### Added
- While Settings is open, click a reading on the overlay and its options open beside the overlay: colour, Warning and Critical, alert, and **Remove from overlay**. A tile also has its size and design there. It works on tiles, the bar and the text line. The reading is outlined while its options are open.
- Drag the options by the name at the top, or by any empty part, to move them. The next reading you click opens in the same place, until Settings closes.
- The click works from every page of Settings, and starts editing the layout if that page did not. A locked overlay passes clicks through until editing starts, so open **Layout** or **Readings** first. With Settings closed, a click does nothing new.
- As before, size, design and removing a reading wait for **Save**; colours and limits are saved straight away.
- Help has a new topic, "Change one reading".
- A graph with **Limit lines** on marks a limit that is out of its view, such as **▲ Warning 2520 MHz** at its top edge. Graphs zoom in on the last minute, so a limit far from the reading has no line, and the switch seemed to do nothing.

### Changed
- **Tiles, the bar and the text line each have their own colours.** With **Bar** or **Text line** showing, picking a reading's colour changes its text there; with tiles showing, it changes the tile's fill. Each keeps its own, and so do the colours of Warning and Critical. The limits themselves are still shared. The text stays white until you pick a colour.
- On the bar and the text line, a clock past its Warning number no longer turns into its tile's colour. It keeps the colour picked there.
- **Limit lines**, **Stats strip** and **Status timeline** show in a reading's options only when its tile has a design that draws them, here and on the Readings page. Before, they were always there and did nothing on most designs. The line is now called **On the graph**.
- A Freeform tile starts to move once the mouse has gone a few pixels, so a click with an unsteady hand no longer shifts it.

## 2026-12-24 — The value beside a graph's dot

### Added
- A graph in a tile shows its reading's current value in a small tag on the scale, which moves up and down with the dot. It has the colour of the line, and shows the same number as the title, without the unit. A number of the scale hides while the tag is over it. The graph of several pins has no tags: they would cover each other.

## 2026-12-24 — Your own group colours

### Added
- Under **Groups on the bar**, each group has a coloured square. Click it to pick another colour, type one with **Other…**, or click **Default** to go back. The group's name changes colour at once, on the bar and in the text line's Grid and Column.
- Group colours are saved straight away and are the same in every layout. They change only the names; each reading keeps its own colour.

## 2026-12-24 — A tidier Text line

### Changed
- **Row:** each value sits right beside its own name, with a line between readings, and each reading takes only the width it needs. Before, all had the same width, so a value was often closer to the next reading's name than to its own.
- **Grid** and **Column:** the readings are gathered in blocks, each a small list under its group's name: FPS, GPU, CPU, VRAM, RAM, PWR, PINS and TEMP. Grid has up to three columns, Column one. Names, colours and order are the bar's. Before, readings came in the order they were switched on, so CPU Clock could be far from CPU Load. To change the order, set it on the bar.
- Under a group's name a reading has a short name, such as **Load** in place of GPU Load. The probes keep the names you gave them.
- The six pins are one line of six values. Each value still takes its own warning colour.
- All names are the same size, and so are all values. Long names used to be shrunk one by one. Units are small and grey, and FPS has none, as its name says it.
- A Row too wide for the screen shrinks to fit it, as the bar does.
- The size follows the readings that are on, so a saved text line can open larger or smaller than before. It still does not change as the values do.

## 2026-12-24 — The overlay stays a moment after Done

### Changed
- With alert mode on, closing Settings no longer hides the overlay at once. The countdown to hiding starts 3 seconds after you click **Done**, and is as long as the one after a click on the corner bell. It waits while your mouse is on the overlay.
- The same goes for starting the app with alert mode on: the overlay stays up, and its countdown to hiding starts 3 seconds later.

## 2026-12-24 — Set order

### Added
- Each group under **Groups on the bar** has a **Set order** button. Click it, then click the readings one after another: each gets its number, and the bar follows. The switches are away while you do this and come back once every reading has a number, or when you click **Finish**.

### Changed
- Clicking a reading's name no longer changes the order unless **Set order** is on. The names beside the switches did not look like something to click, so the order seemed impossible to change.

## 2026-12-24 — Arrange the bar

### Added
- **Groups on the bar**, on the **Layout** page when a layout is shown as a Bar: drag groups up and down to put them in order, switch a whole group off and on, and click **Change** to order its readings by clicking their names, with a preview. Up and down arrow keys move a group too.
- Help has a new topic, "Arrange the bar".

### Changed
- Dragging a group moves it on the bar straight away, instead of when it is let go. This goes for dragging on the overlay too.
- Readings on the bar start in a fixed order, the most important first. Bars saved before keep the order of their groups; the readings inside each group move to the new starting order.
- The bar has an order of its own, saved with each layout. Arranging it no longer changes the order of the tiles.

### Fixed
- A reading, or a whole group, switched off and on again went to the end. It now goes back to its place.

## 2026-12-24 — The countdown waits for your mouse

### Changed
- After a click on the small bell in the corner, the overlay does not count down to hiding while your mouse is on it. The countdown starts from the top once the mouse has been away for more than 3 seconds. A mouse pointer that a game has hidden does not count.
- The top row, which shows the countdown, stays until the countdown ends, also with **Hide it until I point at the overlay** switched on.

## 2026-12-24 — What's new in an update

### Added
- When **Check for updates** finds a newer version, the About page shows what is new in it, with the size of the download and its date. The text comes from the release page on GitHub, in the same answer as before, so nothing more is asked or sent.

## 2026-12-24 — New readings start at S

### Fixed
- Pins starts at size S when it is added, like every other reading.

## 2026-12-24 — Update notice

### Added
- About 5 seconds after the app starts, it asks GitHub once whether there is a newer version. If there is, a small window at the bottom right of the main screen asks **Download update?** **Yes** opens the download page, **No** asks again at the next start, and **Don't tell me again** turns this off. It never takes the keyboard from a game. Without a connection or a newer version, nothing is shown.
- **Tell me about updates when the app starts** on the About page turns this on or off. It is on to start with, also for settings saved by an earlier version. The request says nothing about you or your PC's readings.

## 2026-12-24 — Readings and Alerts in one place

### Added
- A bell beside every reading on the Readings page. It is yellow when the reading is watched, and only an outline while that reading is switched off: only readings on the overlay can alert.

### Changed
- Clicking a reading's name opens its options below it: colour, Warning and Critical, alert, what a Large tile shows, and the ready-made colours. One reading is open at a time.
- Probe 1 Temp and Probe 2 Temp are renamed in their options.
- The Alerts page lists the watched readings with their warning numbers. **Add a reading** adds one and ✕ stops watching one. **Reset to default** works as before.
- Enter flips a switch in Settings, as the space bar does. Before, it pressed **Done**.
- The times on the Alerts page are folded under **Timing**, which names their current values.

### Removed
- The separate windows for colours and limits and for choosing the readings to watch. Everything in them is on the Readings and Alerts pages.
- The setup guide on the Alerts page. The steps are in Help.

## 2026-12-24 — Simpler Settings and menu

### Added
- **Controls** page: hotkeys, locking, the overlay's top row, and **Reset position and size**. To change a hotkey, click it and press the new keys. There is no separate Hotkeys window any more.
- **GPU tool** at the top of the Readings page.
- The Layout page shows **Tiles**, **Bar** and **Text line** as small pictures.

### Changed
- The right-click menu has nine lines instead of twelve and one list instead of four. It keeps what is used while playing: layout, hide, lock, alert mode, Settings, reset, Help and Quit.
- **Settings…** in the menu opens Settings.
- Editing the overlay starts with the Layout or Readings page and lasts until Settings closes. The other pages do not start it. **Settings…** and the gear open on Layout.
- The Layout page shows only the options that work with the choice made. New, Duplicate and Delete are behind **⋯**.
- Arrange offers Grid, Column, Row and **Freeform** (before: Free).
- Appearance is grouped into See-through, Tiles and graphs, and Text, and says that it is for every layout and saved straight away.
- **Undo** and **Save** (before: Revert and Save) are in the bar at the bottom and show only while a layout has unsaved changes.
- "Lock and hotkeys" is now "Controls", "GPU tool source" is "GPU tool", and "Time to confirm closing" is "Second click on X within".

### Removed
- Appearance, GPU tool source, Hotkeys, Edit layout and About in the right-click menu. All are in Settings.
- **Cancel** and **Lock overlay and finish** in Settings.

## 2026-12-24 — Presets

### Added
- Three ready-made layouts: **Gaming** (the Bar, with FPS, GPU, CPU, memory and power), **WireView Pro 2** (the six pins, power, current, voltage and imbalance) and **Temperatures**. They can be changed like any other layout, and **Restore preset** in Settings puts one back. They cannot be renamed or deleted.
- The first start shows WireView Pro 2 if a WireView is found within a few seconds, otherwise Gaming. It is chosen once.
- **WireView checks**: the WireView's five fault checks as one reading that any layout can have, and that alerts can watch.
- On the Bar, **Set up FPS** stands where the frame rate would be until its one-time permission is given. Clicking it opens Settings where FPS is set up.

### Changed
- The menu has one **Layout** list: the presets, then your own layouts.
- Temperatures leaves out its four WireView tiles while there is no WireView. A break in the link shorter than 10 seconds moves nothing.
- Settings from an older version are copied once to `settings.json.presets.bak` before they are changed.

### Removed
- The fixed layouts Basic, Power and All. If you were using one, it is now a layout of your own with the same name and readings.

## 2026-12-24 — Any graphics card

### Added
- Graphics readings on AMD and Intel cards, with nothing extra to install: temperatures and power from the card's own driver, load, memory, clocks and a core temperature from Windows.
- **GPU Power**: the whole graphics card's power, on every brand. On the Bar it sits in the power group.
- On an AMD card, Hot Spot Temp comes from the driver, without GPU-Z, HWiNFO64 or AIDA64.
- If the app closes while it first calls an AMD or Intel driver, it does not call that driver again until the driver or KelVolt is updated. Windows still gives the other readings.

### Changed
- The GPU card on the Readings page names the source in use: NVIDIA driver, AMD driver, Intel driver or Windows.
- With several graphics chips, a graphics card comes before the processor's own graphics, then the one with the most memory.
- GPU RAM Clock has a wider scale on AMD and Intel cards, where about 2500 MHz is normal.

## 2026-12-24 — Readings without a WireView

### Added
- When no WireView is detected, Total Power, Total Current and Avg Voltage come from GPU-Z, HWiNFO64 or AIDA64 (the card's 16-pin readings), marked with the tool's name.
- The Readings page says where each connector reading comes from.

### Changed
- The status reads "WVP2 connected" or "WVP2 not detected".
- "Hot Spot source" in the menu is now "GPU tool source".

## 2026-12-24 — Arranging the Bar

### Added
- While Settings is open, drag a group along the Bar. Pointing at a group boxes it and shows the move cursor, and a line marks where it will land.

### Changed
- The Bar's groups and readings now run left to right in the order you added them, not in a fixed order.
- The FPS group's 1% and 0.1% lows no longer repeat "FPS".
- Settings says which of its choices do not affect the Bar.

## 2026-12-24 — The Bar

### Added
- **Bar** beside Tiles and Text line: every reading you have added on one line, in coloured groups (FPS with a frame-time graph, GPU, CPU, VRAM, RAM, power, the six pins, temperatures). It shrinks to fit a narrower screen, and follows the Box style.

### Changed
- With the Bar showing, the top row hides until you point at the overlay, unless you have set that switch yourself.

## 2026-12-24 — A top row that fades away

### Added
- **Hide the top row until I point at the overlay** (Settings, off by default). The name, close, status, settings, alert, hide and lock row fades away and the overlay takes less room. Rest the pointer on the overlay, still and with no button pressed, for half a second (0.5 to 3, adjustable) to bring it back; a line along the bottom fills while you wait, and clicks go to the game until then. It fades again 2 seconds after you leave. A small red dot shows while the row is hidden and the WireView is disconnected.

## 2026-12-23 — Box style: Flat, Depth, Glow

### Added
- A **Box style** choice in Settings: Flat (the default and the look so far), Depth (shaded boxes and meters) or Glow (shaded, with a soft light around what is lit). One choice for every box, applied at once.

## 2026-12-23 — Box designs, part 3

### Added
- Ten designs for Large boxes, the same for every reading: level bar, rev strip, peak-hold meter, lying gauge, ring set, tuner dial, on-screen readout, history columns, graph and time spent, low-now-high. Pins has its own drawing of each.

### Changed
- Saved Large boxes move to the closest new design; the settings file is backed up first.

### Removed
- The old Large designs, including the Hot Spot gap view and the pin tiles with volts per pin, and the drawing code only they used.

## 2026-12-23 (Box designs, part 2: sixteen Medium designs)

### Added
- A Medium box of every reading now offers the same sixteen designs: a full fill box, six Small designs beside the highest and lowest, five beside a graph, a graph, a large number, and full-width shift lights and VU meter.
- A **Swap sides** button (⇄) in edit mode on the two-half designs.

### Changed
- Saved Medium boxes move to the closest new design the first time the new version starts, keeping the graph on the side it was. A copy of the old settings file is kept beside it.

### Removed
- The old Medium list, including the Large layouts a Medium box could also show, and the Dial beside the highest (shift lights with highest and lowest replaces it).

## 2026-12-23 (Box designs, part 1: nine Small designs)

### Added
- A Small box of every reading now offers the same nine designs: Fill box, Shift lights, VU meter, Side gauge, Ring, Afterburner style, Trace, Needle and Plain. Meters follow each box's Warning and Critical numbers and move smoothly.

### Changed
- Saved Small boxes move to the closest new design the first time the new version starts. A copy of the old settings file is kept beside it as `settings.json.designs1.bak`.
- FPS, 1% Low, 0.1% Low and Avg Voltage start green. A colour you chose stays.

## 2026-12-23 (v1.9.0 re-released: Flowing graphs on by default)

### Added
- A **Graph grid** switch under **Flowing graphs**, off by default. It shows or hides the grid lines of every line graph, flowing or not. On a flowing graph the upright lines move with the readings.

### Changed
- **Flowing graphs** is now on unless it has been switched off. Settings from v1.8.1 and earlier load with it on. The v1.9.0 release was replaced with this build under the same number.

## 2026-12-23 (v1.9.0 — Flowing graphs)

Version 1.9.0 adds the **Flowing graphs** switch, described below. Nothing changes until it is turned on. Settings and layouts from v1.8.1 still load.

## 2026-12-23 (Flowing graphs)

### Added
- A **Flowing graphs** switch on the **Appearance** page, off by default. Line graphs then show the last minute with the newest 12 seconds taking half the width, so readings move quickly as they arrive and slow down as they age. Lines are rounded, never rising above or falling below the real readings, and a dot on the Y axis marks the newest one. These graphs have no grid lines, and a scale that fits itself to the data covers the whole minute, so a peak stays on the graph until it leaves it.
- It applies to the graphs, the pin lines and the faint graph behind a big number (which has no dot). With the switch off, graphs look as before.
- It uses more processor time: with 18 Large graphs on screen, about 52% of one core against 39%.

## 2026-12-23 (README: using the overlay without a WireView Pro II)

### Changed
- The README now says that the overlay also works without a WireView Pro II, and which readings are missing then.

## 2026-12-23 (v1.8.1 — fixes)

Version 1.8.1 holds everything below, down to v1.8.0. The main points:

- **Security:** **Set up FPS** can no longer run a planted file as administrator.
- **Fixed:** three crashes, layouts lost when the settings file could not be read, and an empty **Free** layout that could not be resized.
- **Changed:** limits accept a decimal comma, and choosing **Basic**, **Power** or **All** in the menu closes Settings first.
- Settings and layouts from v1.8.0 still load.

## 2026-12-23 (placeholder icon in the repository)

### Changed
- The repository now holds a plain placeholder app icon: three grey bars. The real icon is kept out of it, in a local `branding` folder that git ignores, and a build uses it when that folder is there.
- The README pictures show the placeholder.

## 2026-12-23 (empty Free layouts can be resized)

### Fixed
- A **Free** layout without tiles can be resized by dragging its edges. It keeps that size when it is saved, when the first tile is added, and when the last one is removed.

## 2026-12-23 (eight fixes from a code and security review)

### Security
- **Set up FPS** now starts Windows' own `net.exe` by its full path. Before, a file with that name in the folder the app was started from could have run as administrator instead.

### Changed
- Limits can be typed with a decimal comma, such as `9,2`. A comma before exactly three digits, such as `2,700`, is still ignored because it could mean two things.
- Locking the overlay while Settings is open for editing takes effect when Settings closes, so the tiles can still be clicked.

### Fixed
- Saved layouts are no longer lost when the settings file is damaged or in use as the app starts. The app tries again, and keeps a copy named `settings.unread-<date>.json` before it saves new settings.
- The bell and the eye appear on the same monitor as the overlay when Windows display scaling is on.
- Turning FPS readings off can no longer freeze the app for two seconds.
- FPS readings use far less processor time in games running at several hundred FPS or more.
- Dragging a tile saves the layout once afterwards instead of at every step, which could make the drag stutter.

## 2026-12-23 (seven fixes from click testing)

### Changed
- Choosing **Basic**, **Power** or **All** in the menu while Settings is open for editing now closes Settings first, and asks about unsaved changes. Before, Settings went on editing a custom layout you could no longer see.
- While Settings asks a question, choosing a layout in the menu brings the question forward instead. **Quit** waits for the answer, then closes the app.

### Fixed
- Dragging a large **Free** layout very short no longer closes the app.
- Quitting while Settings asks **Do you want to save your layout?** no longer crashes.
- **Delete** always deletes the layout named in the question, even if another one is picked in the menu before answering.
- **Alerts appear as text** shows the right state when the layout changes while Settings is open.
- Choosing a saved **Free** layout no longer sometimes counts as an unsaved change.
- Very wide **Free** layouts, such as every reading at Large in one row, keep their width when saved.

## 2026-12-23 (crash fix and screen reader switches)

### Fixed
- The app no longer closes when a layout with many tiles changes to **Row** while **Pins** uses the design that shows the volts of each pin.
- Switches such as **Show overlay name**, **Compact tiles** and **Hide until something needs attention** now change the setting when a screen reader or voice control flips them. Before, only the switch itself moved.

## 2026-12-23 (v1.8.0 — alerts, Settings window and new readings)

Version 1.8.0 holds everything below, down to v1.7.0. The main points:

- **Renamed:** the app is now called **KelVolt Overlay**.
- **Added:** alert mode, the Settings window, a Help page, new layout shapes and Text line, colours and limits for each reading, and readings for FPS, CPU, GPU load, VRAM and system RAM.
- **Changed:** the overlay is drawn on the processor, which frees the GPU. Readings have the same name everywhere.
- **Removed:** the two Info lines in custom layouts. Layouts that had them load without them.
- Settings and layouts from v1.7.0 still load.

## 2026-12-23 (support link)

### Added
- A **Support the author** line on the **About** page opens the author's Ko-fi page in your browser. Tips are optional and unlock nothing, and the app never asks for them.
- The README has a **Support the project** section, and `.github/FUNDING.yml` adds the same page to GitHub's **Sponsor** button.

## 2026-12-23 (new app icon)

### Added
- The app icon is at the top left of the overlay, just before the name. It stays when the name is switched off, and is left out of very narrow layouts, where the buttons need the room.

### Removed
- The **Total I**, **Total P** and **Avg V** text at the top of **Basic**. The totals are still boxes in **Power** and **All**, and can be added to a **Custom** layout.

### Fixed
- The overlay's name no longer disappears from **Basic** when the overlay is made small. At the very smallest sizes the word **Connected** makes way for it; the coloured dot stays.

### Changed
- KelVolt Overlay has a new icon: a **K** whose upright is a yellow lightning bolt. It replaces the six blue pins on the program file, in the tray and on the windows. The smallest sizes have their own bolder drawing, and a thin edge keeps the dark square visible on a dark taskbar. The drawings are `app.svg` and `app-small.svg`, beside `app.ico`.
- The README pictures show the new icon, and **Basic** without its totals text.

## 2026-12-23 (GPU RAM limits that fit the card)

### Changed
- The **Warning** and **Critical** numbers of **GPU RAM Used** now follow your graphics card's memory: 7 and 7.5 GB on an 8 GB card, 14 and 15 on 16 GB, 21 and 22.5 on 24 GB, and 28 and 30 on 32 GB. They were always 28 and 30, which a smaller card could never reach. Numbers you typed yourself stay, and if you change cards the others move to the new card's.

## 2026-12-23 (new name: KelVolt Overlay)

### Added
- **This app is using**, at the bottom left of Settings: the overlay's own processor and memory use, updated every 2 seconds. Processor is a share of the whole processor, as in Task Manager.

### Changed
- The app is now called **KelVolt Overlay** instead of **WV2 Overlay**: on the About page, the tray icon, its notifications and the window titles.
- The program file is now `KelVolt.exe` instead of `Wv2Overlay.exe`. A shortcut to the old file has to be made again.
- The project on GitHub is now `Zulhardy/kelvolt-overlay`. The About page and **Check for updates** use the new address; GitHub sends the old one on to it.
- Settings and layouts carry over: they stay in `%APPDATA%\wv2-overlay`. The old and the new app still cannot run at the same time.

## 2026-12-23 (less processor use, and fixes from a check of the running app)

### Added
- **Graph motion** on the **Appearance** page: **Smooth** moves the graph lines about 30 times a second, **Balanced** (the default) about 15, and **Off** only when a new reading arrives.
- A Help topic, **The overlay uses a lot of my processor**.
- Screen readers now see the buttons at the top of the overlay as buttons, with a name and what a click does.

### Changed
- The overlay uses far less processor time when it shows graphs. Only the moving lines are drawn again between readings, not the whole tile, and they move about 15 times a second instead of about 50. A new FPS reading redraws only the FPS tiles, and the small tiles' fill no longer moves at the screen's full rate. In a test with 18 graphs full of readings, it went from about 140% of one processor core to about 33% (about 50% with **Smooth**, 19% with **Off**).
- **VRAM used** is now **GPU RAM Used**. **Pin max**, **Frame time**, **1% low** and **0.1% low** are now **Pin Max**, **Frame Time**, **1% Low** and **0.1% Low**.
- A Large **System RAM Clock** tile starts as a plain number, because that speed does not change while the PC runs. The graph designs are still there under ◀ ▶.
- **Help** and **About** show one **Close** button when nothing is being edited, instead of **Cancel** and **Done**.
- **Quit** in the right-click menu asks about unsaved layout changes when Settings is open, as the **X** already did.

### Fixed
- The app no longer crashes when you quit it, or sign out of Windows, while Settings is open.
- Text on a light fill can be read: it is now dark on every light colour, such as the yellow of **FPS**, **Frame Time** and **1% Low** and the light blue of **GPU RAM Used**. In a tile with a graph beside it, only the part of the text over the fill turns dark.
- One very long frame no longer flattens the **Frame Time** graph. The spike runs off the top, and the title still gives the highest value.

## 2026-12-23 (alert timing and even text sizes)

### Added
- **Do not ask again** in the question that **Done** asks about locking the overlay. It keeps your answer: Yes locks the overlay each time, No leaves it unlocked. **When I click Done** on the **Lock and hotkeys** page changes it or brings the question back (**Ask me**).
- Two readings, in the group now called **CPU and RAM**: **System RAM** (memory in use, with the total) and **System RAM Clock** (the speed the memory is set to, in MT/s, with its kind such as DDR5). They have the same Small, Medium and Large designs as **VRAM used** and the GPU clocks. System RAM's starting limits are 85 % and 95 % of your own memory.
- A small **i** beside the name of each setting that has a hover tip, in Settings (except the **Readings** page), **Colours and limits** and **Choose readings…**. Click it to read the tip; click anywhere to close it. Beside a row of choices it explains each one.
- **Reset to default** in the **Choose readings…** window puts back the usual warning numbers and watched boxes for the boxes listed (and clears **Also show** when that column is there). **Colours and limits** shows the same numbers, so they change there too; colours and Critical stay as they are.
- **Alerts appear as text** on the **Alerts** page: an alert is written as a line of text on a dark strip instead of its box. Until you click it, it matches **Show as** on the **Layout** page; after that it keeps your choice, and neither setting changes the other. With **Everything** chosen it is not shown, as the whole overlay appears in its own style.
- **Time to confirm closing** on the **Appearance** page: how long the header's **X** stays red waiting for the second click, from 1 to 10 seconds (2 to start with, as before).
- **Wait before showing** on the **Alerts** page: how long a reading must stay past its Warning number before its alert appears, from 0 to 60 seconds. It starts at 0, which shows it right away as before. If the reading drops back during the wait, the wait starts again.
- **Keep showing for** on the same page: how long an alert stays on screen after its reading is back to normal, from 1 to 60 seconds (5 to start with).

### Changed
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
- In **Basic**, the padlock is no longer cut off when a heavy load makes the totals in the header longer. The totals shrink to fit.
- Long names such as **Onboard Out Temp** no longer touch the edges of a Small tile.
- **Choose readings…** and **Colours and limits** show the names you gave the two probes.
- The pins' numbers no longer run past the edges of their boxes in a Medium or Small pins box.
- In a narrow pin graph, the "drifting" note no longer covers the time labels.

## 2026-12-22 (Help)

### Added
- A **Help** page in Settings, above **About**, and **Help** in the right-click menu. It has short step-by-step topics in three groups: **Get started**, **How to** and **Fix a problem**. The steps name your own hotkeys, and most how-to topics link to the page they are about. Reading it leaves the overlay as it is.

## 2026-12-22 (alerts at their own place)

### Added
- **Where it appears** on the **Alerts** page: **Top left** (the default), **Top center**, **Top right** or **My spot**. My spot shows a marker on the screen to drag to where alerts should appear.

### Changed
- With **The warning** or **Plus chosen**, an alert no longer appears where its boxes sit in the overlay. Its boxes appear at the chosen place, side by side in the order they went off, with the chosen boxes after them; at the top right they line up from right to left. When a row is full they go on below it. The overlay itself stays hidden.
- This now works with every layout, including the fixed ones and Text line, which used to bring up the whole overlay.
- The bell stays in the corner of the screen during an alert, and clicking it shows the whole overlay. Alerts at the top left start right beside it.
- Every alert box fades in and out by itself, also while others are showing, and the others slide to close or open the gap. Going from the overlay to the alerts fades too.
- Mouse clicks go through an alert's boxes. If the overlay is already up when an alert comes, it stays as it is.
- **Show PC name** is now called **Show overlay name**, in Settings and in the right-click menu.

## 2026-12-22 (countdown in the bell)

### Changed
- In alert mode, clicking the button in the corner of the screen now shows the overlay for a short time. The header's bell counts down, then the overlay hides again, unless a watched box needs attention. The show/hide hotkey and the tray icon still keep it up. With alert mode off, the overlay stays up as before.

### Added
- **Hide again after** on the **Alerts** page sets how long that countdown is, from 3 to 60 seconds (5 to start with).

## 2026-12-22 (alerts guide)

### Added
- The **Alerts** page in Settings now has a five-step guide to setting up alerts.
- The **Choose boxes…** window has each box's warning number beside it, and you can change it there. It is the same number as in the box's **Colours and limits**: changing it in one place changes it in the other. The **Watch** switch is shared in the same way.

### Fixed
- A limit typed in **Colours and limits** is now kept when you click into another window or close it with the title bar's X.

## 2026-12-22 (close button)

### Added
- A blue **X** button in the overlay header, left of **Connected**, closes the app in two clicks: the first turns it red, the second closes. Left alone for 2 seconds it goes back to blue. It also works while the overlay is locked. If you are editing a layout with unsaved changes, it asks whether to save them first.

### Fixed
- In a narrow layout, such as a Column of Small boxes, the header buttons no longer run off the edge. They shrink to fit, and the status shows as its coloured dot only (hover it for the words).

## 2026-12-22 (new boxes start Small)

### Fixed
- A newly added box now starts at the real **S** size, a quarter of the row. Most boxes started a little wider while their button already said S. The first layout a new user gets uses the same size. Boxes already in your layouts keep their size.

## 2026-12-22 (settings window with a sidebar)

### Changed
- The Edit layout window is now called **Settings**, with a sidebar: **Layout**, **Boxes**, **Appearance**, **Alerts**, **Lock and hotkeys** and **About**. Every setting is still there, one per line, and the opacity sliders show their percentage.
- **Reset** is now called **Revert**. While a layout has unsaved changes, **Revert** and **Save** also appear in the bar at the bottom of every page.
- **About** is now a page in that window instead of a window of its own. **About** in the right-click menu opens it there, and reading it leaves your overlay as it is.
- Alert mode's **!** is now a bell, in the overlay header and in the corner of the screen while the overlay waits.

## 2026-12-22 (author name)

### Changed
- The author is now shown as **Zulhardy Rahim** in the About window, the app's file details and the licence.

## 2026-12-22 (lower GPU and memory use)

### Changed
- The overlay is now drawn by the processor instead of the graphics card. It uses almost none of your GPU and less memory, with about the same CPU use and the same graph smoothness.

## 2026-12-22 (VRAM graph fits the card)

### Fixed
- The **VRAM used** graph and meter now run from 0 to your graphics card's memory. Before, they stopped at 16 GB whatever the card.

## 2026-12-22 (graph numbers, limits on by default)

### Changed
- **Warning** and **Critical** are now switched on for every box by default, at the numbers already filled in. Boxes you have changed keep your settings.

### Fixed
- Short graphs, such as Medium boxes with compact boxes on, had no numbers on the Y axis. They now show the bottom and top of the scale.

## 2026-12-22 (gear button)

### Added
- A gear button in the overlay header, between **Connected** and **!**, opens the Edit layout window. It also works while the overlay is locked.

## 2026-12-22 (Done asks to lock)

### Added
- Clicking **Done** in the Edit layout window now asks whether to lock the overlay (Yes/No), after any question about unsaved changes. It does not ask when the overlay is already locked.

## 2026-12-22 (Free layout background)

### Fixed
- A **Free** layout now has the same panel behind its boxes as the other layouts, at your panel opacity. Before, it had none outside the editor, so the window edges could not be seen to resize it. While unlocked, the gaps between boxes now move the overlay instead of letting clicks through; lock it to click through.

## 2026-12-22 (Reset undoes unsaved changes)

### Fixed
- **Reset** in the Edit layout window put the starter boxes in place of your layout. It now undoes the changes made since you last saved, and is greyed out when there is nothing to undo.

## 2026-12-22 (layout buttons moved up)

### Changed
- In the Edit layout window, **New**, **Duplicate**, **Delete**, **Reset** and **Save** now sit directly under the layout name, above **Shape**.

## 2026-12-22 (header buttons)

### Changed
- The alert **!**, hide and lock icons in the overlay header are now matching buttons with a solid dark background and a coloured border: **!** yellow while alert mode is on, lock blue when unlocked and amber when locked. They stay clear when the panel or box opacity is turned down.

## 2026-12-22 (why to lock)

### Added
- The **Lock and hotkeys** card in the Edit layout window and the tooltip on the header lock icon now say why to lock: so the overlay is not clicked or dragged by accident while gaming.

## 2026-12-22 (alerts fade)

### Changed
- An alert now **fades in** and **fades out** instead of snapping on and off. It keeps showing only its box while it fades away. Showing or hiding the overlay yourself is still immediate.

## 2026-12-22 (alert mode button in the header)

### Added
- A **!** button in the overlay header, between the connection status and the eye. It is yellow while alert mode is on; clicking it turns alert mode on or off, the same setting as in the tray menu and the Edit layout window.

## 2026-12-22 (alert mode corner button)

### Added
- While alert mode is waiting, a small **!** button sits in the top-left corner of the screen. Click it to show the overlay; hide it again with the eye in the overlay header or the show/hide key. The eye button in the corner still means you hid the overlay yourself.

## 2026-12-22 (alert mode rests hidden)

### Changed
- Closing the **Edit layout** window with alert mode on goes back to waiting, so nothing is on screen until an alert, even if the overlay had been shown by hand earlier.
- When an alert triggers, **only the box that needs attention** now appears unless you choose otherwise. A saved choice is kept.

## 2026-12-22 (Several readings removed)

### Removed
- The **Several readings** design (several readings on one graph) is gone from Large and Medium boxes, with its section in **Colours and limits**, its presets and the FPS with frame time two-scale graph. It was more than most people need. **Pin lines** (the six pins on one graph) stays.
- A box that showed Several readings now shows the plain graph. Other boxes keep the design they had. Saved reading choices are dropped from `settings.json` the next time it is saved.

## 2026-12-22 (graph scale on the right)

### Changed
- Graphs have the Y axis and its numbers on the right, beside the newest reading. On a graph with two scales (FPS with frame time) the first reading's scale is on the right and the second's on the left.

## 2026-12-22 (alert mode)

### Added
- **Alert mode**: the overlay stays hidden until a watched box reaches its Warning number, then fades in. It stays at least 5 seconds and hides again once the reading is a little inside the limit. Turn it on from the tray menu or the **Alert mode** card in the Edit layout window.
- Choose what appears: everything, only the box that needs attention, or that box plus boxes you pick. **Choose boxes...** lists the layout's boxes; the Colours and limits window has the same switch for one box. The 6-pin block, Pin max, Imbalance, Hot Spot and GPU Memory are watched to start with.
- Only boxes in the layout that is showing are watched; with none watched the overlay stays visible. The show/hide hotkey still works: it shows the overlay while waiting, and hides an alert until you show the overlay again.

### Changed
- The overlay no longer takes keyboard focus when it appears.

## 2026-12-22 (rename the overlay)

### Added
- **Overlay name** on the Appearance card: the name shown at the top left of the overlay. It starts as the PC name; clear it to go back to that. Naming the overlay turns the name on if it was hidden.

## 2026-12-22 (appearance, lock and hotkeys in the editor)

### Added
- The Edit layout window has an **Appearance** card (background and box see-through sliders, fade box content, show PC name, decimals) and a **Lock and hotkeys** card (the two hotkeys, a button to change them, and **Lock overlay and finish**). The tray menu keeps the same settings. They apply to every layout and are saved at once, so Cancel does not undo them.

## 2026-12-22 (Free starting shapes follow the screen; a roomier editor)

### Added
- A **Bottom row** and a **Right column** starting shape.

### Changed
- Choosing a starting shape gives every box the same size (the one most boxes have) and moves the overlay to that edge of the screen, shrinking it in proportion if it would not fit. The sizes used by the Grid, Row and Column shapes are kept.
- The Edit layout window is now two columns: the layout settings on the left, and the box list on the right using the whole height. It is taller (as far as the screen allows) and has more space around its contents.
- The "Colours and limits" window stays on screen when there is no room to the right of the editor.

### Removed
- The Triangle and Diagonal steps starting shapes.

## 2026-12-22 (Free boxes snap clear of each other)

### Changed
- In the Free shape a box no longer stays on top of another. It can pass over others while being dragged; on release it snaps to the nearest free spot beside a box or an edge. A box resized into its neighbour stops at the neighbour's side, and a size-button change that would cover a neighbour moves the box clear. When there is no room, the box goes underneath and the overlay grows.

## 2026-12-22 (Free placement)

### Added
- A fourth layout shape, **Free**: put every box anywhere, at any size. Switching to Free starts with the boxes exactly where they were. In the editor, drag a box to move it and drag its right side, bottom or corner to resize it; drag the overlay's edge for more room.
- **Snap to grid** (on by default) and **Start from a shape**.
- Outside the editor a Free layout has no panel behind the boxes, and clicks in the gaps go through to what is underneath. The header keeps its own background so the lock and hide icons stay visible.
- A box offers the Small, Medium or Large designs according to its width. Text line and Compact boxes do not apply to Free.

## 2026-12-22 (Medium bar-and-graph designs look like the Large ones)

### Changed
- The two solid-bar-and-graph designs at the end of a Medium box's list (bar on the left or on the right) are now drawn exactly like a Large box's bar and graph: the same narrow bar, the title inside the graph, and the limit lines. Before, they used the VU meter's wider panel, which looked almost like the 50/50 designs. A Medium box in a Grid now shows the same thing a box shows in a Column.

## 2026-12-22 (text line is easier to read over a see-through panel)

### Changed
- In a Text line layout the labels (Pin 1, GPU Core and so on) are now a light grey instead of the muted blue-grey, and all the text has a soft dark shadow, so it stays readable when the panel opacity is turned down and a bright background shows through.

## 2026-12-22 (Show as: Tiles or Text line)

### Added
- Each saved Custom layout has a **Show as** choice in the layout editor: **Tiles** (boxes, as before) or **Text line**. A text line shows every ticked reading as plain text, a label with its value, in a fixed-width cell so the window does not change size as numbers change. It follows the layout's shape: a **Grid** flows three readings to a line, a **Row** puts them all on one line, a **Column** lists them one per line. The pin box shows its six pins as six readings. A reading past its Warning or Critical limit shows its value in that level's colour. Compact boxes make the lines shorter.
- The design buttons do nothing in a text line, because there are no boxes to restyle; switch back to Tiles to change designs.
- Layouts saved before this open as Tiles.

## 2026-12-22 (one size button, and the layout editor always opens on screen)

### Changed
- The three S / M / L buttons on each box in edit mode are now one button showing the box's size (S, M or L). Each click steps Small, Medium, Large and back round, so any size is at most three clicks away, and a Small box has room for all its editing controls.

### Fixed
- With a Row layout as wide as the screen, the layout editor opened off the right edge, so editing could not be finished. The editor now opens beside the overlay when there is room, otherwise below it, above it, or in the screen corner, on the overlay's own monitor. Choosing Edit layout again while it is open brings a lost editor back.

## 2026-12-22 (layout shapes: Grid, Row and Column)

### Added
- Each saved Custom layout now has a **Shape** in the layout editor: **Grid** (the 12-column layout used so far, still the default), **Row** (every box in one line, each as wide as its size) and **Column** (every box in one stack, all as wide as the widest box in it). A box's S / M / L size still decides which designs it offers; in a Column the widest box sets the width for the whole stack, so its designs follow.
- A **Compact boxes** switch in the editor makes the boxes shorter so more fit on screen. Off keeps today's height.
- The overlay window resizes to fit the shape when it changes (a Row is wide and short, a Column narrow and tall), keeping the text size.

### Changed
- Layouts saved before this open as a roomy Grid, exactly as they looked.
- Not yet: a Column does not add a second stack when the window is wide; Free placement, Text line display and edge snapping come in the next parts of this phase.

## 2026-12-22 (back and forward arrows for the box design)

### Changed
- In the layout editor, the single design-switch button (⇄) on each box is now a pair of arrows: ◀ goes to the previous design and ▶ to the next, wrapping round at either end. With so many designs, a user who steps past one they liked can go straight back instead of cycling through the whole list. The hint in the box style window now points to the arrows.

## 2026-12-22 (narrow solid bar beside the graph on Medium boxes)

### Added
- Two more Medium designs for every box except the pin box: the solid bar and the graph split about 25/75, with the bar on the left or on the right. The bar takes the same share of the box as the VU meter does in the VU-and-graph designs. The existing solid bar and graph designs stay 50/50 on Medium. The new ones come last in each Medium list, so saved choices keep their place; Large boxes already have a narrow bar and do not need them.

## 2026-12-22 (solid bar on the clock boxes)

### Added
- The clock boxes (GPU, Memory and CPU Clock) on Medium and Large offer the solid bar design too: the solid bar with the value on it beside the graph (bar on the left, bar on the right) and on its own. The bar rises with the clock speed up to the dial's full scale. They come last in the clocks' lists, so saved choices keep their place. Small clock boxes still offer the dial and the VU meter.

## 2026-12-22 (every design on Medium boxes)

### Changed
- A Medium box (6 to 11 columns) now offers every design a Large box offers, after its own, so a layout saved earlier keeps the design it had. Medium reading boxes gain the VU meter with value, the plain fill bar, the VU meter beside a graph (both ways round), Several readings and the big headline number; Medium clocks gain the dial, the VU meter, Several readings and the headline number; the Medium pin box gains the pin volts, pin bars and Pin lines.
- The graph extras (limit lines, stats strip, status timeline) stay on Large boxes only.

## 2026-12-22 (graphs redraw at the screen's refresh rate)

### Changed
- The graph lines now redraw once per display frame (up to about 60 a second) instead of about 15 a second, so a fast-moving line looks continuous and no longer stutters. Only boxes that show a graph redraw on these frames.
- Laid-out label text is cached between redraws, which cut the cost of drawing all twelve Large graphs from about 5.5 ms to about 2 ms a frame.

## 2026-12-22 (faster graphs)

### Changed
- Every graph now covers only as much time as its reading can fill, so the line travels across the graph quickly, as in MSI Afterburner. The span is about 15 readings wide and picked automatically from how often the reading updates: the WireView readings (twice a second) show 10 seconds, most GPU and CPU readings (once a second) show 15 seconds, FPS (four times a second) shows 5 seconds, and slower readings 30 or 60. Nothing to choose; the left label reads "10 s ago", "15 s ago" and so on.
- The scale fit, the stats strip (average, seconds over Warning) and the status timeline follow the same span. Highest and lowest still run since start-up or reset.
- Several readings and Pin lines use the slowest of their readings' spans.

## 2026-12-22 (smooth left edge on graphs)

### Fixed
- Graph lines now leave through the left edge smoothly instead of disappearing in once-a-second steps. Recorded in `bugfixes.md`.

## 2026-12-22 (Pin lines design)

### Added
- **Pin lines**, a new last design for the Large pin block: all six pin currents as six lines over the last minute, each in its own colour, with the live value of every pin in the legend above. When one pin carries clearly more than the rest (at least 1.5 A over the average of the others, with at least three pins reading), its line is drawn thicker and named under the graph, for example "Pin 3 drifting: 9.3 A". The graph scale fits the data and starts at zero.
- **Pin bars with graph (right and left)**, two more Large pin designs that put the six pin bars and the "Max … · Pin n" line in a narrow panel beside the Pin lines graph, with the panel on the left or on the right, like the medium graph-right and graph-left designs.
- The two bars-with-graph pin designs are also offered on the Medium pin box (after the pin columns), with the same panel beside the graph.
- Every pin now keeps a one-minute history of its own, so the lines are drawn from the moment the overlay starts. A lost device leaves a gap in all six lines.

### Not built
- The 5 and 15 minute graph windows and the "All six pins" preset of Several readings were planned for this step and left out for now.

## 2026-12-22 (Several readings, big headline number and smooth graphs)
### Added
- **Several readings** on every Large box except the pin block (press the box's ⇄ button): one graph with up to four lines, each in its reading's own colour, and a legend of coloured names with their live values. Readings that share a unit share a scale. Purpose: compare readings (for example the GPU Core, Hot Spot and Memory temperatures) on one graph instead of three boxes.
- **FPS + frame time** is drawn on two scales, FPS on the left and frame time on the right, each in its own colour. It is the one mixed-unit set allowed. A Several readings box that includes FPS readings also turns on the frame monitor, as an FPS box does.
- **Choosing the readings:** a collapsed **Several readings** section in the **Colours and limits** window (the coloured button on each layout-editor row) has four presets (GPU temperatures, GPU + Memory clock, CPU + GPU load, FPS + frame time) and a tick for every reading, grouped by device. Up to four. Ticking a reading in another unit starts a new graph in that unit (its tooltip says so); the last reading cannot be removed. The choice is saved per box and shared by all saved layouts; the default is the GPU temperatures. An "all six pins" preset comes with the pin lines (L3), because pins keep no history yet.
- **Big headline number** on every Large box except the pin block: one large value, readable from across the room, with a faint graph of the last minute behind it and the highest and lowest below. Both designs are added at the end of each Large list, so saved layouts keep the design they had.
### Changed
- With FPS and frame time on one graph, the legend points each name at its own scale with an arrow, and the right-hand line is dashed, because the two colours are close.
- **Graph lines now glide.** Readings arrive about once a second, so a graph used to step left once a second. The graphs now redraw about 15 times a second from a point just behind the newest reading (about 1.4 sample intervals), so the line slides continuously and its newest point is worked out between two real readings. Only the Custom layout redraws this way, and only while a box shows a graph and the overlay is visible. The cost is that a graph shows the data about a second late; a reading that stops arriving holds the graph still.
- The status timeline under a Large graph now uses the same one-minute axis as the graph above it, so the two line up and slide together. Before, it stretched the readings it had over the full width, so it did not line up until a full minute had passed.
### Fixed
- The value on a fill-bar box (for example 0.1% low in its light yellow) was drawn in dark text on the dark box while the fill was only a thin strip below it. It is now dark only once the fill has risen behind the text, and white until then. The pin bars follow the same rule for each of their lines. Recorded in `bugfixes.md`.
- Saved layouts forgot every Large design past the third when they were loaded again (a leftover limit of three designs per box). All positions are kept now. Recorded in `bugfixes.md`.

## 2026-12-22 (every small and medium design on Large boxes)
### Added
- A Large box now offers all the designs its smaller sizes have, after its own, on the same ⇄ button: the fill-bar box, the reading with highest and lowest, the reading with a graph on the right and on the left, and Hot Spot's gap over GPU Core. Large clocks (GPU Clock, Memory Clock, CPU Clock) also offer the dial with highest and lowest, the VU meter with highest and lowest, and the graph with the dial or VU meter on either side, plus the small dial and VU meter. The Large pin block also offers the column and bar layouts.
- Purpose: a reading that can be shown a certain way in a Small or Medium box can be shown that way in a Large one too. Constraints: the choices are added at the end of each list, so layouts you saved keep the design they had.
### Changed
- On a Large box, the fill-bar panel beside a graph (and beside highest and lowest) is now **narrow, like the clocks' dial and VU meter**, instead of taking half the box, so the graph gets the room and also shows the stats strip. Medium boxes keep their half-and-half split.
- Large reading boxes also offer the **VU meter with the graph on either side**, as the clocks do, and the Large clock designs with the graph on the left now draw the limit lines too.
- The bars of a reading box's VU meter now turn yellow and red at that box's own Warning and Critical numbers (from **Colours and limits**) instead of at fixed 72 % and 90 % of the scale. With both levels off the bars stay in the box colour. Clocks are unchanged, and a lower-is-worse box (FPS, voltage) has no zones because its meter fills upwards.

## 2026-12-22 (graph extras on Large boxes)
### Added
- A Large box's graph can now show three extras, set per box in **Colours and limits** under a collapsed **Graph extras** section (not on the overlay itself): **Limit lines** (the Warning and Critical numbers drawn as dashed lines in their colours, with the zone beyond each lightly tinted), a **Stats strip** (now, average, highest, lowest and, when Warning is on, how many seconds the last minute spent over it) and a **Status timeline** (a thin band under the graph showing Normal, Warning and Critical over the last minute).
- Purpose: let people who like numbers see where a reading sits against its limits without opening anything. Constraints: they show on Large boxes only; the strip and timeline need a graph wide enough for text, so they are left out beside a Large clock's dial or VU meter; a limit outside the graph's scale draws no line; the timeline uses the box's current limits for the whole minute.
### Changed
- **All three extras are on by default.** Every Large graph now shows its limit lines (for a box with a Warning or Critical level on), the stats strip and the status timeline. Untick any of them in **Colours and limits** under **Graph extras**. Saved layouts with Large boxes will look different until you do. Medium and Small boxes are unchanged.
- The three extras are saved with the box's colours and limits, apply to every saved layout, and are undone by **Reset to default**.

## 2026-12-22 (colours and limits for every box)
### Added
- Every box row in the layout editor has a small coloured button. It opens **Colours and limits** for that box: a **Normal** colour, and a **Warning** and a **Critical** level, each with its own colour and an on/off switch. The number where a level starts is already filled in, so turning a level on is one click. Colours come from 12 swatches or a typed hex code (`#RGB` or `#RRGGBB`). Changes show on the overlay straight away, are saved on their own and are not part of the layout's Save or Cancel.
- Quick buttons in that window: **Default colours**, **Colour-blind safe** (blue, orange and magenta) and **One colour**. Temperature boxes also get **Use these limits on all temperature boxes**, which copies the two levels and leaves each box's own colour alone. **Reset to default** undoes everything for that box.
- Boxes where lower is worse (FPS, the 1% and 0.1% lows, average voltage) turn Warning or Critical when the reading falls below the number. A box with no reading, such as an unplugged device, always stays in its Normal colour.
- Colours and limits are one set per box and apply to every saved layout.
### Changed
- The pin boxes and Pin max use the same system: Warning above 9.5 A and Critical above 10 A are now just the default limits, and can be changed or switched off. Their fills are flat colours instead of the earlier soft gradient.
- The clock dials (GPU Clock, Memory Clock, CPU Clock) show their limits as zones: the yellow segments start at the Warning number and the red segments at the Critical number, in the chosen colours. With the levels off they keep the built-in zones, so the dials look as before until you change them. The zones are for looks only.
- A graph line is drawn in a lighter shade of the box's colour once you change that colour, and keeps its own colour until then.
- Text on a box turns dark when the fill is light (for example yellow) and stays white otherwise.
- Purpose: let people see at a glance what matters to them, with limits that suit their own card. Constraints: the limits colour the overlay only; they do not send alerts yet.

## 2026-12-22 (VU meter beside the graph on medium clocks, and a blank New layout)
### Added
- Medium GPU Clock, Memory Clock and CPU Clock boxes have two more designs, after the existing ones: the **VU meter with the graph on the right**, and the **graph on the left with the VU meter on the right**. They sit beside the dial-and-graph designs, so a clock can use either a speedometer or a VU meter next to its graph. The designs are added at the end of each clock's list, so choices already saved in layouts do not change.
- Purpose: the dial had a graph beside it but the VU meter did not. Constraints: in a narrow box the VU meter shrinks so the graph keeps some room.
### Changed
- **New** in the layout editor now starts with an empty layout (no boxes) instead of a copy of the default arrangement, so you tick only what you want. **Reset** still restores the default arrangement.
- Purpose: starting from the default meant unticking boxes first. Constraints: an empty layout shows only the header until a box is ticked; saved layouts are unaffected.

## 2026-12-22 (medium boxes: graph on the right or the left)
### Added
- Medium boxes have two more designs, reached with the existing switch-design button after the current ones: the reading with a small graph **on the right**, and the same with the graph **on the left** (handy when the overlay sits at the right edge of the screen). The graph keeps the dashed highest and lowest lines and shows "max" and "min" above it. Clock boxes keep their dial beside the graph; every other box keeps its fill bar and value.
- The two designs are new positions at the end of each box's list, so designs already chosen in saved layouts do not change.

## 2026-12-22 (info lines removed from the custom layout)
### Removed
- The two "Info lines" (the Total I / Total P / Avg V line in the header and the Fault status line at the bottom) are no longer options in the custom layout editor, and the editor's "Info lines" card is gone. Saved custom layouts that had them ticked simply load without them. The Basic and All layouts keep their totals and fault lines.

## 2026-12-22 (readings grouped by device, with names and sources)
### Added
- The layout editor now groups readings by the device they belong to: **Power connector** (pins, totals, board temps), **GPU** (temps, clocks, load, VRAM and Hot Spot), **CPU** (load, clock), **Game performance** (FPS, frame time, lows) and **Info lines**. Each card has a coloured label saying where its readings come from: WireView Pro II, NVIDIA driver or Windows. The GPU and CPU cards also show the full name of the chip.
- The GPU Clock and Memory Clock boxes show the graphics card's short name (e.g. "RTX 5090") and the CPU Clock box the processor's (e.g. "Core i7-14700K") under their titles, in the Dial and Bar designs. The Graph design already shows it in its title.
### Changed
- The overlay header now shows this computer's name instead of the graphics card's name. The menu item is now "Show PC name"; the saved setting keeps its old name, so nobody has to switch it on again.
- GPU Load and VRAM used moved to the GPU card, CPU Load and CPU Clock to the CPU card. Saved layouts are unaffected because the box ids did not change.

## 2026-12-22 (FPS, frame time and 1% / 0.1% lows)
### Added
- Four boxes for the Custom layout, off until ticked in the layout editor's Performance card: **FPS**, **Frame time**, **1% low** and **0.1% low**. They follow the usual S / M / L sizes, designs, graphs and per-box opacity. **Frame time shows the slowest frame of the last second**, so a stutter stands out; its large graph also draws the average frame time as a thin dashed line, and the FPS graph draws the 1% low the same way.
- The numbers come from the frame events Windows itself records for every program that draws with DirectX (the same source PresentMon uses). No RTSS, no overlay hooks and no extra software are needed. The overlay follows the program you are using, or the busiest one if it has stopped drawing, and ignores itself and the Windows desktop.
- A one-time **Set up FPS** button appears in the Performance card when Windows does not yet allow the app to read those events. It asks Windows for permission once and adds your account to the "Performance Log Users" group; after signing out of Windows and back in once, FPS works. **Undo FPS setup** removes it again. Until then the FPS boxes show a dash with "needs setup", and every other box works as before. Nothing is read while no FPS box is on the screen.
- Purpose: show game performance next to the power connector without installing anything. Constraints: both lows need about 100 frames of the last minute before they show a number, and with fewer than 1000 frames the 0.1% low is the single slowest frame; the FPS boxes update four times a second (the other readings once a second) and trail the game by one to three seconds because Windows delivers the events in batches; games using Vulkan or OpenGL may show a dash because they may not raise these events; browsers and video players count as programs too, so FPS shows them when one is in front. The FPS graphs fit their vertical scale to the last minute (the lowest and highest values, rounded to round numbers) instead of always showing 0 to 240: the scale is re-checked every 15 seconds and eases to the new range over a few seconds, and it widens at once if a value goes outside it. The first 15 seconds use the fixed scale. When the game in front stops drawing for more than 2 seconds (compiling shaders, loading), FPS reads 0 and the frame time grows with the freeze, so the graphs keep drawing instead of breaking into dashes; after ten seconds of silence the boxes go blank again. The same self-fitting graph scale is used for the GPU, memory and CPU clocks, the GPU and connector temperatures, and total power and current (power and current keep zero at the bottom); each has a minimum range so small wobbles do not look like swings. Loads, voltage, VRAM and the pin readings keep fixed scales. Medium-sized clock boxes and the GPU hot spot box now offer a graph as a third design: the style button cycles through the designs (dial with peak, VU meter with peak, graph; and high/low, gap over the GPU core, graph for the hot spot).

## 2026-12-22 (new reading boxes — load, VRAM, CPU, pin max and imbalance)
### Added
- Six boxes for the Custom layout, off until ticked in the layout editor: **GPU Load**, **VRAM used**, **CPU Load**, **CPU Clock**, **Pin max** (highest pin and its number) and **Pin imbalance** (highest minus lowest pin, naming both). They follow the usual S / M / L sizes, the ⇄ designs, last-minute graphs with highest and lowest, and per-box opacity. CPU Clock is drawn as a dial like the GPU clocks.
- GPU Load and VRAM used are read from the NVIDIA driver; CPU Load and CPU Clock from Windows. None needs administrator rights or other software. The layout editor has a new "Performance" card.
- Purpose: show more than the power connector without installing anything extra. Constraints: a value shows a dash when its source is missing (no NVIDIA driver, WireView unplugged); CPU Clock may show a dash on a Windows that is not set to English, because its counters have English names; GPU readings follow the first NVIDIA GPU. FPS, 1% lows and frame time are a later step.

## 2026-12-22 (edit layout — buttons no longer cover box text)
### Fixed
- While editing a Custom layout, the S / M / L, switch, remove and opacity buttons now appear only while the mouse is over a box. Before, they sat on top of titles and values all the time (Total Current, Total Power, Avg Voltage, Hot Spot and others). Boxes keep their full-size text and designs while editing, and the dashed outline still shows which boxes can be edited. Details in `bugfixes.md`.
- Purpose: the buttons hid readings while arranging boxes. Constraints: nothing changes outside edit mode; while the mouse is over a box its buttons can cover part of that one box.

## Fixed
- While editing a Custom layout, the S / M / L, switch, remove and opacity buttons no longer sit on top of box titles and values. Boxes keep a button strip along the top and bottom, rows are taller while the editor is open, and text shrinks to fit between the strips. The graph and two-part designs (such as Hot Spot) are drawn smaller between the strips. Details in `bugfixes.md`.
- Purpose: the buttons hid readings such as Total Current, Total Power, Avg Voltage and Hot Spot while arranging boxes. Constraints: nothing changes outside edit mode; the overlay is taller while the editor is open and returns to its size when it closes. Windows narrower than about 300 px are still too small to fit text between the strips.

## 2026-12-22 (documentation — lock note)
### Added
- The README opens with an important note: lock the overlay (lock icon at the top right, or Ctrl+Alt+L) so it is not moved by accident while gaming.
- Purpose: stop the overlay being dragged during play. Behavior: documentation only; the lock icon and hotkey already existed.

## 2026-12-21 (repository cleanup)
### Removed
- Tests, design documents, the mockup and `tools/capture-frame.ps1` are no longer in the repository; they are kept locally and ignored by git. The test project is out of the solution.
- Purpose: the repository holds what is needed to build and run the app. The changelogs, README, its screenshots and the licence stay.

## 2026-12-21 (documentation — opacity screenshots)
### Changed
- The README's opacity image shows the current app over a game at three labelled settings, with its description updated to match.
- Purpose: the old image came from an earlier version and did not say which settings it showed.

## 2026-12-21 (v1.7.0 — menu and editor restyle)
### Changed
- The right-click menu and the Edit layout panel have a dark style that matches the overlay.
- The menu is shorter and grouped: a status line, a **Layout** heading, and **Appearance** and **Settings** submenus. Items with a choice show the current value.
- The menu stays open while settings are changed. Edit layout, Hotkeys, About and Quit still close it.
- The editor's groups are collapsible cards with an "n of m" count, tick boxes look like switches, and Hot Spot sits with the other GPU readings. "Components" is now headed "Edit layout".
- Purpose: a more professional look. Constraints: saving works as before; About, Hotkeys and message boxes are not restyled.
### Fixed
- Settings changes are no longer silently lost when antivirus or a search indexer is briefly holding `settings.json`. Details in `bugfixes.md`.
- Tests: 333.

## 2026-12-21 (v1.6.0 — saving in the layout editor)
### Added
- **Save** and **Cancel** buttons in the layout editor, with an "Unsaved changes" note.
- Purpose: stop saved layouts being changed by accident. Constraints: Delete and the Hot Spot source still apply at once.
- Tests: 308.
### Changed
- Editor changes are a preview until saved. Done, closing the window, switching layouts, New and Duplicate ask "save?" when something changed.
- Reset moved next to New, Duplicate and Delete.

## 2026-12-21 (v1.5.0 — GPU clocks, graphs, box sizes)
### Added
- Medium and large boxes now show more: highest and lowest, live 1-minute graphs, VU meters, and the Hot Spot gap over GPU Core. The **⇄** button switches design.
- Pin layouts for each size, including volts per pin. Today's six boxes remain the default.
- **GPU Core clock** and **GPU Memory clock** boxes for Custom layouts, drawn as shift lights or, via the **⇄** button in edit mode, as a VU meter. Read from the NVIDIA driver, so no other tool is needed. Memory clock matches GPU-Z on GDDR6X and GDDR7 cards.
- Purpose: make the larger box sizes worth using. Constraints: graphs hold one minute; highest and lowest are not saved between runs; plain GDDR6 cards show half the memory clock; NVIDIA only for clocks.
- Tests: 297.
### Changed
- In saved Custom layouts, medium and large temperature, current, power and voltage boxes now show the new designs instead of a wider fill bar. Small boxes and the six tall pin boxes look as before.
### Fixed
- The NVIDIA driver libraries (`nvapi64.dll`, `nvml.dll`) are now loaded only from Windows' System32 folder.

## 2026-12-21 (v1.4.2 — edit mode values)
### Fixed
- While editing a Custom layout, the values now sit above the opacity button instead of behind it.

## 2026-12-21 (v1.4.1 — About window fix)
### Fixed
- The **Close** button in the About window now works.

## 2026-12-21 (v1.4.0 — Hot Spot sources)
### Added
- **Hot Spot source** menu: GPU-Z (default), HWiNFO64 or AIDA64. The same choice is a dropdown beside *GPU Hot Spot temp* in the layout editor. The tile names the tool in use. All three have been checked against running copies on an RTX 5090.
- Tests: 244.

## 2026-12-21 (v1.3.0 — GPU temperatures, Custom layout)
### Added
- **GPU Core and Memory temperature** tiles in the All layout, read from the NVIDIA driver (NVAPI) with no extra software.
- **GPU Hot Spot** tile, read from GPU-Z's shared memory. GPU-Z must be running; otherwise the tile shows "—".
- **Custom** layout and an **Edit layout…** window: tick the components to show, drag tiles to reorder, S/M/L widths, rename External 1/2, remove a tile with its ✕. Saved in `settings.json`.
- **About** window (right-click menu → *About*): version (1.3.0, now set in the project file), author, licence, link to the source, and a **Check for updates** button that asks GitHub for the latest release. It only contacts GitHub when you click the button.
- **Box opacity**: a menu setting (25–100%) for the box backgrounds only (text and fill bars stay solid unless you tick *Also fade text and bars*), next to the panel's own opacity (now called *Panel opacity*). In the Custom editor each box also has a **◐** button for its own opacity (Auto follows the menu setting).
- **Header icons**: an eye hides the overlay down to a small eye at the top-left of the screen (click it to restore), and a padlock shows and toggles the lock. Both work while the overlay is locked.
- **Global hotkeys**: Ctrl+Alt+O shows/hides the overlay and Ctrl+Alt+L locks/unlocks it, even while a game has focus. Both are changeable (or can be turned off) under **Hotkeys…** in the menu; shown next to the menu items.
- **Several saved Custom layouts**: a drop-down in the editor (New / Duplicate / Delete / rename) and a **Custom** submenu in the right-click and tray menus. An existing Custom layout becomes "Custom 1".
### Changed
- The Power and All layouts no longer show the Total I / Total P / Avg V text in the header (the tiles already show them). Basic keeps it.
- The All layout is taller to fit the GPU temperature row.
- README screenshots updated; new `overlay-custom.png`.
- Tests: 229.

## 2026-12-20 (v1.2.1 — startup height guard)
### Fixed
- If the saved window height is far taller than the saved layout needs (seen once after a PC restart: Basic layout at layout-3 height), startup now uses that layout's normal height instead of stretching the gauge tiles.

## 2026-12-20 (v1.2.0 — layouts)
### Added
- Three layouts, selectable from the right-click menu and remembered in `settings.json`: **Basic** (pins), **Power** (adds Total Current, Total Power, Avg Voltage tiles) and **All** (adds Onboard In/Out and External 1/2 temperatures plus the five fault statuses).
- Total I / Total P / Avg V in the header of every layout.
- The parser now reads the four temperatures (offsets 0-7, 0.1 °C) and total power (offset 84, mW); both are checked against the captured frame. The fault words (offsets 94/96) are an unconfirmed assumption until a frame with an active fault is captured.
### Changed
- The connection status reads just "Connected" (the device name is no longer repeated).
- Switching layout keeps the text size and changes only the window height.
- README screenshots show the three layouts.
- Tests: 78.

## 2026-12-20 (v1.1.1 — review fixes)
### Fixed
- The overlay no longer assumes the first `0483:5740` COM port is the WireView (that ID is shared by other STM32 boards): it asks each candidate port for its identity and reads only the one that answers as a WireView.
- Quitting while a serial call is stalled can no longer crash with an unhandled `ObjectDisposedException`.
- If the shared WireView2 USB lock belongs to another user/elevation, the status now says "USB lock blocked" instead of a bare "Disconnected" (the existing lock is opened first).
- Unexpected poll errors are written to `Trace` and kept in `DevicePoller.LastError` instead of being silently swallowed.
### Added
- Tests for the gauge fill in the view model and for the lock-denied state (73 tests).

## 2026-12-20 (v1.1.0 — gauge tiles)
### Changed
- Pin tiles are now gauges: the pin name is at the top and the amps at the bottom of one box, and the box fills from the bottom (amps / 10 A, animated ~300 ms). Fill is yellow above 9.5 A; above 10 A the whole box is red. Box size never changes.
- README screenshot updated.
### Added
- `TileClassifier.Fraction` (+ tests), `TileViewModel.Fill`, `GaugeBehavior` (rounded clip and animated fill).

## 2026-12-20 (release prep)
### Changed
- Retargeted from .NET 5 (out of support) to **.NET 10 (LTS)**; `System.IO.Ports` 10.0.0, test SDK 17.14.1 (clears a vulnerable-package warning in the test project).
- Release exe is now framework-dependent single-file (under 1 MB). Windows prompts to download the .NET Desktop Runtime if it is missing.
### Added
- App icon (exe + tray): six blue pills on a dark rounded square.

## 2026-12-20

### Added (project scaffold)
- Solution `Wv2Overlay.sln` with `src/Wv2Overlay` (WPF, net5.0-windows) and `src/Wv2Overlay.Tests` (xUnit, dev-only).
- `tools/capture-frame.ps1` (read-only sensor frame capture) and a real Pro II frame fixture.
- `nuget.config` (project-local nuget.org source; none was configured on this PC).
- Dependency: `System.IO.Ports` 5.0.1 (Microsoft; serial access is not in the .NET 5 shared framework — the design assumed it was built in).

### Added (overlay MVP, 2026-12-20)
- **Purpose:** show only the six per-wire currents of a WireView Pro II in a small always-on-top overlay.
- **Behaviour:** reads the device directly (command `0x04`, 100-byte frame) every 500 ms under WV2's shared lock; tiles labelled Pin 1–6,
  blue / yellow (> 9.5 A) / red (> 10 A); GPU name (discrete GPU preferred) and a permanent status line (green "Connected · WireView Pro II" / red "Disconnected" / "Unsupported device");
  drag to move, edge/corner resize with scaling text; tray + right-click menu (hide/show, lock click-through, opacity, decimals, GPU name, reset, quit);
  settings in `%APPDATA%\wv2-overlay\settings.json`; second launch exits quietly.
- **Constraints:** read-only commands `0x01`/`0x04` only; Pro II only; a busy device is skipped for up to 3 cycles before showing "—"; implausible values (≥ 100 A) are rejected.
- Tests: 48 unit tests (parser incl. a real captured frame, colour thresholds, settings, poller state machine, GPU choice, view models, single instance).
