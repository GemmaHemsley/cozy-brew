# WP-O review

Verdict: **CHANGES REQUESTED** (1 Blocker, 4 Should fix, 4 Nit).

Verified: `dotnet build` 0 warnings / 0 errors; `dotnet test tests/CozyBrew.Tests` 331 passed; headless SmokeTest `SMOKE OK (614 checks)`, no ERROR lines. Screenshots WP-O-prep.png and WP-O-order-shell.png looked at (Prep fits, patience strip visible, tabs correct).

## What I checked and found correct
- Scope: only allowed files edited (CafeScreen, PrepScreen, GameState, LoopSmoke, TutorialSmoke, ScreenshotTool one line, integration/, session/, tests, smoke, report). `TipCalculator` untouched; fed `score/100` via `QualityMap` (CafeScreen.cs Serve). No `using Godot;` in `scripts/stations/integration`.
- Old flow: `UseStations=false` keeps BrewPanel; dialogue text is unchanged when stars are None; LoopSmoke/TutorialSmoke pass.
- Chat point: `FriendshipRule.EarnsChatPoint(stars, true)` runs once per Serve, guarded by `Session._served` and `OnSessionFinished`'s `_brewing == v` check; walk-in pastry passes `Stars.None` so never earns it. All customers are regulars (`Customer.Regular` non-nullable), so `true` is right today.
- Walk-in stock: `TryTakePastry` exactly once (CafeScreen.cs:356), `PastryQuality.Take` once (:361); no double decrement; special is also decremented once (P9) and bounded by stock.
- GameState: `OwnedUpgrades` cleared only in `ResetState` (NewGame), kept across `AdvanceDay`; `RelaxedMode` survives NewGame; `PastryQuality`/`DayOven` rebuilt in `ResetDay` after `Day++` so the week is right.
- Oven ticking: `TickDayOven` runs from `CafeScreen.Tick` (every view) and `PrepScreen.Tick` (4x); Café `_Ready` restores speed 1 (CafeScreen.cs:111); Relaxed pause via `OvenPolicy`.
- Event hygiene: `Oven.Pulled` unsubscribed in `Session.Close`, `_ExitTree`, and in `OvenStation._ExitTree`; closed sessions freed on the next Tick, never inside their own signal; CafeScreen/PrepScreen `_ExitTree` close and free. Walkout mid-order goes `Walkout -> BeginLeave -> FreeBrew -> CloseSession` and restores the hint filter. Clock/day end cannot fire while a shell is open (FinishDay needs `_visits.Count == 0`; patience still drains, so the shell always closes).
- `MouseFilter` workarounds are reversible (hint Stop restored in `CloseSession`; shell Ignore set on session's own instance).

## Blocker
1. **Special pastries are effectively unmakeable and the oven is unreachable in the café** (CafeScreen.cs:200-205 patience drain; StationSession.cs Mix/Oven/Top route). Bake 40-120 s at 1x vs patience 42-86 s, plus Mix and Top. Failure: day with Cake as special: customer orders it, player Mixes (~15 s), bakes (120 s), customer walks out at <= 86 s, one cake lost from the case, a walkout counted. The shell is modal, so the player also cannot serve anyone else during the wait. Related: outside a session there is no way to open the oven at all, so a batter left from Cancel/Leave, or a Prep batch still baking when Open starts, burns unseen.
   **Recommended resolution (apply now, WP-O files only):** two small changes, both only for `SessionKind.PastryToOrder`:
   a. In `StationSession.TickDayOven` (or `OvenPolicy.Apply`) run the oven at `Oven.PrepOvenSpeed` (4x, the P7 precedent) while the active session is a PastryToOrder whose batter is mixed and not yet pulled. Bake becomes cookie 10 s, croissant 15, muffin ~19, cake 30.
   b. In `CafeScreen.Tick` skip `v.Patience.Tick(delta)` for the brewing visit while that same session is waiting on its bake (add a `StationSession.WaitingOnBake` bool: `_mixed && Bake result not yet recorded`). Mix and Top time still costs patience, so the tip still rewards speed.
   Why this and not the alternatives: "Top over a case item only" removes Mix/Bake content that WP-J/K built and rewrites the smoke; "pause only" leaves a 120 s dead wait on a modal shell; "4x only" still fails short-patience customers for Muffin/Cake. Both a and b are ~6 lines plus an `OvenPolicy` test. Update GAME_RULES P9 to say made-to-order bakes at 4x and the customer waits. If you prefer not to change patience, a alone is the minimum, but then say so in the report.

## Should fix
1. **Oven alert in the plain café view (open question 2)**: CafeScreen.cs Tick. Minimal indicator: a 10x10 `ArtCatalog` icon (e.g. `icon_clock`, tinted Lamplight, via `ArtCatalog` only) under the clock panel in the HUD layer, `MouseFilter.Ignore`, shown when `_gs.DayOven.AnyAlmostDone` or any slot is golden/burnt; toggle `Visible` only when the value changes (cache a bool), not every frame. Missing art must fall back to a Palette rect. It is a notification only: pulling still needs an order session until a later package adds an oven-only shell (note for later).
2. **A bad batch downgrades a full case** (StockPlanner.cs:18-27 `ApplyBatch`, `PastryStock.AddBatch`): replacing older units ignores quality. Scenario: case 12/12 with four plain croissants (Q75), player bakes and pulls a burnt batch (Q10): four Q75 units are discarded and replaced with Q10; croissant average drops 75 to 10 and tips fall. Fix: only replace when batch quality is higher than the average of what it replaces (otherwise add into free room only), and cover it with a test. GAME_RULES says "up to capacity via TrySetStock"; the replace rule is a documented deviation and should be written into GAME_RULES "Prep versus to-order".
3. **`RefreshBake` every frame** (PrepScreen.cs:149, in `Tick` from `_Process`): runs LINQ `Slots.Any`, string interpolation and `ArtCatalog.Get` each frame. It can be event-driven (refresh on CycleBake, StartBatch/close, `OnBatchStocked`, `AdjustPastry`, `ToggleRelaxed`) plus when the oven's busy state changes (cache the bool).
4. **Cancelled special can lose its pastry** (CafeScreen.cs:409-418): `TrySetStock(...+1)` returns false if a leftover batch pulled during the order filled the case to 12; the result is ignored, so the cake silently vanishes and `Sync` hides it. Check the return value (fall back to `ApplyBatch`-style replace or drop knowingly). Also the returned unit comes back at plain Q75, not its original quality (documented, acceptable).

## Nit
1. StationSession.cs:230 allocates `new[] { Milk, Top }` every frame; hoist to a static readonly array. `Tick` is also called twice on the first frame (once from `_Ready`).
2. GameState.cs `SetRelaxed`/`SetUpgrade` rebuild the oven only if empty: toggling Relaxed in Prep with a batch in the oven keeps the old band for the day (the pause still follows the flag). Document or rebuild preserving slots.
3. Cancel on a drink leaves `v.Ticket` progress at the old value (CafeScreen.cs:409-420); reset with `v.Ticket?.SetProgress(0)`.
4. Docs drift: GAME_RULES/ARCHITECTURE Build status and the stale Hints lines (Brewing hint "click", Prep hint no baking) are noted by the author; also the `StationShell` MouseFilter belongs to WP-L (cosmetic request recorded).

## Answers to the review questions
- "Cancel order": returns the customer to Waiting with patience still draining and a fresh click re-opens the order (progress is discarded); no coins paid; a special's pastry goes back to the case (see Should fix 4). Semantics consistent and safe.
- Prep oven 4x restored when Open starts: yes (CafeScreen.cs:111) and re-applied every frame by `OvenPolicy.Apply`.
- Double-open guards: `Modal` blocks `OpenOrder` and `_UnhandledInput`; `StartBatch` guards on `BakingOpen`/`GrindOpen`; `OpenShop` blocked while baking.
- Tests are meaningful (29 facts covering mapping, star rule, routing, evaluator, stock, planner); missing only the cases flagged above (bad-batch replace, special oven speed).
