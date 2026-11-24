# WP-H review (phase 2 station contracts, rules, art keys)

Reviewed `git diff main...wp-h` (82d768d, 056b84c) against docs/prompts/PHASE2_PROMPTS.md (WP-H and WP-I..WP-O).
Checked: `dotnet build` 0 warnings / 0 errors; `dotnet test tests/CozyBrew.Tests` 115 passed; all 93 `StationArtKeys.Assets` paths exist and every PNG size matches (script, not committed); every `StationArtKeys` constant has an `Assets` entry; no type-name collisions with existing global types.

## Verdict: CHANGES REQUESTED

Blocker 4, Should fix 7, Nit 5.

## Blocker

**B1. docs/ARCHITECTURE.md has no "Stations" section; the report claims it does.**
`git diff main...wp-h --stat -- docs/ARCHITECTURE.md` is empty and `grep -c Stations docs/ARCHITECTURE.md` is 0. docs/reports/WP-H.md says "`docs/ARCHITECTURE.md` (appended)", and the CONTRACTS ownership row (docs/CONTRACTS.md, Phase 2 ownership table) names it. This is a required deliverable ("Done when" and the Goal item 4). Every package prompt WP-I..WP-N starts with "docs/ARCHITECTURE.md (section 'Stations')", so each builder reads a section that does not exist. It also means consistency between ARCHITECTURE, GAME_RULES and CONTRACTS could not be checked. Failure: wave 2 agents start with no layering/folder/tick-flow guidance.

**B2. Contract code does not compile: `OrderScore` property shadows the `OrderScore` type.**
CONTRACTS Phase 2, WP-J `CoffeeOrderRun` (`public double OrderScore { get; }`) and WP-K `BakeryOrderRun` (`public double OrderScore { get; }`), while WP-I defines `public static class OrderScore` with `Compute`. The property's type is `double`, not `OrderScore`, so the "Color Color" rule does not apply. Inside those classes `OrderScore.Compute(Steps, Results)` binds to the property and fails with CS1061. WP-J/WP-K builders must guess a rename. Fix: rename the property (`Score` or `FinalScore`) or the static class (`OrderScoring`), and update the WP-O text that consumes it.

**B3. Cake topping is not expressible in the WP-K contract.**
GAME_RULES "Top" says Cake = frosting + berries (place), with `PlaceSpotCount` cake frosting 1 and cake berries 6. CONTRACTS WP-K has `enum ToppingKind { Dust, Drizzle, Streusel, Frosting }` (no berries kind), `PastryRecipes.ToppingsFor` returns a list for Cake ("Frosting then Streusel-style berries (Place)", a comment that contradicts the enum), `BakeryOrderRun.Steps` is exactly Mix, Bake, Top (one `StepResult` for Top), and `ToppingModel` takes a single `ToppingKind`. Nothing says how two toppings become one Top score, which kinds use `Place`, what units `Spots`/`Click(Pt)` use (rules say 4 px at 1x, the WP-K prompt says normalised coords), or how many spots Streusel vs Frosting vs berries have. WP-K cannot write the Place tests or ToppingsFor without inventing the design; WP-N cannot lay the screen out. Fix: add `Berries` (or a `Place` kind plus a `PlaceSet`), say Cake's Top = mean of two sub-scores (or only one), and fix `Spots` units (normalised, with hit radius expressed in the same unit or converted by the screen).

**B4. `scripts/stations/integration/**` glob will break `dotnet test` the moment WP-O adds `StationSession`.**
CozyBrew.Tests.csproj (new line 29) compiles the whole `integration/**` folder into a project with no Godot reference, and the WP-O contract (CONTRACTS "WP-O", last code block) puts `public partial class StationSession : Node` in `scripts/stations/integration/`. `Node` does not exist there, so the test project fails to build at wave 5. Fix before WP-O: move `StationSession` to e.g. `scripts/stations/ui/session/` (and add it to WP-O ownership), or change the glob to a Godot-free subfolder (`integration/logic/**`). CONTRACTS line "Godot-free folders (... `scripts/stations/integration/**`...)" also contradicts "Godot-free unless noted".

## Should fix

**S1. The Mix to Oven hand-off (and Oven waiting list) is missing from the WP-N/WP-O contracts.**
`MixStation.Setup(MixModel)` has no callback to deliver a finished mix, and `OvenStation.Setup(Oven, Func<ItemId,double,bool> onPulledToTop)` has no source for the "waiting raw items at waiting_*" that the WP-N prompt says the player drags into slots. `Oven.Insert(slot, pastry, mixQuality)` exists but nobody calls it from a defined flow. Also `BakeryOrderRun` never refers to an Oven slot, so how the Bake `StepResult` for an order is matched to the slot that was pulled is undefined. WP-N and WP-O will each invent this. Add a shared `BakeryBench`/waiting-queue type (Godot-free, WP-K) or an `onMixed` callback.

**S2. Whisk and Mix stir duplicate logic across WP-J and WP-K; constants differ.**
CONTRACTS WP-J `WhiskModel` says "same maths as MixModel stir" but they live in different packages built in parallel (wave 3) with different constants (`WhiskPerCircle` 0.08 vs `StirPerCircle` 0.06, GAME_RULES Whisk/Mix). Circle-counting with roundness is the trickiest bit of logic. Put a `CircleTracker` (Sample(pos, centre), FullCircles, Roundness) in WP-I core with tests, and have both models use it.

