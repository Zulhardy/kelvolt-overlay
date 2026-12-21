# Menu and Edit Layout Restyle Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dark, grouped right-click menu that stays open while settings are tried, and a matching Edit layout panel.

**Architecture:** Menu construction moves out of `OverlayController` into `OverlayMenu`, which reads a `MenuState` and calls `MenuActions`, so it can be tested without a tray icon. The panel gets a window-level resource dictionary and collapsible group cards. No behaviour of saving changes.

**Tech Stack:** C# / .NET 10, WPF (panel), WinForms `ContextMenuStrip` (menu), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-21-menu-restyle-design.md`

## Global Constraints

- No new features, settings or third-party packages.
- **Save**, **Cancel**, **Done** and the unsaved-changes prompts work as today.
- About, Hotkeys, message boxes and the overlay itself are not restyled.
- Colours: background `#161F29`, card `#1D2835`, hovered row `#22303F`, text `#DFE7EF`, secondary `#8FA3B8`, border `#2E3B4A`, input `#0F141A`, accent `#17A9E1`, unsaved `#F2C200`, status OK dot `#2FCC71` (not OK: `#8FA3B8`).
- Component labels keep their current wording.
- Work on branch `feat/menu-restyle`. Never push to `main`, never merge the PR.
- Commit messages carry **no** AI co-author or attribution lines (`docs/agent-rules/repository-rules.md`).
- Test command: `dotnet test Wv2Overlay.sln` (308 tests pass today).

## Review Focus

1. A 24-character layout name or the long "USB lock blocked (WireView2 runs as another user?)" status: the menu widens; label and value never overlap. (Task 2)
2. Layouts added, renamed or deleted since the menu was last opened: the Custom submenu lists the current ones. (Task 1)
3. Choosing the option that is already ticked: it stays ticked, nothing toggles off. (Task 1)
4. Esc or a click elsewhere after several choices: the menu closes. (Task 1)
5. Switching saved layouts while a group was closed or opened by hand: it stays that way. (Task 3)

---

### Task 1: `OverlayMenu` with the new structure that stays open

**Files:**
- Create: `src/Wv2Overlay/Ui/OverlayMenu.cs`
- Modify: `src/Wv2Overlay/Ui/OverlayController.cs` (menu construction, `RefreshMenu`, `Dispose`)
- Modify: `src/Wv2Overlay.Tests/Wv2Overlay.Tests.csproj` (add `<UseWindowsForms>true</UseWindowsForms>`)
- Test: `src/Wv2Overlay.Tests/OverlayMenuTests.cs`

**Interfaces:**
- Produces:

```csharp
public sealed record MenuState(bool Visible, bool Locked, double Opacity, double TileOpacity, bool FadeContent,
    HotSpotProvider HotSpot, int Decimals, bool ShowGpuName, OverlayLayout Layout,
    IReadOnlyList<string> CustomNames, int ActiveCustom, string VisibleHotkey, string LockHotkey,
    string StatusText, bool StatusOk);

public sealed record MenuActions(Action<OverlayLayout> SetLayout, Action<int> SetCustom, Action ToggleVisible,
    Action ToggleLock, Action<double> SetOpacity, Action<double> SetTileOpacity, Action ToggleFade,
    Action<HotSpotProvider> SetHotSpot, Action<int> SetDecimals, Action ToggleGpuName, Action EditLayout,
    Action Hotkeys, Action ResetPlacement, Action About, Action Quit);

public sealed class ValueMenuItem : ToolStripMenuItem { public string Value { get; set; } }

public sealed class OverlayMenu : IDisposable
{
    public OverlayMenu(Func<MenuState> state, MenuActions actions);
    public ContextMenuStrip Strip { get; }
    public void Refresh();   // ticks, texts, values, saved layout list
    public void Close();     // closes the menu and every submenu
}
```

Item `Name`s, in menu order: `status`, separator, `layoutHeader`, `layout.Basic`, `layout.Power`, `layout.All`, `layout.Custom` (children `custom.0`…), `editLayout`, separator, `showHide`, `lock`, separator, `appearance`, `hotSpot` (children `hotSpot.GpuZ`, `hotSpot.HwInfo`, `hotSpot.Aida64`), `settings`, separator, `about`, `quit`.
`appearance` children: `panelOpacity` (`opacity.40/60/80/100`), `boxOpacity` (`tile.25/50/75/100`), `fade`, `decimals` (`decimals.1/2/3`), `gpuName`. `settings` children: `hotkeys`, `reset`.

- [ ] **Step 1: Create the branch and commit the spec and plan**

