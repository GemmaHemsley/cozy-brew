# Game rules and tuning numbers (first pass)

These are **starting values** so work packages aren't blocked. They are tuning knobs: change a number here first, then tell the agent (or edit the constant). Each number should live in exactly one named constant in code. CLAUDE.md is the source of truth for prices, unlock days and the day length.

## Day
- Day length: 360 real seconds (`GameState.DayLengthSeconds`). HUD clock maps it to 8:00 AM–6:00 PM.
- No customers arrive after 90% of the day. When the clock hits 100% (`DayTimeUp`), the café stays open until everyone present has been served or has left.

## Moods
| Mood | Weight | Patience × | Tip × |
|---|---|---|---|
| Cheerful | 30 | 1.2 | 1.25 |
| Calm | 35 | 1.0 | 1.00 |
| Hurried | 20 | 0.7 | 0.90 |
| Sleepy | 15 | 1.1 | 1.00 |

## Customers (the five regulars; all customers are regulars in the MVP)
| Regular | Art key | Patience × | Notes |
|---|---|---|---|
| Juniper | `cust_fox` | 1.0 | Regular |
| Sage | `cust_sage` | 1.2 | Studies here |
| Milo | `cust_beanie` | 0.7 | Commuter, in a hurry |
| Rosie | `cust_rose` | 1.0 | Sweet tooth: pastry orders ×2 weight |
| Theo | `cust_dusk` | 1.2 | Night owl |
(Name-to-sprite mapping is a guess; change `Roster` if wrong.)

## Arrivals (`CustomerSpawner`, seeded `System.Random`, fully deterministic for a seed)
- Customers per day: `min(8 + 2 × (day − 1), 20)`.
- Three waves; share of customers 40% / 35% / 25%; arrival windows as a fraction of day length: 0.02–0.20, 0.28–0.52, 0.60–0.88 (WP-G; was 0.04–0.24, 0.40–0.60, 0.68–0.88). Within a wave the arrivals are stratified (one jittered arrival per equal slice of the window) so a wave has no long hole.
- **First customer:** the earliest arrival is pinned to `CustomerSpawner.FirstArrivalSeconds` = 6 s after opening (capped at 10% of a very short test day). Before: anywhere in 14–86 s.
- Arrivals sorted by time with a minimum gap of 6 s (was 8 s). The same regular never arrives twice in a row.
- Mood drawn by the weights above.

## Orders
- 70% drink, 30% pastry (pick the kind first, then an item uniformly among available items of that kind).
- The special item gets ×2 weight; Rosie ×2 weight on pastries.
- A pastry is only ordered while stock remains: the schedule never contains more orders of a pastry than `DayPlan` stock.
- Customers order exactly one item.

## Counter and patience
- 3 counter slots (`CounterSlots`). A customer who arrives with no free slot waits at the door until one frees; patience starts when they reach a slot.
- Patience seconds = `max(20, 60 × moodMultiplier × customerMultiplier)`. It drains in real time while waiting, ordering and brewing; it stops when served.
- Patience reaching 0 → the customer leaves (`WalkedOut`): no sale, no tip, nothing else lost. Implemented: this also applies mid-brew (the brew is cancelled and the panel freed).
- Implemented (WP-E): customers are created only when a counter slot is free (the door queue is a data queue, not on screen); the clock keeps running while brewing; only one conversation (order dialogue) is open at a time, and opening another puts an unfinished order back to waiting.

## Money (`TipCalculator`)
- `Sale` = item price (always paid on serving).
- `quality` = `0.5 × patienceRemaining + 0.5 × accuracy`, both 0..1. Pastries have accuracy 1.0 (no brewing) in the MVP; with stations on, drinks use the station score / 100 and pastries use their stock quality / 100 (see Stations, "Prep versus to-order").
- `Tip` = `round(price × quality × moodTipMultiplier × 0.75)` (round half away from zero), plus **+1** if the item is today's special.
- Worked examples: Latte (4), perfect, Cheerful → 4×1×1.25×0.75 = 3.75 → **4**; Calm → **3**; quality 0 → **0**; Cookie (2), quality 0.5, Calm → 0.75 → **1**.
- Starting coins 0. No spending in the MVP (shop is later).

