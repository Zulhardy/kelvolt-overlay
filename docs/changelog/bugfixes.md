# Bug fixes

## 2026-12-22 — edit-mode buttons covered box text
- **Problem:** in the layout editor the S / M / L and opacity buttons overlapped the title and value of boxes (Total Current, Total Power, Avg Voltage, Hot Spot, and the half-width and graph designs).
- **Root cause:** edit mode pushed the title down a fixed 24 px and the value up 27 px, but text size scales with the window (14 and 18 points times the scale) and a default custom row is only 78 px at scale 1. Title and value need about 43 px and the strips take 51 px, so they collided even at default size, and more so when the window was enlarged. The painted designs offset only the top (30 canvas units), so the opacity button covered their values.
- **Fix:** new `EditChrome` (strip sizes, `FitFactor`). Custom rows are 60 design px taller while editing (`DesignHeightFor(..., editing)`); box title and value use `MainWindow.TextScale`, which shrinks only while editing; `BoxArt` draws its designs scaled and shifted between the strips. Tests: `EditChromeTests`, `Editing_makes_custom_rows_taller_and_leaves_the_rest_alone`, `Edit_mode_text_stays_clear_of_the_button_strips`, `Every_box_design_keeps_edit_buttons_clear`.
- **Regression risk:** the overlay window grows while the editor is open (it can push the bottom edge off a small monitor; `EnforceOnScreen` pulls it back). Painted designs are about half size while editing, so graphs look small until the editor closes. Windows narrower than about 300 px cannot fit text between the fixed-size strips.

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