```bash
git checkout -b feat/menu-restyle
git add docs/superpowers/specs/2026-12-21-menu-restyle-design.md docs/superpowers/plans/2026-12-21-menu-restyle.md
git commit -m "Add menu restyle design and plan"
```

- [ ] **Step 2: Write the failing tests**

Use an STA helper like `RunSta` in `MainWindowSmokeTests`. A `Make()` helper holds a mutable `MenuState s`, records action calls into `List<string> calls`, and has `ToggleLock`, `SetOpacity` and `SetCustom` also update `s`. `Item(menu, name)` is `(ToolStripMenuItem)menu.Strip.Items.Find(name, true).Single()`.

```csharp
Structure_matches_the_design:
  Assert.Equal(new[]{"status","layoutHeader","layout.Basic","layout.Power","layout.All","layout.Custom","editLayout",
      "showHide","lock","appearance","hotSpot","settings","about","quit"},
      menu.Strip.Items.OfType<ToolStripMenuItem>().Select(i => i.Name));
  Assert.Equal(new[]{"panelOpacity","boxOpacity","fade","decimals","gpuName"}, ChildNames("appearance"));
  Assert.Equal(new[]{"hotkeys","reset"}, ChildNames("settings"));

Settings_clicks_keep_the_menu_open:
  menu.Strip.Show(0, 0);
  Item("lock").PerformClick();  Item("opacity.60").PerformClick();
  menu.Strip.Close(ToolStripDropDownCloseReason.ItemClicked);
  Assert.True(menu.Strip.Visible);

Esc_and_outside_clicks_close:            // Theory: Keyboard, AppClicked
  menu.Strip.Show(0, 0); Item("lock").PerformClick();
  menu.Strip.Close(reason); Assert.False(menu.Strip.Visible);

Window_opening_items_close_the_menu:     // Theory: editLayout, hotkeys, about, quit
  menu.Strip.Show(0, 0); Item(name).PerformClick();
  Assert.False(menu.Strip.Visible); Assert.Single(calls);

Ticks_and_values_update_after_a_click:
  Item("lock").PerformClick();       Assert.True(Item("lock").Checked);
  Item("opacity.60").PerformClick(); Assert.True(Item("opacity.60").Checked); Assert.False(Item("opacity.80").Checked);
  Assert.Equal("60%", ((ValueMenuItem)Item("panelOpacity")).Value);

Choosing_the_ticked_option_keeps_it_ticked:
  Item("opacity.60").PerformClick(); Item("opacity.60").PerformClick(); Assert.True(Item("opacity.60").Checked);

Saved_layout_list_follows_the_state:
  s = s with { CustomNames = new[]{"A","B"}, ActiveCustom = 1, Layout = OverlayLayout.Custom }; menu.Refresh();
  Assert.Equal(new[]{"A","B"}, ChildTexts("layout.Custom")); Assert.True(Item("custom.1").Checked);
  Assert.Equal("B", ((ValueMenuItem)Item("layout.Custom")).Value);
  var first = Item("custom.0"); menu.Refresh(); Assert.Same(first, Item("custom.0"));   // no rebuild while open
  s = s with { CustomNames = new[]{"C"}, ActiveCustom = 0 }; menu.Refresh();
  Assert.Equal(new[]{"C"}, ChildTexts("layout.Custom"));

Status_show_hide_and_hotkeys_follow_the_state:
  status.Value == "Connected"; with Visible=false "showHide".Text == "Show overlay";
  "lock".ShortcutKeyDisplayString == "Ctrl+Alt+L"; empty hotkey gives null.
```

Format percentages with `$"{value:P0}".Replace(" ", "")` in both code and test so the culture's space does not matter.

- [ ] **Step 3: Run and watch them fail**

Run: `dotnet test Wv2Overlay.sln --filter OverlayMenuTests`
Expected: build error, `OverlayMenu` does not exist.

- [ ] **Step 4: Implement `OverlayMenu`**

Every drop-down (root and each submenu) handles `Closing` and sets `e.Cancel = true` when `e.CloseReason == ToolStripDropDownCloseReason.ItemClicked`. The four window-opening items call `Close()` themselves (reason `CloseCalled`) **before** running their action. All other items run their action then `Refresh()`. Clicking `layout.Custom` itself selects Custom. `Refresh` rebuilds the saved layout children only when the names differ. `status` and `layoutHeader` have no action. Call `Refresh()` once in the constructor and on `Strip.Opening`.

- [ ] **Step 5: Wire it into `OverlayController`**

