# WP-I review

Verdict: **APPROVE** (0 blockers, 2 should-fix, 5 nits)

Checked: diff main...wp-i (15 files, all inside scripts/stations/logic/core/**, StationCore*Tests.cs, docs/reports/WP-I.md, so ownership is respected). No `using Godot` under scripts/stations/logic. `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 161 passed. Every contract signature, constant and edge behaviour was compared with docs/CONTRACTS.md WP-I and GAME_RULES "Stations" (Band swap/scale, Meter slow/clamp/dt<=0/ScoreOf, TracePath, StirTracker, OrderScore weights and throws, StarRating, Difficulty, ScaleRadius, StepResult.Of): all match. I did not run the headless smoke test.

## Blocker
None.

## Should fix
1. tests/CozyBrew.Tests/StationCoreTests.cs, Order_latte_worked_any_order: all steps except Pour score 100 and Pour scores 0, so the test only proves Pour = 20 of 100. A wrong weight for Grind/Tamp/Pull/Steam (e.g. Pull 20 and Steam 25) still passes. Failure scenario: a weight typo that keeps the Latte total at 100 ships unnoticed. Use distinct scores per step (the Espresso test does this; the Latte one should too).
2. Same file, Weights_match_rules asserts only Grind, Bake and Count. Whisk/Mix/Top/Tamp/Pull/Steam/Pour are unchecked, and Mix 30 / Top 30 (the bakery) have no weight test at all. Add a theory over all nine values.

## Nit
1. scripts/stations/logic/core/Difficulty.cs:11,15: `_day` is written but never read (dead field).
2. scripts/stations/logic/core/Band.cs:4: not a positional record, so there is no `Deconstruct`, and `band with { Min = 9, Max = 1 }` bypasses the swap and can create an inverted band. Contract shows the positional form. Low risk; a doc comment would do.
3. scripts/stations/logic/core/Band.cs:25: `Scale(double.PositiveInfinity)` gives half = Infinity and a Band of (-Inf, +Inf) when Width > 0, but NaN when Width == 0 (0 x Inf). Unlikely input; could clamp.
4. scripts/stations/logic/core/TracePath.cs:44: Spill returns 1 when the ghost is empty and there are samples. The contract is silent and no test covers it. Coverage/MeanDistance/Spill are O(ghost x samples) on every property read; if a model reads Score each frame while tracing, that can add up (still fine at ~100 x ~600). Cache or document.
5. scripts/stations/logic/core/OrderScore.cs:7: `Weights` is a mutable Dictionary exposed as IReadOnlyDictionary, so a caller can cast and mutate shared static state. Also Meter slow-zone tests do not cover a single large dt crossing slowFrom (the rate is chosen by the value at the start of the tick, so it jumps at the old rate); behaviour is acceptable but undocumented.
