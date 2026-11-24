# Phase 2 · Stations — work package prompts (WP-H … WP-O)

Prerequisite: unzip `little-bean-phase2-pack.zip` so its contents sit at `art/stations/`
(`art/stations/README.md`, `art/stations/screens/`, `art/stations/stations/layout.json`, …), and commit it on main.

Run order (merge each wave into main before creating the next wave's worktrees):

| Wave | Packages | Notes |
|------|----------|-------|
| 1 | WP-H | contracts, rules, art keys; everything else reads these |
| 2 | WP-I, WP-L | Godot-free station core ‖ station shell UI (no shared files) |
| 3 | WP-J, WP-K | coffee logic ‖ bakery logic (both build on WP-I) |
| 4 | WP-M, WP-N | coffee screens ‖ bakery screens (build on L + J / L + K) |
| 5 | WP-O | wire stations into the café loop, prep baking, scoring → tips |

---

````markdown
# WP-H: station contracts & rules (paste into a fresh session in worktree `../cozy-brew-wp-h`, branch `wp-h`)

```
Do this yourself in the lead session (no godot-builder agent): this package writes the contracts the builders follow.

Read first: CLAUDE.md, docs/ARCHITECTURE.md, docs/CONTRACTS.md (whole file, incl. the ownership table and how existing WP sections are written),
docs/GAME_RULES.md, README.md, the art docs, art/stations/README.md, art/stations/stations/layout.json, art/stations/strips/manifest.json.
Also read: scripts/art/ArtKeys.cs, scripts/data/*.cs, scripts/cafe/logic/TipCalculator.cs, scripts/cafe/logic/DayPlan.cs, scripts/core/GameState.cs.

Goal: turn the phase-2 station design into (1) a "Stations" section of GAME_RULES, (2) contract sections WP-I…WP-O plus ownership-table rows,
(3) ArtKeys for every station asset, (4) an ARCHITECTURE section. No gameplay code.

You OWN (create/edit): docs/GAME_RULES.md (new "Stations" section only), docs/CONTRACTS.md (new WP-I…WP-O sections + ownership rows),
  docs/ARCHITECTURE.md (new "Stations" section only), scripts/art/ArtKeys.cs (additions only), docs/reports/WP-H.md.
You must NOT edit: anything else, and no existing rule or contract text. If the design conflicts with an existing rule, keep the existing rule,
  write the conflict and your proposed resolution in the report.

GAME_RULES "Stations" — write these as tables, every number a named constant the builders will copy:
- Common: each step scores 0–100. Score 100 inside the green band, falling linearly to 0 over a falloff width outside it (pick one width per meter).
  Stars: >=90 three, 70–89 two, 40–69 one, <40 none (still pays, no tip). Order quality fed to the existing TipCalculator = score / 100
  (do NOT change the tip formula; if GAME_RULES tips assume a different quality scale, map it and note it).
  Difficulty: green bands shrink 5% per in-game week, floor at 60% of base width. Upgrades widen one band by 25%: Grinder scale (grind),
  Levelling tamper (bubble ring), Thermometer clip (steam temp), Oven light (bake). Relaxed mode: every band x2, ovens pause while you are not on the Oven tab.
  3 stars on an order from a regular = +1 chat point (reuse ChatPointsPerHeart). Mark this one as a proposal in the report.
- Coffee step weights: Grind 15, Tamp 20, Pull 25, Steam 20, Pour 20; renormalise over the steps a drink actually uses.
  Drink steps: Espresso = Grind, Tamp, Pull. Latte = all five. Matcha = Whisk (stir meter), Steam, Pour. Cocoa = Steam, Pour. Iced coffee = Grind, Tamp, Pull.
- Grind: hold to grind, ~2.4 g/s slowing to 40% speed above 16 g; target 17.5–18.5 g; max 22 g.
- Tamp: hold to press, pressure 0..1 rises ~0.45/s; green 0.62–0.80. Bubble drifts (seeded wobble, ~6 px/s at 1x) and is steered;
  ring radius 3.5 px on a 9 px level. Score = pressureScore × levelScore. Result sprite: Tamped (>=70), Uneven (40–69), Channel (<40).
- Pull: click start / click stop. Stream stage by time: Dark 0–8 s, Tiger 8 s → tiger end, Blonde after. Nominal tiger window 25–30 s.
  Dose shifts the window ±1.5 s per gram from 18 g (under = earlier). Uneven tamp: −3 s; Channel: −6 s and the stream flickers blonde
  (1 frame in 4) from 12 s. Score from stop time vs the shifted window. Cup fill frame 0–4 follows elapsed / tiger end.
- Steam: hold to steam, wand depth 0 (surface) .. 1 (deep), steered. Temperature 5 °C → rises 3.2 °C/s; green 55–65 °C; scald > 75 °C.
  Depth < 0.2 = stretch (foam +0.12 cm/s); depth < 0.05 = bubbly (big bubbles, foam score −50%); else roll (foam turns silky).
  Foam targets: flat white 0.5 cm, latte 1.0, cappuccino 2.0, matcha 1.0, cocoa 0.5; "extra foam" +0.5. Score = 50% temp + 50% foam.
- Pour: TracePath over the crema circle; milk only becomes visible once the cup is 50% full. Score = coverage of the ghost − spill outside it.
  Patterns: Blob (free), Heart, Tulip, Rosetta (unlocks: write the rule, tie to friendship or coins per existing progression).
- Bakery weights: Mix 30, Bake 40, Top 30. Pastries: Croissant 60 s, Muffin 75 s, Cookie 40 s, Cake 120 s (game seconds).
- Mix: recipe per pastry (Croissant: flour, butter, milk, sugar · Muffin: flour, egg, butter, sugar, milk, berries · Cookie: flour, butter,
  sugar, egg, choc · Cake: flour, egg, butter, sugar, milk). Wrong ingredient bounces back (no penalty). Stir: each full circle around the
  dotted ring adds 0.06 × roundness (0..1); green 0.55–0.78; above 0.9 = tough. Bowl sprite: dry < 0.2 ≤ streaky < 0.55 ≤ smooth ≤ 0.78 < tough.
- Bake: 3 slots. Stage by fraction of cycle: raw < 0.35, under < 0.64, golden < 0.93, burnt ≥ 0.93. Score 100 in 0.64–0.82, linear to 50 at 0.93,
  10 when burnt, 0 if pulled raw. "Almost done" alert at 0.60. Ovens tick in the background on any screen.
- Top: Croissant = dust, Muffin = streusel or drizzle (ticket says which), Cookie = drizzle, Cake = frosting + berries (place).
  Drizzle = TracePath; Dust = coverage meter, green 0.6–0.85; Place = N marked spots, hit radius 4 px at 1x, extra clicks −5 each.
- Prep vs to-order: in the Prep phase the player bakes batches that fill DayPlan pastry stock (quality stored per batch); walk-in pastry
  orders come from stock with no minigame; specials ("extra golden", "warm cookie") go Mix → Bake → Top while open.
  Write how this fits the existing DayPlan/Prep rules; if it doesn't, propose and flag.

CONTRACTS: one section per package with exact types, signatures and file paths, matching the prompts' ownership:
WP-I scripts/stations/logic/core/** (Band, Meter, TracePath, StepId, StepResult, OrderScore, StarRating, Difficulty, StationUpgrade, Relaxed);
WP-J scripts/stations/logic/coffee/** + scripts/data/DrinkSteps.cs; WP-K scripts/stations/logic/bakery/** + scripts/data/PastryRecipes.cs;
WP-L scenes/stations/StationShell.tscn, scenes/stations/widgets/**, scripts/stations/ui/shell/**, scripts/stations/ui/widgets/**,
  scripts/stations/StationLayout.cs, project.godot (input map only); include IStationScreen (Bind, Enter, Exit, Tick, Finished event with StepResults)
  and the input action names (station_hold, station_left/right/up/down, station_tab_next/prev);
WP-M scenes/stations/coffee/**, scripts/stations/ui/coffee/**; WP-N scenes/stations/bakery/**, scripts/stations/ui/bakery/**;
WP-O: list the EXISTING files it may edit (the café scene/script that starts an order, GameState additions, the Prep phase, settings for Relaxed)
  by exact path, after reading the code. Smoke suite file names per package: scripts/dev/<Name>Smoke.cs.

ArtKeys: add a key for every file the scenes will load from art/stations/ (screens/*_bg.png, stations/<station>/*.png, the 1x pastries,
ingredients, top_tools, stream frames, latte art). Follow the existing ArtKeys naming. Include the pitcher interior rect (5,12,50,68) and
wand x 9 as named constants next to the pitcher key, or in the contract if ArtKeys only holds paths.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; every new ArtKeys path exists on disk (check with a
one-off script, do not commit it); headless smoke prints SMOKE OK (run `"$GODOT" --headless --path . --import` first). Write docs/reports/WP-H.md
listing every conflict/proposal for me to approve, commit on wp-h, do not merge. Reply with a short summary and the report path.
```
````

---

````markdown
# WP-I: station core logic (paste into a fresh session in worktree `../cozy-brew-wp-i`, branch `wp-i`)

```
Use the godot-builder agent to implement work package WP-I (station core logic) of Little Bean Café, in this worktree on branch wp-i.

Read first: CLAUDE.md, docs/ARCHITECTURE.md (section "Stations"), docs/CONTRACTS.md (section "WP-I" and the ownership table),
docs/GAME_RULES.md (section "Stations"), README.md (Commands).
Also read the source you build on: scripts/cafe/logic/TipCalculator.cs, scripts/cafe/logic/PatienceMeter.cs, tests/CozyBrew.Tests/CafeTipTests.cs
(or whichever Cafe*Tests show the house test style).

Goal: the Godot-free building blocks every station uses, fully unit tested.

You OWN (create/edit): scripts/stations/logic/core/**, tests/CozyBrew.Tests/StationCore*Tests.cs, docs/reports/WP-I.md.
You must NOT edit: anything else. Request changes in your report.

Build exactly the types in the contract, numbers from GAME_RULES "Stations" (each one named constant):
Band (min, max, Contains, Scale(factor) around its centre), Meter (value 0..1 or a unit range, rate with optional slow zone, Hold/Release/Tick(dt),
Stop, Score using band + falloff, IsOver(warnFrom)), StirTracker (shared circle counting, see contract), TracePath (ghost points; AddSample; Coverage = fraction of ghost within hit radius of a sample;
Spill = fraction of samples farther than spill radius; MeanDistance; Score), StepId, StepResult, OrderScore (weighted, renormalised over the steps
present), StarRating, StationUpgrade, Difficulty (band scale from week, upgrades, Relaxed; floor from GAME_RULES).
No `using Godot;` anywhere under scripts/stations/logic.

Tests must cover at least:
- Band: Contains edges inclusive, Scale keeps centre, Scale never inverts.
- Meter: hold rises at rate, slow zone halves/slows as specified, never exceeds max or goes below 0, release stops, Score 100 in band,
  linear falloff, 0 beyond falloff, Tick with dt 0 is a no-op.
- TracePath: perfect trace = coverage 1 and spill 0, empty samples = 0, half the path = ~0.5, samples far away count as spill,
  deterministic regardless of sample order.
- OrderScore: worked examples for Espresso (3 steps) and Latte (5 steps) renormalise correctly; missing step throws or is rejected per contract.
- StarRating thresholds at 39/40/69/70/89/90. Difficulty: week 0 = 1.0, shrinks 5%/week, floor 0.6, each upgrade ×1.25 on its step only, Relaxed ×2.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; the headless smoke test prints SMOKE OK
(run `"$GODOT" --headless --path . --import` first in this fresh worktree). Write docs/reports/WP-I.md (format in the agent file),
commit on wp-i, do not merge. Reply with a short summary and the report path.
```
````

---

````markdown
# WP-L: station shell UI (paste into a fresh session in worktree `../cozy-brew-wp-l`, branch `wp-l`)

```
Use the godot-builder agent to implement work package WP-L (station shell UI) of Little Bean Café, in this worktree on branch wp-l.

Read first: CLAUDE.md, docs/ARCHITECTURE.md (section "Stations"), docs/CONTRACTS.md (section "WP-L" and the ownership table),
docs/GAME_RULES.md (section "Stations"), README.md (Commands), art/stations/README.md, art/stations/stations/layout.json.
Also read the source you build on: scripts/art/ArtKeys.cs, the existing UI kit scenes/scripts (9-slice panel, button, fonts) named in ARCHITECTURE,
one existing ISmokeSuite in scripts/dev/.

Goal: the frame every station screen lives in, plus the reusable widgets, so WP-M and WP-N only build station content.
This package does not depend on WP-I: widgets take plain values (floats, bands as min/max), not Meter objects.

You OWN (create/edit): scenes/stations/StationShell.tscn, scenes/stations/widgets/**, scripts/stations/ui/shell/**, scripts/stations/ui/widgets/**,
  scripts/stations/StationLayout.cs, scripts/stations/StationArt.cs, project.godot (input map additions only), scripts/dev/StationShellSmoke.cs, docs/reports/WP-L.md.
You must NOT edit: anything else. Request changes in your report.

Build what the contract lists:
- IStationScreen exactly as specified (Bind, Enter, Exit, Tick, Finished).
- StationShell: 320×180 base scaled by an integer (pixel snap, Nearest), a background slot, a screen slot, and the HUD from the mockups
  (art/stations/screens/*_mockup_4x.png are the reference): TicketPanel (top-left: who, menu icon, line 1, line 2), StepTracker (done / active /
  todo markers), InstructionPanel (step name, one sentence, key chips), TabsBar (Order, Espresso, Milk, Mix, Oven, Top; SetAlert(tab, bool)
  shows the red dot; switching tabs keeps every screen alive so background work keeps ticking).
- Widgets drawn in code with the palette (no new sprites): MeterView (horizontal or vertical: frame, green band, warn band, fill, marker),
  RingTimerView (green arc, burnt arc, progress, needle), TraceView (ghost dotted line + player line), KeyChip.
- StationLayout: loads layout.json, returns Rect2I per (screen, part) and the counter line; throws a clear error for unknown names.
- Input actions: the names in the contract, bound to Space/left mouse for hold, arrows + WASD for steer, Q/E for tabs.

Smoke (scripts/dev/StationShellSmoke.cs, an ISmokeSuite): shell instantiates headless; each tab switch calls Exit/Enter in order on a dummy
IStationScreen; SetAlert toggles; StationLayout loads all five screens and every part named in layout.json; every station ArtKeys path loads
as a Texture2D; MeterView/RingTimerView accept edge values (0, 1, band at the ends) without throwing.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; the headless smoke test prints SMOKE OK
(run `"$GODOT" --headless --path . --import` first in this fresh worktree). Write docs/reports/WP-L.md (format in the agent file) with a screenshot
path if your agent can capture one, commit on wp-l, do not merge. Reply with a short summary and the report path.
```
````

---

````markdown
# WP-J: coffee bar logic (paste into a fresh session in worktree `../cozy-brew-wp-j`, branch `wp-j`)

```
Use the godot-builder agent to implement work package WP-J (coffee bar logic) of Little Bean Café, in this worktree on branch wp-j.

Read first: CLAUDE.md, docs/ARCHITECTURE.md (section "Stations"), docs/CONTRACTS.md (section "WP-J" and the ownership table),
docs/GAME_RULES.md (section "Stations": Common, Coffee, Grind, Tamp, Pull, Steam, Pour), README.md (Commands).
Also read the source you build on: scripts/stations/logic/core/*.cs, scripts/data/*.cs (menu items), tests/CozyBrew.Tests/StationCore*Tests.cs.

Goal: Godot-free models for every coffee step and a sequencer that runs a drink's steps and produces an OrderScore.

You OWN (create/edit): scripts/stations/logic/coffee/**, scripts/data/DrinkSteps.cs, tests/CozyBrew.Tests/Coffee*Tests.cs, docs/reports/WP-J.md.
You must NOT edit: anything else (including scripts/stations/logic/core; request changes in your report).

Build exactly the contract types with GAME_RULES numbers (each one named constant):
DrinkSteps (menu item → ordered StepIds), GrindModel (grams, slow zone, score), TampModel (pressure Meter + 2D bubble with seeded wobble and
steer input; TampQuality Tamped/Uneven/Channel), ShotModel (takes dose + TampQuality; stage Dark/Tiger/Blonde, flicker frames, cup fill 0–4,
shifted window, score), SteamModel (depth, foam cm, temperature, state Cold/Stretch/Silky/Bubbly/Scald, target foam by drink + extra foam, score),
PourModel (TracePath with ghost point sets for Blob/Heart/Tulip/Rosetta in a unit circle; milk visible after 50% fill; score),
CoffeeOrderRun (current step, Submit(StepResult), Next, IsDone, OrderScore). Matcha's Whisk reuses a Meter like the stir meter.
No `using Godot;`. All randomness through an injected seeded Random.

Tests must cover at least:
- DrinkSteps: every menu item that is a drink maps to the steps in GAME_RULES; Iced coffee and Espresso have no Steam/Pour.
- Grind: release in band = 100; slow zone kicks in above the threshold; 22 g cap.
- Tamp: centred bubble + green pressure = Tamped/100; tilted = Uneven; both bad = Channel; same seed = same wobble path.
- Shot: stage changes at 8 s and at the shifted tiger end; under-dose and Uneven/Channel shift the window by the GAME_RULES amounts;
  Channel flickers from 12 s; stopping in the window scores 100; cup fill monotonic 0→4.
- Steam: temperature rises at rate, scald above 75 °C, Bubbly halves foam score, extra foam raises the target by 0.5, cocoa target 0.5.
- Pour: tracing the ghost scores high, nothing poured = 0, pouring outside lowers the score; milk invisible before 50%.
- CoffeeOrderRun: Espresso runs 3 steps then IsDone; Latte 5; submitting out of order is rejected; OrderScore matches a worked example.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; the headless smoke test prints SMOKE OK
(run `"$GODOT" --headless --path . --import` first in this fresh worktree). Write docs/reports/WP-J.md (format in the agent file),
commit on wp-j, do not merge. Reply with a short summary and the report path.
```
````

---

````markdown
# WP-K: bakery logic (paste into a fresh session in worktree `../cozy-brew-wp-k`, branch `wp-k`)

```
Use the godot-builder agent to implement work package WP-K (bakery logic) of Little Bean Café, in this worktree on branch wp-k.

Read first: CLAUDE.md, docs/ARCHITECTURE.md (section "Stations"), docs/CONTRACTS.md (section "WP-K" and the ownership table),
docs/GAME_RULES.md (section "Stations": Common, Bakery, Mix, Bake, Top, Prep vs to-order), README.md (Commands).
Also read the source you build on: scripts/stations/logic/core/*.cs, scripts/data/*.cs, scripts/cafe/logic/DayPlan.cs (read only),
tests/CozyBrew.Tests/StationCore*Tests.cs.

Goal: Godot-free models for mixing, a three-slot oven that runs in the background, toppings, and a sequencer for made-to-order pastries.

You OWN (create/edit): scripts/stations/logic/bakery/**, scripts/data/PastryRecipes.cs, tests/CozyBrew.Tests/Bakery*Tests.cs, docs/reports/WP-K.md.
You must NOT edit: anything else (DayPlan integration belongs to WP-O; request changes in your report).

Build exactly the contract types with GAME_RULES numbers (each one named constant):
PastryRecipes (ingredients, bake seconds, topping kind per pastry), MixModel (TryAdd → false for wrong/duplicate ingredient, IsReady when all in;
StirSample(angle) counts full circles with a roundness factor, progress Meter, BowlState Dry/Streaky/Smooth/Tough, score),
Oven (3 BakeSlots; Insert, Pull, Tick(dt), Paused; per slot Fraction, Stage Raw/Under/Golden/Burnt, Score on pull; AnyAlmostDone),
ToppingModel with Drizzle (TracePath), Dust (coverage Meter), Place (spots in normalised coords per pastry, hit radius, extra-click penalty),
BakeryOrderRun (Mix → Bake → Top, OrderScore) and BatchBake (prep: N pastries of one kind, quality per batch from Mix + Bake).
No `using Godot;`. Randomness through an injected seeded Random.

Tests must cover at least:
- PastryRecipes: all four pastries present, times 40/60/75/120, topping kinds per GAME_RULES.
- Mix: wrong ingredient rejected, duplicate rejected, stirring before all ingredients does nothing (or per contract), a perfect circle adds more
  than a scribble, bowl state thresholds, overmixing reaches Tough and scores low.
- Oven: stage thresholds at 0.35/0.64/0.93, score 100 in 0.64–0.82, 50 at 0.93, 10 burnt, 0 raw; three slots independent; Insert into a full
  oven fails; Pull of an empty slot is harmless; Paused stops time; AnyAlmostDone flips at 0.60; large dt does not skip past Burnt incorrectly.
- Toppings: perfect drizzle high, no drizzle 0; dust above the band loses points; place: all spots hit = 100, misses and extra clicks reduce it.
- BakeryOrderRun order and OrderScore worked example; BatchBake yields N with the batch quality.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; the headless smoke test prints SMOKE OK
(run `"$GODOT" --headless --path . --import` first in this fresh worktree). Write docs/reports/WP-K.md (format in the agent file),
commit on wp-k, do not merge. Reply with a short summary and the report path.
```
````

---

````markdown
# WP-M: coffee station screens (paste into a fresh session in worktree `../cozy-brew-wp-m`, branch `wp-m`)

```
Use the godot-builder agent to implement work package WP-M (coffee station screens) of Little Bean Café, in this worktree on branch wp-m.

Read first: CLAUDE.md, docs/ARCHITECTURE.md (section "Stations"), docs/CONTRACTS.md (section "WP-M" and the ownership table),
docs/GAME_RULES.md (section "Stations"), README.md (Commands), art/stations/README.md, art/stations/stations/layout.json.
Look at art/stations/screens/espresso_mockup_4x.png and milk_mockup_4x.png: they are the target look.
Also read the source you build on: scripts/stations/logic/core/*.cs, scripts/stations/logic/coffee/*.cs, scripts/stations/ui/**,
scenes/stations/StationShell.tscn, scenes/stations/widgets/**, scripts/stations/StationLayout.cs, scripts/art/ArtKeys.cs.

Goal: playable Espresso and Milk screens that implement IStationScreen and drive the WP-J models.

You OWN (create/edit): scenes/stations/coffee/**, scripts/stations/ui/coffee/**, scripts/dev/CoffeeStationSmoke.cs, docs/reports/WP-M.md.
You must NOT edit: anything else (models, shell, widgets, ArtKeys, project.godot). Request changes in your report.

Build:
- EspressoStation (Grind → Tamp → Pull on one screen): espresso_bg + parts placed from StationLayout. Grind: hold, dose MeterView at "dose_meter".
  Tamp: tamper_top_r23 over basket_r30__loose, bubble_level on the knob moving with the model, pressure MeterView at "pressure_meter";
  on release swap the basket to __tamped/__uneven/__channel. Pull: shot_stream frames at 8 fps using the stream strip colour set for the stage
  (with flicker), cup__fill0–4, RingTimerView at "shot_timer" with the shifted window.
- MilkStation (Steam → Pour): pitcher_shell_56x72 with milk and foam drawn as rects inside the interior rect, the wand moving with depth,
  steam puffs while steaming, thermometer MeterView (vertical) at "thermometer". Pour: cup_top_r34__crema, TraceView with the order's pattern
  mapped to the crema circle, milk shown only after 50% fill, pour_pitcher following the cursor.
- Each screen updates StepTracker and InstructionPanel text per step, skips steps the drink doesn't use (from DrinkSteps), and raises Finished
  with the StepResults. Mouse/touch first, keys as backup, exactly the contract's input actions.

Smoke (scripts/dev/CoffeeStationSmoke.cs): instantiate both screens headless in a StationShell; drive a scripted perfect latte (inputs at the right
times via Tick) and a sloppy one; assert perfect >= 90 and sloppy < 70; assert the basket sprite and stream stage change as expected;
Espresso skips Steam/Pour.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; the headless smoke test prints SMOKE OK
(run `"$GODOT" --headless --path . --import` first in this fresh worktree). Write docs/reports/WP-M.md (format in the agent file),
commit on wp-m, do not merge. Reply with a short summary and the report path.
```
````

---

````markdown
# WP-N: bakery station screens (paste into a fresh session in worktree `../cozy-brew-wp-n`, branch `wp-n`)

```
Use the godot-builder agent to implement work package WP-N (bakery station screens) of Little Bean Café, in this worktree on branch wp-n.

Read first: CLAUDE.md, docs/ARCHITECTURE.md (section "Stations"), docs/CONTRACTS.md (section "WP-N" and the ownership table),
docs/GAME_RULES.md (section "Stations"), README.md (Commands), art/stations/README.md, art/stations/stations/layout.json.
Look at art/stations/screens/mix_mockup_4x.png, oven_mockup_4x.png and top_mockup_4x.png: they are the target look.
Also read the source you build on: scripts/stations/logic/core/*.cs, scripts/stations/logic/bakery/*.cs, scripts/data/PastryRecipes.cs,
scripts/stations/ui/**, scenes/stations/StationShell.tscn, scenes/stations/widgets/**, scripts/stations/StationLayout.cs, scripts/art/ArtKeys.cs.

Goal: playable Mix, Oven and Top screens that implement IStationScreen and drive the WP-K models.

You OWN (create/edit): scenes/stations/bakery/**, scripts/stations/ui/bakery/**, scripts/dev/BakeryStationSmoke.cs, docs/reports/WP-N.md.
You must NOT edit: anything else. Request changes in your report.

Build:
- MixStation: mix_bg; the nine ingredients at their "shelf_*" anchors, draggable into the bowl (wrong ones bounce back with a small tween);
  added ones lined up at "added_*"; bowl_w104__<state> swapped from the model; stir by moving the cursor in circles around "stir_ring"
  (centre and radii from the layout) with a dotted ring drawn in code; whisk follows the cursor; stir MeterView at "stir_meter".
- OvenStation: oven_bg; the Oven model is passed in via Bind (do not create your own; it must keep ticking when this tab is hidden).
  Pastry sprites in the window at "slot_*_pastry" swapped by Stage; RingTimerView at "slot_*_timer"; click a slot to pull; pulled items go to
  the cooling rack anchors; waiting raw items at "waiting_*" drag into a free slot.
- TopStation: top_bg; tools at "tool_*" (selected tool highlighted, held tool follows the cursor); hero pastry at "hero_pastry":
  hero_muffin__plain for muffins, the 16 px sprite scaled ×4 (Nearest) for croissant/cookie/cake until hero art exists; drizzle with TraceView
  (muffin path from layout.json; for other pastries build a zigzag over the sprite bounds); dust coverage while hovering; place spots drawn
  as faint markers; finished pastries move to "plate_*".
- Each screen updates StepTracker and InstructionPanel per step and raises Finished with StepResults.

Smoke (scripts/dev/BakeryStationSmoke.cs): headless; scripted perfect and sloppy runs for a muffin through Mix → Oven → Top, perfect >= 90,
sloppy < 70; Oven keeps advancing while the Mix screen is the active tab; bowl sprite state follows the meter.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; the headless smoke test prints SMOKE OK
(run `"$GODOT" --headless --path . --import` first in this fresh worktree). Write docs/reports/WP-N.md (format in the agent file),
commit on wp-n, do not merge. Reply with a short summary and the report path.
```
````

---

````markdown
# WP-O: stations in the café loop (paste into a fresh session in worktree `../cozy-brew-wp-o`, branch `wp-o`)

```
Use the godot-builder agent to implement work package WP-O (station integration) of Little Bean Café, in this worktree on branch wp-o.

Read first: CLAUDE.md, docs/ARCHITECTURE.md, docs/CONTRACTS.md (section "WP-O" and the ownership table), docs/GAME_RULES.md (whole file),
README.md (Commands), docs/reports/WP-H.md … WP-N.md (open requests and known issues).
Also read the source you build on: scripts/core/GameState.cs, scripts/cafe/** (logic and scenes), scripts/stations/**, scenes/stations/**,
every file WP-O is allowed to edit per the contract.

Goal: the phase-2 stations replace the instant "serve" in the café loop, background ovens work across the whole day, prep baking fills the case,
and station scores drive tips, stars and friendship.

You OWN (create/edit): exactly the files listed under WP-O in docs/CONTRACTS.md, scripts/stations/integration/**,
  tests/CozyBrew.Tests/StationIntegration*Tests.cs, scripts/dev/StationIntegrationSmoke.cs, docs/reports/WP-O.md.
You must NOT edit: anything else, including the models and screens from WP-I…WP-N (bugs go in the report with a repro).

Wire up:
- "Start brewing" on a drink order opens StationShell with the right TicketPanel and the drink's steps; on Finished compute OrderScore,
  show stars, pass quality = score / 100 into the existing TipCalculator, apply the 3-star friendship rule from GAME_RULES.
- One Oven instance for the day, ticked from the café loop (in the café view too); TabsBar alert from AnyAlmostDone; Relaxed pauses it off-tab.
- Prep phase: BatchBake runs fill DayPlan pastry stock with per-batch quality; walk-in pastry orders use stock (no minigame);
  specials go through BakeryOrderRun.
- Difficulty from GameState (week, owned upgrades, Relaxed). Upgrades as a GameState set with a dev toggle; buying them is out of scope.
- Reset station state on NewGame / AdvanceDay alongside the existing resets.

Tests (xUnit, Godot-free parts in scripts/stations/integration): quality mapping, star → friendship rule, stock decrement from batches,
special-order routing. Smoke (scripts/dev/StationIntegrationSmoke.cs): a scripted day with one latte, one walk-in muffin from stock and one
special cookie; ovens advance while on the coffee tab; tips and chat points change as the rules say; resets on AdvanceDay.

Done when: `dotnet build` 0 errors/0 warnings; `dotnet test tests/CozyBrew.Tests` green; the headless smoke test prints SMOKE OK
(run `"$GODOT" --headless --path . --import` first in this fresh worktree). Write docs/reports/WP-O.md (format in the agent file) with a short
manual playtest checklist for me, commit on wp-o, do not merge. Reply with a short summary and the report path.
```
````
