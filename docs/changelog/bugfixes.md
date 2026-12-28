# Bug fixes

## 2026-12-28 — Start with Windows: switch out of date

- Found in review, never released. With the **Controls** page left open, turning KelVolt off in Task Manager did not show on the switch. It is read again when the window comes back.

## 2026-12-28 — Sound picture in Help: heading cut in half

- Seen in hand testing of the new pictures, never released. Zoomed in on **Volume**, the "Alarms and alerts" heading was half out of the picture. It is now left out of the close-up.

## 2026-12-28 — Crash when the card of the lessons opened

- KelVolt closed as soon as the card opened (found in hand testing, never released). The new glide started from the place of a window not yet shown, which is no number. The hidden test desktop has animations off, so the tests passed; one now turns them on.

## 2026-12-28 — Lessons, after the first hand test

- The card of the lessons could open far from the overlay: the place Windows gave the new window was taken for one already chosen. It is now placed beside the overlay, and stays only while it still stands beside something.
- The ring could lie behind a menu that opened after it. It is now kept in front.

## 2026-12-28 — Found while testing the first run

### Fixed
- A single overlay could be dragged so flat or narrow that its readings were no longer visible. It now stops at half its usual size, and one saved that way opens large enough again.
- The title bar of a single small overlay shrank with it, until its buttons were too small and crammed to use.
- **Save and deploy** opened the menu of a **Freeform** overlay by itself.
- The words **Do not ask again** in **Switch to Column?** were black on the dark box.
- The **Connector** list looked pickable with only one device; its words are now grey.
- The number and bin of an overlay could stand in the middle of a **Freeform** overlay instead of outside its edge.

## 2026-12-27 — Found in review of the first run, before release

- A **Global setting** link moved the KelVolt window across the screen.
- A first overlay came out at about two thirds of its size: it kept the scale of the small window the app opened with.
- **Skip** did not show **WireView Pro 2** when the WireView was already connected.
- The **Overlay name** box kept the old layout's name after switching, and leaving it could give that name to every layout.
- Closing the window on the board in the first start threw away what was built without asking.
- A reading name still being typed beside the board was lost, without a question, when the window was closed.

## 2026-12-27 — Found in review of the new reading designs, before release

- **History strip** no longer drops a short peak past a limit: each cell shows the worst of its time, not one sample.
- **Connector** colours a pin past **Critical** as critical also when only one of the two pin limits is on.
- **Change**, **History strip** and **Colour tile** have the **Glow** look.

## 2026-12-27 — Thermometers on readings without a temperature, and the six bars of Imbalance gone

- Problem: every reading offered **Thermometer**, also load, power, clocks and FPS. Imbalance had lost the design with six bars that lit the most unbalanced pins.
- Root cause: one list of designs served every reading, and the six bars were dropped with the old small designs.
- Fix: `BoxDesigns.Options` gives each kind of reading its own list, saved choices are moved (`DesignListUpgrade.ToOwnLists`, design list 7), and **Six bars** is back on Imbalance.
- Tests (local only): `DesignListSevenTests`, `TileOwnDesignTests.Six_bars_names_the_two_pins`.
- Regression risk: medium. Saved overlays with a thermometer on such a reading now show another design.

## 2026-12-27 — Enter after a Help search closed Settings

- Problem: typing in **Search the help** and pressing Enter closed Settings.
- Root cause: **Done** was the window's default button, so any Enter that nothing else took pressed it (search box, lists, sliders).
- Fix: **Done** is no longer a default button; Enter presses it only when it has the keyboard.

## 2026-12-27 — Found in review of the KelVolt window, before release

- Renaming a layout and then clicking another one now switches to it on the first click, and Enter leaves the keyboard on **Rename**.
- Every page of the KelVolt window is the same width, also when maximized.
- **Quit** while a question is minimized brings the question back.

## 2026-12-27 — The title bar still grew inside a single overlay

- Problem: in a large overlay, such as a bar at three times its size, the title bar was three times the usual size.
- Root cause: the earlier fix covered only the title bar beside an overlay. A single overlay has its title row inside its window, and that row scaled with the overlay.
- Fix: the row stops growing at its usual size (`ShapeLayout.RowSaves`, `WholeHeight`, `ScaleForHeight`). Smaller overlays are as before. Overlays saved by 1.11 and older keep their tiles in place.
- Tests (local only): `TitleBarSizeTests.Inside_the_overlay_it_stops_growing`.
- Regression risk: medium. A large overlay with its title bar showing is lower than before by the height the row no longer takes.

## 2026-12-27 — Undo did not bring back a group's colour

- Problem: in the menu of a bar or text overlay, **Undo** stayed grey after a group's colour was changed, and kept the new colour when it undid other changes.
- Root cause: `UndoPoint` did not store the group colours.
- Fix: it stores, compares and restores them. Found by code review.
- Tests (local only): `UndoGroupColourTests`.
- Regression risk: low.

## 2026-12-27 — A sound without anything to see

- Problem: with alert mode and an alarm sound on, KelVolt chimed while nothing on the overlay pulsed, also after every Warning was switched off. Only removing Frame Time from the watched readings stopped it.
- Root cause: alert mode used the Warning number of a watched reading without looking at its switch (`WatchedReadings`, `FirstLimit`), and tiles did not pulse at all in alert mode (`AimAlarms` returned at once). With a menu open the normal overlay shows, so nothing told which reading it was. A hidden overlay was also heard beside one on screen.
- Fix: a level that is off never counts; with only Critical on, that is where it alerts. `AlertsInSight` is the one list behind the sound, the pulse (`AimAlerts`) and **Going off now** (`GoingOff`). Adding a reading to the list with both levels off switches its Warning on.
- Tests (local only): `AlarmSoundTests.Whatever_is_heard_can_be_seen`, `A_level_that_is_off_is_silent`, `A_hidden_overlay_is_silent_beside_one_that_is_not`, `The_page_names_what_goes_off_and_opens_its_menu`.
- Regression risk: medium. A reading watched since an older version with its Warning off, such as GPU Fan, no longer alerts until it is switched on; the list says so and has the switch. `BoxStyles.Upgrade` changes a saved GPU RAM Clock of exactly 1440 and 1800 to the new limits.

## 2026-12-27 — Medium tiles in a small overlay did not show the design in the menu

- Problem: in an overlay at half size a medium Pins tile showed one pin in every design. For most other readings Flow, Wakes up, Limit in sight and Lowest, now, highest were small signs; with a long name (GPU RAM Temp, GPU RAM Clock) Outline was too.
- Root cause: what a tile shows depended only on its pixels. Under a limit it fell back to what a small tile shows (`BoxArt.ShowsSixPins`, `PaintSign`), without looking at whether the user chose Medium. `TileSweepTests` accepted a sign as the picture of a design.
- Fix: `TileLayout.HoldsDesign` is true for a Medium or Large tile from 102 x 23 on. There the pins stand side by side (`PlaceOfNarrowPin`), a graph goes under the words (`GraphUnderWords`), the lowest and highest go on a second line, and a long name shrinks to the least size (`NarrowLine`). Pin currents of 10 A and more lose their decimal before the others do.
- `MarkedScale` no longer throws on a scale as narrow as its dot; the same line is on `fix/tiny-tile-crash`.
- Tests (local only): `SmallestMediumTests`; pictures from `SmallestMediumSheet`.
- Regression risk: medium. Small tiles are as before; Freeform tiles from 217 wide count as Medium.

## 2026-12-27 — A tile with almost no height or width stopped the app

- Problem: `ArgumentException` inside `BoxArt.OnRender` while an overlay was dragged by its corner, switched its layout or was exchanged for another. Found by the random click robot.
- Root cause: two separate mistakes. **Lowest, now, highest**, and the round pictures (Ring, Lights, Needle, Spinning fan), take the space at the edges, never less than 4, from the height without a limit; under 3.2 high that gave a `Rect` of negative height. In **Marker**, `MarkedScale` used `Math.Clamp` between the two ends of the scale; on a scale just as wide as its dot, rounding could put the ends the wrong way round (6 and 5.999999999999999), which `Clamp` refuses. That one also happened in a narrow, high tile, such as 12 by 62.
- Fix: one guard for all designs, in `BoxArt.PaintDesign`: a tile lower than `TileLayout.LeastHeight` (8, too low for any digit) shows only its background. `MarkedScale` uses `Math.Max` and `Math.Min`, which give the same place and never throw.
- Tests (local only): `TinyTileTests.Every_design_can_be_drawn_at_any_size`: every design of every reading, from 0.5 to 640 wide and high, with and without readings and during an alarm. 11,508 pictures from before and after are the same, except those that crashed before.
- Regression risk: low. The lowest tile the app makes is 15.5 high.

## 2026-12-27 — The title bar grew with a stretched bar or text line

- Problem: beside a wide bar or text line the title bar was much larger than beside a grid.
- Root cause: `HeaderWindow.StandBeside` drew it at 1.2 times the scale of its overlay, with a least size and no greatest one.
- Fix: it is always 32 high, as the title bar of a Windows 11 window, with buttons of 28.
- Tests (local only): `TitleBarSizeTests.It_has_one_size_beside_every_overlay`.
- Regression risk: low. The title bar inside a single overlay is part of its window and is as it was.