## Prep
- **Grind beans:** one `TimingBar`; `GrindQuality = 0.5 + 0.5 × accuracy` (0.5–1.0). Skipping uses 0.75. The grind bar itself runs at the Shot speed (0.7 cycles/s, `PrepScreen.GrindBarQuality` 0.75). One grind per day. It widens the perfect zone of every brew step that day: `perfectHalfWidth = 0.04 + 0.06 × GrindQuality`.
- **Pastry case:** capacity 12 pastries total. Default: split evenly among unlocked pastries (day 1: croissant 4, muffin 4, cookie 4). Player adjusts with +/− buttons; cannot exceed capacity.
- **Special:** any unlocked item; default Latte. Effects: ×2 order weight and +1 tip.

## Brewing (`TimingBar`)
- A marker moves back and forth across 0..1 as a triangle wave at `cyclesPerSecond`. The player clicks (or presses `confirm`) to stop it. A target position is chosen randomly in 0.30..0.70.
- `distance = |marker − target|`. `accuracy = clamp(1 − (distance − perfectHalfWidth) / (0.35 − perfectHalfWidth), 0, 1)`; accuracy is 1.0 inside the perfect zone and 0 at distance ≥ 0.35.
- Step speeds (cycles/s): Shot 0.7, Milk 0.9, Matcha 0.8, Cocoa 0.8, Ice 1.0.
- **First-time-player easing (WP-G, `TimingBarMath.SpeedMultiplier/WidthBonus`):** day 1 runs at 65% speed with the perfect half-width +0.05 (Shot 0.7 -> 0.455 cycles/s; half-width 0.085 -> 0.135, i.e. the green zone goes from 17% to 27% of the bar); day 2: 85% and +0.025; day 3 onwards: unchanged. The grind bar follows the same easing.
- Every brew panel shows the step name, "Stop in the green: ..." (`BrewRecipes.InstructionFor`), the keys (`BrewRecipes.KeysText`), the item art, a running quality bar, and a Perfect/Good/Miss word for `TimingBar.FeedbackSeconds` = 0.8 s (was 0.5); the pause before the next step is 0.9 s (was 0.6).
- Recipes: Espresso [Shot]; Latte [Shot, Milk]; Matcha [Matcha, Milk]; Cocoa [Cocoa, Milk]; Iced coffee [Shot, Ice, Milk]; pastries [] (no minigame).
- Final accuracy = mean of step accuracies. There is no failing a brew; a bad one just tips less.

## Chat and friendship
- After a customer is served they may be chatted with **once per visit**, within `CafeScreen.LingerSeconds` (6 s) after serving, after which the customer leaves (X/Esc sends them off sooner): shows a line from `ChatLines`, adds 1 chat point for that regular.
- 3 chat points = 1 heart; hearts cap at 5 (`GameState.MaxHearts`). Nothing unlocks yet; the HUD does not show hearts in the MVP.

## Unlocks
- Matcha on day 2, Cake on day 5, automatically (see `Menu`). The Close screen shows "New tomorrow: …" for anything that unlocks next day.

## Win/lose
There is none. Days continue forever.

## Legibility (WP-G)
Body text is 12 px, titles 24 px (`CafeTheme.BodySize/TitleSize`, the only place sizes are defined). Pixelify Sans is illegible at 8 px and still ambiguous at 10 px (screenshots in docs/reports/WP-G.md). Headings use the Regular weight in Cherry: Bold clogs at 12 px. A capital Z is drawn like a 2, so on-screen key hints say Enter (same action) and a lowercase z.

## Day-1 hints (WP-G)
On day 1 only (`Hints.IsTutorialDay`; there is no save, so first day = `GameState.Day == 1`), Prep and Open show a one-line hint bar (`HintBar`, text from the Godot-free `Hints`). Dismiss with X/Esc (when X has no other use) or a click.

