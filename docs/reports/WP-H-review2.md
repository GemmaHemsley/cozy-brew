# WP-H review, round 2 (commit ccb43f1)

Checked: `dotnet build` 0 warnings / 0 errors; `dotnet test tests/CozyBrew.Tests` 115 passed. Read the full diff of ccb43f1 against docs/ARCHITECTURE.md, docs/CONTRACTS.md, docs/GAME_RULES.md and the csproj.

## Verdict: APPROVE

Blocker 0, Should fix 0, Nit 3.

## Round 1 resolution
- B1 resolved: docs/ARCHITECTURE.md:86-101 has the "Stations" section (flow, layering, one shared Oven, art, folders). Matches CONTRACTS names (StationSession, StationShell, StationStepScore, StirTracker, DayOven, PastryStock).
- B2 resolved: `FinalScore` in CoffeeOrderRun and BakeryOrderRun (CONTRACTS.md ~353, ~408); no `OrderScore {` property remains (grep). Only the static class `OrderScore` is left (CONTRACTS.md:270).
- B3 resolved: `ToppingKind { Dust, Drizzle, Streusel, Berries }`; ToppingsFor lists per pastry; one scored topping per order, so Top is one StepResult; Cake = Berries with frosting cosmetic; GAME_RULES.md:134 agrees (berries 6, streusel 5, `PlaceHitRadius` 0.15, normalised units). The old `PlaceHitRadiusPx` and cake-frosting spot count are gone from the docs.
- B4 resolved: StationSession and OrderTab moved to `scripts/stations/session/` (CONTRACTS.md:222, 485, 491); the csproj globs (lines 29-30) cover only `logic/**` and `integration/**`; ARCHITECTURE.md:97 states the rule. No contradiction left with the "Godot-free folders" sentence at CONTRACTS.md:210.
- S1 resolved: Oven.Waiting/Enqueue/InsertFromWaiting/Pulled, BakeSlot.OrderId, MixStation.Mixed; OvenStation.Setup lost the callback; ownership consistent (WP-O calls Enqueue on Mixed, Pulled links by OrderId).
- S2 resolved: StirTracker in WP-I core, referenced by WhiskModel and MixModel. Per-circle constants stay separate (0.08 Whisk, 0.06 Mix) and match GAME_RULES.md:123, 130.
- S3 resolved acceptably: GAME_RULES.md ~141 reconciles the special rule (stock-bounded, made to order, decrements stock).
- S4 resolved: explicit "Supersedes" bullet in GAME_RULES.md ~139.
- S5 resolved in contract (StationArt.cs to WP-L, Order tab to WP-O, StationStepScore conversion). The PHASE2_PROMPTS WP-L text is still stale, as the report discloses; the contract is declared authoritative.
- S6, S7 resolved: `StepResult.Of`, `Difficulty.ScaleRadius`, Pull tiger end not scaled, one oven slot per batch, slow-factor wording.

No new name clashes found: `Mixed`, `Pulled`, `Waiting`, `WaitingItem`, `FinalScore`, `StirTracker` do not collide with each other or with existing global types (grep of scripts/). Constants named in GAME_RULES match those used in CONTRACTS.

## Nit
- N1. docs/GAME_RULES.md:134 and CONTRACTS.md (ToppingModel.Click comment): `PlaceHitRadius` 0.15 is "about 4 px on the 16 px sprite", but 0.15 x 16 = 2.4 px (4 px would be 0.25). A WP-K test or WP-N layout built from either number will disagree. Pick one (0.25 or "about 2 px").
- N2. docs/GAME_RULES.md ~142: the old "Specials (original text)" bullet is kept right after its replacement, so the file still states the contradictory rule (made to order, does not use stock). Delete it or mark it "superseded, do not implement" to stop a builder reading it as current.
- N3. docs/CONTRACTS.md ownership/WP-I section: the WP-I prompt in docs/prompts/PHASE2_PROMPTS.md does not list StirTracker, and the WP-L prompt still omits StationArt.cs. Both are disclosed in the WP-H report; consider adding a one-line note at the top of each prompt so the wave-2 builder sees it without reading CONTRACTS first.