## 2026-12-26 — Moving a tile in a grid moved the others too

- Problem: a tile could only go to the left or right of another one, and every tile after it moved along.
- Root cause: a Grid had only an order; `SpanLayout.Place` filled the rows from it.
- Fix: a tile can have a cell of its own (`LayoutItem.Cell`, saved with the layout). `SpanLayout.Drop` finds where a tile lands and what makes way, and `CustomLayoutViewModel.PutInGrid` keeps it. The order of the list still follows the places, for a Row, a Column and older versions of the app.
- Tests (local only): `SpanLayoutTests` (5,000 random grids), `PieceWindowTests.In_a_grid_*`. Four older tests expected the row to move along and were changed.
- Regression risk: medium. A new optional field in the settings file; without it a Grid is laid out as before.

## 2026-12-26 — The blue line stood beside the tiles of a column

- Problem: dragging a tile in a column showed the blue line at the side of a tile, and its left or right half decided whether the tile went before or after it.
- Root cause: `DropPosition` only knew rows that are read from left to right.
- Fix: `InsertIndex` and `IndicatorRect` take `column`, given by `CustomLayoutViewModel.IsColumn`: a Column, a Grid that stands at the side of the screen, or a Grid with only Large tiles.
- Tests (local only): `DropPositionTests.In_a_column_the_line_lies_above_or_below_a_tile`, `PieceWindowTests.In_a_column_the_line_lies_flat_and_the_tile_lands_there`.
- Regression risk: low. Rows work as before; grids are in the entry above.

## 2026-12-26 — A Freeform tile could not go between two others

- Problem: a tile dragged to the right of another one jumped below it when the next tile was closer than its own width.
- Root cause: `PieceLayout.Against` only looks for a place where the tile covers no other; the others never moved for it.
- Fix: `PieceLayout.MakeWay` also considers the places next to, over and under each tile, and pushes what is there along the row or column. While the tile is held only the window shows it (`MainWindow.ShowMadeWay`); the layout changes when the tile is let go. It is always counted from the places at rest, so nothing drifts.
- Tests (local only): `PieceLayoutTests` (rows, columns, blocks, a gap that is too narrow, and 3,000 random shapes in which nothing may overlap or come loose), `FreeformWindowTests.The_others_make_way_for_the_tile_in_hand` and `Another_overlay_makes_way_too`.
- Regression risk: medium. Letting a tile go over another one in Freeform now moves that one instead of landing beside it.

## 2026-12-26 — Small tiles without their picture, graphs without their axis, and lights that missed a limit

- Problem: Flow, Wakes up and Limit in sight showed only the number in small tiles. In an overlay made smaller, Ring, Lights, Needle and others did too, and medium graphs lost their axis. Segments and Lights could show no yellow or red past a limit. Headroom drew spikes with Glow.
- Root cause: a small tile is 121 by 70 at most, and 76 by 50 in an overlay at 0.63 of its size. A picture without room was left out, and the axis was left out below a fixed width. The tests drew small tiles at full overlay size only. A light took the colour of the zone its own middle is in, so a reading just past a limit lit no light in that zone. The light around a very short Headroom bar was drawn with pointed corners.
- Fix: small tiles draw a sign in place of the three graphs (`BoxDesigns.At`), and every design without room for its picture draws a small one or a thin bar (`BoxArt.PaintSign`). The axis depends on the room the plot has (`BoxArt.AxisIn`). The last lit light has the colour of the reading (`BoxArt.LightColour`). The light has round corners, and a short bar is at least 4 wide.
- Tests (local only): `TileSweepTests` (every reading and design in S, M and L from half size to one and a half, and seven readings in Freeform from the least size), `TileSignTests`, `TileGraphTests.A_medium_tile_keeps_its_axis_in_a_smaller_overlay`, `TileMeterTests.Every_reading_has_its_picture_in_the_default_small_tile`, `TileMeterTests.Past_the_warning_lights_and_headroom_show_its_colour`.
- Regression risk: medium. Words and pictures in small tiles share the room a little differently, also where a longer short name makes a ring slightly smaller.

## 2026-12-26 — The corner of a Freeform tile was hard to take hold of

- Problem: dragging the corner of a tile often sized the whole overlay instead, and the design buttons were in the way.
- Root cause: the panel is only 6 units wider than the tiles, and the handles of the overlay filled all of that, right up to the tile. The tile had one corner to size it by, a triangle of 9 pixels below the buttons and beside the ▶ button. At its other three corners a drag sized the overlay or moved the tile.
- Fix: while the tiles of a Freeform overlay can be changed, its window is 12 pixels larger on every side (`MainWindow.GiveRoom`). The layout keeps the place without that room, so nothing moves and nothing else is saved. The handles of the overlay leave the part along the tiles free. All four corners and sides of a tile size it: a left or top side is worked out as its mirror image (`FreeLayout.Mirrored`). A corner takes hold over 21 pixels, 5 of them outside the tile, and less in a very small one. The buttons on the tiles are gone; they are in its menu. Where two tiles meet, the one being pointed at wins.
- Tests: `EditRoomTests` (local only): opening and closing the menu at the middle and the edges of the screen, what is under the pointer around every corner, every side and corner dragged while the one across stays, moving and undoing with the menu open, and changing to a Grid and back.
- Regression risk: medium. The place of a Freeform overlay on the screen and in the layout now differ while its menu is open. At the edge of the screen the extra room is past the edge.

## 2026-12-26 — The Move handle was missing from the title bar

- Problem: **Move** was only in the title bar while the menu of an overlay was open. It was missing when pointing at an unlocked overlay, and while Settings or the Readings menu was open, although the overlay could be moved.
- Root cause: the handle followed `IsEditing` alone. Since arranging moved to the menu of an overlay, Settings no longer sets that either.
- Fix: it follows `OverlayViewModel.CanMove`: the overlay is unlocked, or its menu is open. A locked overlay has no handle.
- Tests: `PieceWindowTests.The_handle_moves_the_overlay_and_not_a_tile` (local only), for one overlay and for several.
- Regression risk: low. The title bar has a little less room for the name while the overlay is unlocked.

## 2026-12-26 — A menu stayed where it was when the wrench of another overlay was clicked

- Problem: with two overlays, the menu switched to the other overlay but did not move beside it. The Readings menu did not move either when the list icon of another overlay was clicked.
- Root cause: `SideMenus` kept the place a menu was dragged to for every menu after it, whichever overlay that was about. An open Readings menu was only brought to the front.
- Fix: the place counts only for the overlay it was chosen at (`SideMenus.GoTo`). For another overlay the menu opens beside that one.
- Tests: `SideMenusTests.The_menu_goes_to_the_overlay_whose_icon_is_clicked` (local only), for the three menus, dragged first and not.
- Regression risk: low. For the same overlay a dragged menu stays where it was put, as before.

## 2026-12-26 — A small bar at the bottom reached below the screen

- Problem: an overlay that is lower than 60 pixels with its title bar, such as a small bar, was up to 8 pixels or so below the screen at the bottom edge while the title bar showed. A very narrow one could reach past the right edge in the same way. Seen after combining two overlays on a second monitor. Found by the random-click test.
- Root cause: Windows shows the overlay at least `MinWidth` by `MinHeight` large. `PlacementMath.Clamp` was given those but did not use them, so it worked out the place from the smaller size that was asked for.
- Fix: `Clamp` uses the least size for the place, and leaves the size alone. `MainWindow.HeaderHidden` does the same when it checks whether the overlay is on the bottom edge, so it goes back down to the edge when the title bar hides.
- Tests: `SmallOverlayTests` (local only): combined low at the bottom of a second monitor, and the title bar hidden and shown five times there. Both failed before the fix.
- Regression risk: low. An overlay larger than the least size is placed as before.

## 2026-12-26 — A much stretched overlay came back smaller

- Problem: with several overlays, one whose side was dragged to more than four times its own height or width was smaller after KelVolt was started again. Found by the random-click test.
- Root cause: `LayoutPieces.Clean` cut the stretch to 4 when settings were loaded, while dragging a side allows anything that fits the screen.
- Fix: the limit is 1000, which only keeps nonsense in a file out. The overlay is still cut to its screen when it opens.
- Tests: `SmallOverlayTests.A_much_stretched_overlay_comes_back_as_large` (local only), for the bottom and the right side, saved, loaded and opened again. Failed before the fix.
- Regression risk: low. Stretches up to 4 are read as before.

## 2026-12-25 — Windows took overlays off a monitor that had just come on