## Economy check (WP-F, unchanged by WP-G)
`CafeEconomySimulationTests` plays whole days over the real spawner and `TipCalculator`. No tuning constant was changed in WP-F; WP-G's arrival-timing changes leave the numbers identical because earnings depend on who orders what, not when. WP-G also asserts a day-1 ceiling (perfect brews, 0.8 patience: 49.4 coins). Average coins per day (30 seeds, every customer served; accuracy / patience remaining): 0.7 / 0.6 earns 44, 57, 68, 78, 95 on days 1 to 5. A bad player (0.4 / 0.3) still earns every day (sales are always paid).

## Stations (phase 2, WP-H; built in WP-I to WP-O)
Hands-on stations replace the single timing bar for drinks (coffee bar: Espresso and Milk screens) and add a bakery (Mix, Oven, Top). Every number below is a named constant in the package that implements it (class named in docs/CONTRACTS.md). "Game seconds" are seconds of the running café clock, i.e. real seconds while the day runs. All distances are in game pixels at 1x unless stated.

### Common
| Rule | Value (constant) |
|---|---|
| Step score | 0..100. 100 inside the green band, linear to 0 over a falloff width outside it (`Meter.Score(band, falloff)`) |
| Stars (`StarRating`) | score >= 90 `ThreeStarMin` = three; 70..89 `TwoStarMin` = two; 40..69 `OneStarMin` = one; < 40 none (the sale is still paid, no tip) |
| Order quality | `OrderScore / 100` is passed as the `accuracy` argument of the existing `TipCalculator.Calculate` (it already means 0..1 accuracy; `quality = 0.5 x patience + 0.5 x accuracy` is unchanged). No tip formula change. "< 40 stars none, no tip" is a display rule: below 40 the tip is simply whatever the existing formula gives (small); see report, proposal P3 |
| Week | `Difficulty.WeekOf(day) = (day - 1) / 7` (integer division). The game has days, not weeks |
| Band shrink | each week shrinks every green band by `WeeklyShrink` = 5% of its base width, floor `MinBandScale` = 0.60 (reached in week 8) |
| Upgrades | one band 25% wider each (`UpgradeScale` = 1.25), only on its own step: Grinder scale (Grind dose band), Levelling tamper (Tamp bubble ring radius), Thermometer clip (Steam temperature band), Oven light (Bake golden band) |
| Relaxed mode | every band x `RelaxedScale` = 2; ovens pause while the player is not on the Oven tab. Applied after week shrink and upgrades |
| Regular bonus | 3 stars on an order from a regular = +1 chat point (`GameState.AddChatPoint`, i.e. `ChatPointsPerHeart` = 3 points per heart). Implemented as proposed (`FriendshipRule`), pending your approval (P4) |

Falloff widths (one per meter): Grind dose 4 g (`GrindFalloffGrams`); Tamp pressure 0.25 (`TampPressureFalloff`); Tamp level distance 6 px beyond the ring (`TampLevelFalloffPx`); Pull stop time 6 s (`PullFalloffSeconds`); Steam temperature 15 degC (`SteamTempFalloff`); Steam foam 0.5 cm (`FoamFalloffCm`); Whisk and Stir 0.25 (`StirFalloff`); Dust coverage 0.30 (`DustFalloff`).

### Coffee bar
Step weights (`OrderScore.Weights`): Grind 15, Tamp 20, Pull 25, Steam 20, Pour 20, Whisk 20 (**proposal**, none was specified; P5). Weights are renormalised over the steps a drink uses: `score = sum(w x s) / sum(w)`.

| Drink | Steps (`DrinkSteps`) |
|---|---|
| Espresso | Grind, Tamp, Pull |
| Latte | Grind, Tamp, Pull, Steam, Pour |
| Matcha | Whisk, Steam, Pour |
| Cocoa | Steam, Pour |
| Iced coffee | Grind, Tamp, Pull (no milk step; see report, conflict C2) |
| Pastries | none (stock or bakery, see below) |

**Grind** (`GrindModel`): hold to grind. `GrindRateGramsPerSecond` 2.4; above `GrindSlowFromGrams` 16 g the rate is x `GrindSlowFactor` 0.40; hard cap `GrindMaxGrams` 22. Green band `GrindBandMin` 17.5 to `GrindBandMax` 18.5 g. Score from the grams at release.

