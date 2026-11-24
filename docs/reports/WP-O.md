# WP-O report: stations in the café loop

## Summary
The phase-2 stations now run inside the real game.
- **Drink orders** ("Start brewing") open a `StationShell` through a new `StationSession`: the right ticket, the drink's steps, Espresso/Milk/Oven tabs (Mix/Top greyed), one `CoffeeOrderRun` shared by both coffee screens. When every step is in, the Order tab shows the per-step scores, the overall score and stars and a **Serve** button. Serve computes `OrderScore -> stars -> accuracy = score / 100` and feeds the **unchanged** `TipCalculator`; three stars on a regular add one chat point (P4). The serve dialogue shows `(+N coins, 3 stars) +1 friend point`.
- **Walk-in pastries** come out of the case with no minigame; the tip accuracy is the stock quality / 100 (plain stock 75). **Today's special pastry** is made to order (Mix, Oven, Top through `BakeryOrderRun`) and still takes one item out of the case (P9).
- **One `Oven` per day** (`GameState.DayOven`), ticked by `CafeScreen.Tick` on every view and tab; Relaxed mode pauses it off the Oven tab; the Oven tab shows an alert when `AnyAlmostDone`. In Prep the same oven runs at 4x (`PrepScreen.Tick`).
- **Prep baking**: a "Bake batch" row (pastry picker + "Bake x4") opens the shell with Mix and Oven (and Order); a pulled batch fills `DayPlan` stock up to capacity with a per-batch quality kept in `PastryStock`. A "Relaxed: off/on" toggle sits on the grind row.
- **Difficulty** comes from `GameState.CurrentDifficulty()` (week from the day, `OwnedUpgrades` with a dev toggle `SetUpgrade`, `RelaxedMode`).
- Everything resets in `NewGame` / `AdvanceDay` as the contract says. Patience keeps draining at the stations; a customer who walks out mid-order closes the shell cleanly; "Cancel order" puts the customer back to waiting.
- The old BrewPanel flow is intact behind `CafeScreen.UseStations = false` (the old smoke suites use it; the default is true).

Screenshots (windowed, 4x nearest, I looked at each): `docs/reports/WP-O-order-shell.png` (shell opened from a latte order, patience strip along the top, Milk tab not yet needed), `WP-O-results.png` (Order tab after a perfect espresso), `WP-O-serve-dialogue.png` (serve dialogue with stars, coins, friend point), `WP-O-prep.png` (Prep with the Bake and Relaxed controls), `WP-O-prep-baking.png` (Prep batch in the oven), `WP-O-special-cookie-mix.png` (special cookie after the Mix, "Oven tab" prompt).

## Files added/changed
New, Godot-free (`scripts/stations/integration/`, compiled by the test project): `QualityMap`, `FriendshipRule`, `OrderRoute` (enum), `OrderRouting`, `PastryStock`, `StockPlanner` (+ `BatchStocking`), `BatchQuality`, `OrderOutcome`, `OrderEvaluator`, `PourUnlocks`, `OvenPolicy`, `TicketText`.
New, Godot (`scripts/stations/session/`): `StationSession` (+ `SessionKind`), `OrderTab`, `PatienceStrip`.
Tests: `tests/CozyBrew.Tests/StationIntegrationRulesTests.cs`, `StationIntegrationStockTests.cs`. Smoke: `scripts/dev/StationIntegrationSmoke.cs`.
Existing files edited (all on the allowed list):
- `scripts/core/GameState.cs`: `OwnedUpgrades`, `RelaxedMode`, `PastryQuality`, `DayOven`, `CurrentDifficulty()`, `SetUpgrade`, `SetRelaxed` (rebuilds the oven only if it is empty); resets in `ResetState`/`ResetDay`.
- `scripts/screens/CafeScreen.cs`: `UseStations`, routing in `OnStartBrewing`, `StartSession`/`CloseSession`, oven tick and session tick in `Tick`, stars and chat point in `Serve`, modal handling, `EnqueueArrivalForTests` (test hook).
- `scripts/screens/PrepScreen.cs`: Bake row, Relaxed toggle, `Tick`, batch session handling, stock sync on +/-. "Open shop" moved onto the Special row (see Deviations).
- `scripts/dev/LoopSmoke.cs`, `TutorialSmoke.cs`: `screen.UseStations = false` after each `Instantiate<CafeScreen>` (they drive the old BrewPanel for drinks). `LayoutSmoke` and `BrewSmoke` needed no change.
- `scripts/dev/ScreenshotTool.cs`: it broke (modes `brew`, `brewstop`, `served` read `ActiveBrew`, which is null with stations on); one line `screen.UseStations = false`. Noted as the contract asked.
- `.uid` files and the screenshots with their `.import` files are committed.
Not touched: models, screens, shell, widgets, BrewPanel, `scripts/brew`. `CafeEconomySimulationTests` was not changed: it models the old rule (pastry accuracy 1.0) as a self-contained simulation, and every assertion still holds (they are thresholds that 1.0 satisfies as an upper bound). It no longer mirrors the game for pastries (see Open questions).