**S3. Specials rule contradicts the existing rules.**
GAME_RULES "Specials" says pastry specials (and "warm cookie"/"extra golden" styles) are made to order and bypass stock. Existing rules (GAME_RULES lines 36-37, 56) say special = any unlocked ItemId only (no variants) and "a pastry is only ordered while stock remains: the schedule never contains more orders of a pastry than DayPlan stock". So a special croissant with 0 stock is never ordered, and the style variants do not exist in `DayPlan.IsSpecial`. The new text is neither flagged in the report as a conflict nor reconciled. `OrderRouting.For(ItemId, bool isSpecial)` is therefore underspecified (what is a special cookie vs a stock cookie when stock exists?). Add a conflict entry and a precise rule (e.g. special pastry is always made to order and exempt from the stock cap, which needs a change to the spawner that WP-O does not own).

**S4. Existing rule "pastries have accuracy 1.0" (GAME_RULES lines 48, 64) is silently superseded.**
The new text changes stock pastries to feed `quality/100` (default 75). This lowers every pastry tip, affects `CafeEconomySimulationTests` and the day-1 ceiling (49.4) documented in GAME_RULES line 84, and is only noted as P2 in the report. The existing lines are left in place, so the file now states both. Add a one-line cross reference at the old rules or an explicit "supersedes" note, and tell WP-O to update the simulation tests (WP-O's file list has no `CafeEconomySimulationTests`).

**S5. WP-L ownership mismatch.**
CONTRACTS ownership table and WP-L section give WP-L `scripts/stations/StationArt.cs` and `StationStepScore`, but the WP-L prompt's OWN list (docs/prompts/PHASE2_PROMPTS.md, WP-L) omits `StationArt.cs` and says "must NOT edit anything else". Also the prompt says `Finished` carries StepResults while the contract uses `StationStepScore(string, double)` (documented in the report, but the prompt was not updated, and WP-O/M/N prompts do not mention the conversion). Also `StationShell.Tab.Order` has no owning screen anywhere (WP-M/N own the other five); say who fills it (WP-L placeholder or WP-O). WP-L does not depend on WP-I types (confirmed: all widget signatures use doubles/Vector2), but it does need `StationArtKeys` and the missing layout.json (known, C1).

**S6. Tamp ring / pour / drizzle difficulty scaling is undefined.**
`Difficulty.Apply` only takes a `Band`. Upgrades widen "Tamp bubble ring radius", but `TampModel.RingRadius` is a radius, not a band, and the Pour/Drizzle hit radii have no scaling rule. State the mapping (e.g. `Apply(StepId.Tamp, new Band(-r, r)).Max`) or add `Difficulty.ScaleFor`-based guidance. WP-J tests "Relaxed x2" cannot be written for these steps otherwise. Also `StepResult.Of` is referred to in the comment on `StepResult` (clamped helper) but is not in the signature.

**S7. WP-I/J/K buildability: mostly fine, remaining gaps.**
WP-I can be built and tested from the contract alone (Band, Meter, TracePath, OrderScore, StarRating, Difficulty are all specified with edge behaviour). Gaps: `Meter` slow factor semantics (rate x slowFactor above slowFrom; the WP-I prompt says "halves/slows"); `Band` positional record with swap-on-construct needs a custom ctor (fine, but say "primary constructor normalises"); `Difficulty` has no entry for Pull/Pour/Mix/Top (just week scale: fine, state it). WP-J: Pull `Window` base values are in GAME_RULES (25..30) but `Window` is a `Band` of seconds and `Difficulty.Apply` would widen it around its centre (shifting the tiger end?) which is not stated. WP-K: `BatchBake.Quality` "40% bake / 30% mix renormalised" vs `Oven.Pull` needing a `BakeSlot` for the batch; the contract has no way for `BatchBake` to take the bake score from an Oven slot except `SubmitBake(StepResult)` (OK) but where `BatchSize` pastries occupy slots (1 slot or 4?) is unspecified.

## Nit

**N1.** GAME_RULES Common table: "floor `MinBandScale` 0.60 (reached in week 8)". With `WeekOf` zero-based and a linear 5% of base width, the floor is hit at week index 8 (the ninth week, day 57). Say "week index 8" to avoid an off-by-one in tests.
**N2.** `TampRingRadiusPx` 3.5 and `BubbleDriftPxPerSecond` 6 give half-pixel positions; the pixel rule is satisfied only if the screen rounds when drawing. Say "round when drawing" in the WP-M contract.
**N3.** `StationArtKeys.MeterTimerQuarter` maps to file `meters__timer_25%.png`; a literal `%` in a resource path is legal in Godot but easy to mangle by URI-style tooling. Consider noting it in the art manifest (the key itself is fine).
**N4.** CONTRACTS `BakeSlot` is shown with fields and the text below says it is really properties; just show properties.
**N5.** Header text in CONTRACTS ("Written by WP-H ... a one-line deviation") claims the csproj edit is one line; it is two globs (acceptable, but update the wording). docs/reports/WP-H.md's "Files added" also lists ARCHITECTURE.md, which is untrue (B1).

## Checked, no finding
- Scope: only the prompt's owned docs plus the csproj (disclosed, C3) changed; `.import` files for the art pack are consistent with how the repo already tracks them (243 tracked). No gameplay code.
- ArtKeys.cs: constants in a separate `StationArtKeys` class so `FoundationSmoke` (reflects over `ArtKeys` constants) is unaffected; palette/art conventions unaffected; `Assets` is Godot-free and compiles into the test project. Pitcher shell constants (56x72) are documented as not matching the shipped 42x48 sprites (known art issue).
- No existing rule text was edited (additions only), per the WP-H constraint; the conflicts above are about unreconciled overlaps.
- Known issue not re-flagged: missing layout.json and the other absent sprites (docs/reports/WP-H.md C1).
