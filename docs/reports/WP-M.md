# WP-M report: coffee station screens

## Summary
Playable Espresso (Grind, Tamp, Pull) and Milk (Whisk for matcha, Steam, Pour) screens built on the real art pack and `layout.json`, driving the WP-J models and hosted in the WP-L `StationShell`. Each screen derives everything it shows from the shared `CoffeeOrderRun` (current step and the models' state), so the two screens stay in step without talking to each other, and a step the drink does not use is simply never active on that screen. Both implement `IStationScreen`, update the shell's `StepTracker` and `InstructionPanel` per step, `Submit` results to the run and raise `Finished` with `StationStepScore`s of their own steps.

Screenshots (windowed, 4x nearest, real frames; looked at against the mockups): `docs/reports/WP-M-espresso-grind.png`, `-espresso-tamp.png`, `-espresso-pull.png`, `-milk-steam.png`, `-milk-pour.png`, `-milk-done.png`. They match the mockups: wooden panel with the basket (loose, bubble level with ring and bubble), pressure/dose meters, ring timer with the green window and stream over the cup, pitcher with milk/foam rects and wand, thermometer, heart ghost then the revealed heart. One thing I fixed from the first screenshot: the pitcher shell is opaque inside, so milk/foam are painted after the shell, not under it.

## Files added/changed
- `scripts/stations/ui/coffee/`: `CoffeeStationBase.cs` (shared life cycle, input, HUD, Finished), `EspressoStation.cs`, `MilkStation.cs`, `PitcherView.cs`, `SteamPuffs.cs`, `TampBubbleView.cs`, `PourCupView.cs` (+ `.uid`). All top-level classes (no nested Godot classes).
- `scenes/stations/coffee/EspressoStation.tscn`, `MilkStation.tscn` (root Control + script; the node tree is built in the constructor so `new` works too).
- `scripts/dev/CoffeeStationSmoke.cs` (+ `.uid`), `docs/reports/WP-M.md`, six screenshots with their `.import`.

## How it works (per step)
- Grind: `HoldPressed` starts, release finishes (a bare click that ground nothing is ignored). `dose_meter` MeterView with the model's band; `portafilter_at_grinder` shown until the tamp starts.
- Tamp: loose basket + `tamper_top_r23` + `bubble_level` with my `TampBubbleView` (target ring from the model's `RingRadius`, bubble). Steer = arrows every frame (`Steer` is re-sent each tick, as WP-J requires), or, when the hold started with the mouse, the bubble chases the pointer. Release finishes; basket swaps to `__tamped/__uneven/__channel`; pressure MeterView at `pressure_meter` uses `PressureBand`.
- Pull: click starts (ignored for 0.6 s after the tamp so a double click cannot start it), click stops; `portafilter_locked`, cup `fill0..4` from `CupFill`, stream frame from the 1x stream keys `stream__<stage>_<frame>` using `Stage` and `StreamFrame` (flicker included), RingTimerView with the shifted window and `TigerEnd` as the burnt start. If never stopped the shot stops itself 6 s after the tiger end and the model scores it. Basket becomes `__spent` afterwards.
- Whisk (matcha): click to start, circle the pointer round the dotted ring (mouse or arrows), click to finish; meter on the thermometer rect, matcha disc over the empty cup.
- Steam: hold; the wand follows the pointer height once it has moved (or up/down arrows); `PitcherView` draws milk (36 px) and foam (12 px/cm) as rects inside the interior rect (5,12,50,68), wand at x 9; puffs while holding; thermometer MeterView (0..100, green band, warn from 75); bubbly shows Sky bubbles; text follows `State`. Release finishes (needs temperature above start).
- Pour: hold and trace the ghost over the cup (unit radius = 30 px); `pour_pitcher` follows the pointer; the player trail is buffered and only shown once `MilkVisible` (then the whole trail appears); full cup or release ends it; a finished latte reveals `cup_top_r34__<pattern>` (blob if the pour scored < 70).
- HUD: only the active screen writes `shell.Steps` and `shell.Instructions`, on Enter and when the text key changes. Waiting/none/done messages ("No milk in this drink", "Finish the espresso shot first", "Serve the order").
- Input: `station_hold` handled only in `_UnhandledInput` while the tab is current (tab/HUD clicks are consumed by Controls; every node here has MouseFilter Ignore); a release without a hold of ours is ignored; arrows and mouse position are polled in Tick only while active. Leaving the tab mid-hold lets go (Grind/Steam release without finishing; Tamp finishes because `TampModel` has no separate Release).

## Public test hooks (documented as the contract allowed)
`CoffeeStationBase`: `HoldPressed(bool fromMouse = false)`, `HoldReleased()`, `SetSteer(dx, dy)` (next Tick only), `SetPointer(Vector2)` (then real mouse/keys stop moving the pointer), `Stage` (StepId?), `HasWork`, `IsFinished`, `Active`, `Pointer`. `EspressoStation`: `BasketKey`, `StreamKey`, `CupKey`, static `StreamKeyFor`, `BasketFor`, `CupKeyFor`. `MilkStation`: `CupCentre`, `UnitToPx`, `PxToUnit`, `TipPixelY(depth)`, `CupKey`, `MilkTrailShown`, `TrailPointCount`, `SteamPuffsActive`, static `PatternKey`.

## How verified
- `dotnet build`: 0 errors, 0 warnings.
- `dotnet test tests/CozyBrew.Tests`: 277 passed.
- `$GODOT --headless --path . --import`, then `res://scenes/dev/SmokeTest.tscn`: `SMOKE OK (382 checks)` (318 before + 64 from `[CoffeeStation]`), no leak messages.
- Smoke covers: both scenes instantiate, implement IStationScreen, `Setup(null)` throws; scripted perfect latte (grind to 17.95 g, steered tamp, shot stopped mid-window, steam at depth 0.1 then 0.5 to 60 C, pour tracing the ghost) scores >= 90 per step and >= 90 overall, with HUD step name/tracker index per step, basket `loose -> tamped -> spent`, stream `dark -> tiger`, cup fill advancing, trail hidden below 50% fill and shown after, pattern art revealed, `Finished` payloads (Grind,Tamp,Pull / Steam,Pour) raised once; sloppy latte (overgrind, 0.2 s tamp, early stop, 1.5 s steam, off-pattern pour) < 70 with basket uneven/channel; Espresso drink skips Steam/Pour (Milk screen "No milk", no Milk Finished, final >= 90); Cocoa skips espresso; matcha whisk circles >= 7 and scores >= 90; `station_hold` events ignored when not current, bare release ignored, leaving mid-grind/tamp behaviour; bubbly at depth 0, HUD text follows state, down arrow lowers the wand.

## Deviations from the contract
- Both screens derive from a shared abstract `CoffeeStationBase : Control, IStationScreen` (still `EspressoStation : Control, IStationScreen` as far as callers see). Extra top-level helper Controls (`PitcherView`, `SteamPuffs`, `TampBubbleView`, `PourCupView`).
- `Setup` on a run with none of the screen's steps is allowed: the screen shows "nothing to do here" and never raises `Finished` (WP-O should expect no Finished from that screen).
- The pour pattern art is chosen by recognising the ghost's point count, because `CoffeeOrderRun` does not expose its `PourPattern`.
- Pull keeps running if the player switches tabs (real behaviour; the shell keeps ticking), with the 6 s auto-stop as a safety.
- Whisk uses the thermometer rect for its meter and the cup rect for the stir; no coffee-station whisk art exists (reuses `part_mix_whisk`).

## Needs from other packages
- WP-O: set `shell.Ticket`; call `Setup(run)` on both screens with the same run, select a tab, and alert the Milk tab when Espresso raises `Finished` if the drink continues. Expect `Finished` from Espresso only when the drink has espresso steps, and from Milk only when it has milk steps.
- WP-J (optional): expose `CoffeeOrderRun.Pattern` and `TampModel.Release()` (leaving mid-tamp currently has to end the tamp).
- WP-L (cosmetic): the ticket text "Juniper: Latte" shows as "Juniper:..." (known 8-char limit).

## Open questions
- Should leaving the Espresso tab mid-tamp finish the tamp (current) or discard it?
- Is a click-to-finish for Steam wanted (so the player can pause)? Currently release finishes, which matches "score from release".

## Ideas for later
Tamper that visibly presses down with pressure, thermometer art with bulb, per-state pitcher art (`pitcher__*` strips exist), shot-glass crema, a pointer-hint cursor on the ghost, sfx on state changes, hide Pull lock with a visible cooldown.

## Review fixes

All three Should-fix findings and the cheap nits are done (build 0 warnings, `dotnet test` 277 passed, headless smoke `SMOKE OK (396 checks)`, no leak messages).

- **S1 Steam wand jump (MilkStation, CoffeeStationBase):** new `PointerFromMouse` flag, set only by a real mouse move or `SetPointer`, cleared by `HoldPressed`. While holding Steam, the arrow keys drive the depth and clear the flag; the pointer only drives depth again after the mouse moves. Releasing an arrow keeps the depth. New smoke `KeysOnlySteam` goes through the real `PollInput` with `Input.ActionPress("station_down"/"station_up")` (depth drops, stays put on release, rises on up).
- **S2 Pull off-tab (EspressoStation):** `Run.Shot` is no longer ticked (and the 6 s auto-stop not checked) while the screen is not Active. Documented in the code: the shot pauses when you leave the tab and carries on when you return. Smoke `PullPausesOffTab`: tab away, tick 15 s, elapsed unchanged and no result; back on the tab it advances.
- **S3 Pattern reveal:** `PatternOf` now compares the run's ghost point-by-point with `new PourModel(Difficulty.Default, p).Ghost` for each `PourPattern` (cached), so it no longer depends on point counts. Smoke `PatternLoop` builds a Latte for each of Blob, Heart, Tulip, Rosetta (via the `pattern:` constructor argument, `Build` got a `pattern` parameter), traces the ghost (cup shows `PatternKey(p)`) and pours badly (cup shows the Blob art).
- **Nits:** `_pourScore` moved to the field block; `CoffeeResultsExtensions` moved to `CoffeeResultsExtensions.cs` (+ .uid); part sprites/views hidden in the constructors (`HideParts`) and shown at the first `Setup`; `_pullTotal` reset to 36 in `OnSetup`; `Pointer` is synced to the mouse in `Enter` when the cursor is over the screen (and no scripted pointer).
- **Kept as the review advised:** finishing the tamp when leaving the tab mid-tamp, and Steam finishing on release.
- Not done (notes only): HUD/Render allocation nit, rounding key-moved `Pointer`, `CoffeeOrderRun.Pattern` / `TampModel.Release` (WP-J later).
