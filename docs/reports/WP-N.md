# WP-N report: bakery station screens

## Summary
Playable Mix, Oven and Top screens (`IStationScreen`) that drive the WP-K models, built on the WP-L shell. Contract API as written: `MixStation.Setup(MixModel)` + `Mixed(ItemId, double)`, `OvenStation.Setup(Oven)`, `TopStation.Setup(ToppingModel, ItemId)`. Screenshots (windowed, scripted state, 4x nearest, real HUD): `docs/reports/WP-N-mix.png`, `WP-N-oven.png`, `WP-N-top.png`. I looked at all three against `art/stations/screens/*_mockup_4x.png`: ingredients, bowl, whisk, dotted ring, meter, oven dials, slot pastries, rack, tool shelf, hero muffin and plates match the mockups; the HUD covers no moving part.

## Files added/changed
- `scripts/stations/ui/bakery/`: `BakeryStationBase.cs` (shared input, HUD, sprite helpers, Done button), `MixStation.cs`, `OvenStation.cs`, `TopStation.cs`, `TopOverlay.cs` (guide dots, place markers, dust dots, tool hint arrow), `DotRingView.cs` (dotted stir ellipse); `.uid` files committed
- `scenes/stations/bakery/MixStation.tscn`, `OvenStation.tscn`, `TopStation.tscn` (root + script; the node tree is built in the constructor, so `new MixStation()` works too)
- `scripts/dev/BakeryStationSmoke.cs` (+ `.uid`), `docs/reports/WP-N.md`, `docs/reports/WP-N-{mix,oven,top}.png` (+ `.import`)

## How verified
- `dotnet build`: 0 errors, 0 warnings
- `dotnet test tests/CozyBrew.Tests`: 277 passed
- `$GODOT --headless --path . --import` then `res://scenes/dev/SmokeTest.tscn`: `SMOKE OK (421 checks)` (318 before, +103 from `[BakeryStation]`); no ERROR lines, no leak messages at exit
- Smoke covers: art keys exist for every pastry stage and ingredient; inactive screens ignore input; wrong, duplicate and outside-bowl drops bounce home; pips; added ingredients lined up; stir sampling via scripted pointer; bowl sprite equals the model's bowl state after every frame (Dry/Streaky/Smooth/Tough all seen); meter equals model value; Done only after stirring; `Mixed` and `Finished` once; Setup resets. Oven: waiting sprites, +N counter, drag into slot, refused drop on occupied slot, click uses first free slot, host-ticked oven advances while the Mix tab is current and the hidden Oven screen's sprite and ring timer follow, click while hidden does not pull, pull puts the item on the rack (kept to the last four), `Finished` carries Bake, event unsubscribed after the screen is freed. Top: tool pick/put back, held tool follows cursor, wrong tool does nothing, drizzle of the model ghost, dust by hover (3 s = 0.75, meter follows), streusel and berries markers, plating, hero art size (muffin 70x66, croissant 72x56). HUD: step tracker and instruction per screen, Mix sentences <= 40 characters, Done buttons clear the meter, strip, ticket and tracker. Scripted muffin runs Mix -> Oven -> Top through the shared oven: perfect 100.0 (>= 90), sloppy 4.0 (< 70); Finished events arrive Mix, Bake, Top.
- Screenshots from a temporary scene (deleted before commit).

## Behaviour notes (for WP-O)
- Input is polled in `Tick`, only between `Enter` and `Exit`: pointer = mouse, hold = `station_hold`. The click that selects the tab is swallowed on `Enter`. `ScriptedInput`, `SetPointer`, `SetDown` (public) replace the real mouse for tests.
- **Done** ends a step: a 52x16 button (Mix at (258,124) on the counter front; Top at (262,17)) and the `confirm` action. Mix accepts Done only when every ingredient is in and the meter is above 0.
- Mix: drag from the shelf; stir by moving the cursor around the dotted ellipse (stir_ring), pointer paths are re-sampled every 3 px so a fast circle counts, and y is scaled by rx/ry so following the ellipse is a perfect circle for `StirTracker`. Shelf items that the recipe still needs get a small Lamplight pip (a hint; wrong ones still bounce with no penalty).
- Oven: `Finished` is raised on every pull with one `Bake` score; it does not know the order, so WP-O should use `oven.Pulled` (`BakeSlot.OrderId`) for the real routing and may ignore `OvenStation.Finished`. The screen shows at most two waiting batters plus a "+N" label; waiting batters also insert by plain click into the first free slot.
- Top: the dust and place tools are scored by the model; clicking the right tool is required (a hint arrow bobs over it). Sprinkles is selectable but decorative (no topping kind uses it). The topped pastry is shown on the plate with `pastries__<pastry>_topped`; the two most recent plates persist across `Setup`.
- HUD: each screen sets `Shell.Steps` to `Mix, Bake, Top` (active 0/1/2) and `Shell.Instructions` while active. The Ticket is WP-O's.