**Tamp** (`TampModel`): hold to press; pressure 0..1 rises `TampPressureRate` 0.45 per second. Green `TampBandMin` 0.62 to `TampBandMax` 0.80. A level bubble drifts with a seeded wobble (`BubbleDriftPxPerSecond` 6 at 1x) and is steered with the arrows or the mouse; the ring has radius `TampRingRadiusPx` 3.5 on a `TampLevelSizePx` 9 px level. `score = pressureScore x levelScore / 100` (both 0..100; level score 100 while the bubble is inside the ring at release, falling linearly over `TampLevelFalloffPx`). Result (`TampQuality`): Tamped (score >= 70), Uneven (40..69), Channel (< 40).

**Pull** (`ShotModel`): click to start, click to stop. Stream stage by time: Dark 0..`DarkEndSeconds` 8, Tiger from 8 s until the tiger end (nominal `TigerEndSeconds` 30), Blonde after. The green stop band is the last part of the tiger stage, `PullBandMin` 25 to `PullBandMax` 30 s (nominal). The whole window (band and tiger end) shifts by `DoseShiftSecondsPerGram` 1.5 s per gram away from `NominalDoseGrams` 18 (under-dosed = earlier, over-dosed = later), and by `UnevenShiftSeconds` -3 or `ChannelShiftSeconds` -6 for those tamp results. Channel also flickers: from `ChannelFlickerFromSeconds` 12 s, one frame in `ChannelFlickerEvery` 4 shows the Blonde stream. Score from stop time vs the shifted band; stopping before the Tiger stage starts scores 0. Cup fill frame 0..4 = `floor(4 x elapsed / shiftedTigerEnd)` clamped to 4.

**Steam** (`SteamModel`): hold to steam; wand depth 0 (surface) to 1 (deep), steered. Temperature starts `SteamStartTempC` 5, rises `SteamTempRate` 3.2 degC per second while held. Green `SteamBandMin` 55 to `SteamBandMax` 65 degC; scald above `SteamScaldC` 75. Depth < `StretchDepth` 0.2 = stretch (foam +`StretchFoamCmPerSecond` 0.12 cm/s); depth < `BubblyDepth` 0.05 = bubbly (big bubbles, foam score x `BubblyFoamFactor` 0.5); deeper = roll (foam turns silky, no new foam). State: Cold / Stretch / Silky / Bubbly / Scald. Foam targets (`FoamTargetCm`): latte 1.0, matcha 1.0, cocoa 0.5, flat white 0.5 and cappuccino 2.0 (not on the menu; constants kept for later); "extra foam" +`ExtraFoamCm` 0.5. `score = 0.5 x tempScore + 0.5 x foamScore` (`SteamTempWeight`, `SteamFoamWeight`).

**Whisk** (matcha, `WhiskModel`): a stir meter like Mix's: each full circle adds `WhiskPerCircle` 0.08 x roundness; green `WhiskBandMin` 0.55 to `WhiskBandMax` 0.78; above `ClumpedFrom` 0.9 = clumped (a flag only: unlike Mix there is no Tough score cap, the score keeps using the band falloff).

**Pour** (`PourModel`): `TracePath` over the crema circle in unit coordinates (circle radius 1). Milk is only visible once the cup is `MilkVisibleFill` 50% full. `score = 100 x max(0, coverage - spill)` with `PourHitRadius` 0.12 and `PourSpillRadius` 0.20 (unit circle). Patterns: Blob (always), Heart, Tulip, Rosetta. Unlock rule (P6, implemented by `PourUnlocks` in WP-O): the best pattern unlocked by the highest hearts of any regular is used: Heart at 2 hearts, Tulip at 4, Rosetta at 5, i.e. tied to friendship so they stay free; Blob otherwise.

### Bakery
Step weights: Mix 30, Bake 40, Top 30. Pastry bake times (`PastryRecipes`, game seconds): Croissant 60, Muffin 75, Cookie 40, Cake 120.