Replace the menu fields and `RefreshMenu` with one `OverlayMenu`; `_tray.ContextMenuStrip` and the `MenuRequested` handler use `Strip`. `SetCustom` keeps today's body, with one addition: call `_menu.Close()` first when `_editor != null && _vm.Custom.HasUnsavedChanges`, so the save prompt is not hidden under the menu. `Quit` keeps `_vm.Custom.EndEdit()` before shutdown.

- [ ] **Step 6: Run all tests**

Run: `dotnet test Wv2Overlay.sln` — Expected: all pass.

- [ ] **Step 7: Commit**

```bash
git add src/Wv2Overlay/Ui/OverlayMenu.cs src/Wv2Overlay/Ui/OverlayController.cs src/Wv2Overlay.Tests
git commit -m "Regroup the right-click menu and keep it open for settings"
```

---

### Task 2: Dark menu style

**Files:**
- Create: `src/Wv2Overlay/Ui/DarkMenuRenderer.cs`
- Modify: `src/Wv2Overlay/Ui/OverlayMenu.cs`
- Test: `src/Wv2Overlay.Tests/OverlayMenuTests.cs`

**Interfaces:**
- Consumes: `OverlayMenu`, `ValueMenuItem`, item names from Task 1.
- Produces: `public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer`.

- [ ] **Step 1: Write the failing tests**

```csharp
Every_drop_down_uses_the_dark_renderer_and_background:
  foreach drop-down d (root and all submenus):
    Assert.IsType<DarkMenuRenderer>(d.Renderer);
    Assert.Equal(ColorTranslator.FromHtml("#161F29").ToArgb(), d.BackColor.ToArgb());

Long_names_and_status_widen_the_menu:     // Theory
  // status = "USB lock blocked (WireView2 runs as another user?)", then CustomNames = { new string('W', 24) }
  foreach ValueMenuItem v:
    Assert.True(v.Owner.MinimumSize.Width >=
        TextRenderer.MeasureText(v.Text, v.Font).Width + TextRenderer.MeasureText(v.Value, v.Font).Width + 48);
```

- [ ] **Step 2: Run to verify they fail** — `dotnet test Wv2Overlay.sln --filter OverlayMenuTests`, expected: `DarkMenuRenderer` missing.

- [ ] **Step 3: Implement**

The renderer paints background, hovered row (none for `status` and `layoutHeader`), text, separators, border and arrows in the spec colours; secondary colour for `layoutHeader`, values and shortcut text. The tick is `●` for `layout.*` and `custom.*`, `✓` elsewhere, in accent. `status` gets a dot image coloured by `StatusOk`. `ValueMenuItem.OnPaint` draws `Value` right-aligned, left of the arrow. `Refresh` sets each drop-down's `MinimumSize.Width` to the larger of 260 (scaled by `DeviceDpi / 96`) and its widest label + value + padding.

- [ ] **Step 4: Run all tests** — `dotnet test Wv2Overlay.sln`, expected: all pass.

- [ ] **Step 5: Commit**

```bash
git add src/Wv2Overlay/Ui src/Wv2Overlay.Tests/OverlayMenuTests.cs
git commit -m "Give the right-click menu a dark style"
```

---

### Task 3: Panel groups, counts and names

**Files:**
- Modify: `src/Wv2Overlay/Settings/CustomLayoutSettings.cs` (`GroupTitle`, new `GroupNote`)
- Modify: `src/Wv2Overlay/Ui/LayoutEditorWindow.xaml` and `.xaml.cs`
- Modify: `src/Wv2Overlay.Tests/CustomLayoutSettingsTests.cs:26-30`
- Test: `src/Wv2Overlay.Tests/LayoutEditorGroupTests.cs`

**Interfaces:**
- Produces: `ComponentCatalog.GroupNote(ComponentGroup) : string?`; on `LayoutEditorWindow`, `IReadOnlyDictionary<ComponentGroup, Expander> GroupPanels` (no `GpuZReadings` key) and `string CountText(ComponentGroup group)`.

- [ ] **Step 1: Write the failing tests** (default layout, STA)

```csharp
Groups_show_counts_and_open_when_something_is_on:
  Assert.Equal(new[]{ WvpPower, WvpTemps, GpuTemps, InfoLines }, editor.GroupPanels.Keys);
  counts:      "4 of 4", "0 of 4", "2 of 5", "0 of 2"
  IsExpanded:  true,     false,    true,     false

Counts_follow_edits_without_opening_or_closing:
  vm.Custom.SetEnabled("onboardIn", true);
  Assert.Equal("1 of 4", editor.CountText(WvpTemps)); Assert.False(editor.GroupPanels[WvpTemps].IsExpanded);

Switching_saved_layouts_keeps_what_was_opened_or_closed:
  close WvpPower, open InfoLines, vm.Custom.New(), vm.Custom.SwitchTo(0); both stay as set.
```