## Deviations from the contract
- **Drizzle guide is the model's `ToppingModel.Ghost`, not layout.json's `drizzle_path_muffin`.** The model scores against its own random sine ghost (0..1 over the target rect), so showing the layout path would make a perfect trace score badly. For the muffin the 0..1 square maps to the dome (54x24 inside the hero rect); for other pastries it is the scaled sprite bounds. `StationLayout.DrizzlePathMuffin` is unused.
- The guide is drawn by `TopOverlay`, not `TraceView.SetGhost`: the widget's Honey dots are invisible on the muffin top (checked in a screenshot). `TraceView` is used for the player's line.
- Hero pastry for non-muffins is the `golden` sprite x4 regardless of how the pastry actually baked (Setup does not receive the bake stage).
- `PartTopHeldTool` (generic held tool) is not used; the held sprite is the selected tool's own `top_tools__*` sprite.
- Public test/support hooks beyond the contract: `ScriptedInput`, `SetPointer`, `SetDown`, `Done()`, `IsActive`, read-only state on each screen (`BowlKey`, `SlotKey`, `RackKey`, `Target`, `ToScreen`, ...), and the oddly named `DoneButton_Visible/Position`, `Shell_Instruction` on the base class (read-only helpers for the smoke).
- No keyboard-only play yet (arrows + Z): mouse first, only `confirm` = Done is wired.

## Needs from other packages
- WP-O: call `MixStation.Setup/TopStation.Setup` per order, `Oven.Enqueue` from `Mixed`, tick the shared Oven every frame and set the Ticket. The screens never tick or create the Oven. For Prep batches, `MixStation.Setup(batch.Mix)` works unchanged (Top skipped by simply not showing the tab).
- WP-L (nice to have): `TraceView` ghost colour Honey has no contrast on golden pastries; consider Milk with an Espresso shadow.
- WP-K (nice to have): let `ToppingModel` accept a ghost (or expose `drizzle_path_muffin`) if the art's muffin guide path should be the scored one.

## Open questions
- Should Done also be reachable on Oven (e.g. "send it out")? Currently the bake step ends by pulling.
- Should the pips be removed to keep the recipe a small puzzle?

## Ideas for later
- Pull feedback toast ("Golden!", "Burnt") above the slot; oven light glow when `AnyAlmostDone`; wobble on the whisk; flour-puff particles on each ingredient; arrow-key stir and Z-to-drag for keyboard play; recipe card on Mix; pass the bake stage into `TopStation.Setup` so burnt pastries look burnt; hero art for croissant, cookie and cake.

## Review fixes

Fixed after `docs/reports/WP-N-review.md`:

1. **Bounce tween** (should-fix 1): `BakeryStationBase` keeps the bounce tween in a field; `BounceHome` kills any previous one, and new `StopBounce()` is called when a Mix or Oven drag starts, in both `Setup` methods, and the field is cleared in `_ExitTree`. Smoke: a refused Mix drop starts a bounce (`BounceRunning`), grabbing another ingredient kills it.
2. **OvenStation.Finished** (should-fix 2): the event is kept (inherited, contract compatible) but `OvenStation` **never raises it**. **Note for WP-O: bake results come only from `oven.Pulled` / `BakeSlot.OrderId`; do not subscribe to `OvenStation.Finished`.** Smoke asserts it stays silent; the order-run smoke now expects Finished = Mix, Top, with Bake taken from `Pulled`.
3. Nits: `TopOverlay.SetHint` only redraws when the hint changes; Top shelf shows a Lamplight bar under the selected tool; alpha modulates use `Palette.Milk`; test hooks renamed `DoneButtonVisible()`, `DoneButtonPosition()`, `ShellInstruction()`.
4. **Keyboard backup**: in `BakeryStationBase.Tick` the arrow keys / WASD (`station_left/right/up/down`) move the pointer at 90 px/s (mouse movement takes it back), `station_hold` (Space) presses, `confirm` = Done. Works for Mix and Top (and Oven drags). Not covered by smoke (the smoke uses ScriptedInput); needs a windowed playtest. Z-as-hold is not added (Space is the hold key).

Verified: `dotnet build` 0 warnings / 0 errors; `dotnet test` 277 passed; headless smoke `SMOKE OK (423 checks)`, no leak messages.
