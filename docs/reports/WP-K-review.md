# WP-K review (bakery logic)

Verdict: **APPROVE** (0 Blocker, 2 Should fix, 4 Nit)

Checked: `git diff main...wp-k` (21 files, one commit), every changed source and test file in full, CONTRACTS WP-K, GAME_RULES Stations (Bakery, Prep vs to-order), PHASE2 WP-K prompt. `dotnet build`: 0 warnings, 0 errors. `dotnet test tests/CozyBrew.Tests`: 228 passed, 0 failed.

Scope: only owned paths plus `docs/reports/WP-K.md` and `.uid` files. No `using Godot` in `scripts/stations/logic/bakery` or `PastryRecipes.cs`. Contract signatures match (Insert, Enqueue, InsertFromWaiting, Pulled, Pull with out, Tick, Paused, SpeedMultiplier, AnyAlmostDone, GoldenBand, Clear; MixModel, ToppingModel, BakeryOrderRun, BatchBake). Constants match GAME_RULES: thresholds 0.35/0.64/0.93, band 0.64-0.82, 20 ramp / 100 / 50 at 0.93 / 10 burnt, 0 raw, AlmostDone 0.60, bake times 60/75/40/120, recipes (all four lists match, in rules order), StirPerCircle 0.06, band 0.55-0.78, StirFalloff 0.25, ToughFrom 0.90, dust 0.60-0.85 / 0.30, drizzle radii 0.08/0.14, PlaceHitRadius 0.25, penalty 5, spot counts 5/6, PrepOvenSpeed 4, BatchSize 4. Oven behaviour verified in code: three independent slots, Insert into occupied or out of range returns false, Pull of empty returns null and fires nothing, Paused and dt<=0 are no-ops, Pulled fires after the slot is cleared and carries OrderId, Enqueue rejects non-pastries. BatchBake weighting (Mix 30 / Bake 40, renormalised) and BakeryOrderRun step order and FinalScore are correct and tested.

## Blocker
None.

## Should fix

1. `scripts/stations/logic/bakery/Oven.cs:~112-121` (`Tick`): the substep loop `while (left > 0) { step = min(left, 1); left -= step; ... }` never terminates for `dt = double.PositiveInfinity` or any dt >= ~1e16 (`left - 1 == left`), and takes ~N iterations for dt = N seconds (1e9 gives a multi-second freeze). The substepping buys nothing: `Elapsed` is clamped to `Seconds` and `Stage`/`Score` are pure functions of `Fraction`, so a big dt can never skip Burnt anyway. Failure: WP-O feeds `Tick(delta * speed)` after a long app suspend or a bad timestamp, and the game hangs. Fix: drop the loop and do `s.Elapsed = Math.Min(s.Seconds, s.Elapsed + dt * SpeedMultiplier)`, or clamp `left` to the longest `Seconds` first. Also reject `double.IsNaN`/infinite SpeedMultiplier. Add a test with `Tick(double.PositiveInfinity)` and `Tick(1e300)`.

2. `scripts/stations/logic/bakery/Oven.cs:~28-31` (`BakeSlot.Stage`) vs `ScoreAt`: Stage uses the fixed `GoldenFrom` 0.64, but with the Oven light the scoring band starts earlier (0.6175). Failure: with the light, pulling at fraction 0.62 shows stage Under (UI sprite and label) but scores 100; with Relaxed + light the mismatch is larger (band min clamps to 0.35 while stage stays Under until 0.64, so a "raw/under" slot scores 100). The WP-N/O UI will show the wrong stage for the scored state. Either derive Golden from `GoldenBand.Min` (needs the slot to know the oven's band) or document that Stage is cosmetic and the UI must use `ScoreAt`. Decide before WP-N.

## Nit

1. `tests/CozyBrew.Tests/BakeryOrderRunTests.cs:~55-60` (`Batch_occupies_one_oven_slot`): asserts only that one `Insert` fills one slot, which is true for any Oven. It does not test BatchBake. Delete it or move the "one slot" rule to a WP-O integration test.
2. `scripts/stations/logic/bakery/MixModel.cs:~44-47` and `BakeryMixTests.cs` (`Bowl_state_thresholds`): the Smooth range 0.78-0.90 (report deviation) and the exact boundaries 0.20, 0.55 and 0.90 are not asserted, and Tough under Relaxed (`ToughStart = max(0.90, Band.Max)`) is untested.
3. `MixModel.cs:Finish` (`ToughMaxScore` 30): judged acceptable (falloff alone gives 52 at 0.90, which is not "low"), but it makes the score jump from about 52 at 0.899 to 30 at 0.90. Record it in GAME_RULES (and check WP-J `WhiskModel` "score as Tough" uses the same cap, for consistency).
4. `scripts/stations/logic/bakery/BatchBake.cs:~12` ignores `rng` (`_ = rng`), and `Oven.Enqueue` has no capacity limit. Harmless now. `Oven.GoldenBand` clamp to [0.35, 0.93] is a sound guard (avoids overlap with Burnt and division by zero) but shifts the band centre under Relaxed + light, and the clamp is not documented in GAME_RULES.

## Deviations judged
- Bowl Smooth 0.78-0.90: fine, fills a gap in the rules table.
- Tough cap 30: fine, see Nit 3.
- GoldenBand clamp: fine, see Nit 4 and Should fix 2.
