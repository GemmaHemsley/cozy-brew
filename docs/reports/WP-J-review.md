# WP-J review (coffee bar logic)

## Verdict: APPROVE

Blockers 0, Should fix 3, Nit 5. `dotnet build`: 0 warnings, 0 errors. `dotnet test tests/CozyBrew.Tests`: 216 passed. I did not run the headless smoke test.

Checked:
- **Ownership:** the diff touches only `scripts/stations/logic/coffee/**`, `scripts/data/DrinkSteps.cs`, `Coffee*Tests.cs`, `.uid` files and the WP-J report.
- **Godot-free:** no `using Godot`.
- **Contract:** signatures match `docs/CONTRACTS.md`. The extras are additive and listed in the report.
- **Constants:** every GAME_RULES number I checked matches a named const.
  - Grind: 2.4 g/s, slow factor 0.4 above 16 g, cap 22, band 17.5..18.5.
  - Tamp: 0.45/s, band 0.62..0.80, ring 3.5, level 9 px, thresholds 70/40.
  - Shot: dark end 8 s, window 25..30, dose shift 1.5 s/g from 18, Uneven -3, Channel -6, flicker from 12 s one frame in 4, cup fill `floor(4 x t / tigerEnd)` clamped to 4.
  - Steam: start 5 C, +3.2 C/s, band 55..65, scald 75, stretch below 0.2 adds 0.12 cm/s, bubbly below 0.05 halves the foam score, targets 1.0/1.0/0.5, extra foam +0.5, 50/50 weights.
  - Whisk: 0.08 per circle, band 0.55..0.78, clumped from 0.9.
  - Pour: milk visible from 50% fill, hit radius 0.12, spill radius 0.20.
  - Falloffs: all as in GAME_RULES line 101.
- **DrinkSteps:** the table matches GAME_RULES, including Iced coffee = Grind, Tamp, Pull.
- **Sequencing:** `CoffeeOrderRun` rejects out-of-order and post-done submits. The dose and tamp quality feed the Shot. The FinalScore worked example is correct: (15x100 + 20x50 + 25x80)/60 = 75.
- **Determinism:** only the tamp wobble draws randomness, through the injected `Random`.
- **Pull window:** the Pull band is scaled about its own centre and then shifted, and the tiger end is not scaled, as the contract says.

## Blocker
None.

## Should fix

1. `scripts/stations/logic/coffee/SteamModel.cs:80` (`if (Depth < BubblyDepth) _bubbly = true;`). Bubbly is latched forever by a single tick below 0.05.
   - Scenario: the player steers with the mouse in the 0.05..0.2 stretch zone and the wand dips to 0.04 for one frame. The foam score is permanently halved, so a perfect latte caps at 75.
   - The rule only says that depth below 0.05 is bubbly.
   - `State` also reports Bubbly after Release, and in preference to Cold or Silky.
   - Suggest keeping the latch (it is an acceptable design) but making it need a meaningful amount of bubbly time or foam, for example accumulating bubbly foam cm and applying the factor in proportion, or at least documenting it in GAME_RULES. Open question 3 in the report already flags this.

2. `tests/CozyBrew.Tests/CoffeeMilkModelsTests.cs:128-133` (`Pour_radii_scale_with_difficulty`). The test is vacuous. It only asserts that the score is in 0..100, and its own comment says "just must not crash".
   - Scenario: `ScaleRadius` is removed from `PourModel`'s constructor and every test still passes.
   - Fix: compare a point at a distance between 0.12 and 0.24 from the ghost at 1x and at Relaxed. The score must be higher under Relaxed.

3. `tests/CozyBrew.Tests/CoffeeEspressoModelsTests.cs:128`, `:136-140`, and `TampModel.QualityOf` has no direct test.
   - Missing: the 70/69.99 and 40/39.99 boundaries of `TampModel.QualityOf`, the exact 1-in-4 flicker ratio, and `StreamFrame` (never asserted).
   - Scenario: the flicker test passes if the Blonde frame appears even once, so flicker on 1 frame in 2 would not be caught.
   - Scenario: changing `>= 70` to `> 70` in `QualityOf` would not be caught.

## Nit

1. `scripts/stations/logic/coffee/TampModel.cs:30` and `:33-36`. With Relaxed (x2) the ring radius is 7 px, which is larger than the 4.5 px level half-size, so the bubble can never leave the ring and the level score is always 100.
   - Consider clamping the ring to the level (for example `Math.Min(ring, LevelHalfSize)`) or accept it as intended for Relaxed mode.
   - Also, the worst possible tilt (corner, 6.36 px) gives a level score of about 52, so tilt alone can never produce Channel. That is consistent with the rules, but the "Channel needs both bad" test relies on low pressure.

2. `scripts/stations/logic/coffee/TampModel.cs:12`. The wobble draws one random number per Tick, so the path depends on the dt sequence as well as the seed. Same seed with a different frame rate gives a different path. This is acceptable, but note it for the screen package: tests and replays must use a fixed step.

3. `scripts/stations/logic/coffee/CoffeeOrderRun.cs:16`. A null `rng` only fails (NRE) when the Tamp step starts, and for a Matcha or Cocoa run it never fails. Add an early `ArgumentNullException`.

4. `scripts/stations/logic/coffee/SteamModel.cs:78`. `State` is Silky whenever the temperature is in or above the band and the wand is deep, even with 0 foam. This is cosmetic only.

5. `scripts/stations/logic/coffee/CoffeeOrderRun.cs:42`. Submit does not check that the model was finished. `Grind.Grams` is used as the dose even if `Grind.Finish()` was never called, which leaves `Holding` true on the model. Harmless, but the screen WP should always call Finish.

## Judgement on the report's open questions
1. Tamper widening the pressure band as well as the ring: **accept**. Core `Difficulty.Apply` is the only API, and the upgrade is a stated difficulty relief. If it is meant to cover only the ring, that would need a core change.
2. Foam band half-width 0.1 cm: **accept**. It gives a 0.2 cm green window, which is 1.7 s of stretching at 0.12 cm/s. That is tight but doable, and it scales with the Thermometer clip and Relaxed. Note the cocoa target (0.5 cm) takes about 4 s of stretching, and the ~60 C target takes about 17 s, so foam and temperature fit together.
3. No extra scald penalty: **accept**. A temperature score of 33 at 75 C is already harsh enough. The latch on Bubbly is covered by Should fix 1.
4. Clumped whisk scored by the plain band falloff: **accept**. It matches GAME_RULES (`StirFalloff` applies). At 0.9 the score is about 52 and at 1.0 about 12.
5. Pour fill 0.2/s, steer speed 14 px/s, ghost shapes: **accept**. They are named constants and the ghost fit and trace tests pass.
