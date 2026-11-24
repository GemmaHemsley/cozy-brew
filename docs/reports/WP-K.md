# WP-K: bakery logic

## Summary
Godot-free bakery models: `PastryRecipes`, `MixModel`, `Oven` (3 slots, waiting list, `Pulled` event), `ToppingModel` (Dust / Drizzle / Streusel / Berries), `BakeryOrderRun`, `BatchBake`. Every number is a named constant; randomness is an injected `Random`. Contract followed where it differs from the prompt (see below).

## Files added/changed
- `scripts/data/PastryRecipes.cs` (also holds `Ingredient` and `ToppingKind` enums)
- `scripts/stations/logic/bakery/`: `MixModel.cs` (+`BowlState`), `Oven.cs` (+`BakeStage`, `BakeSlot`, `WaitingItem`), `ToppingModel.cs`, `BakeryOrderRun.cs`, `BatchBake.cs`
- `tests/CozyBrew.Tests/Bakery{Mix,Oven,Topping,OrderRun}Tests.cs` (.uid files included)

## How verified
- `dotnet build`: 0 errors, 0 warnings.
- `dotnet test tests/CozyBrew.Tests`: Passed 228, Failed 0.
- `--import` then headless smoke: `SMOKE OK (248 checks)` (no new smoke suite: all logic is Godot-free).

## Deviations from the contract
- Project has nullable reference annotations off, so `BakeSlot?` etc. are written without `?` (null entries still mean empty slot).
- `BakeSlot` has get-only properties; `Elapsed` has an internal setter. `Fraction` is clamped to 1 (Elapsed capped at Seconds).
- `BakeryOrderRun.FinalScore` and `BatchBake.Quality` throw `InvalidOperationException` until done.
- `BatchBake.MixQuality` (double?) added so callers can pass it to `Oven.Insert`. The ctor `rng` is unused (kept for shape).
- `Oven.GoldenBand` is clamped to [0.35, 0.93] so Relaxed + Oven light cannot overlap the burnt stage. Added `Oven.ScoreAt(fraction)` and `WaitingItem` record.
- Bowl state: Tough from `max(0.90, Band.Max)`; Smooth from `Band.Min` (scaled) up to Tough; so 0.78..0.90 is Smooth (rules table leaves that gap).
- Extra `ToppingModel` accessors: `SpotsHit`, `ExtraClicks`, `DustBand`.

## Assumptions (named constants)
- `MixModel.ToughMaxScore` 30: a tough batter never scores above 30 (falloff alone gave ~50 at 0.90).
- `ToppingModel.DustRatePerSecond` 0.25 (rules give no rate); `DrizzleGhostPoints` 24; three ghost shapes chosen by rng; `PlaceJitter` 0.05 on fixed spot layouts.
- `Oven.MaxTickStepSeconds` 1: Tick substeps so a huge dt cannot skip a stage.
- Place click takes the nearest unused spot inside the (Top-scaled) radius, otherwise counts as an extra click (-5).
- Enqueue does not auto-insert; the player (WP-N/O) calls `InsertFromWaiting`.
- Drizzle and place radii use `Difficulty.ScaleRadius(StepId.Top, ...)` (week shrink and Relaxed only; Top has no upgrade).

## Needs from other packages
- WP-O: set `Oven.SpeedMultiplier = Oven.PrepOvenSpeed` in Prep, `Paused` per Relaxed rule; call `Enqueue` on `MixStation.Mixed`.

## Open questions
- Should Place spots be re-rolled per order (they are, via rng jitter) or fixed so the ticket can preview them?

## Ideas for later
- Special variants (warm cookie), more ghost shapes, per-slot Oven light visuals.
