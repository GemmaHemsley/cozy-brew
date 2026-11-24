# WP-N review (bakery station screens)

Branch wp-n, one commit (3bb7e67) against main. Read in full: BakeryStationBase, MixStation, OvenStation, TopStation, TopOverlay, DotRingView, the three scenes, BakeryStationSmoke (key parts), the report, and the three screenshots against the mockups.

## Verdict: APPROVE (0 blockers, 2 should-fix, 6 nits)

Checked and run: `dotnet build` 0 warnings / 0 errors; `dotnet test` 277 passed; headless smoke `SMOKE OK (421 checks)`, exit 0, with my own import + run in the worktree. Only owned paths are touched (plus docs/reports PNGs and `.import` files). Contract signatures match CONTRACTS.md exactly (`Setup(MixModel)` + `Mixed(ItemId,double)`, `Setup(Oven)`, `Setup(ToppingModel, ItemId)`). No Godot 3 API, no nested Godot script classes (TopOverlay and DotRingView are top-level), no `GD.Print`, `[Export]` is not needed here.

## What I verified (no findings)
- IStationScreen: `Tick` runs for every screen; the pointer and `station_hold` are polled only while `IsActive` (BakeryStationBase.cs Tick), `Enter` swallows the tab-selecting click (`_prevDown` seeded). `_UnhandledInput` ignores hidden screens.
- Oven: never creates or ticks an Oven; slot sprite comes from `BakeSlot.Stage` (GoldenBand-based), timer ring gets `GoldenBand`/`BurntFrom`; refresh runs for hidden tabs too (smoke proves the hidden screen follows a host-ticked oven). Waiting items go through `InsertFromWaiting`, pull through `Oven.Pull` and the `Pulled` event; `Pulled` is unsubscribed in `_ExitTree` and re-hooked in `_EnterTree`.
- Mix: wrong or duplicate ingredients bounce with no model penalty (`TryAdd` false); `StirSample` is a no-op until all ingredients are in; bowl key follows `_mix.Bowl` every frame; meter sits on `stir_meter`; compact Mix strip (y146) does not touch `stir_meter` (y132..144); Done button (258,124,52x16) clears the meter and strip. `Mixed` fires once per `Done` (guarded by `_finished`), after `Finish`. The Done guard `IsReady && Value > 0` is "ingredients in and some stirring" and matches the model (`Finish` returns 0 when not ready).
- Top: muffin uses `hero_muffin__plain` at the `hero_pastry` anchor; others use the 16 px sprite x4 with Nearest (int multiple, no float scale); dust coverage goes through `ToppingModel.DustAdd`; place spots, extra-click penalty and plates are model-driven.
- Smoke is real: perfect muffin run scores 100.0 (asserted >= 90), sloppy 4.0 (asserted < 70) through real screen input (scripted pointer, not model calls), including the shared oven ticked by the host while another tab is current.
- Palette: all colours from `Palette`; only white modulate alphas (`new Color(1,1,1,a)`) are raw (see nits). No pure black.

## Judgement calls
- **Drizzle guide = `ToppingModel.Ghost` instead of layout.json `drizzle_path_muffin`: accept.** The model scores against its own ghost, so drawing the layout path would make a perfect trace fail; the screenshot shows the dotted guide on the muffin dome and it is readable. Request to WP-K (nice to have): let `ToppingModel` take the ghost so the art's zigzag can be the scored one. Request to WP-L: Honey ghost colour in `TraceView.SetGhost` is invisible on golden pastries (the report is right); the overlay workaround is fine.
- **Keyboard: acceptable for this package, but track it.** Only `confirm` = Done is wired. Space (`station_hold`) works as a held click at the last pointer position, so there is no arrow-key pointer, no Z-to-drag, no Oven keyboard route. CLAUDE.md says arrows + Z/X are a backup, so schedule a follow-up (suggest WP-O or a small keyboard package: arrow-moved virtual pointer feeding `SetPointer`/`SetDown`, which the base class already supports) before release. Not a blocker for a mouse-first MVP of the stations.
- **Oven `Finished` on every pull: acceptable as documented**, but see should-fix 2 about WP-O misuse.