**Mix** (`MixModel`): recipes. Croissant: flour, butter, milk, sugar. Muffin: flour, egg, butter, sugar, milk, berries. Cookie: flour, butter, sugar, egg, choc. Cake: flour, egg, butter, sugar, milk. The nine ingredients on the shelf are flour, sugar, egg, butter, milk, berries, choc, cinnamon, honey; a wrong ingredient (not in the recipe, or already added) bounces back with no penalty. Stirring only counts once every ingredient is in. Each full circle around the dotted ring adds `StirPerCircle` 0.06 x roundness (0..1) to the stir meter; green `StirBandMin` 0.55 to `StirBandMax` 0.78; above `ToughFrom` 0.90 = tough. Bowl state: dry < 0.2 <= streaky < 0.55 <= smooth <= 0.78 < tough (`BowlState`). Score from the meter value when the player finishes, via the band and `StirFalloff`.

**Bake** (`Oven`): 3 slots (`Oven.SlotCount`). Stage by fraction of the cycle (elapsed / bake time): raw < 0.35, under < 0.64, golden < 0.93, burnt >= 0.93. Score on pull: 0 if pulled raw (< 0.35); in the under stage a linear ramp from `UnderRampStartScore` 20 at 0.35 to 100 at 0.64 (assumption P8); 100 in 0.64..0.82 (`BakeBandMin`/`BakeBandMax`), linear down to 50 at 0.93, 10 once burnt. "Almost done" alert at `AlmostDoneFrom` 0.60 (any slot). Ovens tick on every screen, including the café view. Relaxed mode pauses them off the Oven tab. The Oven light upgrade widens the 0.64..0.82 band by 25% around its centre.

**Top** (`ToppingModel`): Croissant = dust, Muffin = streusel (place) or drizzle (the ticket says which; default drizzle), Cookie = drizzle, Cake = berries (place; frosting is cosmetic). Drizzle: `TracePath` in 0..1 coordinates over the pastry sprite, `DrizzleHitRadius` 0.08, `DrizzleSpillRadius` 0.14. Dust: coverage meter, green `DustBandMin` 0.60 to `DustBandMax` 0.85, falloff `DustFalloff`. Place: N marked spots (`PlaceSpotCount` per pastry: muffin streusel 5, cake berries 6), hit radius `PlaceHitRadius` 0.25 of the sprite (about 4 px on a 16 px sprite at 1x), each extra click beyond N or off a spot costs `PlaceExtraClickPenalty` 5 points, score = 100 x hits / N - penalties, floor 0.

### Prep versus to-order (how the bakery fits `DayPlan`)
Existing rules kept: case capacity 12 (`DayPlan.PastryCapacity`), stock per pastry, `TryTakePastry` on a walk-in order, pastry orders have no minigame.
- **Prep baking (optional).** In Prep the player may bake a batch of one pastry: `BatchBake` of `BatchSize` 4 pastries runs Mix, then Bake (Top is skipped; batches are plain), producing one batch quality 0..100 (`BatchQuality`) and filling stock through `StockPlanner`. During Prep the oven runs at `Oven.PrepOvenSpeed` 4x so a 60 s croissant takes 15 s (P7). Skipping baking is allowed: the existing +/- stock buttons still work.
- **Replace rule (`StockPlanner.ApplyBatch`, review fix).** A new batch always fills free room in the case, whatever its quality. It replaces older units of the same pastry only if the batch quality is **strictly higher** than that pastry's current average quality in the case (`PastryStock.QualityOf`). Equal or lower quality adds only into free room and the rest of the batch is discarded (the Bake button is disabled when there is no room and none of that pastry). So a burnt Q10 batch never downgrades a full case of Q75 units. The default case is already 12/12, so on day 1 a baked batch replaces plain units only if it beats Q75.
- **Supersedes the MVP rule "pastries have accuracy 1.0"** (Money section, Orders): pastry accuracy is now the stock quality / 100 (P2). `CafeEconomySimulationTests` and the day-1 ceiling (49.4) still hold as upper bounds because accuracy <= 1 (`CafeEconomySimulationTests` was left unchanged in WP-O: it still models pastries at accuracy 1.0 as a self-contained simulation, so it no longer mirrors the game for pastries; a plain-stock pastry is now 0.75).
- **Quality of stock (P1).** `DayPlan` stores counts only. A parallel `PastryStock` (in `scripts/stations/integration`, held by `GameState.PastryQuality`, reset each day) keeps a per-pastry running average batch quality 0..100. Stock added by the +/- buttons (and surplus units beyond what was tracked, via `SetPlain`) has quality `DefaultStockQuality` 75 ("store-bought"). A walk-in pastry order takes one from `DayPlan` and `PastryStock.Take` returns the average quality, fed as `quality/100` as `accuracy` (the old rule fed 1.0, so a plain-stock pastry tips less: P2).
- **Specials (P9, made to order; resolves the conflict with the MVP rules).** A pastry special is ordered only while stock remains, exactly as before (the spawner is unchanged), but when ordered it is made to order (Mix, Bake, Top through `BakeryOrderRun`) and still takes one item out of the case. Raw bake times (40 to 120 s) outlast a customer's patience (42 to 86 s), so (review fix of WP-O): while the batter is mixed and not yet pulled (`StationSession.WaitingOnBake`) the **whole shared oven** runs at 4x (`OvenPolicy.Speed`; any other batch in it speeds up too) and that customer's patience is **paused** (`OvenPolicy.PatienceDrains`). Bake becomes about cookie 10 s, croissant 15, muffin 19, cake 30. Mix and Top time still drain patience, other customers' patience is unaffected, drinks and walk-ins are unchanged. When the pull happens, or the order is cancelled or the customer leaves, speed returns to 1x and patience drains again.
- **Cancelled special.** Cancelling returns the pastry to the case through `StockPlanner.ReturnOne` as a plain Q75 unit; if the case is full, it first drops one unit of the lowest-quality pastry present (possibly the same pastry), so the pastry is never lost.
- **Oven alert in the café.** `CafeScreen` shows a small clock icon (`OvenPolicy.NeedsAttention`: a slot almost done, golden or burnt) so a batter left in the oven is noticed outside a station shell. Notification only.
- Special variants ("warm cookie", "extra golden") do not exist yet; the special stays "any unlocked ItemId".

