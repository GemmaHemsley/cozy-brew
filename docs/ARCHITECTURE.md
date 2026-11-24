# Architecture (MVP)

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
| WP-F tuning and polish | Done, pending merge (see docs/reports/WP-F.md; docs-keeper to finalise) |

Verified on `integration` after merging A-E: `dotnet test` 97 passed; headless smoke `SMOKE OK (156 checks)`. No visual (windowed) check has been done yet; layouts are unverified by eye.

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
scripts/ui/        CafeTheme, Hud
scripts/dev/       SmokeTest + one *Smoke.cs suite per package (not game code)
scenes/            Title, Prep, Open, Close (.tscn)   scenes/actors  scenes/brew  scenes/ui  scenes/dev
tests/CozyBrew.Tests/   xUnit, compiles only the Godot-free folders above
```
Every class is `public partial class` (Godot nodes) with filename == class name. Global namespace (no `namespace` blocks).

## Room for later (do not build now)
- **Friendship stories:** `RegularId` + `GameState` hearts and chat points exist; a future `StoryScene` keyed by `(RegularId, heart level)` plugs in where hearts change (`HeartsChanged` signal). `CustomerDef` already has room for a favourite ("usual") order.
- **Decor / coziness:** `GameState` will gain `OwnedDecor` and `Coziness`; `CustomerDef.MinCoziness` gates new customer types; `CustomerSpawner` already takes the available-customer list as input.
- **Recipe shop:** `MenuItem.UnlockCost` exists (0 = free on its unlock day).
- **Save/load:** `GameState` is plain data; serialise it by item/regular *names*, not numbers.
- **Audio:** fill in `AudioHooks`; call sites exist.
- **Pour art, walk cycles, seated poses:** art not made; swap in via `ArtCatalog`.

## Stations (phase 2, planned; see docs/CONTRACTS.md "Phase 2" and docs/GAME_RULES.md "Stations")
Hands-on stations replace the single timing bar for drinks and add a bakery. Nothing here is built yet (WP-H wrote the docs and the art keys).

```
Open screen ("Start brewing") ──► StationSession (WP-O) ──► StationShell (WP-L): ticket, step tracker, instructions, tabs
   Tabs: Order (WP-O panel) · Espresso · Milk · Mix · Oven · Top      every screen stays alive; Tick(dt) runs for all of them
   EspressoStation (WP-M)  Grind → Tamp → Pull       drives CoffeeOrderRun (WP-J)
   MilkStation     (WP-M)  Whisk → Steam → Pour      drives CoffeeOrderRun (WP-J)
   MixStation / OvenStation / TopStation (WP-N)       drive MixModel → Oven.Enqueue → shared Oven → ToppingModel (WP-K)
Finished(StationStepScore list) ──► StepResults ──► OrderScore (WP-I) ──► stars + accuracy = score/100 ──► existing TipCalculator ──► coins, chat point
```
- **Logic is Godot-free and tested**: `scripts/stations/logic/core` (Band, Meter, TracePath, StirTracker, OrderScore, StarRating, Difficulty), `.../coffee`, `.../bakery`, `scripts/stations/integration`. Views and screens are Godot nodes with smoke tests. Godot nodes never live in a folder the test project compiles (`scripts/stations/session` holds `StationSession`).
- **One Oven per day** (`GameState.DayOven`), ticked by the café loop on every screen, so baking continues while the player makes coffee. Relaxed mode pauses it off the Oven tab. In Prep it runs at 4x for batch baking that fills `DayPlan` stock (quality tracked in a parallel `PastryStock`).
- **Art**: `art/stations/1x` sprites and `art/stations/screens` backgrounds, keys in `StationArtKeys`, registered with `ArtCatalog` by `StationArt.RegisterAll()`. Layout rectangles come from `layout.json` through `StationLayout` (file missing from the pack at WP-H time).
- **Old brew path stays**: `BrewPanel`/`TimingBar` remain for the Prep grind and as fallback; only drink orders move to stations.
- Folders added: `scripts/stations/{logic/core,logic/coffee,logic/bakery,integration,session,ui/shell,ui/widgets,ui/coffee,ui/bakery}`, `scenes/stations/{widgets,coffee,bakery}`.