In `CustomLayoutSettingsTests`, the titles become "Power connector", "Board temps", "GPU temps and clocks", "GPU temps and clocks", "Info lines".

- [ ] **Step 2: Run to verify they fail** — `dotnet test Wv2Overlay.sln --filter "LayoutEditorGroupTests|CustomLayoutSettingsTests"`.

- [ ] **Step 3: Implement**

One `Expander` per group with title and count in its header; `GpuZReadings` items are appended to the `GpuTemps` card. Set `IsExpanded` once in the constructor; `Sync` updates counts only. `GroupNote`: power and temps "WireView Pro II (WVP2)"; GPU "Read from the NVIDIA driver. Hot Spot needs GPU-Z, HWiNFO64 or AIDA64."; info lines `null`; shown as header tooltip. Heading "Edit layout", hint "Drag tiles to reorder. S / M / L set the width."

- [ ] **Step 4: Run all tests** — expected: all pass, including `Editor_has_a_hot_spot_source_dropdown_that_stays_in_step`.

- [ ] **Step 5: Commit**

```bash
git add src/Wv2Overlay src/Wv2Overlay.Tests
git commit -m "Group the edit layout panel into collapsible cards"
```

---

### Task 4: Dark panel style

**Files:**
- Create: `src/Wv2Overlay/Ui/DarkTheme.xaml`
- Modify: `src/Wv2Overlay/Ui/LayoutEditorWindow.xaml` and `.xaml.cs`
- Test: `src/Wv2Overlay.Tests/LayoutEditorGroupTests.cs`

**Interfaces:**
- Consumes: the cards from Task 3.
- Produces: resource keys `Switch` (CheckBox), `PrimaryButton` (Button); implicit styles for `Button`, `ComboBox`, `ComboBoxItem`, `TextBox`, `Expander`, `ScrollBar`.

Merge the dictionary in the window's `Resources`, not `App.xaml`: tests build the window without an `App`.

- [ ] **Step 1: Write the failing test**

```csharp
Panel_uses_switches_and_highlights_Save_only_when_unsaved:
  every CheckBox in the panel has Style == editor.FindResource("Switch");
  SaveButton.Style != editor.FindResource("PrimaryButton"); IsEnabled false
  after vm.Custom.SetEnabled("onboardIn", true): Style == PrimaryButton; IsEnabled true
```

- [ ] **Step 2: Run to verify it fails** — `dotnet test Wv2Overlay.sln --filter LayoutEditorGroupTests`.

- [ ] **Step 3: Implement**

`Switch` shows content on the left and the switch at the right edge, filling the row. `ComboBox` needs a full template, or Windows keeps it light. Remove the inline `Foreground="Black"`, the code-behind brushes and the `SaveButton.Background` code; `Sync` swaps `SaveButton.Style`. The Hot Spot drop-down is layered over its row's switch (a `Grid`, right margin clear of the switch), not nested inside the `CheckBox`. Saved layout controls sit in a card: drop-down, name box, New, Duplicate, Delete, Reset, Save, unsaved marker. Keep the keyboard focus visible on every restyled control.

- [ ] **Step 4: Run all tests** — `dotnet test Wv2Overlay.sln`, expected: all pass.

- [ ] **Step 5: Commit**

```bash
git add src/Wv2Overlay src/Wv2Overlay.Tests
git commit -m "Give the edit layout panel a dark style"
```

---

### Task 5: Check in the running app, then document

**Files:**
- Modify: `docs/changelog/changelog.md`, `README.md` (menu and editor wording), `docs/images/layout-editor.png`

- [ ] **Step 1: Run the app** (quit the installed copy first; only one instance runs) — `dotnet run --project src/Wv2Overlay`. Check: menu from the tray icon and from the overlay; submenus stay open and do not jump after a click; Esc and outside click close; switching a saved layout with unsaved changes shows the prompt on top; panel drop-downs, keyboard Tab/Space, scrolling with all groups open; Windows scaling above 100%.
- [ ] **Step 2: Add a changelog entry** headed `## 2026-12-21 (unreleased — menu and editor restyle)` with "Changed" bullets for the dark style, the regrouped menu, staying open and the collapsible groups, and the test count.
- [ ] **Step 3: Update README wording** that names moved menu items, and retake `docs/images/layout-editor.png`.
- [ ] **Step 4: Run all tests, then commit**

```bash
git add docs README.md
git commit -m "Document the menu and editor restyle"
```
