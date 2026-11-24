# WP-J report: coffee bar logic

## Summary
Godot-free models for every coffee step plus a sequencer: `DrinkSteps`, `GrindModel`, `TampModel`, `ShotModel`, `SteamModel`, `WhiskModel`, `PourModel`, `CoffeeOrderRun`, and enums `TampQuality`, `StreamStage`, `SteamState`, `PourPattern`. Every GAME_RULES number is a named public const on its model. Randomness only through the injected `Random` (only the tamp wobble uses it). Core was not touched.

## Files added/changed
- `scripts/data/DrinkSteps.cs`
- `scripts/stations/logic/coffee/`: GrindModel, TampModel, ShotModel, SteamModel, WhiskModel, PourModel, CoffeeOrderRun, TampQuality, StreamStage, SteamState, PourPattern (+ `.uid` files)
- `tests/CozyBrew.Tests/CoffeeDrinkStepsTests.cs`, `CoffeeEspressoModelsTests.cs`, `CoffeeMilkModelsTests.cs`, `CoffeeOrderRunTests.cs` (+ `.uid`)
- `docs/reports/WP-J.md`

## How verified
- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test tests/CozyBrew.Tests`: Passed 216, Failed 0 (39 new Coffee tests included in that total).
- `"$GODOT" --headless --path . --import` then `SmokeTest.tscn`: `SMOKE OK (248 checks)`.

## Deviations from the contract
- Contract wins over prompt as instructed: `WhiskModel` uses `StirTracker(WhiskPerCircle)`; shot `Window = Difficulty.Apply(Pull, 25..30)` then dose/tamp shift, `TigerEnd` unscaled; radii via `ScaleRadius`; results via `StepResult.Of`.
- Extra public members (additive): `TampModel.PressureBand`, `TampModel.QualityOf(score)` (static), `WhiskModel.Clumped/FullCircles`, `PourModel.IsFull`, `SteamModel.FoamTargetCm` table, `CoffeeOrderRun` ctor throws for pastries.
- `Steer(dx, dy)` sets this frame's input (clamped -1..1) and is consumed by the next `Tick`; call it every frame while a key is held. Mouse "nudge" is the caller's job (convert to -1..1).
- `ShotModel.Stage` includes the Channel flicker (on a flicker frame it returns Blonde); `Flickering` is the state flag (Channel and Elapsed >= 12).
- `CoffeeOrderRun.Current` returns the last step once done (does not throw); `FinalScore` throws `InvalidOperationException` until done. The run takes dose from `Grind.Grams` and tamp quality from the submitted Tamp score (`TampModel.QualityOf`), so it works even if the UI submits without calling `Finish`.

## Needs from other packages
None.

## Open questions (my constants where GAME_RULES is silent)
1. Tamp pressure band uses `Difficulty.Apply(Tamp, ...)`, so the Levelling-tamper upgrade also widens the pressure band, not only the ring. Core cannot give week shrink without the upgrade; acceptable?
2. Foam band half-width `FoamToleranceCm` 0.1 (rules give only the 0.5 cm falloff); also scaled by `Apply(Steam)` (so the Thermometer clip widens it).
3. Scald (> 75 C) has no extra penalty beyond the temperature falloff (33 at 75 C). Bubbly is latched once any foam was made at depth < 0.05.
4. Whisk "clumped, score as Tough": Mix's Tough scoring is WP-K's; I use the plain band falloff (0.9 scores about 52).
5. Steer speed 14 px/s, wobble turn rate 4 rad/s, pour fill 0.2 per second (5 s cup), start depth 0.5, ghost shapes (Blob spiral, heart curve, tulip cups, rosetta leaves scaled to radius 0.85) are my choices, all named constants.

## Ideas for later
Pour ghosts could be authored art-driven; a `Tamp` auto-centre assist for Relaxed mode; expose a `Stage` without flicker for the cup sprite.

## Review fixes

All 3 Should-fix findings and two nits addressed. Build 0 warnings/0 errors; `dotnet test` 221 passed (was 216); headless smoke `SMOKE OK (248 checks)`.

1. **SteamModel Bubbly** (`scripts/stations/logic/coffee/SteamModel.cs`): the permanent latch is gone. The model tracks foam made while depth < 0.05 and exposes `BubblyFraction` (bubbly foam / total foam). Foam score = foam x (1 - 0.5 x fraction), so an all-bubbly run still halves it (test kept, now also asserts fraction 1.0) and a one-frame dip scores > 99 (new test). `State` is Bubbly only while holding with the wand currently below `BubblyDepth`. Zero foam now reports Cold instead of Silky.
2. **Pour_radii_scale_with_difficulty** now scores the same trace (ghost offset 0.15, between hit 0.12 and relaxed hit 0.24) under Default and Relaxed and asserts Relaxed is higher, so removing `ScaleRadius` fails it.
3. **Espresso tests**: `QualityOf` at 70/69.99 and 40/39.99; flicker ratio over 64 stream frames is within 0.23..0.27 (1 in 4); `StreamFrame` stays in 0..3 and visits all four frames; a non-Channel shot never shows Blonde while in the tiger window.
4. **Nit**: `TampModel` ctor throws `ArgumentNullException` for null rng (tested). `CoffeeOrderRun` is unchanged, since the Tamp model is built there only when the Tamp step starts; Submit left as is.

Remark (not changed): with Relaxed (x2) the ring radius is 7 px, larger than the 4.5 px level half-size, so the bubble can never leave the ring and level score is always 100. This is accepted as intended for Relaxed mode.

Needs from other packages: the steam screen should read `State` for the bubbly visual (it is now transient) and may show `BubblyFraction`.