- Problem: with KelVolt started while the TV was off, switching the TV on put its overlays there, and about 80 ms later they were on the main screen again. A restart put them right. Seen on a real TV (100% scaling, left of a main screen at 150%), in a recording of the window places.
- Root cause: Windows arranges the windows again shortly after a monitor comes or goes. `MainWindow.WatchScreens` took that move for the overlay's new place.
- Fix: for five seconds after the monitors changed, a move that neither KelVolt nor the user made is undone (`HoldPlace`), at most ten times. A press on the overlay ends that at once.
- Tests: `MonitorTests` (local only) moves the window from outside after a pretended monitor came on. Repeated on the real TV: the overlays stay.
- Regression risk: low. Outside those five seconds nothing changes. Another program that moves the overlay in that time is overruled.

## 2026-12-25 — A dragged menu was pulled back when it was let go

- Problem: the menu of a reading seemed to snap to random places on a TV at 300% scaling.
- Root cause: `SideMenu` let Windows drag it anywhere and pulled it onto the screen only after the button was let go. At 300% the screen has so little room that this happened nearly every time.
- Fix: it answers Windows' question where it may go while it is dragged (`WM_MOVING`), so it stops at the edge.
- Tests: `MonitorTests.A_menu_stops_at_the_edge_while_it_is_dragged` (local only).
- Regression risk: low. Only the drag of these two menus is touched.

## 2026-12-25 — Overlays forgot a monitor that was off

- Problem: when KelVolt was started while a second monitor was off, the overlays on it opened on the screen that was left and stayed there after the monitor came on. Changing the layout while the monitor was off, or quitting with only one overlay, lost the place for good. A single overlay that gained a reading meanwhile came back at its old height, with smaller text. Found while checking the code for a test with a real second monitor.
- Root cause: `MainWindow` only kept a place from before the monitors changed while it ran, so not at a start. `PieceSet.KeepPlaces` wrote the stand-in place over the one in the layout, `SavedBounds` saved it, `SettingsStore.Load` replaced a place outside the screens by the starting place, and the old window size was put back whatever the layout needed.
- Fix: a place that no monitor shows is kept until one does (`WaitsForMonitor`), in the layout and in the saved settings, unless the user moves the overlay. Going back uses the size the layout has now.
- Tests: `MonitorTests` (local only): started with monitors off, saved while off, one overlay, one the user moved, and a reading added meanwhile. Also checked by hand on a real TV.
- Regression risk: low to medium. It touches where every overlay opens, but only differs when the middle of the saved place is on no monitor. A single overlay whose monitor is gone for good now opens at the nearest edge of the screen that is left, as several overlays already did, not at the starting place.

## 2026-12-25 — Undo put a resized overlay back at another height

- Problem: with several overlays, undoing a resize could leave the overlay higher or lower than it was. Only in this unreleased version. Found by the random-click test.
- Root cause: `MainWindow.ShowPiece` took a restored place for new only when its left or top differed. Dragging the right or bottom side changes neither, so the window shrank around its old bottom or middle.
- Fix: a different size or stretch counts as a new place too.
- Tests: `SideMenusTests.Undo_puts_a_resized_overlay_back_where_it_was` (local only), as tiles, bar and text.
- Regression risk: low. A size set by dragging is already in the saved place before the window follows.

## 2026-12-25 — Resizing a very full overlay pushed it off the screen

- Problem: an overlay with more tiles than fit the screen grew past the edge as soon as a corner was dragged. Only in this unreleased version. Found by the random-click test.
- Root cause: `PieceSet.SizeTo` worked out the largest size from the window, which had been squeezed onto the screen, not from the size its tiles need.
- Fix: `PieceSet.MostTimes` uses the larger of the two, and the text may get smaller than usual when nothing else fits.
- Tests: `SideMenusTests.Resizing_a_very_full_Freeform_overlay_keeps_it_on_the_screen` (local only), failing before the fix.
- Regression risk: low. For an overlay that fits the screen both sizes are the same.

## 2026-12-25 — Dropping changes to a Freeform layout could end the app

- Problem: with Settings open and separate Freeform overlays, dropping changes that had added another overlay ended the app with an error. Only in this unreleased version. Found by the random-click test.
- Root cause: `CustomLayoutViewModel.Load` announces the overlay being edited before the windows follow the new layout. `PieceSet.PlaceNumbers` then looked for the tiles of an overlay that was already gone.
- Fix: a number without tiles to stand beside uses the place of its window until the windows have followed.
- Tests: `HiddenOverlayTests.Dropping_changes_in_Freeform_takes_the_numbers_along` (local only), failing before the fix.
- Regression risk: low. Only the place of the number tabs is involved.

## 2026-12-25 — The title bar pushed an overlay past the edge of the screen

- Problem: when the title bar came back in an overlay that was already as tall as the screen, or a very small one just above the bottom, up to 40 pixels of it were off the screen until it was moved. Found by the random-click test.
- Root cause: `MainWindow.HeaderHidden` switches the check that keeps the window on the screen off while it sets height and place, and never ran it afterwards.
- Fix: `EnforceOnScreen` runs once both are set.
- Tests: `TallLayoutTests` (local only).
- Regression risk: low. An overlay with room for its title bar is not touched.

## 2026-12-25 — Overlays did not go back to their monitor

- Problem: when a monitor was switched off, unplugged or changed to a lower resolution, an overlay on it moved to a screen that was left (or shrank) and stayed there after the monitor came back. With several overlays they could all end up on one screen. Found while checking the code for several monitors.
- Root cause: `EnforceOnScreen` only pulled the window onto a screen that was there, and nothing kept the place from before.
- Fix: `MainWindow.WatchScreens` keeps the last place and size from before the screens changed and puts the window back once a screen covers that place again, unless the user moved it meanwhile.
- Tests: `MonitorTests` (local only), with three pretended monitors, one with places below zero. Not tested on real second monitors.
- Regression risk: low. Nothing changes while the screens stay the same.

## 2026-12-25 — The page jumped after a reset

- Problem: clicking the round arrow beside **Colour** scrolled the **Readings** page to the end of the card. Other resets could do the same.
- Root cause: a reset is switched off once there is nothing left to put back. WPF then gives the keyboard focus to the nearest parent that can take it, the whole card, and scrolls that into view.
- Fix: `ResetButton` hands the focus to the control beside it when its click switches it off.
- Tests: `ResetFocusTests` (local only) clicks the resets on the Readings, Alerts, Layout and Controls pages and in a tile's own window, each at three heights of the page.
- Regression risk: low. Only where the keyboard focus goes after a reset has changed.

## 2026-12-25 — Tiles flickered between see-through and solid

- Problem: with see-through tiles, the FPS tile kept turning solid and back while a game ran at about 60 FPS, with alert mode off and its opacity on Auto.
- Root cause: a tile past its Warning number is drawn solid, and `FadeTiles` decided that from each single reading. FPS warns below 60, so every small dip switched it. Any reading that hovers around its limit did the same: load above 90 %, power around 500 W.
- Fix: `OverlayViewModel` uses an `AlertMonitor` of its own for this, so a tile stays solid until its reading has been inside the limit by the usual margin for five seconds. Readings in FPS, ms and % turn solid only for an alert the user asked for. The change is eased over 0.4 seconds by `StepFade`.
- Tests: `SolidOverLimitTests` (local only), for every reading.
- Regression risk: low. Power, current, temperatures, pins, voltage, memory and the WireView checks still turn solid at once when they pass a limit, only five seconds slower back.

## 2026-12-25 — WireView checks were read from the wrong place

- Problem: **WireView checks** could show a fault that was not there when the power supply offers less than 600 W (for example "Fault" on a 450 W cable), and a real fault showed only as "Logged". Found while comparing the data layout with two other open-source programs.
- Root cause: `SensorParser` read the two fault words at bytes 94 and 96. Byte 94 is the wattage the power supply offers (0 for 600 W); the fault words are at 96 and 98. The recorded test data has zeros in all of them, so the tests could not tell.
- Fix: the words are read at 96 and 98.
- Tests: `The_wattage_the_power_supply_offers_is_not_a_fault` and `Reads_active_and_logged_faults` (local only).
- Regression risk: low. The new places agree with LibreHardwareMonitor and wireview-linux and fill the 100 bytes exactly. Which bit stands for which check has still not been seen with a real fault.

## 2026-12-25 — FPS stayed blank after its Windows trace was ended

- Problem: FPS showed "—" until KelVolt was restarted. Seen when the automatic tests ran beside a running overlay.
- Root cause: Windows allows one trace of a name, and starting one ends the one before. Four tests of `EtwPresentListener` used the app's own name, `WV2Overlay-FPS`. The app did not notice that its trace had ended, and never opened it again.
- Fix: the listener tells when its trace ended (`HasEnded`), and `FpsMonitor` starts it again after two seconds. If it keeps being ended the wait doubles, up to a minute. A trace that could not start is tried again in the same way; without the Windows permission it is not, because that takes a new sign-in. The listener takes a trace name, and the tests and the click robot have their own.
- Tests: `FpsMonitorTests` and `EtwPresentListenerTests` (local only). One of them ends a real trace from outside and waits until it is back.
- Regression risk: two programs that both want `WV2Overlay-FPS`, such as KelVolt and the old WV2 Overlay, can take it from each other, up to once a minute.

## 2026-12-25 — Some readings did not come back after their source was lost

