# WP-L report: station shell and widgets

## Summary
The frame every station screen lives in, plus drawn-in-code widgets, `StationLayout` and `StationArt`. Contract API implemented as written (`IStationScreen`, `StationShell`, `TicketPanel`, `StepTracker`, `InstructionPanel`, `TabsBar`, `MeterView`, `RingTimerView`, `TraceView`, `KeyChip`, `StationLayout`, `StationArt`), 7 input actions added. The Order tab slot is empty (accepts any Control; WP-O fills it).

Screenshot (windowed run, 4x nearest, Oven tab with demo widgets drawn on top of the real HUD): `docs/reports/WP-L-shell.png`. I looked at Espresso, Milk, Mix and Oven captures; HUD sits over the backgrounds without covering the moving-part rectangles in `layout.json`, except the ticket (x 2..98, y 2..50) which overlaps the top-left corner of the milk pitcher's rectangle (the pitcher body starts lower, y~43).

## Files added/changed
- `scripts/stations/ui/shell/`: `IStationScreen.cs` (also `StationStepScore`), `StationShell.cs`, `TicketPanel.cs`, `StepTracker.cs`, `InstructionPanel.cs`, `TabsBar.cs`
- `scripts/stations/ui/widgets/`: `MeterView.cs`, `RingTimerView.cs`, `TraceView.cs`, `KeyChip.cs`
- `scripts/stations/StationLayout.cs`, `scripts/stations/StationArt.cs`
- `scenes/stations/StationShell.tscn` (root node + script only; the whole tree is built in the constructor so it also works with `new StationShell()`); `scenes/stations/widgets/` not needed (widgets are pure code, folder not created)
- `project.godot`: input actions `station_hold` (Space, left mouse), `station_left/right/up/down` (arrows + WASD), `station_tab_next` (E), `station_tab_prev` (Q)
- `scripts/dev/StationShellSmoke.cs` (55 checks; includes a `DummyStationScreen` test double)
- `docs/reports/WP-L.md`, `docs/reports/WP-L-shell.png` (+ `.import`)

## How verified
- `dotnet build`: 0 errors, 0 warnings
- `dotnet test tests/CozyBrew.Tests`: 277 passed
- `$GODOT --headless --path . --import` then `res://scenes/dev/SmokeTest.tscn`: `SMOKE OK (303 checks)` (248 before, +55 from `[StationShell]`)
- Windowed screenshot (temporary scene, deleted before commit; ScreenshotTool is not my file).
Smoke covers: scene instantiates at 320x180; Bind on AddScreen; Exit-before-Enter order; only current screen visible; invalid/same tab no-op; every screen ticked every frame; alert/enabled toggles; tab click; Q/E cycling incl. wrapping and skipping disabled tabs; `Finished` payload; all 5 screens and every part (53) of layout.json resolve to the JSON rectangles; unknown screen/part throw `KeyNotFoundException` naming them; all 128 `StationArtKeys.Assets` load as `Texture2D` at the listed size through `ArtCatalog`; widgets accept edge values (0, 1, NaN, inverted bands, zero range, tiny size); input actions and their bindings exist.

## Deviations from the contract
- `TicketPanel`, `StepTracker`, `InstructionPanel` derive from `PanelContainer` (a `Control`) rather than plain `Control`, to get the theme 9-slice panel and auto sizing. Callers see the same API.
- `AddScreen`: for `Tab.Order` any `Control` is accepted (WP-O's `OrderTab` need not implement `IStationScreen`; Bind is called only if it does). Station tabs throw `ArgumentException` for a non-`IStationScreen`; adding twice to one tab throws.
- The shell changes the background itself per tab (`StationBg*` art, flat Latte for Order); no separate background API.
- "Integer scaling": the project's viewport stretch already scales 320x180 by whole numbers, so the shell is a fixed 320x180 Control with Nearest filtering; `StationShell.IntegerScaleFor(Vector2)` is provided (and tested) for hosts that need it.
- Extras beyond the contract (test/support hooks): `StationShell.CycleTab`, `ScreenOf`, `ScreenSlot`, `Background`, `TabsBar.Press/SetSelected/HasAlert/IsEnabled/IsSelected`, `StationLayout.Parse(json)`, read-only state properties on widgets/panels.
- StationShell does not mark a tab alert by itself; WP-O drives `Tabs.SetAlert`.
- No `scenes/stations/widgets/*.tscn`: widgets are code-only.

## Needs from other packages
- WP-O: call `Shell.Tabs.SetAlert/SetEnabled`, set Ticket/Steps/Instructions per step, add the Order panel with `AddScreen(Tab.Order, ...)`. The shell never calls `SelectTab` on its own; do `SelectTab(Espresso)` after adding screens. The Order slot is the initial tab.
- WP-M/N: screens are Controls with FullRect anchors inside the shell; position moving parts with `StationLayout.Part(screen, part)` (1x pixels, same as the shell). Text is 12 px (tall lines, 16 px per line): the instruction sentence fits 2 lines of ~45 characters, key chips should be short ("Space", "Arrows", "Q/E"), ticket lines ~14 characters. `Space`/mouse left is `station_hold`; do not rely on UI focus (tab buttons take no focus).
- Note: Z/confirm is not bound in the shell; screens needing it forward it manually as elsewhere.

## Open questions
- REAL COLLISION: the instruction strip (y 119..164, x 2..318) covers the Mix `stir_meter` rect (108,132,104,12 in layout.json), which the mockup draws on the counter front. Not resolved here. Options for WP-N/WP-O: move/resize `shell.Instructions` (a public Control) while the Mix tab is active, e.g. a narrow strip beside the meter, or draw the screen slot above the strip. The other four screens keep all moving parts above the counter line (y<=118) apart from small base bits.
- Ticket overlap with the milk pitcher corner is small; could shrink if WP-M finds it intrusive.

## Ideas for later
- Tab hotkey hints (Q/E chips), transition fade between tabs, audio hooks on tab switch, hide the HUD pieces per tab, a tab-specific order-ready pulse on the alert dot.
