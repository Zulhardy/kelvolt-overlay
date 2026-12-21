# Menu and Edit layout panel restyle

Date: 2026-12-21. Status: awaiting approval.

## Intent

Make the right-click menu and the Edit layout panel look more professional and match
the dark overlay. Also keep the menu open while settings are being tried out.

## Goals

- A dark style for the right-click menu (tray icon and overlay) and the Edit layout panel.
- A shorter, grouped menu.
- Menu stays open after choosing a setting.

## Non-goals

- No new features, settings or third-party packages.
- No change to saving: **Save**, **Cancel**, **Done** and the unsaved-changes prompts work as today.
- About and Hotkeys windows and the message boxes are not restyled.
- The overlay itself is not restyled.

## Approaches

| Approach | Trade-off |
|---|---|
| **A. Restyle what's there (chosen)** | No new dependency, least risk. Colours live in two places (menu renderer, panel style sheet). |
| B. Replace the tray menu with a WPF menu | One shared style, but more rework and fiddly dismissal from the tray. |
| C. Third-party UI library | Fast polish, but a bigger download and the library's look. |

## Colours

| Use | Value |
|---|---|
| Background | `#161F29` |
| Group card / hovered menu row | `#1D2835` / `#22303F` |
| Text / secondary text | `#DFE7EF` / `#8FA3B8` |
| Borders and separators | `#2E3B4A` |
| Input background | `#0F141A` |
| Accent | `#17A9E1` |
| Unsaved marker | `#F2C200` |

## Right-click menu

Keep the Windows `ContextMenuStrip` and give it a custom renderer, applied to all submenus.

```text
● WV2 Overlay                Connected
---------------------------------------
Layout
    Basic
    Power
    All
  ● Custom             My favorite  >     saved layouts
    Edit layout…
---------------------------------------
    Hide overlay          Ctrl+Alt+O
  ✓ Lock position         Ctrl+Alt+L
---------------------------------------
    Appearance                      >
    Hot Spot source         GPU-Z   >
    Settings                        >
---------------------------------------
    About
    Quit
```

- **Appearance:** Panel opacity, Box opacity (each a submenu showing its current value),
  Also fade text and bars, Decimals (submenu), Show GPU name.
- **Settings:** Hotkeys…, Reset position and size.
- The top line and the "Layout" heading cannot be clicked. The top line shows the app's
  connection status text, with a green dot only when the status is OK. It updates each time
  the menu opens.
- "Hide overlay" still reads "Show overlay" when hidden. Hotkey text follows the user's settings.

### Staying open

| Stays open | Closes |
|---|---|
| Layouts and saved layouts, Hide/Show, Lock position | Edit layout… |
| Opacity, fade, decimals, GPU name | Hotkeys… |
| Hot Spot source, Reset position and size | About, Quit |

- Clicking elsewhere or pressing Esc closes the menu.
- Ticks and current values update immediately, without the menu or submenu closing or jumping.
- If picking a saved layout raises the "save your changes?" prompt, the menu closes first.

## Edit layout panel

Same window, width and behaviour, restyled with one shared WPF style file covering buttons,
drop-downs, text boxes, switches, group headers and the scrollbar.

- Heading "Edit layout" (was "Components"). Hint: "Drag tiles to reorder. S / M / L set the width."
- Saved layout card: drop-down, name box, New, Duplicate, Delete, Reset, Save, unsaved marker.
- **Save** is the highlighted button, only when there are unsaved changes.
- Footer: **Cancel** and **Done**.
- Tick boxes look like switches. The two renamable sensors keep their name boxes.
- Each group is a collapsible card with an "n of m" count. When the window opens, a group with
  at least one item on is expanded and the others are collapsed. This is not saved. After that,
  only clicking a header opens or closes a group, including when switching saved layouts.
- GPU Hot Spot joins the GPU temps and clocks group, with its source drop-down beside its switch.
  This changes how the panel groups it, not the saved settings.
- Component labels keep their current wording (the mockup shortened some).
- Group names: "Power connector", "Board temps", "GPU temps and clocks", "Info lines".
  The WVP2 and NVIDIA driver notes move to tooltips on the headers.

## Testing

- Existing tests pass. The group-title assertions in `CustomLayoutSettingsTests` change with the names.
- New tests: which menu items keep the menu open, ticks refresh after a click,
  group counts and initial expand state.
- Manual check: the menu from both the tray icon and the overlay, submenus, and Windows
  display scaling above 100%.
- Update `docs/changelog/changelog.md` and the layout editor screenshot in the README.

## Left to the builder

Spacing, corner rounding, hover details and how the code is split.
