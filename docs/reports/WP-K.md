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
- (Removed in review fixes) `Oven.MaxTickStepSeconds`: Tick no longer substeps.
- Place click takes the nearest unused spot inside the (Top-scaled) radius, otherwise counts as an extra click (-5).
- Enqueue does not auto-insert; the player (WP-N/O) calls `InsertFromWaiting`.
- Drizzle and place radii use `Difficulty.ScaleRadius(StepId.Top, ...)` (week shrink and Relaxed only; Top has no upgrade).

## Needs from other packages
- WP-O: set `Oven.SpeedMultiplier = Oven.PrepOvenSpeed` in Prep, `Paused` per Relaxed rule; call `Enqueue` on `MixStation.Mixed`.

## Open questions
- Should Place spots be re-rolled per order (they are, via rng jitter) or fixed so the ticket can preview them?

## Ideas for later
- Special variants (warm cookie), more ghost shapes, per-slot Oven light visuals.

## Review fixes
Should-fix:
1. `Oven.Tick` is now one clamped add: `Elapsed = min(Seconds, Elapsed + dt * SpeedMultiplier)`. The substep loop and `MaxTickStepSeconds` are gone (no stage can be skipped because Stage and Score depend only on Fraction). `dt` or `dt * SpeedMultiplier` that is NaN or <= 0 is a no-op; +infinity and 1e300 clamp to `Seconds`. Test `Tick_handles_infinity_nan_and_huge_dt` covers NaN, +/-infinity, 1e300, infinite and NaN `SpeedMultiplier`.
2. `BakeSlot.Stage` now follows the Oven's `GoldenBand`: Raw < 0.35, Under from 0.35 to `GoldenBand.Min`, Golden from `GoldenBand.Min` (so a slot that scores 100 is never Under or Raw), Burnt from 0.93. The slot gets `GoldenFrom` from the Oven at Insert (documented in code). Default difficulty gives 0.64, identical to before. Tests: `Stage_follows_oven_light_band`, `Stage_follows_relaxed_light_band_and_Golden_never_scores_below_100_start`.

Nits:
- `Batch_occupies_one_oven_slot` now builds a `BatchBake`, submits Mix and inserts its `MixQuality` as one slot.
- Added bowl boundary tests at 0.20, 0.55, 0.78 (stays Smooth) and 0.90, plus Tough starting at `Band.Max` under Relaxed. Value only moves in whole circles, so the tests step one circle at a time and check the state flips exactly when Value first reaches the threshold.

Notes for docs (GAME_RULES not edited; please add):
- `Oven.GoldenBand` is the Bake band after difficulty scaling, clamped to [0.35, 0.93] (Under start and Burnt start) so Relaxed + Oven light cannot overlap Burnt or divide by zero. Under Relaxed + light this shifts the band centre, and Stage's Golden start equals the clamped Min.
- `MixModel.ToughMaxScore` = 30: a Tough bowl (Value >= max(0.90, Band.Max)) never scores above 30. Score therefore jumps from about 52 at 0.899 to 30 at 0.90. WP-J `WhiskModel` should use the same cap for consistency (not checked here).
- Bowl Smooth range 0.78 to 0.90 fills a gap in the rules table.

Verification: `dotnet build` 0 warnings 0 errors; `dotnet test` 233 passed; headless smoke `SMOKE OK (248 checks)`.
