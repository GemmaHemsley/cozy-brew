# Architecture (MVP + phase 2 stations)

Goal: a playable loop **Title → Prep → Open → Close → next day**. Friendship story scenes and decor are out of the MVP, but the data model leaves room for them (see the end).

Godot terms used here, for a C# developer: a **scene** (`.tscn`) is a saved tree of nodes you instance like a prefab; an **autoload** is a node Godot creates once at startup and keeps alive across scene changes (a singleton); a **signal** is Godot's observer pattern (like a C# event); a **Control** is a UI node; a **CanvasLayer** draws on a separate layer above the world; a **Tween** animates properties over time.

## Build status
| Piece | Status |
|---|---|
| `GameState` autoload, `Menu`/`MenuItem`, `ArtCatalog`/`ArtKeys`/`Palette`, `CafeTheme`, `AudioHooks` (no-op) | **Done** |
| xUnit project, headless smoke test, input actions (`confirm` Z/Enter, `cancel` X/Esc) | **Done** |
| WP-A core logic (moods, tips, spawner, day plan/summary, roster, chat lines) | **Done** (merged into `integration`) |
| WP-B screen shell (`SceneRouter`, Title/Prep/Open/Close stubs, HUD) | **Done** (merged into `integration`) |
| WP-C café world views (room, barista, cat, customer, ticket, dialogue box) | **Done** (merged into `integration`) |
| WP-D brew (timing bar, brew panel, recipes) | **Done** (merged into `integration`) |
| WP-E integration (the real loop, Prep, Close) | **Done** (merged into `integration`) |
| WP-F tuning and polish | **Done** (merged) |
| WP-G polish round 2 (12 px font, tutorial hints, brew clarity, 6 s first customer) | **Done** (merged) |
| WP-H phase-2 contracts, rules, `StationArtKeys` | **Done** (merged) |
| WP-I station core logic (`Band`, `Meter`, `TracePath`, `StirTracker`, `OrderScore`, `StarRating`, `Difficulty`) | **Done** (merged) |
| WP-J coffee logic (`Grind/Tamp/Shot/Steam/Whisk/PourModel`, `CoffeeOrderRun`, `DrinkSteps`) | **Done** (merged) |
| WP-K bakery logic (`MixModel`, `Oven`, `ToppingModel`, `BakeryOrderRun`, `BatchBake`, `PastryRecipes`) | **Done** (merged) |
| WP-L station shell and widgets (`StationShell`, tabs, ticket, `MeterView`, `StationLayout`, `StationArt`) | **Done** (merged) |
| WP-M coffee screens (`EspressoStation`, `MilkStation`) | **Done** (merged) |
| WP-N bakery screens (`MixStation`, `OvenStation`, `TopStation`) | **Done** (merged) |
| WP-O integration (`StationSession`, `OrderTab`, Prep baking, oven HUD icon) | **Done** (merged; manual playtest checklist in docs/reports/WP-O.md is still to be walked through by a human) |

Verified on `main` after merging WP-O (docs/reports/WP-O.md "Review fixes"): `dotnet build` 0 warnings / 0 errors; `dotnet test` **342 passed**; headless smoke **`SMOKE OK (624 checks)`**. Windowed screenshots exist for the station screens and Prep (docs/reports/WP-L..WP-O PNGs); the full playtest has not been signed off.

### Resolved in WP-E / still open
Resolved:
- `BlinkTimer.cs` is linked into the xUnit project (4 tests in `BlinkTimerTests.cs`); the duplicate checks in `WorldSmoke` were removed in WP-F.
- The deferred-emit path of `Customer.WalkTo`/`Leave` (called before the node is in the tree) is not used by the game: customers are added to the tree before `WalkTo`. It stays covered by the smoke suite only.
- Screens forward Z through `ScreenKit.HandleConfirm`; `GameState.LastSummary` and `NewUnlocksTomorrow` are filled before `AdvanceDay()`; pastries use `Plan.TryTakePastry`; the grind bar uses the Shot step config (0.7 cycles/s).

Still open:
- The day-5 Prep layout (4 pastry rows) fits 320x180 by minimum size only (188 x 166, `PrepScreen.PanelMinimumSize`); it needs a visual check.
- Biscuit and ticket-strip positions are hard-coded in `CafeScreen`.
- `OrderTicket` is 86 px wide, not the 80 px in `art/DESIGN_REFERENCE.md`; accept or tighten.
- `BrewPanel` dims nothing; the grind overlay has no focusable control (keyboard works via Z/X); no hover highlight on customers.

## Autoloads (registered in project.godot)
| Name | Job |
|---|---|
| `GameState` | All mutable game data: coins, day, clock, unlocked recipes, hearts, today's `DayPlan`, last `DaySummary`. Signals for changes. |
| `AudioHooks` | `PlaySfx(SfxId)` / `PlayMusic(MusicId)`; no-ops until audio exists. |
| `SceneRouter` (WP-B) | `GoTo(Screen)` with a short fade. Owns its own CanvasLayer for the fade. |