## Should fix
1. **Bounce tween is never killed when a new drag starts.** `BakeryStationBase.cs:~84-91` (`BounceHome`), used at `MixStation.cs` `DropIngredient` (else branch) and `OvenStation.cs` `DropWaiting`. The 0.18 s tween writes `position` and finally `Visible = false` on the shared `_dragSprite`. Scenario: drop a wrong ingredient, grab another within 180 ms; the drag sprite is hidden by the old tween's callback and its position is fought over for the rest of the tween, so the player drags an invisible or jittering ingredient. Same for Oven batter. Fix: keep the bounce tween in a field, `Kill()` it when a drag starts (and in `Setup`).
2. **`OvenStation.Finished` can double-count with `oven.Pulled` in WP-O.** `OvenStation.cs OnPulled` raises `RaiseFinished` for every pull, including pulls of prep batches and of items for other orders; the event carries no order id. If WP-O wires all three `Finished` events into one `OrderRun` (as the smoke does) a second pastry in the oven or a Prep batch pull will add a spurious Bake score. Not wrong per the report, but a trap. Mitigation for WP-O is documented; add a one-line warning to CONTRACTS.md WP-N (WP-O to ignore `OvenStation.Finished`) or drop the event.

## Nits
1. **Hard-coded positions not in layout.json.** `MixStation.cs` Done at (258,124); `TopStation.cs:~66-68` dust meter (208,48,10x60) and Done (262,17); `TopStation.cs Setup` dome target `+(8,10)` size 54x24; held-tool offset (8,22) and whisk offset (5,24); shelf sprite size 14x14 literal. The prompt wants layout anchors. No anchors exist for these, so request WP-H/art owner to add `done`, `dust_meter`, `hero_dome` to layout.json and read them via `StationLayout`.
2. **Per-frame redraw work.** `TopStation.Refresh` calls `_overlay.SetHint(...)`, which calls `QueueRedraw()` unconditionally every frame (TopOverlay.cs `SetHint`), redrawing up to 60 dust dots plus the ghost at 60 fps. Compare before redrawing. Mix/Oven/Top `Refresh` also run every frame for hidden tabs (needed for the Oven only).
3. **Place hits are anisotropic on the muffin dome.** `Norm()` divides by the 54x24 target, so the 0.25 hit radius is ~13 px across but ~6 px up/down; hitting a streusel spot by eye feels stricter vertically. Consider a squarer target or aspect-corrected radius (model change, WP-K).
4. **Non-muffin hero art ignores how it baked.** Burnt croissants/cookies/cake always show `_golden` x4 (TopStation.cs Setup); `Setup` has no stage parameter (contract). Raise with WP-O/contract if burnt art matters.
5. **Odd public names**: `DoneButton_Visible`, `DoneButton_Position`, `Shell_Instruction` (BakeryStationBase.cs) break C# naming; test hooks could be `internal`.
6. **Screenshot differences vs mockups**: the Top tool shelf has no selected-tool highlight beneath the shelf (the mockup shows a Lamplight bar; here the tool just lifts 2 px and others dim), and on Mix the ticket bottom touches the top of the flour sprite (ticket y2..34 vs shelf_flour y34). Cosmetic. `new Color(1,1,1,0.45f/0.6f)` modulates are raw colours; use `Palette.Milk` with alpha if strictness matters.

## Requests
- WP-L: none blocking (TraceView ghost contrast, optional).
- WP-K: optional ghost injection into `ToppingModel`.
- WP-O: ignore `OvenStation.Finished`; route by `oven.Pulled` and `BakeSlot.OrderId`; call `Setup` before `Enter`.