- Problem: CPU Clock went blank for good after one failed read. The clocks, load, RAM used and power of NVIDIA cards could stay blank after a driver restart. GPU load and RAM used of AMD and Intel cards could stay blank if Windows' counters were not ready at the start. Found while checking every source after the FPS fault above.
- Root cause: `CpuSensorSource` switched its clock off on any error. The three `Nvml…` sources each opened nvml.dll again after a failure without closing it; the library counts its openings and keeps the old connection until it is closed as often. `GpuCounters` added its counters only once.
- Fix: `NvmlSession` is one shared connection, closed and opened again after five failed answers in a row; if that fails it tries every ten seconds. `Retry` asks a failed clock or counter again every tenth poll: always if it has worked before, six times if it never has. A driver of AMD, Intel or NVIDIA temperatures that breaks after it has worked is asked again too. A missing driver file is still not asked again.
- Tests: `SourceRecoveryTests` (local only), with stand-ins, and on a PC with an NVIDIA card by closing the real library in the test program. A real driver restart was not tried, nor any AMD or Intel card.
- Regression risk: low; while everything answers, the same calls are made as before.

## 2026-12-25 — A tile's own opacity was not applied after a start

- Problem: a tile with its own opacity was drawn solid after a start, until some layout or opacity setting was changed. Only while **Tiles** on the Appearance page was at 100%.
- Root cause: the opacities were put on the tiles only when the layout or the global value changed, and setting a global value of 100% at the start is no change.
- Fix: `OverlayViewModel` puts them on whenever it paints the tiles, which includes the start.
- Tests: `SolidOverLimitTests.An_own_opacity_applies_at_start` (local only); it fails without the fix.
- Regression risk: low; the same values are applied, only sooner.

## 2026-12-25 — Undo FPS setup was missing although FPS worked

- Problem: with the FPS permission in place, **Undo FPS setup** did not show if the settings file did not remember the setup, for example after a reset.
- Root cause: it depended only on `FpsSetupRequested` in the settings file, not on the permission itself.
- Fix: it also shows when this Windows sign-in carries the group (`FpsSetup.InGroup`). The line says that other FPS tools may use the permission too, because it may have been given for one of them.
- Tests: `Undo_is_offered_too_when_the_account_got_the_permission_elsewhere` (local only).
- Regression risk: low. After an undo and a restart of the app, but before signing out, the line offers the undo again; trying it fails, and the message says to sign out.

## 2026-12-25 — Set up FPS seemed to do nothing

- Problem: clicking **Set up FPS** on the bar opened Settings, but nothing about FPS was in sight. Declining the Windows question, or a failed change, was not reported either.
- Root cause: the setup was in the last group of the Readings page, below the visible part. `ChangeFpsGroup` returned without a word when `net.exe` did not succeed.
- Fix: the setup is a card at the top of the page (`FpsSetupCard`), and the view model holds how the last attempt ended (`FpsChange`), which the card and the undo line show. The message also covers an account that is already in the group but has not signed in again, which Windows reports as a failure.
- Tests: `FpsBannerTests` and `BarFpsSetupTests` (local only), with a stand-in for the Windows question. The real question was not tested automatically.
- Regression risk: low. When the card appears or goes while the page is scrolled down, the page scrolls along so that the list stays where it was.

## 2026-12-24 — Tiles on top of each other after a group came back on the bar

- Problem: switch a group off on the bar, rearrange the tiles in Freeform, and switch the group on again: in Freeform its tiles covered others, and stayed so after a restart.
- Root cause: a reading switched off with its group is kept with its place in Freeform (`BarOff`), as a part of the layout's area. It came back at that place without a look at what is there now, and with another size if the area had changed.
- Fix: `CustomLayoutViewModel.BackFromBarOff` forgets the place if another tile is there, or if it is now smaller than a tile can be. The reading then gets a free place, like one that was just added.
- Tests: `A_group_that_comes_back_never_lands_on_tiles_moved_in_Free_meanwhile` (local only), and the click robot, which found it, over every pair of layout choices.
- Regression risk: low. A layout already saved with tiles on top of each other stays as it is; drag them apart once.

## 2026-12-24 — A damaged alert position closed the app

- Problem: with an endless number (such as `1e999`) as the alert position in the settings file, the app closed the next time it saved its settings.
- Root cause: `AlertSettings.Clean` passed the position on unchecked. Reading turns such a number into infinity, which cannot be written back, and the error was not caught.
- Fix: `Clean` keeps the position only if both numbers are finite.
- Tests: `An_impossible_alert_spot_is_forgotten_and_a_real_one_is_kept`, and `No_number_in_a_damaged_file_stops_the_settings_from_being_saved`, which tries it with every number in a file with a Freeform layout (local only).
- Regression risk: low.

## 2026-12-24 — FPS stuck after the Windows clock was set

- Problem: after the Windows clock moved forward, FPS read 0 for as long as the jump was, so after an hour's jump until a restart. After it moved back, FPS stayed at its last value and the 1% low went blank.
- Root cause: `EtwPresentListener` asked for counter time stamps but opened the trace without `PROCESS_TRACE_MODE_RAW_TIMESTAMP`, so Windows turned them into its own clock's time. The listener turned them back with an offset measured once, at the start.
- Fix: the trace is opened with that flag. The stamps come as the counter that `Stopwatch` uses, and the offset is gone.
- Tests: `Receives_present_events_when_allowed` compares real frames with the Stopwatch clock without any conversion, and fails without the flag (local only). The Windows clock itself was not changed to test this.
- Regression risk: low to medium; it changes the time of every frame. Tested on Windows 11 only.

## 2026-12-24 — NVIDIA temperatures stayed blank after a driver restart

- Problem: GPU Core Temp and RAM Temp could stay blank until the overlay was restarted, once the NVIDIA driver had restarted or if it was not ready when the overlay started. Found in a code review.
- Root cause: `NvapiThermalSource` kept the first card handle for good, and one failed start switched it off for good. The other driver sources start again after a failure.
- Fix: it is a `NativeGpuSource` now, like the AMD and Intel sources. A failed answer closes the connection, opens it again and asks once more; if that fails too, it tries again every 10 polls. The old handle is forgotten before closing, because using it afterwards crashes the app.
- Tests: `NvapiThermalSourceTests`, with a stand-in driver and, on an NVIDIA PC, 20 reconnections to the real one (local only). A real driver restart was not tried.
- Regression risk: low to medium. Checked on an RTX 5090 only.

## 2026-12-24 — A colour picked on the bar or the text line changed the tile instead

- Problem: with Bar or Text line showing, picking a reading's colour changed nothing there, but changed the fill of its tile.
- Root cause: the bar and the text line drew every normal value in white, and each reading had one saved colour, which only the tiles used.
- Fix: a reading's saved style has an optional set of colours for each (`BoxStyle.Bar`, `BoxStyle.Text`). The options read and change those of the view that is showing (`BoxStyles.In`, `BoxStyles.Change`); limits are shared.
- Tests: `BarColourTests` (local only).
- Regression risk: medium. The settings file has two new optional entries for each reading; older versions of the app ignore it. A tile colour changed by mistake while the bar or text line was showing stays as it was saved.

## 2026-12-24 — Graph choices offered for designs without them

- Problem: Limit lines, Stats strip and Status timeline were offered for every tile, and did nothing on most designs.
- Root cause: `ReadingOptions` only checked whether the reading can have a graph, not whether the chosen design draws one with these extras.
- Fix: `BoxArt.ExtrasOf` says what a tile draws as it is now, and only that is offered. Tests: `Large_tile_extras_are_offered_where_they_can_be_seen`, `A_stretched_solid_and_graph_tile_offers_the_strip_when_it_draws_it`.
- Regression risk: low; the saved choices are untouched. A new design that draws these extras has to be added to `ExtrasOf`.

## 2026-12-24 — The bar's readings changed places when switched off and on

- Problem: on the Bar, a reading switched off and on again went to the end of its group, and a group with all its readings switched off went to the end of the bar.
- Root cause: the bar had no order of its own. It used the order of the tiles, where a new tile goes last.
- Fix: each layout saves an order for the bar with a place for every reading, shown or not (`BarOrder`). Layouts from before open with their groups where they were.
- Tests: `BarOrderTests` (places, saving, Undo, older and damaged files, groups off and on), `BarGroupListTests` (the list in Settings) and `BarTests` (dragging on the bar) (local only).
- Regression risk: medium. The settings file has two new optional entries for each layout; older versions of the app ignore them.

## 2026-12-24 — Pins was added at size L

- Problem: switching Pins on added it at size L, also after it had been made smaller, removed and added again. Every other reading starts at S.
- Root cause: the list of readings gave Pins a starting size of its own (the full width), and the test for new readings left Pins out.
- Fix: it starts at S like the others. Saved layouts and the WireView Pro 2 preset, where Pins is L, are unchanged.
- Tests: `NewBoxSizeTests` covers all 27 readings in all four arrangements, also removed and added again (local only).
- Regression risk: low.

