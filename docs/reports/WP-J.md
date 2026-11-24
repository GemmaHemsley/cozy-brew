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
- `dotnet test tests/CozyBrew.Tests`: Passed 216, Failed 0 (101 new Coffee tests included in that total).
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
