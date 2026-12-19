# Bug fixes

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