Static classes (no scene state, so not autoloads): `ArtCatalog`, `ArtKeys`, `Palette`, `Menu`, `Roster`, `ChatLines`, `TipCalculator`.
The project-wide `Theme` (`theme/cafe_theme.tres` → `CafeTheme`) is set in Project Settings > GUI > Theme.

## Flow
```
main.tscn (Main: boot only) ──► SceneRouter.GoTo(Title)
Title    "New day" ─► GameState.NewGame() ─► Prep
Prep     grind beans (TimingBar), fill pastry case, pick special ─► writes GameState.Plan ─► Open
Open     GameState.StartDay(); spawner schedule → customers arrive → order → brew → serve → tip → chat
         when DayTimeUp and the café is empty ─► GameState.LastSummary = summary ─► Close
Close    summary + "new tomorrow" ─► "Next day" ─► GameState.AdvanceDay() ─► Prep
```
No fail state: a slow day just means fewer tips.

## Open screen internals (WP-E wires these together)
`CafeScreen` (root of `Open.tscn`) owns a small state machine per customer: `Arriving → Waiting (patience drains) → Ordering (dialogue box) → Brewing (BrewPanel) → Served (tip) → Chatting (optional) → Leaving`; or `WalkedOut` if patience hits 0.
- Logic (Godot-free, unit tested): `CustomerSpawner`, `PatienceMeter`, `TipCalculator`, `CounterSlots`, `DayPlan`, `DaySummary`.
- Views (Godot): `CafeRoom`, `Barista`, `Biscuit`, `Customer`, `OrderTicket`, `DialogueBox`, `Hud`.
- Brew: `BrewPanel` hosts one `TimingBar` per recipe step.
No walk or seated sprites exist, so customers slide to a counter slot with a Tween and stand there; all positions are whole pixels.

## Folders
```
scripts/core/      GameState, AudioHooks, SceneRouter, Screen, SfxId, MusicId
scripts/data/      MenuItem, Menu, enums, CustomerDef, Roster, ChatLines          (Godot-free)
scripts/art/       ArtCatalog, ArtKeys, ArtEntry, Palette                          (only ArtKeys is Godot-free)
scripts/cafe/logic/  Mood, PatienceMeter, TipCalculator, CustomerSpawner, ...      (Godot-free)
scripts/cafe/view/   CafeRoom, Barista, Biscuit, Customer, OrderTicket, DialogueBox, BlinkTimer, RoomPreview (dev)
scripts/brew/logic/  BrewStep, BrewRecipes, TimingBarMath, ...                     (Godot-free)
scripts/brew/        BrewPanel, TimingBar
scripts/screens/   ScreenKit, TitleScreen, PrepScreen, CafeScreen, CloseScreen
scripts/ui/        CafeTheme, Hud, HintBar
scripts/stations/  phase 2 stations (see the Stations section at the end)
scripts/dev/       SmokeTest + one *Smoke.cs suite per package (not game code)
scenes/            Title, Prep, Open, Close (.tscn)   scenes/actors  scenes/brew  scenes/ui  scenes/dev
tests/CozyBrew.Tests/   xUnit, compiles only the Godot-free folders above (plus scripts/stations/logic and scripts/stations/integration)
```
Every class is `public partial class` (Godot nodes) with filename == class name. Global namespace (no `namespace` blocks).

## Room for later (do not build now)
- **Friendship stories:** `RegularId` + `GameState` hearts and chat points exist; a future `StoryScene` keyed by `(RegularId, heart level)` plugs in where hearts change (`HeartsChanged` signal). `CustomerDef` already has room for a favourite ("usual") order.
- **Decor / coziness:** `GameState` will gain `OwnedDecor` and `Coziness`; `CustomerDef.MinCoziness` gates new customer types; `CustomerSpawner` already takes the available-customer list as input.
- **Recipe shop:** `MenuItem.UnlockCost` exists (0 = free on its unlock day).
- **Save/load:** `GameState` is plain data; serialise it by item/regular *names*, not numbers.
- **Audio:** fill in `AudioHooks`; call sites exist.
- **Pour art, walk cycles, seated poses:** art not made; swap in via `ArtCatalog`.

## Stations (phase 2, built: WP-H to WP-O)
Hands-on stations replace the single timing bar for drinks (coffee bar: Espresso and Milk screens) and add a bakery (Mix, Oven, Top). Rules and tuning numbers: docs/GAME_RULES.md "Stations"; APIs: docs/CONTRACTS.md "Phase 2" and its "Deviations recorded after merging WP-H to WP-O".