## 2026-12-24 — Settings: switches without a name, and an overlay name lost while typing

- Problem: screen readers read five switches in Settings without a name (Fade text and bars too, Flowing graphs, Hide until something needs attention, As text instead of a tile, Hide it until I point at the overlay).
- Root cause: their label is made of several parts, and Windows takes a name only from plain text.
- Fix: each has its name set.
- Problem: an overlay name still being typed went back to the old one when another option changed at that moment.
- Root cause: every change of an option refilled the name box.
- Fix: the box is left alone while the cursor is in it.
- Tests: `UpdateNoticeTests` (local only).
- Regression risk: low.

## 2026-12-24 — Readings and Alerts: four problems

- Problem: the warning number of a watched reading could not be typed in its colours and limits while its Warning level was off, although alerts use that number.
- Root cause: the box followed only the level's switch.
- Fix: it can be typed when the level is on or the reading is watched.
- Problem: the list of readings to watch went out of date when the layout or its readings changed while it was open.
- Root cause: it was a separate window that was filled once.
- Fix: the list is on the Alerts page and follows the layout.
- Problem: a probe renamed while its options or the alert list were open kept its old name there.
- Root cause: the name was read once.
- Fix: it is read each time it is shown.
- Problem: pressing Enter on a switch in Settings closed Settings instead of flipping the switch. Found in review.
- Root cause: Windows check boxes leave Enter to the window's main button, which is Done.
- Fix: a switch takes Enter as it takes the space bar.
- Tests: `ReadingOptionsTests`, `AlertsPageTests`, `ReadingsAlertsReviewTests` (local only).
- Regression risk: medium for the Readings and Alerts pages, because two windows were replaced; saved settings are the same as before.

## 2026-12-24 — Settings and menu: seven problems

- Problem: **Cancel** in Settings looked as if it undid everything, but only undid changes to the layout.
- Root cause: most options are saved at once, and nothing said which were not.
- Fix: Cancel is gone. The bar at the bottom names the layout with unsaved changes and offers Undo and Save.
- Problem: opening Settings on any page but Help and About, such as Alerts, unlocked the overlay, showed it if it was hidden and put editing buttons on every tile.
- Root cause: editing started with the window instead of with the pages that need it.
- Fix: only Layout and Readings start editing. It then lasts until Settings closes.
- Problem: pressing the current hotkey in the Hotkeys window also hid or locked the overlay, and a new hotkey could act at once while still held down.
- Root cause: the old hotkeys stayed in force while new ones were pressed, and a new one was in force as soon as it was pressed.
- Fix: hotkeys pause while new keys are pressed, and new ones start when the keys are let go.
- Problem: while another program used one hotkey, the other one could not be changed either.
- Root cause: a change was refused if either hotkey could not be registered, even the one that was not being changed.
- Fix: only a hotkey that is being changed can be refused.
- Problem: a layout named "CPU & GPU" lost its "&" in the right-click menu.
- Root cause: Windows menus use a single "&" to underline a letter.
- Fix: it is written twice for the menu.
- Problem: a probe name still being typed was lost, without a question, when another layout was picked in the right-click menu. Found in review.
- Root cause: the name was only taken when its box lost the focus, which does not happen when another window comes forward.
- Fix: names being typed are taken before the layout is switched.
- Problem: resetting the position with Settings open could put the overlay behind Settings. Found in review.
- Root cause: Settings was only placed beside the overlay when it opened.
- Fix: it is placed again after a reset.
- Tests: `EditingRulesTests`, `ControlsPageTests`, `OverlayMenuTests`, `HelpWordingTests`, `ClickRobotFindingsTests` (local only).
- Regression risk: medium for editing, because which pages start and stop it changed; low for the others.

## 2026-12-24 — Presets: the window's size wore away, found in review

Both found by a code review before release.

- Problem: until FPS was set up, the Bar (the Gaming preset) opened smaller at every start, down to half size.
- Root cause: the window was saved at the width it has with the **Set up FPS** button, but opened at the wider one the readings need, so its scale dropped each time.
- Problem: on Temperatures, a window stretched out of its normal proportions lost its size when the WireView tiles left or came back, at each start with a WireView and each time Settings opened without one. An overlay on the bottom edge of the screen did not stay on it.
- Root cause: every change of the layout's size set the window's height anew from the scale.
- Fix: the window is saved with room for everything the layout has (`FullDesignSize`), and opens without the room for what is left out. When that changes, only that much room is added or taken, and a window on the right or bottom edge stays there. FPS is now checked before the window opens.
- Tests: `StartSizeTests` (local only), which start the app several times in a row.
- Regression risk: low to medium. It touches how every window opens, but where nothing is left out the size is the saved one, as before.

## 2026-12-24 — Any graphics card: four problems found in review

All found by a code review before release. No AMD or Intel Arc card was at hand, so the fixes are checked with made-up readings only.

- Problem: a driver that was not ready at start could crash the app ten seconds after every start, without the guard noticing.
- Root cause: the crash note was only left before the very first call, even when that call had failed.
- Fix: a note is left before every call until the driver has answered, and again after it had to be set up anew.
- Problem: an AMD card without a screen plugged into it could show no power, GPU RAM temperature or hot spot.
- Root cause: the driver's entries without a screen were skipped.
- Fix: an entry with a screen is preferred, and one without is used when there is no other.
- Problem: on an AMD processor's own graphics, GPU Power could show the whole processor's power.
- Root cause: without a figure for the whole card, the "chip" figure was used for every chip.
- Fix: that figure is used for graphics cards only.
- Problem: a virtual display, such as remote desktop programs add, could be chosen instead of the real chip, leaving every graphics reading empty.
- Root cause: only Windows' software renderer was left out.
- Fix: only adapters that draw and are not virtual displays count.
- Tests: `DriverGuardTests`, `GpuDriverSourceTests`, `GpuCardsTests` (local only).
- Regression risk: low. NVIDIA cards do not use the first three, and the RTX 5090 and UHD 770 are still found.

## 2026-12-24 — The wrong graphics chip could be named

- Problem: on a PC with both AMD and NVIDIA graphics (an AMD processor with its own graphics, or two cards) the overlay could show the name of the wrong one. After swapping a card it could also keep the old card's name.
- Root cause: the name came from the driver list in the registry, taking the first AMD or NVIDIA entry. That list does not say which chip is a card, and keeps entries of cards that are gone.
- Fix: the chips are listed through Windows itself (`GpuCards`), which knows what is present and what is built into the processor. A card comes first, then the one with the most memory. The registry is only asked when Windows lists nothing.
- Tests: `GpuCardsTests` (local only).
- Regression risk: low. On a PC with one card the name is the same. NVIDIA readings still come from the driver's first card, as before.

## 2026-12-24 — Readings without a WireView: five problems found in review

All found by a code review before release. Tests are in `ConnectorFallbackTests` (local only).

- Problem: on the Bar, Total Power from a GPU tool had no tool name, so it looked like a WireView reading.
- Root cause: the name was put on the bar part, but large readings neither drew it nor left room for it.
- Fix: `BarLayout` makes room for it and `BarArt` draws it.
- Problem: a brief USB drop erased the highest and lowest of the three totals, even with no tool to fall back to.
- Root cause: they were reset on every link change, not when another source supplied a value.
- Fix: the last source to supply a value is remembered, and they reset only when it changes.
- Problem: plugging or unplugging with the Bar off saved settings and could overwrite a layout name being typed.
- Root cause: the bar was re-measured in every layout.
- Fix: it is re-measured only when the Bar is showing.
- Problem: the Readings page said "not detected" for an unsupported device or a blocked USB lock.
- Fix: the badge follows the status text.
- Problem: the help topic and README still said "Disconnected".
- Fix: both rewritten.
- Regression risk: low. With the WireView connected, readings are unchanged.

## 2026-12-23 — Flowing graphs: peaks ran off the top, and lines passed the Y axis

Both found while trying Flowing graphs, before it was released.

- Problem: peaks still on screen ran off the top of a graph that fits its scale to the data.
- Root cause: the scale was fitted to what a normal graph shows (about 15 seconds), and a flowing graph shows 60.
- Fix: `ReadingTrend.UpdateScale` covers the whole minute for flowing graphs, and refits at once when the switch changes. Frame Time spikes beyond five times the usual value still run off the top, as before.
- Problem: a line showed a little past the Y axis.
- Root cause: the plot was cut 4 units past the axis, and a flowing line runs on to readings it has not reached yet.
- Fix: a flowing line is cut exactly at the axis (`BoxArt.PlotClip`).
- Regression risk: low; graphs with the switch off are unchanged.

## 2026-12-23 — An empty Free layout could not be resized

- Problem: with **Free** chosen and no tiles, dragging the overlay's edge did nothing while Settings was open for editing.
- Root cause: `CustomLayoutViewModel.PlaceNewBoxes` lays everything out afresh when no tile has a place. With no tiles that is always true, so every change put the area back to 520 x 102. The size was also lost on saving, on adding the first tile and on removing the last.
- Fix: the area is laid out afresh only when there is none. A Free layout loaded from a file without places still starts as a grid.
- Tests: `ReviewFindingsTests`.
- Regression risk: low. Layouts with tiles behave as before, and the saved file is unchanged.

