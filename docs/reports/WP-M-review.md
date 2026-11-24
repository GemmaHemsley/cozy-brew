# WP-M review: coffee station screens

Branch `wp-m` (1 commit, 1eb9204) vs `main`. Reviewed: CoffeeStationBase, EspressoStation, MilkStation, PitcherView, PourCupView, SteamPuffs, TampBubbleView, both .tscn, CoffeeStationSmoke, WP-M.md, the six screenshots against `art/stations/screens/*_mockup_4x.png`, and the WP-J/WP-L code they build on.

## Verdict: CHANGES REQUESTED (0 Blocker, 3 Should fix, 6 Nit)

The package is in good shape and nothing blocks the merge by itself. The keyboard-only Steam path has a real bug (S1) that the smoke suite cannot see, and two smaller gaps are cheap to close now.

Verified: `dotnet build` 0 warnings / 0 errors; `dotnet test` 277 passed; headless smoke `SMOKE OK (382 checks)` (run here with /Applications/Godot_mono.app). Only owned files changed (scenes/stations/coffee, scripts/stations/ui/coffee, CoffeeStationSmoke.cs, WP-M.md, screenshots). No Godot 3 API, no nested Godot classes, no raw hex (all colours via `Palette`), art only through `ArtCatalog`/`StationArtKeys`, whole-pixel draws (`Round`, `RoundToInt`, 1x1 rects), no autoload signals so nothing to disconnect, no tweens, no `Instance` deref without `?.`.

## What I checked and found correct

- IStationScreen: `Bind` once, `Enter`/`Exit` flip `Active`, `Tick` runs for every screen (`CoffeeStationBase.cs:78-87`), `Exit` releases a hold (`:70-74`). Repeated Enter/Exit and `Setup` twice are safe (Setup resets held/raised flags, Milk resets trail/reveal/ghost; HUD forced).
- Input: `station_hold` only read in `_UnhandledInput` and only when `Active` (`:107-119`); a release without our own hold is ignored (`Held` guard, EspressoStation.cs:83, MilkStation.cs:93); only `station_*` actions are used; every node is MouseFilter Ignore. Tab-bar and HUD clicks never reach it.
- Step ownership: `Stage` is non-null only for this screen's steps (`:48`); Finished is raised once, only when all of this screen's steps have results, with only its own steps in order (`Submit`, `:176-188`). Espresso drink never raises Milk Finished; Cocoa never raises Espresso Finished (smoke covers both). A drink with none of the screen's steps shows "No milk/espresso" and never raises Finished. `Run.Submit` returning false is swallowed correctly (no sfx, no Finished).
- Espresso: grind -> tamp -> pull; basket loose/tamped/uneven/channel/spent; stream key from `Stage`+`StreamFrame` (flicker comes from the model); cup `fill0..4`; ring timer uses the model's shifted `Window` and `TigerEnd`; start click locked 0.6 s after the tamp. Meters/ring/bubble are placed with `AddAtPart` from layout.json.
- Milk: pitcher interior (5,12,50,68) and wand x 9 come from `StationArtKeys` (ArtKeys.cs:234-235); milk and foam are rects painted after the opaque shell (PitcherView.cs:40-61); trail is buffered and shown only once `MilkVisible` (MilkStation.cs:138-149); whisk for matcha; skipped steps never become `Stage`.
- Screenshots match the mockups (panel, basket + level, meters, ring, pitcher, heart reveal). HUD does not cover moving parts: ticket ends about y=33, x=85 (puffs start x=88), instruction panel starts y=119 (counter line 118). Known gaps vs the mockups (thermometer bulb art, tamper not pressing down, no pitcher tilt) are cosmetic and already in "Ideas for later".
- Smoke strength: it really asserts `pull >= 95`, every perfect step `>= 90` and `FinalScore >= 90` (PerfectLatte, lines 106, 125, 150, 168, 170), sloppy `FinalScore < 70` (line 203) plus per-step floor/zero checks, basket and stream key changes, skip behaviour, HUD index per step. The sloppy case is robust: Grind < 40 and Pull = 0 already pin it under 70 independent of the seed.

## Should fix

**S1. Keyboard Steam: the wand jumps back when the arrow is released.**
`CoffeeStationBase.cs:174-180` (PollInput moves `Pointer` by `axis * 70 px/s` and sets `PointerMoved = true`) and `MilkStation.cs:127-128` (while holding, Steer.Y moves depth at 0.6/s, but with no steer it sets depth from `DepthAtY(Pointer.Y - ...)`).
Scenario: keys only, Steam held, wand at depth 0.5, foam 0. Hold Down for 0.3 s: depth becomes 0.68 but the invisible pointer has moved 21 px (about 0.66 of the 32 px span) from its start at the cup centre, so on release `DepthAtY` snaps the wand to about 0.25. The wand also moves again each time the key is pressed, so the player cannot park it at a chosen depth, and the same arrows also let the pointer wander off screen (no clamp in Steam). The player on the "keys as backup" path cannot hold a steady depth; the zone thresholds are 0.05 and 0.2, so this decides Stretch vs Bubbly vs Roll.
Fix: only use the pointer for depth when the real mouse moved (a separate "mouse moved" flag, or skip the pointer branch when the last input was keys), or write the wand's tip y back into `Pointer` while arrows steer. Add a smoke check. Note the hooks hide this: `SetSteer`/`SetPointer` make `Tick` skip `PollInput` entirely (`:81` requires `_scriptSteer == null`, `:187` returns on `_scriptPointer`), so no smoke path exercises the real polling code. A smoke case that calls `PollInput`-equivalent logic (or an `InputEventAction`-driven `Input.ActionPress`) would have caught it.