```
Open screen ("Start brewing") ──► CafeScreen.OnStartBrewing ──► OrderRouting.For(item, isSpecial)
   CoffeeStations     ──► StationSession.ForDrink          Espresso / Milk / Oven tabs, one CoffeeOrderRun shared by both screens
   BakeryMadeToOrder  ──► StationSession.ForPastryOrder    today's special pastry: Mix -> Oven -> Top (BakeryOrderRun)
   FromStock          ──► no shell: StockPlanner / PastryStock quality feeds the tip, no minigame
Prep "Bake x4"        ──► StationSession.ForBatch           Mix -> Oven (BatchBake), result stocked via StockPlanner

StationSession (scripts/stations/session) builds a StationShell (WP-L): ticket, step tracker, instructions, tabs
   Tabs: Order (OrderTab) · Espresso · Milk · Mix · Oven · Top     every screen stays alive; Tick(dt) runs for all of them
   EspressoStation / MilkStation (WP-M)   drive CoffeeOrderRun (WP-J)
   MixStation / OvenStation / TopStation (WP-N)   MixModel -> Oven.Enqueue -> shared Oven -> ToppingModel (WP-K)
Last step in ──► OrderTab shows per-step scores, score, stars, "Serve" ──► StationSession raises OrderFinished(OrderOutcome(Score, Stars, Accuracy))
   ──► CafeScreen.Serve ──► QualityMap (score/100) ──► existing TipCalculator ──► coins; FriendshipRule: 3 stars on a regular = +1 chat point
```
- **Godot-free logic, unit tested** (compiled by `tests/CozyBrew.Tests`): `scripts/stations/logic/{core,coffee,bakery}` and `scripts/stations/integration`: `QualityMap`, `FriendshipRule`, `OrderRouting`/`OrderRoute`, `OrderEvaluator`/`OrderOutcome`, `PourUnlocks`, `TicketText`, `BatchQuality`, `PastryStock` (per-pastry average quality 0..100 next to `DayPlan`'s counts), `StockPlanner` (puts a baked batch into the case; returns a cancelled special), `OvenPolicy` (pause in Relaxed mode, speed, patience rule, `NeedsAttention`, `IsBusy`). Godot nodes never live in a folder the test project compiles.
- **`StationSession`** (`scripts/stations/session/`, a Godot `Node`): built by `ForDrink` / `ForPastryOrder` / `ForBatch` (`SessionKind`). It owns the shell and all five station screens, wires `CoffeeOrderRun`/`BakeryOrderRun`/`BatchBake`, subscribes to `oven.Pulled` (bake scores come from there, not from `OvenStation.Finished`), and reports through plain C# events `OrderFinished(OrderOutcome)`, `Cancelled`, `BatchStocked`. `WaitingOnBake` is true while a made-to-order batter is mixed and not yet pulled; the static `TickDayOven` is how the café and Prep tick the shared oven. `OrderTab` (Order tab panel with Serve and Cancel order / Leave) and `PatienceStrip` (thin patience bar along the top edge of the shell) are its helpers.
- **One `Oven` per day** (`GameState.DayOven`, rebuilt each day; `SetRelaxed`/`SetUpgrade` rebuild it keeping slots). `CafeScreen.Tick` and `PrepScreen.Tick` tick it every frame through `OvenPolicy`, so baking continues on every tab and in the plain café view. Relaxed mode pauses it off the Oven tab. It runs at 4x in Prep and, for the whole shared oven, while a made-to-order special waits on its bake (the customer's patience is paused for that wait only).
- **Oven HUD icon**: `CafeScreen` shows a 10x10 `icon_clock` (Lamplight, at x155 y6, not clickable, `OvenIconVisible`) when `OvenPolicy.NeedsAttention` (a slot almost done, golden or burnt), so a forgotten batch is noticed outside a shell.
- **`CafeScreen.UseStations`** (default true): `false` keeps the old `BrewPanel`/`TimingBar` drink flow. `LoopSmoke`, `TutorialSmoke` and `ScreenshotTool` set it to false because they drive the old panel. `BrewPanel` also stays for the Prep grind.
- **Prep** gains a "Bake batch" row (pastry picker plus "Bake x4"), a "Relaxed: off/on" toggle on the grind row, and "Open shop" moved onto the Special row to fit (minimum size 298 x 137).
- **GameState additions**: `OwnedUpgrades`, `SetUpgrade`, `RelaxedMode`, `SetRelaxed`, `PastryQuality`, `DayOven`, `CurrentDifficulty()`.
- **Art**: `art/stations/1x` sprites, `art/stations/screens/<name>_bg.png` backgrounds and `art/stations/stations/<station>/*.png` moving parts; keys in `StationArtKeys` (in `scripts/art/ArtKeys.cs`), registered with `ArtCatalog` by `StationArt.RegisterAll()`. Layout rectangles come from `art/stations/stations/layout.json` through `StationLayout`. See art/ART_MANIFEST.md.
- Folders: `scripts/stations/{StationArt,StationLayout}.cs`, `scripts/stations/{logic/core,logic/coffee,logic/bakery,integration,session,ui/shell,ui/widgets,ui/coffee,ui/bakery}`, `scenes/stations/{StationShell.tscn,coffee,bakery}` (widgets are code-only, no `scenes/stations/widgets`). Smoke suites: `StationShellSmoke`, `CoffeeStationSmoke`, `BakeryStationSmoke`, `StationIntegrationSmoke`.
- Known gaps: stale day-1 hints (`Hints`: the Brewing hint still says "click" and the Prep hint does not mention baking); `CafeEconomySimulationTests` still feeds pastries accuracy 1.0; buying upgrades is out of scope (dev toggle only).
