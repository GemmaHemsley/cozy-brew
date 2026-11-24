# WP-O review, round 2

Verdict: **APPROVE** (0 Blocker, 0 Should fix, 5 Nit). Commit 2292567 resolves the round 1 Blocker and all four Should-fix items.

Verified: `dotnet build` 0 warnings / 0 errors; `dotnet test tests/CozyBrew.Tests` 342 passed; headless SmokeTest (`res://scenes/dev/SmokeTest.tscn`) `SMOKE OK (624 checks)`, exit code 0, only the intentional missing-art WARNING lines.

## What I checked (all correct)
- **Special bake (Blocker).** `StationSession.WaitingOnBake` (StationSession.cs:84) is true only for PastryToOrder, batter mixed, own slot not yet pulled, session not closed. `_bakePulled` is set only when `slot.OrderId == OrderId` (:297), so a leftover Prep batch (OrderId 0) or another order's slot cannot end the wait. `TickDayOven` (:102-108) feeds it to `OvenPolicy.Apply`; `OvenPolicy.Speed` gives 4x only for Prep or waiting, else 1x. The speed is recomputed every frame, so it cannot stay at 4x: Cancel/Leave and walkout call `Close()` (`_closed`), `CafeScreen._session` becomes null and the next Tick passes `active == null`. Serve implies the pull happened. Day end needs `_visits.Count == 0`, so no session is open then. A double open is blocked by `Modal`. A session closed while WaitingOnBake loses the flag at once. CafeScreen `_Ready` also resets speed to 1 (CafeScreen.cs:114), and Prep sets 4x only through `Apply(prep: true)`.
- **Patience skip hits the right visit only** (CafeScreen.cs:209-210): `v.State == Brewing && _brewing == v && _session.WaitingOnBake`. Other visits, drinks, walk-ins and the day clock still drain or run. Patience cannot pause forever: it resumes at the pull, Cancel or walkout (walkout cannot happen while paused, but Cancel is always available).
- **Relaxed interaction.** Oven `Paused` stays driven by `ShouldPause` (off the Oven tab), so in Relaxed the bake and the patience are both frozen while the player is on Mix/Top and run only on the Oven tab. Consistent; no deadlock, because the player has to be on the Oven tab to drag and pull anyway.
- **Oven HUD icon.** Icon at (155, 6), 10x10, after the coin panel (about x 2..45) and before the clock panel (about x 230..318). The day-1 hint strip starts at y 23 and the tickets at y 42, so no collision. `MouseFilter.Ignore`, Lamplight modulate, `ArtCatalog.Get(IconClock)` supplies the fallback, and `_ovenAlert` caches the bool so `Visible` is set only on change (CafeScreen.cs:238-246). `NeedsAttention` has no LINQ.
- **ApplyBatch.** Free room is always filled; replacement only if `quality > stock.QualityOf(pastry)` (StockPlanner.cs:25). Tests cover burnt-over-full (no change), equal quality, bad batch into free room, bad batch into partial room, and the old Q100-over-Q75 replace still passes.
- **RefreshBake** is event-driven (CycleBake, StartBatch/close, OnBatchStocked, AdjustPastry, ToggleRelaxed) plus a cached `_ovenBusy` check in Tick (PrepScreen.cs:150). `IsBusy` has no allocation.
- **ReturnOne.** Normal +1; if the case is full it drops one unit of the lowest-quality pastry (possibly the same one) first, so the pastry is never lost and the total never exceeds 12 (smoke and four tests). Used by `OnSessionCancelled`, which also resets `Ticket.SetProgress(0)`.
- **GameState.RebuildOven** copies slots (with `Elapsed`), the waiting list, `Paused` and `SpeedMultiplier`; the golden threshold is recomputed from the new band. Its only callers are `PrepScreen.ToggleRelaxed` (shell hidden then) and dev code, so the session-holds-old-oven hazard is not reachable in play. `ResetDay` makes a fresh oven at day change (no session can be open then).
- **Ownership / old flow.** Round 2 touched only WP-O files (GameState limited to the contract's oven members); no `using Godot;` in `scripts/stations/integration`. `UseStations=false` path unchanged (LoopSmoke/TutorialSmoke pass).

## Blocker
None.

## Should fix
None.

## Nit
1. **StationSession.cs:102-108 / OvenPolicy.cs Speed**: the 4x applies to the whole shared oven, so a leftover Prep batch (or another slot) baking while a special is waiting also runs at 4x and can burn sooner than the player expects. Failure: a croissant batch left at 70 percent when the player starts a special cake order burns within a few seconds. Acceptable (the oven icon warns), but say so in GAME_RULES P9.
2. **CafeScreen.cs:209**: patience is frozen from the Mix result onward, including while the batter is still in the Waiting list (not yet dragged into a slot) and while Relaxed pauses the oven. A player can park a special order open indefinitely and keep that one customer's patience (and tip) intact; `FinishDay` then waits for that visit, though the day clock still runs and Cancel is available. Only that visit is affected and Mix/Top time still costs patience, so I do not consider it a blocker. Optional: freeze only while a slot holds this order's batter.
3. **HUD icon art**: the oven icon reuses `icon_clock`, the same glyph as the day clock panel, so it can read as a second time display. Cosmetic; a dedicated icon or an Apricot tint later.
4. **Docs still stale** (author flagged, not in the WP-O file list): GAME_RULES P9 (made-to-order now bakes at 4x and the customer waits) and "Prep versus to-order" (strictly-better replace rule, `ReturnOne` on cancel), Build status lines, stale Hints, `StationShell` MouseFilter (WP-L). A docs-keeper pass should apply these.
5. **Manual playtest checklist (docs/reports/WP-O.md)**, mostly accurate and followable. Gaps:
   - Step 6 says "Case 12/12, so a further batch would replace older croissants": no longer true as written (only a strictly better batch replaces); step 18 states the real rule, so reword step 6.
   - Step 12: "Turn Relaxed on in Prep (step 2)" is ambiguous (step 2 ends with it off). Say "click Relaxed: off so it reads on" and what to expect (oven bar stops moving off the Oven tab).
   - Missing checks for the Blocker fix: (a) during a special's bake open the dialogue-free café view and confirm another waiting customer's patience bar still drains while the special customer's bar holds; (b) cancel mid-bake and confirm the bar drains again and the oven returns to normal speed (a leftover batch then takes about 4x longer to turn golden); (c) day 5 Cake special end to end (30 s bake at 4x). Also no note that `GODOT` must be set to the Godot binary path before step 1 (README has it) and that a display is needed.
   - Step 16 says "top centre"; precisely it is between the coin and the clock panels.