## 2026-12-23 — Eight problems found by a code and security review

Tests for all eight: `ReviewFindingsTests`.

**Saved layouts could be lost**
- Problem: a damaged settings file, or one another program held open at start, made the app start with the defaults. The next save then replaced the file.
- Root cause: `SettingsStore.Load` treated every read error as "no file", with no retry and no copy.
- Fix: reading is retried for about 0.3 s, like saving. If the file still cannot be used, `Save` copies it to `settings.unread-<date>.json` first, and saves nothing if that copy fails.

**FPS setup could run another program as administrator (CWE-427)**
- Problem: a `net.exe` in the current folder was started instead of the one in Windows. Shown without administrator rights; the permission prompt itself was not tested.
- Root cause: `FpsSetup.RunElevated` gave only the name, and Windows looks in the current folder first.
- Fix: the full path in the Windows system folder.

**Decimal commas were ignored**
- Root cause: `BoxStyleEditor.SetLimit` read numbers with a point only, and put the old number back without a word.
- Fix: a single comma counts as the decimal point, except before exactly three digits.

**Locking during editing let clicks through**
- Root cause: `ApplyClickThrough` looked only at the lock, not at whether Settings was editing.
- Fix: clicks pass through only when locked and not editing.

**Bell or eye on the wrong monitor**
- Root cause: `ShowInCorner` passed WPF units to `Screen.FromRectangle`, which expects pixels. They differ when display scaling is on.
- Fix: `PlacementMath.CornerSpot` uses the monitor areas in WPF units. Tested by calculation, not on two real monitors.

**Two second freeze when FPS readings go off**
- Root cause: `FpsMonitor` held its lock while waiting for the listener's thread, which could be waiting for the same lock.
- Fix: the listener is stopped after the lock is released. A second lock keeps starts and stops in order.

**FPS readings slow at high frame rates**
- Root cause: `FrameStatsCalculator` moved a minute of frames along in a list for every new frame, about 18 % of a processor core at 1,000 FPS.
- Fix: a queue.

**Settings saved at every step of a drag**
- Root cause: `Custom.Changed` saved at once. A step took 377 ms while another program had the file open.
- Fix: saved half a second after the last change, as colours and limits already are. Closing Settings and quitting still save at once.

- Regression risk: low to medium. A crash within half a second of a layout change loses that change. The saved file's format is unchanged.

## 2026-12-23 — Seven bugs found by clicking through the app at random

A test program clicked through the real windows in random order and through every pair of layout choices. Tests for all seven: `ClickRobotFindingsTests`; quitting for real is in `QuitTests` (`WV2_QUIT=asking`).

**Crash when a large Free layout is dragged very short**
- Problem: with the overlay scaled up by about a quarter or more, dragging its bottom edge to the smallest height closed the app.
- Root cause: `MainWindow.GiveRoom` took the header's height from the window's height. A big overlay's header is taller than the smallest window, so the result was negative.
- Fix: the room left is never less than zero. The edge then stops at the tiles, as it does at other sizes.

**Crash when quitting during the save question**
- Problem: **Quit**, or the overlay's X, crashed the app while Settings asked about unsaved changes.
- Root cause: the question holds up only Settings. `Quit` closed Settings again while it was already closing.
- Fix: Settings knows when it is asking (`Asking`), and `Quit` runs once the question is answered.

**Delete could remove another layout**
- Problem: choosing layout B in the menu while Settings asked whether to delete A made **OK** delete B.
- Root cause: `DeleteActive` deletes whichever layout is active when the answer comes.
- Fix: the layout cannot be changed from the menu while a question is open.

**Settings edited a layout that was not on show**
- Problem: after choosing Basic, Power or All in the menu, Settings stayed open and changed the hidden custom layout.
- Root cause: the menu set the layout without telling Settings.
- Fix: Settings closes first and asks about unsaved changes. It stays open when only Help or About was read.

**Alerts appear as text showed the wrong state**
- Root cause: until the user sets it, the switch follows the layout on show, but was not updated when that changed.
- Fix: it is updated on every layout change.

**Unsaved changes when nothing was changed**
- Problem: a few saved Free layouts (5 of 1,200 tried) counted as changed as soon as they were chosen.
- Root cause: tile places are saved as fractions and shown in design units. Converting there and back can change the last digit, and the comparison was exact.
- Fix: places are compared to within a billionth of the area.

**Very wide Free layouts lost width**
- Root cause: `CleanCanvas` cut the width to 10,000, but all 25 readings at Large in a row take 13,000.
- Fix: the limit is 100,000, which only a damaged file exceeds.

- Regression risk: low to medium; the menu now closes Settings for a built-in layout. The saved file is unchanged.

## 2026-12-23 — Crash when a layout changes to Row

- Problem: in v1.8.0, changing a layout of eight medium tiles from **Column** to **Row** closed the app ("Width and Height must be non-negative"). It needs **Pins** in the design that shows the volts of each pin.
- Root cause: the tiles are drawn once at the old window width before the overlay grows to fit the Row. At that width there was no room for six pins, so `BoxArt.PinsVolts` worked out a negative width.
- Fix: `PinsVolts` draws no pins when there is no room for them; they appear as soon as the overlay has grown. Tests: `NarrowTileTests`, which also draws every design of every reading at widths from 0.5 to 130. No other design failed.
- Regression risk: low; only a tile too narrow to show anything is affected.

## 2026-12-23 — Switches that ignored screen readers

- Problem: flipping a switch with a screen reader or voice control moved the switch but did not change the setting. Nine switches were affected: **Show overlay name**, **Fade tile content too**, **Compact tiles**, **Snap to grid**, **Hide until something needs attention**, **Alerts appear as text**, the two in **Choose readings…**, and **Alert me at this number**.
- Root cause: these switches save the setting on `Click`. WPF's check box changes only its tick when UI Automation flips it, and raises no `Click`.
- Fix: a new `SwitchBox` acts on UI Automation as it does on a click. Switches that listen to `Checked` and `Unchecked` already worked and are unchanged. Tests: `SwitchAccessibilityTests`.
- Regression risk: low; the mouse and keyboard work as before.

## 2026-12-23 — Name missing from a small Basic overlay

- Problem: in Basic, the name at the top was cut short or gone when the overlay was small, and only showed on a wide one.
- Root cause: the header gave the totals text (Total I, Total P, Avg V) its room first, and the name got what was left.
- Fix: the totals text is removed from Basic's header, so the name has the room. At the overlay's smallest sizes, where the text no longer shrinks, the word **Connected** is left out and its dot stays. This also replaces the earlier fix that shrank the totals beside the buttons. Test: `Basic_shows_the_whole_name_at_every_size`.
- Regression risk: low; Power, All and Custom never showed that text.

## 2026-12-23 — GPU RAM limits a smaller card could never reach

- Problem: **GPU RAM Used** turned yellow at 28 GB and red at 30 GB on every graphics card, so on an 8 GB or 16 GB card it never warned.
- Root cause: the two numbers were fixed for a 32 GB card.
- Fix: they are now 87.5% and 93.75% of the card's memory, read from the driver. The size is saved with the settings, so a number the user typed can be told apart from one that belongs to the card.
- Regression risk: low; a 32 GB card keeps 28 and 30. Tests: `CardLimitTests`.

## 2026-12-23 — Crash when quitting with Settings open

- Problem: **Quit** in the right-click menu, or signing out of Windows, crashed the app while Settings was open ("Cannot set Visibility or call Show ... after a Window has closed").
- Root cause: the app closed the overlay's windows first. Settings closed after them, and closing it shows the overlay or its corner button again.
- Fix: `Quit` closes Settings first, which also asks about unsaved changes, and `ApplyVisibility` does nothing once the overlay's window has closed. Tests: `QuitTests`.
- Regression risk: low; quitting with Settings closed works as before.

## 2026-12-23 — High processor use with graphs

- Problem: a layout with 18 graphs used about 85% of one processor core all the time.
- Root cause: every graph tile was drawn in full on each step of the movement, about 50 times a second, and every tile again on each FPS reading. Most of the cost is Windows painting the see-through window again, so it grows with how often and how much of it changes.
- Fix: `BoxArt` draws the lines on a layer of their own and the rest only when a reading changes. A timer moves the lines, about 15 times a second, or as **Graph motion** says. FPS readings redraw only the FPS tiles, and the small tiles' fill animation is held to 30 steps a second. Keeping the still part of a tile as a cached picture was tried and did not help.
- Regression risk: medium; it changes how every graph is drawn. Covered by `Only_the_lines_are_drawn_again_on_a_glide` and by looking at pictures of the designs.

## 2026-12-23 — One long frame flattened the Frame Time graph

- Problem: a pause of 2,497 ms stretched the graph's scale, so normal frame times looked like a flat line at the bottom.
- Root cause: the scale always made room for the highest value.
- Fix: the top stays within five times the usual frame time, or 50 ms if that is more. Frames that stay slow still fit.
- Regression risk: low; only Frame Time uses it.