## How verified
- `dotnet build`: **0 errors, 0 warnings.**
- `dotnet test tests/CozyBrew.Tests`: **331 passed** (277 before; 54 new: quality mapping, star rule, routing, evaluator, pour unlocks, oven policy, ticket text, `PastryStock`, `StockPlanner` incl. full-case replacement, walk-in decrement, special bounded by stock).
- `"$GODOT" --headless --path . --import`, then `res://scenes/dev/SmokeTest.tscn`: **`SMOKE OK (614 checks)`** (501 before; 113 new in `[StationIntegration (WP-O)]`); no ERROR lines, no leak messages (the two WARNING lines are the existing intentional missing-art check in FoundationSmoke).
- The new smoke plays a scripted day on the real `Open.tscn`: a perfect latte (all five steps through the session; 3 stars, +7 coins Calm, +1 chat point, dialogue text), a sloppy espresso (low score, small tip, no chat point), a walk-in muffin from stock (no minigame, plan and quality record decrement, 5 coins), a special cookie made to order (Mix with scripted drag/stir, batter waits with this order's id and nothing is auto-inserted, oven bakes it from the café loop, Bake from `oven.Pulled`, Top drizzle, 3 stars). Also: the oven advances on the café's Tick while on the Espresso tab; the Oven tab alerts at 60%; Relaxed pauses it off the Oven tab and runs it on the tab; a leftover prep batch pulled mid-order goes into the case; a **real mouse press** pushed through the viewport reaches the Espresso screen (this is what exposed two input bugs, below); cancel and mid-order walkout close the shell, free it on the next Tick and leave the customer/stock consistent; a Prep batch on the real `Prep.tscn` (4x oven, +4 croissants into free room, quality 87.5 blend, Done closes, panel returns, Leave); resets on `AdvanceDay`/`NewGame`; difficulty (Oven light widens the band, week 1 on day 8, Relaxed kept across `NewGame`).
- `LayoutSmoke` still passes for Prep day 1 and day 5 (min 298 x 137).

## Input bugs found and fixed (worth knowing)
1. `StationShell` root has the default `MouseFilter.Stop`, so a left click on it never reached the screens' `_UnhandledInput` (`station_hold` includes left mouse). The session sets `Shell.MouseFilter = Ignore` (I did not edit the shell; WP-L may want to set it in its constructor).
2. The day-1 `HintBar` (Stop filter) sits under the shell in the café and swallowed clicks in its strip (y 23..41), eating the grind hold. `CafeScreen` sets its filter to Ignore while a session is open and back to Stop on close. In Prep the whole centre panel and hint are hidden while the shell is open.

## Deviations from the contract
- **Prep layout**: adding the Bake row overflowed the day-1 layout (min height 156 > 143 with the hint strip). "Open shop" now shares the Special row; min size is 298 x 137.
- `PastryStock.AddBatch(p, count, quality, replacing = 0)` has an extra optional parameter, and `StockPlanner` (not in the contract) puts a batch into the case: free room first, then it **replaces older units of the same pastry** (the default case is already 12/12, so otherwise a baked batch would do nothing on day 1). A batch with no room and none of that pastry is discarded (the Bake button is disabled in that case).
- `PastryStock.Take` returns the average quality 0..100 and decrements; `SetPlain(p, count)` sets the total (extra units are plain 75).
- `StationSession` raises C# events (`OrderFinished(OrderOutcome)`, `Cancelled`, `BatchStocked`), not Godot signals (the payloads are not Variants). The contract said `Finished(OrderScore, Stars)`; the payload is `OrderOutcome(Score, Stars, Accuracy)`.
- Serving is explicit: the Order tab opens when the last step is in and the player presses Serve (or Z/Enter); results are not auto-served. "Cancel order" (Leave for a batch) is an addition so the player is never trapped.
- Pour pattern for a drink is the best unlocked one by the highest hearts of any regular (`PourUnlocks`, P6): Heart at 2, Tulip at 4, Rosetta at 5.
- A special pastry that is cancelled returns its item to the case at plain quality.
- `OvenStation.Finished` is ignored (never raised); bake results come from `oven.Pulled`. `MixStation.Mixed` -> `Oven.Enqueue(orderId)`; the player drags the batter in (no auto insert). After Mix and after the bake the session alerts the next tab but does not switch tabs for the player.
- `CafeScreen.EnqueueArrivalForTests` and `StationSession`'s public screen properties are test hooks.

## Needs from other packages
- **WP-L** (cosmetic): set `MouseFilter = Ignore` on the `StationShell` root so hosts do not need to; `TicketPanel` fits about 8 characters per row (I shorten "Croissant" to "Croiss.", "Iced coffee" to "Iced").
- **WP-G / Hints** (`scripts/cafe/logic/Hints.cs`, not mine): the day-1 Brewing hint says "Stop the marker in the green: click." and the Prep hint does not mention baking; both are stale (the Brewing one is hidden under the shell anyway).
- **WP-F / economy tests**: `CafeEconomySimulationTests` still feeds pastries accuracy 1.0; to mirror the game it should use 0.75 for plain stock (the day-1 ceiling of 49.4 then drops). Left alone (no assertion breaks).
- **Docs**: GAME_RULES/ARCHITECTURE "Build status" and the `Pour` unlock rule now implemented (P6) could be updated by docs-keeper.

## Open questions
- **Made-to-order specials versus patience.** Bake times are 40 to 120 s at 1x (Croissant 60, Muffin 75, Cookie 40, Cake 120) but a customer's patience is 42 to 86 s, and the player also has to Mix and Top. A special Croissant/Muffin/Cake will usually walk out; Cookie is just possible. Tuning options: the special's order waits (patience pauses while the oven works), the made-to-order oven runs faster, or specials bake from the case with only a Top step. Not changed (rule P9 as written).
- No visible oven alert in the plain café view (no TabsBar there): a batch left in the oven during a drink order only alerts inside a shell. A tiny oven indicator in the café HUD would fix it (outside my files).
- P2 (plain stock tips 25% less on the accuracy half) is now live; a quick perfect Prep batch makes it back.
- Should "Back" restore a half-done order's progress? Currently Cancel discards it (a batter already in the oven keeps baking and its pull is ignored).
- Two Prep sessions with the same pastry: whichever batch is pulled first counts for the open session (the oven slot, not the session, is the truth for stocking, so stock is always right; only the session's "Done" screen can show the other batch's quality).

## Ideas for later
Auto-select the next tab after a step; an oven glow/indicator in the café; show stock quality per pastry in Prep (currently only the picker row shows "Q75"); buying upgrades; a results card with per-step stars; sfx hooks on tab alerts.

## MANUAL PLAYTEST CHECKLIST (click by click)
First, in the terminal: `export GODOT="/Applications/Godot_mono.app/Contents/MacOS/Godot"`, `cd ~/cozy-brew`, then `"$GODOT" --path .` (needs a display). Z = Enter works as confirm; mouse first.
1. **Title** -> New day -> **Prep** (day 1). You see: Grind row with a "Relaxed: off" button, the pastry case 12/12, **Bake batch** row (`<` croissant `>` "Bake x4" "Q75"), Special row with "Open shop" on the right, hint strip at the bottom.
2. Click **Relaxed: off**: it reads "Relaxed: on". Click again to turn it off.
3. Click **-** next to Muffin four times (case 8/12). Leave the picker on Croissant and click **Bake x4**. The Prep panel disappears and the shell opens on the **Mix** tab: ticket "Batch x4 / Croiss.", tracker "Mix, Bake", tabs Order/Mix/Oven on, others greyed, no patience strip.
4. **Mix**: drag each ingredient from the shelf to the bowl (the ones the recipe needs have a small yellow pip), then move the mouse round the dotted ring for about 10 laps until the meter is in the green, press **Done** (or Z). Message: "Mixed! Off to the oven". The **Oven** tab gets a red dot.
5. **Oven** tab: drag the batter (or click it) into a slot. The oven runs 4x: a croissant is golden after about 11 seconds (the ring timer's green zone). Click the slot to pull it when golden. The Order tab opens: "Batch quality NN", Mix/Bake scores. Click **Done**.
6. Back in Prep the croissant count went 4 -> 8 and the Bake row says "+4 Q..". (A further batch only replaces older croissants if its quality is higher than theirs; equal or lower quality only fills free room.) Try **Leave** in a second batch: it returns to Prep without adding stock; the oven keeps baking ("Oven busy").
7. Pick **Special** with `>` until **Cookie**, click **Open shop**.
8. **Open**: wait for the first customer (about 6 s). Click them, click **Start brewing** on a drink: the shell opens on the **Espresso** (or Milk for cocoa) tab with their name and the drink on the ticket and a thin green patience bar along the very top edge. Play: Grind (hold Space or the mouse, release in the green), Tamp (hold, steer the bubble with the arrows or mouse, release), Pull (click to start, click to stop in the green); after the espresso the **Milk** tab shows a red dot (latte): Steam (hold, keep the wand near the surface for foam, release at the green), Pour (hold and trace the ghost). Q/E switch tabs.
9. When the last step is in, the **Order** tab opens: step scores, "Score NN: N stars", **Serve** (or Z/Enter). Click **Serve**. The shell closes and the dialogue shows "(+N coins, 3 stars) +1 friend point" (the friend point only for three stars). Click **Chat** for the usual extra point.
10. **Walk-in pastry**: a customer ordering a Muffin/Croissant: click, **Start brewing** -> no shell, paid at once (quality 75 stock: 2 coin tip on a 3 coin muffin; your Prep batch tips more), the case count drops.
11. **Special cookie**: when a customer orders the special Cookie, Start brewing opens Mix/Oven/Top: Mix, drag the batter into an oven slot on the Oven tab, wait a few seconds (made-to-order bakes run at 4x), pull when golden, then the **Top** tab (red dot): pick the icing tool, trace the dotted guide, **Done**, then Serve. Expect "(+4 coins...)" with the special's +1 bonus. (Review fix: while the batter is mixed and not yet pulled, the oven runs 4x so the cookie is golden in about 8 to 10 s, and the customer's patience bar holds still; it drains again after the pull.)
12. **Oven keeps baking**: start a second order while a batter is in the oven; on the Espresso tab the **Oven** tab gets a red dot when it is 60% baked. Separately, on another day: in Prep click Relaxed so it reads "Relaxed: on", bake a batch, open an order and stay on the Espresso tab: the oven should not progress while you are off the Oven tab (switch back to Oven and it resumes).
13. **Cancel order** on the Order tab returns the customer to waiting with their ticket; a cancelled special puts the cookie back. Let a customer's patience run out while in the shell: the shell closes, they leave, no coins.
14. Close the day, **Next day**, check Prep is fresh (case 12/12 at quality 75, oven empty). Check no input is stuck: in the shell press Q/E (tabs), arrows steer the tamp bubble and the steam wand.
15. Things to look at: the shell looks the same as in the WP-L/M/N screenshots; ticket text not clipped; Prep panel fits the screen on day 1 (hint strip) and day 5 (Cake row).

## MANUAL PLAYTEST ADDITIONS (review fixes)
16. Leave a batter in the oven (start a drink order, or a special's batter, then Cancel order). In the plain café view a small clock icon appears between the coin and clock panels at the top (x 155, y 6; it looks like a small clock) once a slot is almost done, golden or burnt; it disappears when the slot is pulled. It is not clickable.
17. In Prep with a batch baking, press Relaxed: on/off: the batch keeps its progress. The Bake status ("Oven busy" / "Q75") updates when the batch finishes without lag.
18. Case 12/12 of plain croissants, bake a deliberately burnt croissant batch: the status says "Case full" and the case keeps its Q75 croissants (a better batch still replaces).
19. Special pastry order, cancel it while the case is full: the pastry is back in the case (a lowest-quality unit makes room).

# Review fixes
Verified after the fixes: `dotnet build` 0 warnings / 0 errors; `dotnet test tests/CozyBrew.Tests` 342 passed (331 + 11 in `StationIntegrationReviewTests.cs`); headless SmokeTest `SMOKE OK (624 checks)` (10 more in `[StationIntegration (WP-O)]`), no ERROR or leak lines.

**Blocker (special pastries).** Chosen resolution as recommended. `StationSession.WaitingOnBake` (PastryToOrder, batter mixed, own pastry not yet pulled, session not closed). `OvenPolicy.Speed(prep, waitingOnBake)` runs the oven at `Oven.PrepOvenSpeed` (4x) while true (via `StationSession.TickDayOven`, which passes `active.WaitingOnBake`); `CafeScreen.Tick` skips that visit's `Patience.Tick` while `OvenPolicy.PatienceDrains(waitingOnBake)` is false. Only the brewing visit whose session is the open PastryToOrder one is affected; drinks, Prep (already 4x) and walk-ins are unchanged. Cancel/walkout closes the session (`_closed`, and `CafeScreen._session` becomes null), so speed returns to 1x next Tick and patience drains again. Mix and Top time still costs patience. Bake at 4x: cookie 10 s, croissant 15, muffin about 19, cake 30. A batter abandoned in the oven is no longer invisible: see the HUD icon. Tests: `OvenPolicy` speed/patience, a 4x cake bake, `NeedsAttention`/`IsBusy`; smoke: speed 4, patience unchanged during the bake, back to 1x and drain after the pull.

**Should-fix 1 (oven icon).** `CafeScreen` adds a 10x10 `TextureRect` (`ArtKeys.IconClock`, Lamplight modulate, `MouseFilter.Ignore`, hidden by default; `ArtCatalog` supplies the coloured-rect fallback) at (155, 6) in the UI layer, between the coin and clock panels (the top-right/under-clock spots collide with the day-1 hint strip). `UpdateOvenIcon` runs each Tick but only sets `Visible` when `OvenPolicy.NeedsAttention(oven)` (almost done, golden or burnt) changes (cached bool). Public `OvenIconVisible` for tests. Notification only.

**Should-fix 2 (replace rule).** `StockPlanner.ApplyBatch`: free room is always filled (any quality); units of the same pastry are replaced only when the batch quality is strictly HIGHER than that pastry's current average quality in the case (`PastryStock.QualityOf`). Equal or lower quality adds only into free room; the rest is discarded. Tests: burnt Q10 into full Q75 case (no change), equal quality, a bad batch into free room, a bad batch into partial room (adds what fits, replaces nothing). Existing replace tests still pass (Q100 over Q75). GAME_RULES "Prep versus to-order" should state this rule (not my file).

**Should-fix 3 (RefreshBake).** No longer per frame. It is called on `CycleBake`, `StartBatch`/close, `OnBatchStocked`, `AdjustPastry`, `ToggleRelaxed`, plus from `Tick` only when `OvenPolicy.IsBusy` (a loop, no LINQ) differs from the cached `_ovenBusy`.

**Should-fix 4 (cancelled special).** New `StockPlanner.ReturnOne(plan, stock, pastry)`: normal `TrySetStock(+1)`; if the case is full, first drops one unit of the lowest-quality pastry present (possibly the same pastry), so the pastry is never lost; the returned unit is plain Q75. Tests (free room, full case drop, case full of the same pastry, non-pastry rejected) and a smoke case. `CafeScreen.OnSessionCancelled` uses it.

**Nits.** 1: `AlertTabs` is a static readonly array (no per-frame allocation); the double `Tick` on the first frame is kept on purpose (the `Tick(0)` in `_Ready` sets the initial alert dots and tab). 2: `GameState.SetRelaxed`/`SetUpgrade` now rebuild the oven always (`RebuildOven`), copying slots with their `Elapsed`, the waiting list, `Paused` and `SpeedMultiplier`, so a baking batch follows the new band (the slot's golden threshold is recomputed; progress kept). Must be called outside a session (a session subscribes to the old instance); the Prep toggle is, since the shell hides the panel. Smoke covers it. 3: a cancelled order resets `v.Ticket?.SetProgress(0)`. 4: stale docs and hints left as notes: GAME_RULES P9 (made-to-order now bakes at 4x and the customer waits) and "Prep versus to-order" (replace rule), ARCHITECTURE/GAME_RULES Build status, Hints (Brewing "click", Prep without baking), `StationShell` MouseFilter (WP-L).

Files changed in this round (all on the WP-O list): `scripts/stations/integration/{OvenPolicy,StockPlanner}.cs`, `scripts/stations/session/StationSession.cs`, `scripts/screens/{CafeScreen,PrepScreen}.cs`, `scripts/core/GameState.cs`, `scripts/dev/StationIntegrationSmoke.cs`, new `tests/CozyBrew.Tests/StationIntegrationReviewTests.cs`.
Ideas for later: oven-only shell opened by clicking the icon (to pull a leftover batch outside an order); burnt-versus-golden icon tint.

20. While a special order waits on its bake, other customers keep losing patience normally (only the special customer's bar holds still). Cancel the special mid-bake: that customer's patience drains again and the oven returns to normal speed.
21. On day 5 (Cake unlocks), make Cake the special in Prep and serve a Cake order end to end (Mix, Oven about 30 s at 4x, Top with berries).