**S2. The shot keeps running while the player is on another tab (EspressoStation.cs:126-128).**
`Tick` runs for inactive screens, so after the first click an accidental E/Q (tab key) leaves the shot ticking, the tiger window passes, and 6 s after the tiger end it auto-stops and submits a poor score and raises Finished while the player is looking at the Milk tab. Grind and Steam pause when you leave (release), Tamp ends, but Pull silently burns the score. Cheap fix: skip `Run.Shot.Tick(dt)` while `!Active` (shot pauses like the other holds); keep the 6 s auto-stop for the active case. Add a smoke check (tab away, tick 10 s, elapsed unchanged).

**S3. Pattern reveal is untested for Heart, Tulip and Rosetta, and detection is fragile (MilkStation.cs:216-223, 195).**
`PatternOf` guesses the pattern from the ghost's point count; the only reveal asserted in smoke is Blob (CoffeeStationSmoke.cs:172), because `Build` never passes a pattern. WP-O will pass real patterns (the customer's usual is a heart). If WP-J changes a point constant so two patterns share a count, the cup silently shows the wrong art. Do now: add a smoke loop that builds a Latte run with each `PourPattern` through the existing `CoffeeOrderRun(..., pattern:)` constructor, traces the ghost and asserts `Milk.CupKey == PatternKey(pattern)`, plus the sloppy (< 70 -> Blob) case. Do later: WP-J adds `CoffeeOrderRun.Pattern`, then delete `PatternOf`.

## Nit

- `MilkStation.cs:171`: `_pourScore` is declared in the middle of the class, between methods; move it to the field block (`:19-28`).
- `EspressoStation.cs:216-224`: `CoffeeResultsExtensions` is an extra top-level class in `EspressoStation.cs` (convention: filename == class name). Move it to its own file or into CoffeeStationBase.
- `EspressoStation.cs:37-51`, `MilkStation.cs:41-54`: the constructor does not call `Render`, so until `Setup` a screen shows every part at once (tamper, level, locked portafilter, stream, pitcher wand). Harmless in the planned flow (Setup before Enter) but a screen added without Setup looks broken. Call `Render` once Run is set, or hide the part sprites in the constructor.
- `EspressoStation.cs:23, 55`: `Setup` a second time keeps the previous `_pullTotal` (used by the idle timer ring in `Render`'s `else` branch, line 169); reset it to 36 in `OnSetup`.
- `CoffeeStationBase.cs:78-87, 223-235`: every frame, for both screens even when inactive, `Render` runs and (when active) `HudText()` allocates a new chips array and, on Milk, a string concat (`"steam-" + State`). Views guard their own redraws, so the cost is small; if cheap, compute the HUD key without allocating and skip `Render` for a screen with no work and not active.
- `CoffeeStationBase.cs:24, 62-67`: `Pointer` starts at (160, 90) / the cup centre and only follows the mouse after it moves, so a Pour or Whisk begun without any mouse movement since `Setup` records the cup centre instead of the actual mouse position. Sync `Pointer` to the mouse in `Enter` when the cursor is inside the screen. Also, key-moved `Pointer` is a float (not whole pixel) and is only rounded when used to place sprites; harmless but worth rounding once.

## The two open questions and the optional WP-J requests

1. Leaving the Espresso tab mid-tamp: keep the current behaviour (finish the tamp) for now. `TampModel` has no `Release`, its pressure `Meter` stays in the holding state until `Finish`, so "discard" is impossible without a model change and "do nothing" would let the pressure keep climbing off-tab. It is an accident case (tab keys E/Q are the only way out besides a mouse click on a tab, and a mouse hold is released by the click) and costs one tamp score. Later: WP-J adds `TampModel.Release()` (stop pressure, keep the model usable); then `OnCancelHold` should just release, like Grind and Steam. Not needed for WP-O.
2. Steam finishing on release vs an explicit click: keep release-finishes for now. It matches GAME_RULES ("hold to steam", score taken at the let-go) and the Grind/Tamp pattern, and an early release under 5 degC is already ignored (MilkStation.cs:98) so a stray click cannot end the step. A "pause" is possible today only by releasing above 5 degC, which ends the step, which is the one rough edge: in playtesting, if players complain about ending too soon, add a click-to-finish (Space again) rather than release. Do not build it now.
3. `CoffeeOrderRun.Pattern`: request it, but as a later WP-J cleanup; do S3's smoke check now so it is safe meanwhile. `TampModel.Release`: later, as in 1.

## Other notes for WP-O / the merge

- The contract lists `EspressoStation : Control, IStationScreen`; both now derive from `CoffeeStationBase : Control, IStationScreen` (abstract partial). Signatures (`Setup(CoffeeOrderRun)`, `Run`, `Finished`) are unchanged and the scenes instantiate as the concrete classes, so callers are unaffected; the deviation is documented. WP-O should expect no Finished from a screen the drink does not use.
- A shot running when the order is abandoned is a WP-O concern (call `Setup` with the next run; Setup resets all held state).