## 2026-12-23 — Padlock cut off in Basic under a heavy load

- Problem: in Basic at its default size, totals such as "Total P: 342.742 W" pushed the padlock partly off the overlay's edge.
- Root cause: the header gave the totals their full width before the buttons, so the buttons ran past the edge. The earlier narrow-layout fix only compared the buttons with the whole header.
- Fix: the header in `MainWindow.xaml` places the buttons first, and the totals shrink into the room that is left. Test: `Every_header_button_fits_beside_the_totals_of_a_heavy_load`.
- Regression risk: low; when everything fits, sizes are the same as before.

## 2026-12-23 — Box names differed between the menus and the overlay

- Problem: the same box had two names, such as "GPU Core clock" in Settings and "GPU Clock" on the overlay. A renamed External sensor still showed its old name in **Choose readings…** and **Colours and limits**.
- Root cause: `ComponentCatalog` and the tiles in `OverlayViewModel` each had their own names, and `BoxStyleEditor` read only the catalogue.
- Fix: the catalogue uses the on-screen names, and `BoxStyleEditor` takes the name from the box itself. Test: `Menus_call_every_box_by_the_name_it_shows`.
- Regression risk: low; names only, saved settings use ids.

## 2026-12-23 — Pin numbers too big for their boxes, uneven text sizes

- Problem: in a Medium pins box the currents touched or ran past the edges of the pins. Titles and values also differed in size from box to box.
- Root cause: Small boxes and the pins used a fixed text size that ignored the box's own size, and each painted design had its own numbers (titles 13 to 18, values 24 to 32).
- Fix: `BoxText` holds one set of sizes, used by `BoxTemplates.xaml` and `BoxArt`. Pins also limit the size by their width, and text that is still too wide shrinks to fit. Tests: `BoxTextTests`.
- Regression risk: medium; every box's text changed a little. Set `WV2_SNAPSHOT_DIR` and run `Snapshot_of_every_design` to see them all.

## 2026-12-22 — A typed limit could be lost

- Problem: a number typed in **Colours and limits** was not kept if you clicked into another window or closed it with the title bar's X before pressing Enter.
- Root cause: the number was saved on `LostFocus`, which WPF does not raise when another window takes the keyboard or the window closes.
- Fix: `BoxStyleWindow` saves on `LostKeyboardFocus` and on closing; the new numbers in `AlertWindow` do the same. Test: `Closing_the_choose_window_keeps_a_number_still_being_typed` (covers `AlertWindow`).
- Regression risk: low; an unusable number is still put back, and an untouched one is not rewritten.

## 2026-12-22 — Header buttons cut off in narrow layouts

- Problem: in a Column of Small boxes the gear, bell, eye and padlock were partly or fully off the overlay's edge.
- Root cause: the header's status and buttons have a fixed width, wider than such a layout.
- Fix: a `Viewbox` in `MainWindow.xaml` shrinks them to the header's width, and the status words are hidden below 240 design units. Test: `Every_header_button_fits_in_a_narrow_column`.
- Regression risk: low; headers with room are drawn at the same size as before.

## 2026-12-22 — New boxes were wider than Small

- Problem: a newly added box such as GPU Memory was wider than the S boxes beside it, although its button said S.
- Root cause: 18 of the 23 boxes had a starting width of 4 columns (a third), left over from before the S/M/L button, whose S is 3 columns. The button labels anything under 6 as S, which hid it.
- Fix: every box except the full-width pins starts at `ComponentCatalog.Small`, which the size button uses too. Tests: `NewBoxSizeTests` (every box, every shape).
- Regression risk: low; saved layouts keep the widths they have.

## 2026-12-22 — VRAM used graph and meter stopped at 16 GB

- Problem: on an 8 GB card the graph never passed halfway; on a 32 GB card the meter showed full from 16 GB and the graph stretched only after usage went that high.
- Root cause: the reading's scale was a fixed 0–16 GB, although the card's total memory is already read.
- Fix: `OverlayViewModel.ApplyGpu` moves the top of the scale to the card's total (`ReadingTrend.SetTop`). Tests: `VramScaleTests`.
- Regression risk: low; without a reported total the scale is left as it was.

## 2026-12-22 — Free layout had no background and could not be resized

- Problem: a Free layout showed no panel even at 100% opacity, and its window could not be resized.
- Root cause: `MainWindow.UpdateBackdrop` removed the panel for Free layouts outside the editor by design, which also left the resize strips at the window edges invisible.
- Fix: Free layouts keep the panel. Test: `A_free_overlay_keeps_the_panel_behind_it_at_the_chosen_opacity`.
- Regression risk: low; while unlocked the gaps no longer pass clicks through.

## 2026-12-22 — Reset replaced the layout with the starter boxes

- Problem: pressing Reset while editing showed data boxes the user had not chosen.
- Root cause: `CustomLayoutViewModel.Reset` loaded `ComponentCatalog.Default` instead of the last saved layout.
- Fix: Reset discards the unsaved changes. Test: `Reset_undoes_the_unsaved_changes`.
- Regression risk: low; no button loads the starter boxes any more.

## 2026-12-22 — A narrow Column layout reopened much too short

- Problem: after restarting the app, a Column layout narrower than the normal 520 width opened with a fraction of its height.
- Root cause: the start-up check for a too-tall saved height assumed every layout is 520 design units wide, so a narrow layout's correct height looked far too tall and was replaced.
- Fix: the check compares against the layout's own design width and height (`MainWindow.SensibleHeight`).
- Regression risk: low; layouts that are 520 wide are judged exactly as before.

## 2026-12-22 — Layout editor opened off-screen next to a wide Row

- Problem: after switching a layout to Row, the overlay spanned the screen and edit mode could not be left, because the editor window was not visible.
- Root cause: the editor was always placed 12 px to the right of the overlay, which is outside the monitor when the overlay is as wide as the screen.
- Fix: `PlacementMath.EditorSpot` picks a spot on the overlay's monitor (right, left, below, above, then the corner); choosing Edit layout again repositions an open editor.
- Regression risk: low; the usual case (room on the right) places the editor exactly where it was.

## 2026-12-22 — graph lines ended in steps at the left edge
- **Problem:** the right end of a graph glides, but at the left edge (the vertical axis) the line still disappeared in once-a-second steps, so the whole graph looked like it was stepping as it scrolled.
- **Root cause:** a reading kept exactly the last 60 seconds of samples, and the graph's left edge sits slightly earlier than that (the right edge trails the clock). The line therefore began at the oldest real sample, and that start jumped forward each time a sample dropped out.
- **Fix:** history keeps 3 seconds more than the window, and a graph cuts its line exactly on the left edge with a point worked out between the two real readings either side of it (none across a gap), so the start slides smoothly. Tests in `GraphTimeTests`: the line starts on the edge, the start moves a little each time rather than jumping, history keeps the extra seconds, a gap is not bridged and a short history is left alone.
- **Regression risk:** the scale fit and the stats strip now look at about 63 seconds instead of 60.

## 2026-12-22 — saved layouts forgot the Large designs past the third
- **Problem:** a layout set up with Large boxes in their later designs (for example the dial with highest and lowest, or graph with VU meter), then saved, came back with every box on its third design or earlier when the layout was loaded again.
- **Root cause:** `LayoutItem.Chosen` clamped the saved design position to 2, a limit from when a box had at most three designs. Large boxes now have up to eleven, and loading a file (or a saved layout) ran every position through that clamp. The next save then wrote the clamped number back, so the choice was lost for good.
- **Fix:** the clamp is now 99, which only guards against a damaged file; a position past the end of a box's list already falls back to its last design. Tests: `A_design_position_past_the_third_survives_sanitizing_and_a_save_and_load` (three positions, through `Sanitize`, a settings save and load, and the layout view-model) and `A_nonsense_design_position_is_brought_back_to_a_sane_one`.
- **Regression risk:** layouts that were already saved and loaded with the old clamp hold the clamped designs; those boxes need their design picked again once.

## 2026-12-22 — value text unreadable on a light fill bar that was nearly empty
- **Problem:** the value of a fill-bar box such as 0.1% low (light yellow) showed as dark text on the dark box, which was hard to read, when the reading was low and the fill a thin strip at the bottom.
- **Root cause:** the text colour was chosen from the fill colour alone (dark text on a light fill), assuming the fill sits behind the text. The fill rises from the bottom, so a low reading leaves the text over the dark box.
- **Fix:** a new `ValueBrush` is the dark colour only once the fill has risen to the value text (45 % of the box), and white otherwise. The pin bars design applies the same rule to each of its three lines. Test: `The_value_text_turns_dark_only_when_the_fill_reaches_it`.
- **Regression risk:** while the fill is rising through the text, part of the value can sit on the fill in white; a very light fill colour there has weaker contrast for a moment.

