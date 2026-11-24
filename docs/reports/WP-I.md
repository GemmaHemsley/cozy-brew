# WP-I report: station core logic

## Summary
Godot-free building blocks for all stations, in `scripts/stations/logic/core/`: Pt, StepId, Stars, StationUpgrade, StepResult (`Of` clamps), Band, Meter (Add/Reset/Stop/ScoreOf), TracePath, StirTracker, OrderScore, StarRating, Difficulty (incl. `ScaleRadius`, `Default`). Built to the contract (which wins over the prompt), constants named per GAME_RULES.

## Files added/changed
- `scripts/stations/logic/core/`: Band, Difficulty, Meter, OrderScore, Pt, Stars, StarRating, StationUpgrade, StepId, StepResult, StirTracker, TracePath (.cs)
- `tests/CozyBrew.Tests/StationCoreTests.cs`, `StationCoreStirTests.cs`
- `docs/reports/WP-I.md`

## How verified
- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test tests/CozyBrew.Tests`: Passed 161, Failed 0 (46 new).
- Headless smoke: `SMOKE OK (248 checks)` (no new smoke suite: pure logic, nothing Godot to exercise; the prompt asks only for the existing smoke to stay green).

## StirTracker semantics (defined here)
- `Sample(pos, centre)`: angle = atan2 around centre. Delta vs previous sample is wrapped to (-pi, pi]. |delta| > `maxStep` (0.5 rad) is a jump: ignored, but the reference angle moves. Samples at the centre (radius ~0) are ignored.
- Direction: the first accepted movement fixes it (clockwise or anticlockwise both count). Movement the other way subtracts progress (floor 0; at 0 the direction flips), so scrubbing back and forth never completes a circle.
- A circle completes when accumulated forward angle reaches 2 pi (remainder carries over). `FullCircles++`.
- Roundness of that circle = clamp(1 - 2 x stddev(r) / mean(r)) over the radii sampled during it: 1 for constant radius, 0 when radius varies by half its mean. `Roundness` is that of the last completed circle (0 before the first).
- `Value` = sum(perCircle x roundness), clamped 0..1. `Reset()` clears everything.
- Caller must sample often enough that angular steps stay under `maxStep` (at 60 fps, up to about 30 rad/s).

## Other choices
- `Band` is a hand-written readonly record struct (not positional) so the constructor can swap reversed args; there is no `Deconstruct`.
- `Band.Scale` with NaN factor behaves like factor <= 0.
- `Difficulty.WeekOf` treats day < 1 as week 0. Floor is hit exactly at week 8.
- `TracePath` with an empty ghost: Coverage 0, Spill 1 (if samples), MeanDistance 0. O(ghost x samples); fine for tens of points and a few hundred samples.
- `OrderScore.Compute` also clamps each score to 0..100 defensively; a duplicate in `required` is treated as one step.
- `Meter` swaps min/max if reversed; `Reset(value)` clamps.

## Deviations from the contract
None.

## Needs from other packages
None.

## Open questions
- Is Pull's "shot window shift" applied by WP-J (as the contract note says)? `Difficulty` only provides `Apply` on the nominal band.

## Ideas for later
- Optional spatial grid in TracePath if sample counts grow.
- `StirTracker` could expose current-circle progress (0..1) for a UI ring.

## Review fixes
- Should-fix 1: the Latte worked example is now a per-step theory (each of Grind/Tamp/Pull/Steam/Pour zeroed in turn, total must drop by exactly that weight) plus a distinct-scores any-order test.
- Should-fix 2: `Weights_match_rules` is a theory over all nine weights (including Mix 30, Top 30); a second test checks the count and that `Weights` is not a mutable dictionary.
- Nits: removed unused `_day` in `Difficulty`; `OrderScore.Weights` is now wrapped in `ReadOnlyDictionary`; `TracePath.Spill` documented (empty ghost with samples = 1, plus the O(ghost x samples) per-read cost) and tested; `Meter.Tick` documents that the slow-zone rate is chosen from the value at the start of the tick, with a test using one large dt crossing slowFrom.
- Left alone: Band positional-record/`with` bypass, Band.Scale(Infinity).
- Committed the previously untracked `.uid` files.
- Verified: `dotnet build` 0 warnings / 0 errors; `dotnet test` 177 passed; headless smoke `SMOKE OK (248 checks)`.