### Station proposals P1-P9: status
All nine were implemented in WP-O (or earlier) exactly as proposed in docs/reports/WP-H.md and are **implemented as proposed, pending your approval**; none has been signed off yet. Change the named constant or the rule here first if you disagree.
| # | Proposal | Where it lives |
|---|---|---|
| P1 | `PastryStock` parallel to `DayPlan`, plain stock = Q75 | `PastryStock.DefaultStockQuality` |
| P2 | Walk-in pastries tip on stock quality, not 1.0 | `CafeScreen.Serve` |
| P3 | Under 40 points still pays the sale, tip from the unchanged formula | `QualityMap`, `TipCalculator` |
| P4 | 3 stars on a regular = +1 chat point | `FriendshipRule` |
| P5 | Whisk weight 20 | `OrderScore.Weights` |
| P6 | Pour patterns by hearts: Heart 2, Tulip 4, Rosetta 5 | `PourUnlocks` |
| P7 | Prep baking: batch of 4, Mix + Bake, 4x oven | `BatchBake`, `Oven.PrepOvenSpeed` |
| P8 | Under-baked ramp 20 to 100 over 0.35..0.64 | `Oven.UnderRampStartScore` |
| P9 | Special pastries made to order, bake at 4x with patience paused while waiting on the bake | `OvenPolicy`, `StationSession.WaitingOnBake` |

### Stations: tuning numbers added by the logic packages (WP-J, WP-K)
- Oven: `GoldenBand` is clamped to 0.35..0.93; `BakeSlot.Stage` follows it (Golden from `GoldenBand.Min`), so a pastry that scores 100 never shows as Under.
- Mix: a Tough bowl (stir >= 0.90) never scores above `ToughMaxScore` 30. Bowl state Smooth covers 0.78..0.90 (the gap the table left). Whisk (matcha) has no such cap: past `ClumpedFrom` 0.9 it just uses the band falloff (inconsistency, tune after playtest).
- Steam: foam green band half-width 0.1 cm; Bubbly is proportional (`BubblyFraction` = share of foam made below depth 0.05; foam score x (1 - 0.5 x fraction)), not latched.
- Levelling tamper upgrade also widens the tamp pressure band (side effect of `Difficulty.Apply`), accepted.
- Dust fills at `DustRatePerSecond` 0.25 per second of hover; `Oven.Tick` is one clamped add (no substeps).