## 2026-12-22 — FPS blanked to a dash every few seconds and its graph broke into pieces
- **Problem:** during a game the FPS boxes showed "—" for a moment every few seconds, and their graph lines were broken into short dashes.
- **Root cause:** Windows hands frame events to the app once a second, and each batch holds frames one to three seconds old (measured: 1.75 s on average, 2.9 s at most). The monitor decided "this program stopped drawing" from the age of the newest frame, with a 2 second limit, so late batches looked like a stopped game.
- **Fix:** a program counts as still drawing when events from it have arrived in the last 2 seconds (our clock), however old the frames in them are. The numbers themselves are still measured from the frames' own times. Tests: `Events_delivered_in_bursts_three_seconds_late_never_blank_the_reading`, `A_program_that_stops_delivering_events_goes_blank_after_a_few_seconds`.
- **Regression risk:** FPS shows the game as it was one to three seconds ago, because that is how old the newest frames are when Windows delivers them. This delay is in Windows' event delivery and cannot be removed without another frame source.

## 2026-12-22 — FPS read lower than the real frame rate, and Frame time looked inconsistent
- **Problem:** in a game running at about 60 FPS the FPS box showed 53 while Frame time (slowest frame of the last second) showed 17.4 ms; the slowest frame cannot be shorter than the average (1000 / 53 = 18.9 ms).
- **Root cause:** Windows hands frame events to the app in batches, a little after each frame. The last second was measured up to the clock, so the newest, not yet delivered frames were missing and the count came out low.
- **Fix:** `FrameStatsCalculator` now measures the last second up to the newest frame it has, and FPS is 1000 divided by the average frame time of that second, so the two always agree. Tests: `Frames_still_on_their_way_do_not_pull_the_frame_rate_down`, `The_slowest_frame_is_never_shorter_than_the_average_and_fps_matches_the_average`.
- **Regression risk:** FPS can stay at its last value for up to 2 seconds after a game stops presenting, before the box shows a dash.

## 2026-12-22 — edit-mode buttons covered box text
- **Problem:** in the layout editor the S / M / L and opacity buttons overlapped the title and value of boxes (Total Current, Total Power, Avg Voltage, Hot Spot, and the half-width and graph designs).
- **Root cause:** each box had five buttons drawn over it permanently, along its top and bottom, while its text and drawings used the whole box. A default custom row is 78 px tall at scale 1 and the text needs about 43 px, so the buttons (about 51 px of strips) collided with it.
- **Fix:** first tried keeping button strips and shrinking text and drawings between them; that left the text about two thirds of its normal size, so it was replaced. The buttons now sit in a layer that is hidden until the mouse is over the box (`EditLayer` / `EditButtons` in `MainWindow.xaml`). Text, designs and row heights are the same as outside edit mode. Test: `Edit_buttons_stay_hidden_until_the_mouse_is_over_a_box`.
- **Regression risk:** buttons are not visible until hovered, so the dashed outline is the only hint that a box is editable; while hovered the buttons can cover part of that one box.

## 2026-12-21 — a settings save could fail while another program held the file
- **Problem:** `SettingsStore.Save` sometimes threw `UnauthorizedAccessException` from `File.Move` (seen once in about 30 test runs). In the app `SaveNow` swallows that error, so the change was lost without a message.
- **Root cause:** Windows refuses to replace a file that is open, even by a reader that allows delete sharing. Something outside the app opens `settings.json` for a few milliseconds after it is written. On the machine tested Norton was active and no user process showed as the holder, so its file-system filter is the likely one (not proven). Measured: 170 of 20,000 replaces failed in `%TEMP%`, 125 of 5,000 in a second run, all cleared within 18 ms; 0 of 5,000 under `%APPDATA%` (a redirected copy, seen from the development tool).
- **Fix:** `Save` retries the replace after 5, 10, 20, 40, 80 and 160 ms, then lets the error through. Tests: `Save_retries_while_another_program_holds_the_file`, `Save_gives_up_on_a_file_that_stays_held_and_keeps_the_old_settings`.
- **Regression risk:** a save that can never succeed (read-only file) now blocks the UI thread for about 0.3 s before failing as before. A holder that stays longer than that still loses the save.

## 2026-12-21 — saved layouts changed by accident
- **Problem:** trying something in the layout editor overwrote the saved layout; Done gave no warning.
- **Root cause:** every editor change was written to `settings.json` immediately.
- **Fix:** the editor keeps the last saved library until Save; the app writes that copy. Tests: `LayoutEditSaveTests`.
- **Regression risk:** tray layout switching while the editor is open now goes through the editor. The tray menu clicks themselves are not covered by tests.

## 2026-12-21 — code review before release of the clock boxes and graphs

### A driver library placed beside the exe would be loaded
- **Problem:** a fake `nvapi64.dll` (shipped since v1.3.0) or `nvml.dll` (new, unreleased) in the app's folder would be loaded and run.
- **Root cause:** `DllImport` searches the application folder first.
- **Fix:** `DefaultDllImportSearchPaths(System32)` on every driver import. Test: `Driver_libraries_load_only_from_System32`.
- **Regression risk:** a very old NVIDIA driver that keeps `nvml.dll` outside System32 would show no clocks. Live clock and temperature reads verified.

### Unreleased box designs: stale graphs, missing grid, leftover highest
- **Problem:** WireView graphs froze while disconnected; graphs had no grid at the default window size; Hot Spot highest and lowest carried over to a newly chosen tool.
- **Root cause:** a disconnect is published only once; the grid needed a box taller than the default; switching tool did not reset the history.
- **Fix:** gaps are recorded while there is no frame; the grid height limit was lowered; switching tool resets the extremes. Tests: `BoxReviewFixTests`.
- **Regression risk:** low; only the painted designs use this history.

## 2026-12-20 — second hands-on test

### Corner resize handles did nothing; resized size seemed "not remembered"
- **Problem:** dragging a corner did not resize the overlay. Separately, an overlay resized in one launch came back at 520x150 in the next.
- **Root cause (corners):** the window is transparent (`AllowsTransparency`) and the resize handles were filled with fully transparent brushes. Windows passes clicks straight through pixels with alpha 0, and the panel's rounded corners are alpha 0, so a click at the very corner never reached the handle. Edges were unaffected.
- **Root cause (size "not remembered"):** not a code defect — saving and loading were verified (edge drag, kill, relaunch keeps the size in the user's real `%APPDATA%`). The earlier resize had been saved by an instance started from the development tool, whose `%APPDATA%` is a private copy; the user's double-click launch reads the real one.
- **Fix:** handles use a 1/255-opaque fill (`#01000000`) so every pixel is hit-testable.
- **Regression risk:** none for layout; handles remain invisible. Verified by a real mouse drag at the corner in the user's session.

## 2026-12-20 — reported by the user during first hands-on test

### Dragging to the top-left corner made the overlay full screen; it could also be dragged off-screen
- **Problem:** dragging the overlay to the top of the screen made Windows maximize it (huge tiles covering the desktop); it could also be dragged partly or fully off-screen.
- **Root cause:** moving used WPF `DragMove()` and resizing used `WindowChrome` — both native window operations, so Windows' Aero Snap applied (drag-to-top = maximize). Nothing constrained the window to a monitor. (This also covers the review's weak visibility check, finding #9.)
- **Fix:** no native move/resize any more (`ResizeMode=NoResize`, no `WindowChrome`). The overlay handles its own drag and its own edge/corner resize handles, and constrains every change to a monitor's working area (`PlacementMath`, 14 unit tests). A maximize request is reverted to Normal. The same clamp runs at start-up, after any move/resize and when monitor settings change.
- **Regression risk:** custom hit-testing — resize handles are 7 DIP edges / 12 DIP corners; right-click on the handles does not open the menu (use the panel or tray). Verified: absurd saved size/position is pulled back on start; forced maximize is reverted. Real mouse drag to the screen edges must be confirmed by hand.

## 2026-12-20 — found in final review of the overlay MVP

### Start-up crash if the shared USB lock cannot be opened
- **Problem:** the app could die at launch (leaving a ghost tray icon) if the named lock `Global\Access_USB_Sensors` could not be opened.
- **Root cause:** the lock was created in the transport's constructor with no error handling (e.g. WV2 running elevated with a restrictive ACL).
- **Fix:** the lock is opened lazily inside `Transact`; failure returns `TransportResult.Failed` (the device is not touched). Unhandled exceptions now dispose the tray icon. Test: `Transport_survives_a_shared_lock_that_cannot_be_opened`.
- **Regression risk:** low. If the lock can never be opened the overlay shows "Disconnected" instead of reading.

### Shared lock held too long
- **Problem:** a stalled device could keep WV2's shared lock for ~1.5 s per cycle, blocking WV2's own polling.
- **Root cause:** 1000 ms reply cap plus 500 ms per-read timeouts while holding the lock (the real reply takes ~10 ms).
- **Fix:** reply cap 300 ms, port timeouts 150 ms. Verified on hardware: 116 of ~120 readings in 60 s with WV2 running in the tray, no disconnects.
- **Regression risk:** a device slower than 300 ms to answer would show as disconnected; none observed.
