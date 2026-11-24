# Contracts

The exact public surface each work package (WP) must **provide** and may **consume**. This is what lets packages A–D be built in separate worktrees at the same time and still fit together in WP-E. If you need to deviate, **do not change another package's files**: implement what you can, and write the deviation under "Deviations" in your report.

Wave 1 rule: WP-B, WP-C and WP-D may only depend on the **Foundation** types below and on primitives (`string`, `double`, `int`, `Vector2`). They must **not** reference types from WP-A (`Mood`, `DayPlan`, ...). WP-E adapts between packages.

All code is in the global namespace. Signals use Godot `[Signal]` delegates. Enums cross signals as `int`.

## File ownership (exclusive per wave)
| Path | Wave 1 owner | Notes |
|---|---|---|
| `scripts/data/CustomerDef.cs`, `Roster.cs`, `ChatLines.cs`; `scripts/cafe/logic/**`; `tests/CozyBrew.Tests/Cafe*Tests.cs`; `scripts/dev/CafeLogicSmoke.cs`; `scripts/core/GameState.cs` | **A** | `GameState.cs` additions are listed under WP-A |
| `project.godot`; `scripts/core/SceneRouter.cs`, `Screen.cs`; `scenes/Title|Prep|Open|Close.tscn`; `scripts/screens/**`; `scenes/ui/Hud.tscn`, `scripts/ui/Hud.cs`; `scripts/dev/ShellSmoke.cs` | **B** | |
| `scenes/actors/**`; `scenes/ui/OrderTicket.tscn`, `DialogueBox.tscn`; `scripts/cafe/view/**`; `scenes/dev/RoomPreview.tscn`; `scripts/dev/WorldSmoke.cs` | **C** | |
| `scenes/brew/**`; `scripts/brew/**` (incl. `logic/`); `tests/CozyBrew.Tests/Brew*Tests.cs`; `scripts/dev/BrewSmoke.cs` | **D** | |
| `tests/CozyBrew.Tests/CozyBrew.Tests.csproj` | **E** (links `scripts/cafe/view/BlinkTimer.cs`; owner of the file from wave 2) | |
| `scripts/art/ArtKeys.cs`, `ArtCatalog.cs`, `scripts/ui/CafeTheme.cs`, `CLAUDE.md`, `art/**` | nobody (request changes in your report) | |
Edits to a file you don't own are rejected in review. New smoke suites are separate files implementing `ISmokeSuite`.

## Foundation (exists; read the source for details)
- `GameState.Instance`: `Coins`, `Day`, `ClockSeconds`, `ClockRunning`, `DayProgress` (0..1), `DayLengthSeconds`; `NewGame()`, `AdvanceDay()`, `StartDay()`, `SetClockRunning(bool)`, `TickClock(double)`, `GetClockText()` ("9:40 AM"), `AddCoins(int>0)`, `TrySpend(int)`, `IsUnlocked(ItemId)`, `UnlockedItems`, `GetHearts/SetHearts/AddHearts(RegularId, ...)`.
  Signals: `CoinsChanged(int)`, `DayChanged(int)`, `RecipeUnlocked(int itemId)`, `HeartsChanged(int regularId, int hearts)`, `DayTimeUp()`, `GameReset()`.
- `Menu.All`, `Menu.Get(ItemId)`, `Menu.AvailableOnDay(int)`; `MenuItem(Id, Name, Price, Kind, Recipe, ArtKey, UnlockDay, UnlockCost)`; enums `ItemId`, `ItemKind` (`Drink`/`Pastry`), `RegularId` (`Juniper, Sage, Milo, Rosie, Theo`).
- `ArtCatalog.Get(key)` (never null), `ArtCatalog.SizeOf(key)`, `ArtKeys.*`, `Palette.*`.
- `CafeTheme` type variations: `HeadingLabel`, `TitleLabel`, `SecondaryLabel`, `PatienceBar` (a `ProgressBar`; set `ShowPercentage = false`).
- `AudioHooks.Instance.PlaySfx(SfxId)`, `PlayMusic(MusicId)`.
- Input actions: `confirm` (Z, Enter), `cancel` (X, Esc); arrows are Godot's built-in `ui_*`.
- Smoke tests: implement `ISmokeSuite` (see `scripts/dev/`).

## WP-A: core logic (Godot-free, `scripts/cafe/logic/` and `scripts/data/`)
Must not `using Godot;`. Numbers come from `docs/GAME_RULES.md`, each in one named constant.
```csharp
public enum Mood { Cheerful, Calm, Hurried, Sleepy }

public sealed record CustomerDef(RegularId Regular, string Name, string ArtKey, float PatienceMultiplier, float PastryWeight);
public static class Roster { public static IReadOnlyList<CustomerDef> All; public static CustomerDef Get(RegularId id); }

public sealed class PatienceMeter {
    public PatienceMeter(double totalSeconds);
    public static double TotalSeconds(CustomerDef customer, Mood mood);
    public double Remaining { get; }   // 0..1 fraction left
    public bool Expired { get; }
    public void Tick(double deltaSeconds);
}

public readonly record struct TipResult(int Sale, int Tip) { public int Total => Sale + Tip; }
public static class TipCalculator {
    public static TipResult Calculate(MenuItem item, double patienceRemaining, double accuracy, Mood mood, bool isSpecial);
}

public sealed class DayPlan {
    public const int PastryCapacity = 12;
    public ItemId Special { get; set; }              // default Latte
    public double GrindQuality { get; set; }         // 0.5..1, default 0.75
    public int GetStock(ItemId pastry);
    public bool TrySetStock(ItemId pastry, int count);   // false if it would exceed capacity or count < 0
    public bool TryTakePastry(ItemId pastry);            // decrements stock
    public bool IsSpecial(ItemId item);
    public static DayPlan CreateDefault(IEnumerable<MenuItem> available);   // even split of capacity over pastries
}

public sealed record Arrival(double TimeSeconds, CustomerDef Customer, Mood Mood, ItemId Item);
public sealed class CustomerSpawner {
    public CustomerSpawner(int seed);
    public IReadOnlyList<Arrival> BuildSchedule(int day, double dayLengthSeconds, IReadOnlyCollection<MenuItem> available, DayPlan plan);
}

public sealed class CounterSlots {
    public CounterSlots(int count = 3);
    public int Count { get; }
    public bool HasFree { get; }
    public int TryOccupy();          // slot index, or -1 if full
    public void Release(int slot);
}

public sealed class DaySummary {
    public int Served { get; } public int WalkedOut { get; } public int SalesCoins { get; } public int TipCoins { get; }
    public int TotalCoins => SalesCoins + TipCoins;
    public List<ItemId> NewUnlocksTomorrow { get; }
    public void RecordServed(TipResult result);
    public void RecordWalkout();
}

public static class ChatLines {
    public static string OrderLine(CustomerDef c, Mood m, MenuItem item, System.Random rng);   // e.g. "Morning! Could I get a latte?"
    public static string ThanksLine(CustomerDef c, Mood m, System.Random rng);
    public static string SmallTalk(CustomerDef c, Mood m, System.Random rng);                  // ≥3 per regular, in character
}
```
`GameState` additions (WP-A edits `GameState.cs`): `DayPlan Plan { get; set; }` and `DaySummary LastSummary { get; set; }` (both reset in `NewGame`/`AdvanceDay`; `Plan` recreated with `DayPlan.CreateDefault`); `const int ChatPointsPerHeart = 3`; `int GetChatPoints(RegularId)`; `void AddChatPoint(RegularId)` (adds a point, converts every 3 points into a heart via `AddHearts`).
Also adds a `NewGame()`-time reset of chat points and emits nothing new.

## WP-B: screen shell
```csharp
public enum Screen { Title, Prep, Open, Close }          // scripts/core/Screen.cs
public partial class SceneRouter : Node {                // autoload "SceneRouter"
    public static SceneRouter Instance { get; }
    public void GoTo(Screen screen);                     // fade out, ChangeSceneToFile, fade in; ignores calls while fading
    public bool IsTransitioning { get; }
}
```
Scenes (root script class in brackets): `res://scenes/Title.tscn` (`TitleScreen`), `Prep.tscn` (`PrepScreen`), `Open.tscn` (`CafeScreen`), `Close.tscn` (`CloseScreen`). Stub behaviour: Title "New day" → `GameState.NewGame()` then Prep; Prep "Open shop" → Open; Open calls `GameState.StartDay()` in `_Ready` and has a "Close shop" button → Close; Close "Next day" → `GameState.AdvanceDay()` then Prep. `Main._Ready` routes to Title.
`res://scenes/ui/Hud.tscn` (`Hud : CanvasLayer`): top-left panel with coin icon + coins; top-right panel with clock icon + `Day N · 9:40 AM`; updates from `GameState` signals and a once-per-second clock refresh; disconnects in `_ExitTree`. Instanced by `Open.tscn` (and optionally Prep/Close). Project settings owned by B: register `SceneRouter` autoload, set main scene (unchanged).

## WP-C: café world views (primitives and foundation types only)
```csharp
public partial class CafeRoom : Node2D {                  // scenes/actors/CafeRoom.tscn; built from tiles/props via ArtCatalog
    public const int SlotCount = 3;
    public Vector2 GetSlotPosition(int slot);             // where a customer's feet stand (whole pixels)
    public Vector2 DoorPosition { get; }                  // spawn/exit point (off-screen or at the door)
    public Vector2 BaristaPosition { get; }
}
public partial class Barista : Node2D { }                 // scenes/actors/Barista.tscn: idle+bob at 4 fps, blink every 3-5 s
public partial class Biscuit : Node2D { }                 // scenes/actors/Biscuit.tscn: idle, blink every 3-5 s
public partial class Customer : Node2D {                  // scenes/actors/Customer.tscn
    [Signal] public delegate void ArrivedEventHandler();
    [Signal] public delegate void LeftEventHandler();
    public void Setup(string artKey, string displayName);
    public void SetPatience(double fraction01);           // drives a small PatienceBar above the head
    public void ShowPatience(bool visible);
    public void WalkTo(Vector2 target, double seconds);   // Tween slide; emits Arrived
    public void Leave(Vector2 exit, double seconds);      // Tween slide; emits Left (does NOT free itself)
}
public partial class OrderTicket : Control {              // scenes/ui/OrderTicket.tscn, per UI kit
    public void SetOrder(MenuItem item, string customerName, int orderNumber);
    public void SetProgress(double fraction01);           // Apricot progress bar
}
public partial class DialogueBox : Control {              // scenes/ui/DialogueBox.tscn: bottom panel per art/DESIGN_REFERENCE.md
    [Signal] public delegate void StartBrewingPressedEventHandler();
    [Signal] public delegate void ChatPressedEventHandler();
    public void Show(string customerName, string line);   // name in HeadingLabel
    public void SetPatience(double fraction01);
    public void SetButtons(bool startBrewing, bool chat);  // enabled flags (disabled style); hidden when both false and no line
    public void Hide();
}
```
Positions are whole pixels. `scenes/dev/RoomPreview.tscn` shows the room with barista, cat and three customers for visual checking.

## WP-D: brew
Godot-free in `scripts/brew/logic/`:
```csharp
public enum BrewStep { Shot, Milk, Matcha, Cocoa, Ice }
public static class BrewRecipes { public static IReadOnlyList<BrewStep> StepsFor(ItemId item); }   // pastries: empty
public readonly record struct TimingBarConfig(double CyclesPerSecond, double PerfectHalfWidth, double ZeroAccuracyDistance);
public static class TimingBarMath {
    public static double Position(double elapsedSeconds, double cyclesPerSecond);     // triangle wave 0..1
    public static double Accuracy(double position, double target, double perfectHalfWidth, double zeroDistance);
    public static double PerfectHalfWidth(double grindQuality);
    public static TimingBarConfig ConfigFor(BrewStep step, double grindQuality);
    public static double Combine(IReadOnlyList<double> stepAccuracies);                // mean; empty list → 1.0
}
```
Godot views:
```csharp
public partial class TimingBar : Control {                // scenes/brew/TimingBar.tscn; reusable (also used by Prep grinding)
    [Signal] public delegate void StoppedEventHandler(double accuracy);
    public void Begin(string label, TimingBarConfig config, System.Random rng);   // starts moving; stops on click or `confirm`
}
public partial class BrewPanel : Control {                // scenes/brew/BrewPanel.tscn
    [Signal] public delegate void BrewFinishedEventHandler(double accuracy);       // 0..1
    public void Begin(MenuItem item, double grindQuality, int day = 3);   // (WP-G: optional day applies first-day easing; 3 = none) runs the recipe's steps in order; zero steps → emits BrewFinished(1.0) next frame
}
```
Neither view may reference WP-A types; `grindQuality` is a plain double.

## WP-E: integration (wave 2; may edit any file listed above, one agent)
Consumes everything. Owns: `CafeScreen`, `PrepScreen`, `CloseScreen` bodies; `scripts/dev/LoopSmoke.cs`. Keeps contracts intact; any change to a contract is recorded in this file in the same commit.

## Deviations recorded after merging WP-A to WP-D
Source: `docs/reports/WP-*.md`. Contract signatures are intact; these are additions and behaviour notes.

**WP-A**
- `GameState.GetChatPoints` returns the remainder towards the next heart (0..2), not a lifetime total. `ChatPointsPerHeart` is `public const int`.
- `LastSummary` is reset to a fresh empty `DaySummary` (never null) in `NewGame`/`AdvanceDay`, so WP-E must store the finished day's summary and fill `NewUnlocksTomorrow` before `AdvanceDay`.
- `CustomerSpawner.BuildSchedule` builds its `Random` per call from `seed` and `day` (same inputs, same schedule). It throws if nothing is orderable. Min 8 s gap uses a forward pass then a backward pass from the 90% limit.
- `PastryWeight` scales the 0.3 pastry-kind weight; the special's x2 applies within the chosen kind. `MoodRules` (in `Mood.cs`) holds mood weights/multipliers.
- Extras: `DayPlan.TotalStock`, `CustomerSpawner.CustomerCount(day)`; `DayPlan.TrySetStock` rejects non-pastries; `GrindQuality` setter clamps to 0.5..1.

**WP-B**
- Added `scripts/screens/ScreenKit.cs` (shared UI helpers: `AddButton`, `HandleConfirm`). Both ignore presses while `SceneRouter.IsTransitioning`. Reason: Z (`confirm`) is not bound to `ui_accept`, so screens forward it from `_UnhandledInput`; later screens with buttons must call `ScreenKit.HandleConfirm`.
- `SceneRouter.PathOf(Screen)` is public (used by smoke). `SceneRouter.ResetTransition()` is a public dev/test hook (the synchronous smoke suite cannot wait for the fade). A failed scene load logs an error and fades back in.
- Screens build their children in code in `_Ready`; the `.tscn` files hold only the root and script. Close stub also calls `SetClockRunning(false)`. `Hud` refreshes its clock from a 1 s `Timer` child.

**WP-C**
- Added Godot-free `BlinkTimer` (`scripts/cafe/view/`) and dev-only `RoomPreview` (`scenes/dev/RoomPreview.tscn` runs it). Blink checks live in `WorldSmoke` because the test csproj is not WP-C's; WP-E has since linked `BlinkTimer.cs` into the test project (4 xUnit tests).
- `Customer.ActiveTween` is a public getter used only as a test hook (smoke steps the tween with `CustomStep`). Extras: `Customer.ShowName`, `OrderTicket.ItemName/CustomerName`, `DialogueBox.NameText/LineText/BrewEnabled/ChatEnabled`.
- `Customer.WalkTo`/`Leave` before the node is in the tree snap to the target and emit deferred. A new call supersedes a running slide (the superseded one emits nothing); each call emits at most once; treat `Left` as terminal.
- `OrderTicket` is about 86 px wide (content minimum), not 80. `DialogueBox.Hide()` uses `new`; `Show(string,string)` is an overload; the line is capped at 2 lines with an ellipsis; focus is managed by `EnsureFocus()`.
- Views are placed by the caller: `DialogueBox` self-positions at (8,115) so it needs a `CanvasLayer`/`Control` parent; actors must be children of `CafeRoom` to y-sort. Layout: slots y=114 at x 96/160/224 (feet stay above the dialogue box top, y=115), barista (120,80), door (-16,114).

**WP-D**
- Extras: `TimingBar.StopNow/Cancel/Running/Target/MarkerPosition`; `BrewPanel.StepCount/StepIndex/StepText/Bar/Active`, static `LabelFor`; test hooks `BrewPanel.RunPendingForTests()` and `SkipPauseForTests()`.
- WP-G: `BrewRecipes.NameFor/InstructionFor/KeysText` (text), `TimingBarMath.ConfigFor(step, grind, day)` (easing), `TimingBar.LastFeedback/Config/FeedbackFor`. `CustomerSpawner.FirstArrivalSeconds`. `Hints` (Godot-free onboarding text), `HintBar` (view). Layout at 12 px text: OrderTicket 102 px wide, ticket strip y 42, hint strip y 23 (18 px), HUD margin 2.
- `BrewPanel` pauses 0.9 s (WP-G; was 0.6) after each step (`StepPauseSeconds`) so feedback is readable; `BrewFinished` fires after the last pause. It is modal while brewing (mouse filter Stop). One `Begin` per run: a second `Begin` supersedes the first, which never emits. Zero steps emit 1.0 deferred. `Begin` before `_Ready` starts once ready.
- `TimingBarMath.Accuracy` with `zeroDistance <= perfectHalfWidth` is a step function (no divide by zero). "Perfect!" means accuracy at least `1 - 1e-9`. `TimingBar` ignores input on the frame a run begins.

## WP-E additions (integration)
No contract signature changed. Additions and decisions:
- `CafeScreen`: public test hooks `Tick(double)`, `ClickAt(Vector2)`, `DismissDialogue()`, `MoveFocus(int)`, `NavigateHook` (an `Action<Screen>`, defaults to `ScreenKit.GoTo`), and read-only `Dialogue`, `ActiveBrew`, `Room`, `Summary`, `ScheduleCount`, `VisitCount`, `TicketCount`, `Finished`. Time is driven by `_Process` -> `Tick`; the schedule clock is `GameState.ClockSeconds`.
- `PrepScreen`: public `StartGrind/FinishGrind/SkipGrind/CloseOverlay/AdjustPastry/CycleSpecial/OpenShop` plus text/plan getters (used by `LoopSmoke`). One grind per day; skip keeps 0.75.
- `CloseScreen`: `NextDay()`, `TotalText`, `NewTomorrowText`.
- `tests/CozyBrew.Tests` now also compiles `scripts/cafe/view/BlinkTimer.cs` (Godot-free).
- Behaviour decisions: customers are only created when a counter slot is free (door queue is a data queue, not a node); the clock keeps running while brewing; one conversation at a time (opening another order puts an unfinished order back to Waiting, a served customer leaves); served customers stay `CafeScreen.LingerSeconds` (6 s) for an optional chat; X/Esc dismisses the dialogue.
- Patience keeps draining while brewing; a customer who runs out mid-brew walks out and the `BrewPanel` is freed. A customer is added to the tree before `WalkTo`, so the deferred-emit path is unused in the game. Biscuit and ticket positions are hard-coded.
- `PrepScreen` grind bar uses `TimingBarMath.ConfigFor(BrewStep.Shot, PrepScreen.GrindBarQuality = 0.75)` (0.7 cycles/s); `PrepScreen.PanelMinimumSize` is public for smoke. `CafeScreen.ClickAt` takes room-local coordinates; `ClickAtGlobal` converts via `_room.ToLocal`. `NavigateHook` is `internal`.

---

# Phase 2: stations (WP-H to WP-O)
Written by WP-H. Numbers live in `docs/GAME_RULES.md` section "Stations" (each one a named constant). Design flow: WP-H (this) then wave 2 WP-I and WP-L, wave 3 WP-J and WP-K, wave 4 WP-M and WP-N, wave 5 WP-O. All code is in the global namespace. Godot-free folders (`scripts/stations/logic/**`, `scripts/stations/integration/**`, `scripts/data/**`) never `using Godot;`; their tests compile through `tests/CozyBrew.Tests/CozyBrew.Tests.csproj`, which WP-H extended with the two new globs (a one-line deviation from the ownership table, recorded in docs/reports/WP-H.md). Randomness is always an injected `System.Random`.

## Phase 2 file ownership
| Path | Owner | Notes |
|---|---|---|
| `docs/GAME_RULES.md` (Stations), `docs/CONTRACTS.md` (this part), `docs/ARCHITECTURE.md` (Stations), `scripts/art/ArtKeys.cs` (additions), `tests/CozyBrew.Tests/CozyBrew.Tests.csproj` (two globs) | **H** | |
| `scripts/stations/logic/core/**`, `tests/CozyBrew.Tests/StationCore*Tests.cs` | **I** | |
| `scenes/stations/StationShell.tscn`, `scenes/stations/widgets/**`, `scripts/stations/ui/shell/**`, `scripts/stations/ui/widgets/**`, `scripts/stations/StationLayout.cs`, `scripts/stations/StationArt.cs`, `project.godot` (input map additions only), `scripts/dev/StationShellSmoke.cs` | **L** | |
| `scripts/stations/logic/coffee/**`, `scripts/data/DrinkSteps.cs`, `tests/CozyBrew.Tests/Coffee*Tests.cs` | **J** | reads core (merged by wave 3) |
| `scripts/stations/logic/bakery/**`, `scripts/data/PastryRecipes.cs`, `tests/CozyBrew.Tests/Bakery*Tests.cs` | **K** | reads core |
| `scenes/stations/coffee/**`, `scripts/stations/ui/coffee/**`, `scripts/dev/CoffeeStationSmoke.cs` | **M** | reads core, coffee, shell |
| `scenes/stations/bakery/**`, `scripts/stations/ui/bakery/**`, `scripts/dev/BakeryStationSmoke.cs` | **N** | reads core, bakery, shell |
| `scripts/stations/integration/**` (Godot-free only), `scripts/stations/session/**` (Godot nodes), `tests/CozyBrew.Tests/StationIntegration*Tests.cs`, `scripts/dev/StationIntegrationSmoke.cs`, plus the existing files listed under WP-O | **O** | |
Each package also owns `docs/reports/WP-<X>.md` (and -review, -verify). Nobody else edits another package's files; request changes in the report.

## Shared types (defined once, in WP-I) 
```csharp
public enum StepId { Grind, Tamp, Pull, Whisk, Steam, Pour, Mix, Bake, Top }
public readonly record struct StepResult(StepId Step, double Score) { public static StepResult Of(StepId step, double score); }   // Of clamps Score to 0..100; models always create results with Of
public enum Stars { None = 0, One = 1, Two = 2, Three = 3 }
public enum StationUpgrade { GrinderScale, LevellingTamper, ThermometerClip, OvenLight }
public readonly record struct Pt(double X, double Y);                     // Godot-free 2D point (units depend on the model)
```

## WP-I: station core (`scripts/stations/logic/core/`)
```csharp
public readonly record struct Band(double Min, double Max) {              // custom constructor swaps Min/Max if reversed
    public double Center { get; } public double Width { get; }
    public bool Contains(double v);                                       // inclusive both ends
    public Band Scale(double factor);                                     // same centre, width x factor; factor <= 0 yields a zero-width band at the centre (never inverted)
}
public sealed class Meter {
    public Meter(double min, double max, double ratePerSecond, double slowFrom = double.NaN, double slowFactor = 1.0);   // from slowFrom upward the rate is multiplied by slowFactor (0.4 = 40% speed)
    public double Value { get; } public double Min { get; } public double Max { get; } public bool Holding { get; }
    public void Hold(); public void Release();
    public void Tick(double dt);              // dt <= 0 is a no-op; while holding adds rate x dt (rate x slowFactor once Value >= slowFrom); clamped to [Min, Max]
    public void Add(double amount);           // for stir/whisk meters (clamped)
    public double Stop();                     // Release + return Value
    public void Reset(double value = double.NaN);   // back to Min (or value)
    public double Score(Band band, double falloff);    // 100 inside band, linear to 0 over falloff outside it, 0 beyond; falloff <= 0 = step
    public bool IsOver(double warnFrom);      // Value >= warnFrom
    public static double ScoreOf(double value, Band band, double falloff);   // the same maths, static (used by every model)
}
public sealed class TracePath {
    public TracePath(IReadOnlyList<Pt> ghost, double hitRadius, double spillRadius);
    public void AddSample(Pt p);              // caller samples at a fixed step; models interpolate if needed
    public int SampleCount { get; }
    public double Coverage { get; }           // fraction of ghost points with a sample within hitRadius (0 if no samples)
    public double Spill { get; }              // fraction of samples farther than spillRadius from every ghost point (0 if no samples)
    public double MeanDistance { get; }       // mean over samples of distance to the nearest ghost point (0 if none)
    public double Score { get; }              // 100 x max(0, Coverage - Spill)
    public void Clear();
}
public sealed class StirTracker {                                         // shared circle counting for WhiskModel (WP-J) and MixModel (WP-K)
    public StirTracker(double perCircle, double maxStep = 0.5);
    public void Sample(Pt pos, Pt centre);                                // angle around centre; a full circle = 2 pi of accumulated forward angle
    public int FullCircles { get; } public double Roundness { get; }      // roundness 0..1 = how constant the radius was over the last circle
    public double Value { get; }                                          // sum of perCircle x roundness per circle, clamped 0..1
    public void Reset();
}
public static class OrderScore {
    public static readonly IReadOnlyDictionary<StepId, double> Weights;   // Grind 15, Tamp 20, Pull 25, Whisk 20, Steam 20, Pour 20, Mix 30, Bake 40, Top 30
    public static double Compute(IReadOnlyCollection<StepId> required, IReadOnlyCollection<StepResult> results);
        // 0..100, sum(w x score) / sum(w) over `required`. Throws ArgumentException if `required` is empty, a required step has no result, a result is for a step not required, or a step appears twice.
}
public static class StarRating {
    public const double ThreeStarMin = 90, TwoStarMin = 70, OneStarMin = 40;
    public static Stars FromScore(double score);
}
public sealed class Difficulty {
    public const double WeeklyShrink = 0.05, MinBandScale = 0.60, UpgradeScale = 1.25, RelaxedScale = 2.0; public const int DaysPerWeek = 7;
    public Difficulty(int day, IReadOnlyCollection<StationUpgrade> upgrades, bool relaxed);
    public int Week { get; } public bool Relaxed { get; }
    public static int WeekOf(int day);                         // (day - 1) / 7
    public double ScaleFor(StepId step);                       // weekScale x (1.25 if the step's upgrade is owned) x (2 if relaxed). Upgrade steps: Grind, Tamp, Steam, Bake
    public Band Apply(StepId step, Band baseBand);             // baseBand.Scale(ScaleFor(step)); steps with no upgrade still get week shrink and Relaxed
    public double ScaleRadius(StepId step, double baseRadius);   // baseRadius x ScaleFor(step): used for the tamp ring radius and the Pour / Drizzle / Place hit radii
    // Pull: the nominal band is Apply'd around its own centre, then the shot window shift is added; the tiger end (blonde switch) is NOT scaled
    public static Difficulty Default { get; }                  // day 1, no upgrades, not relaxed
}
```
Tests (`StationCore*Tests.cs`) per the WP-I prompt: Band edges, Scale keeps centre/never inverts; Meter hold/slow zone/clamp/release/score/dt 0; TracePath perfect/empty/half/spill/order-independence; OrderScore Espresso and Latte worked examples and the throwing cases; StarRating at 39/40/69/70/89/90; Difficulty week 0 = 1.0, 5% per week, floor 0.6, upgrade on its step only, Relaxed x2.

## WP-J: coffee logic (`scripts/stations/logic/coffee/`, `scripts/data/DrinkSteps.cs`)
```csharp
public static class DrinkSteps { public static IReadOnlyList<StepId> For(ItemId item); public static bool UsesSteps(ItemId item); }   // scripts/data; pastries: empty
public enum TampQuality { Tamped, Uneven, Channel }
public enum StreamStage { Dark, Tiger, Blonde }
public enum SteamState { Cold, Stretch, Silky, Bubbly, Scald }
public enum PourPattern { Blob, Heart, Tulip, Rosetta }

public sealed class GrindModel {
    public GrindModel(Difficulty d);
    public double Grams { get; } public bool Holding { get; } public Band Band { get; }
    public void Hold(); public void Release(); public void Tick(double dt);
    public StepResult Finish();                                   // Score at Grams; ends the step
}
public sealed class TampModel {
    public TampModel(Difficulty d, Random rng);
    public double Pressure { get; } public Pt Bubble { get; }      // Bubble in px relative to the level centre (ring radius from the difficulty)
    public double RingRadius { get; } public double LevelHalfSize { get; }
    public void Hold(); public void Steer(double dx, double dy);   // dx, dy in -1..1 (key) or a target nudge (mouse); applied in Tick
    public void Tick(double dt);
    public TampQuality Quality { get; }                            // valid after Finish
    public StepResult Finish(); // score = pressureScore x levelScore / 100; Quality from the score
}
public sealed class ShotModel {
    public ShotModel(Difficulty d, double doseGrams, TampQuality tamp);
    public bool Running { get; } public double Elapsed { get; }
    public StreamStage Stage { get; } public int StreamFrame { get; }   // 0..3 animation index for the current stage (8 fps)
    public bool Flickering { get; }                                      // Channel from 12 s, one frame in 4 shows Blonde
    public int CupFill { get; }                                          // 0..4
    public Band Window { get; } public double TigerEnd { get; }          // shifted by dose and tamp quality
    public void Start(); public void Tick(double dt);
    public StepResult Stop();                                            // score from Elapsed vs Window
}
public sealed class SteamModel {
    public SteamModel(Difficulty d, ItemId drink, bool extraFoam);
    public double Depth { get; } public double TempC { get; } public double FoamCm { get; } public double TargetFoamCm { get; }
    public SteamState State { get; } public bool Holding { get; } public Band TempBand { get; }
    public void Hold(); public void Release(); public void SetDepth(double depth01); public void Tick(double dt);
    public StepResult Finish();                                          // 50% temp + 50% foam, Bubbly foam score x 0.5
}
public sealed class WhiskModel {                                          // matcha; uses StirTracker(WhiskPerCircle)
    public WhiskModel(Difficulty d);
    public double Value { get; } public Band Band { get; }
    public void Sample(Pt pos, Pt centre); public StepResult Finish();    // full circles x roundness, same maths as MixModel stir
}
public sealed class PourModel {
    public PourModel(Difficulty d, PourPattern pattern);
    public IReadOnlyList<Pt> Ghost { get; }                              // unit circle coordinates
    public double Fill { get; } public bool MilkVisible { get; }         // visible once Fill >= 0.5
    public void Pour(Pt pos, double dt);                                 // adds a sample and fill
    public StepResult Finish();
}
public sealed class CoffeeOrderRun {
    public CoffeeOrderRun(ItemId drink, Difficulty d, Random rng, bool extraFoam = false, PourPattern pattern = PourPattern.Blob);
    public ItemId Drink { get; } public IReadOnlyList<StepId> Steps { get; }
    public StepId Current { get; } public bool IsDone { get; } public IReadOnlyList<StepResult> Results { get; }
    public double DoseGrams { get; }                                     // grams from Grind, feeds the shot
    public GrindModel Grind { get; } public TampModel Tamp { get; } public ShotModel Shot { get; }   // null if the drink does not use the step; created lazily when the step starts
    public WhiskModel Whisk { get; } public SteamModel Steam { get; } public PourModel Pour { get; }
    public bool Submit(StepResult r);                                    // false (and ignored) unless r.Step == Current
    public double FinalScore { get; }                                    // OrderScore.Compute(Steps, Results); valid when IsDone (not named OrderScore: that would shadow the class)
}
```
Tests (`Coffee*Tests.cs`) per the WP-J prompt.

## WP-K: bakery logic (`scripts/stations/logic/bakery/`, `scripts/data/PastryRecipes.cs`)
```csharp
public enum Ingredient { Flour, Sugar, Egg, Butter, Milk, Berries, Choc, Cinnamon, Honey }
public enum ToppingKind { Dust, Drizzle, Streusel, Berries }   // Dust = coverage meter, Drizzle = TracePath, Streusel and Berries = Place (spots)
public enum BowlState { Dry, Streaky, Smooth, Tough }
public enum BakeStage { Raw, Under, Golden, Burnt }
public static class PastryRecipes {                                      // scripts/data
    public static IReadOnlyList<ItemId> Pastries { get; }                // Croissant, Muffin, Cookie, Cake
    public static IReadOnlyList<Ingredient> IngredientsFor(ItemId p); public static double BakeSeconds(ItemId p);
    public static IReadOnlyList<ToppingKind> ToppingsFor(ItemId p);      // Croissant [Dust]; Muffin [Drizzle, Streusel] (first = default); Cookie [Drizzle]; Cake [Berries]. Exactly one topping is scored per order, so Top is one StepResult. Cake frosting is cosmetic (the cake_topped sprite shows it)
}
public sealed class MixModel {
    public MixModel(Difficulty d, ItemId pastry);
    public bool TryAdd(Ingredient i);        // false: wrong or duplicate; no penalty
    public IReadOnlyList<Ingredient> Added { get; } public bool IsReady { get; }
    public void StirSample(Pt pos, Pt centre);       // ignored until IsReady; counts full circles, roundness 0..1
    public double Value { get; } public Band Band { get; } public BowlState Bowl { get; }
    public StepResult Finish();
}
public sealed class BakeSlot { public int OrderId; public ItemId Pastry; public double Elapsed; public double Seconds; public double Fraction => ...; public BakeStage Stage => ...; public double Quality /*Mix score 0..100*/; }
public sealed class Oven {
    public const int SlotCount = 3;
    public Oven(Difficulty d);
    public IReadOnlyList<BakeSlot> Slots { get; }             // length 3, null entries for empty
    public bool Insert(int slot, ItemId pastry, double mixQuality, int orderId = 0);   // false if occupied or out of range; orderId 0 = prep batch
    public IReadOnlyList<WaitingItem> Waiting { get; }        // mixed batters waiting for a free slot ("waiting_*" anchors); record WaitingItem(ItemId Pastry, double MixQuality, int OrderId)
    public void Enqueue(ItemId pastry, double mixQuality, int orderId = 0);   // WP-O calls this when MixStation.Mixed fires
    public bool InsertFromWaiting(int waitingIndex, int slot);
    public event System.Action<BakeSlot, StepResult> Pulled;  // BakeSlot.OrderId links the result back to its order
    public StepResult? Pull(int slot, out BakeSlot pulled);  // null if empty (harmless); else Bake score
    public void Tick(double dt);                              // dt <= 0 no-op; multi-step internally so a big dt cannot skip Burnt; ignored while Paused
    public bool Paused { get; set; } public double SpeedMultiplier { get; set; }   // 1 (4 in Prep)
    public bool AnyAlmostDone { get; }                        // any slot Fraction >= 0.60 and not yet pulled
    public Band GoldenBand { get; }
    public void Clear();
}
public sealed class ToppingModel {
    public ToppingModel(Difficulty d, ItemId pastry, ToppingKind kind, Random rng);
    public ToppingKind Kind { get; }
    public IReadOnlyList<Pt> Ghost { get; }                  // Drizzle: normalised 0..1; empty otherwise
    public void DrizzleSample(Pt p);                         // Drizzle
    public void DustAdd(double dt); public double Coverage { get; }   // Dust (hover coverage)
    public IReadOnlyList<Pt> Spots { get; } public void Click(Pt p);   // Place. Pt is normalised 0..1 over the pastry sprite; hit radius PlaceHitRadius 0.25 (about 4 px on the 16 px sprite); Streusel 5 spots, Berries 6
    public StepResult Finish();
}
public sealed class BakeryOrderRun {
    public BakeryOrderRun(ItemId pastry, Difficulty d, Random rng, ToppingKind? topping = null);
    public IReadOnlyList<StepId> Steps { get; }              // Mix, Bake, Top
    public StepId Current { get; } public bool IsDone { get; }
    public MixModel Mix { get; } public ToppingModel Topping { get; }
    public bool Submit(StepResult r); public double FinalScore { get; }
}
public sealed class BatchBake {                              // Prep: one batch of BatchSize; the whole batch occupies ONE oven slot (Oven.Insert once with the batch mix quality, BakeSlot.OrderId 0)
    public const int BatchSize = 4;
    public BatchBake(ItemId pastry, Difficulty d, Random rng);
    public MixModel Mix { get; }
    public bool SubmitMix(StepResult r); public bool SubmitBake(StepResult r);
    public bool IsDone { get; } public double Quality { get; }   // 0..100, 40% bake / 30% mix weights renormalised over Mix and Bake
    public int Count { get; }                                  // BatchSize
}
```
`BakeSlot` is a plain class with public get-only properties in the real code (the sketch above lists fields for brevity). Tests (`Bakery*Tests.cs`) per the WP-K prompt.

## WP-L: station shell and widgets
Reads nothing from WP-I (plain values only). `StationLayout` reads `art/stations/stations/layout.json` (added with the v2 art pack).
```csharp
public readonly record struct StationStepScore(string Step, double Score);   // Step = StepId name; WP-M/N convert StepResult to this
public interface IStationScreen {                                   // scripts/stations/ui/shell/
    void Bind(StationShell shell);        // once, after the screen is a child of the shell's screen slot
    void Enter();                         // tab became active
    void Exit();                          // tab left; the screen stays alive and Tick keeps being called
    void Tick(double dt);                 // called for every screen every frame, active or not (shell forwards _Process)
    event System.Action<IReadOnlyList<StationStepScore>> Finished;   // this screen's steps for the current order are done
}
public partial class StationShell : Control {                       // scenes/stations/StationShell.tscn
    public enum Tab { Order, Espresso, Milk, Mix, Oven, Top }
    public const int TabCount = 6;
    public TicketPanel Ticket { get; } public StepTracker Steps { get; } public InstructionPanel Instructions { get; } public TabsBar Tabs { get; }
    public void AddScreen(Tab tab, Control screen);                 // screen must implement IStationScreen; calls Bind
    public void SelectTab(Tab tab);                                 // Exit old, Enter new, in that order; invalid tab = no-op
    public Tab Current { get; }
}
public partial class TicketPanel : Control { public void Set(string who, string itemArtKey, string line1, string line2); }
public partial class StepTracker : Control { public void Set(IReadOnlyList<string> names, int activeIndex); }   // done / active / todo markers
public partial class InstructionPanel : Control { public void Set(string stepName, string sentence, IReadOnlyList<string> keyChips); }
public partial class TabsBar : Control { public void SetAlert(StationShell.Tab tab, bool on); public void SetEnabled(StationShell.Tab tab, bool on); [Signal] public delegate void TabPressedEventHandler(int tab); }
public partial class MeterView : Control { public void Set(double min, double max, double value, double bandMin, double bandMax, double warnFrom = double.NaN); public bool Vertical { get; set; } }
public partial class RingTimerView : Control { public void Set(double progress01, double greenFrom01, double greenTo01, double burntFrom01); }
public partial class TraceView : Control { public void SetGhost(IReadOnlyList<Vector2> pts); public void AddPlayerPoint(Vector2 p); public void ClearPlayer(); }
public partial class KeyChip : Control { public string Text { get; set; } }
public static class StationArt { public static void RegisterAll(); }   // registers every StationArtKeys.Assets entry with ArtCatalog.Register (ArtEntry file = StationAsset.Path)
public sealed class StationLayout {                                 // art/stations/stations/layout.json: {"counter_y":118,"screens":{screen:{part:[x,y,w,h]}},"drizzle_path_muffin":{"relative_to":"top.hero_pastry","points":[...]}}
    public static StationLayout Load(string path = "res://art/stations/stations/layout.json");
    public Rect2I Part(string screen, string part);                  // 1x pixel rect on the 320x180 screen; throws KeyNotFoundException naming the screen/part
    public int CounterLine { get; }                                  // counter_y (one value for all screens)
    public IReadOnlyCollection<string> Screens { get; } public IReadOnlyCollection<string> PartsOf(string screen);
    public IReadOnlyList<Vector2> DrizzlePathMuffin { get; }         // points relative to the top.hero_pastry rect
}
```
Input actions added to the input map: `station_hold` (Space, left mouse), `station_left`, `station_right`, `station_up`, `station_down` (arrows and WASD), `station_tab_next` (E), `station_tab_prev` (Q). The Order tab has no station screen: WP-O supplies a simple `OrderTab` panel in `scripts/stations/session/`; WP-L only provides the empty slot. WP-L also owns `scripts/stations/StationArt.cs` (the PHASE2_PROMPTS WP-L prompt omitted it; this contract is authoritative). `Finished` carries `StationStepScore`: WP-M/N convert from `StepResult`, WP-O converts back with `Enum.Parse<StepId>`. Smoke: `scripts/dev/StationShellSmoke.cs` per the prompt.

## WP-M: coffee screens
```csharp
public partial class EspressoStation : Control, IStationScreen {     // scenes/stations/coffee/EspressoStation.tscn
    public void Setup(CoffeeOrderRun run);                            // before Enter; run.Grind / Tamp / Shot are used in order; steps the drink lacks are skipped
    public CoffeeOrderRun Run { get; }
}
public partial class MilkStation : Control, IStationScreen {         // scenes/stations/coffee/MilkStation.tscn
    public void Setup(CoffeeOrderRun run);                            // Whisk (matcha), Steam, Pour as the drink needs
    public CoffeeOrderRun Run { get; }
}
```
Both submit `StepResult`s to the run (`Submit`) and raise `Finished` with the scores of their own steps. Test hooks (public): `Drive(string action, double dt)`-style scripted input is allowed; document what you add in the report. Uses only existing art; for sprites missing from the pack use palette-coloured rectangles through `ArtCatalog` fallbacks.

## WP-N: bakery screens
```csharp
public partial class MixStation : Control, IStationScreen   { public void Setup(MixModel mix); public event System.Action<ItemId, double> Mixed; }   // WP-O handles Mixed by calling Oven.Enqueue
public partial class OvenStation : Control, IStationScreen  { public void Setup(Oven oven); }   // the day's shared Oven; waiting items come from oven.Waiting; pulled results arrive via oven.Pulled
public partial class TopStation : Control, IStationScreen   { public void Setup(ToppingModel topping, ItemId pastry); }
```
OvenStation never creates or ticks its own Oven; WP-O ticks the shared one.

## WP-O: integration
It may edit these EXISTING files and no others:
- `scripts/screens/CafeScreen.cs` (open the shell on "Start brewing", serve with the station score, tick the Oven, route pastries to stock or made-to-order),
- `scripts/screens/PrepScreen.cs` (batch baking, a Relaxed toggle),
- `scripts/core/GameState.cs` (below),
- `scripts/dev/LoopSmoke.cs`, `scripts/dev/TutorialSmoke.cs`, `scripts/dev/LayoutSmoke.cs`, `scripts/dev/BrewSmoke.cs` only where they assume the old BrewPanel flow for drinks (keep `BrewPanel` and `scripts/brew/**` untouched: the old panel stays as the fallback and for the Prep grind).
New Godot-free files in `scripts/stations/integration/` (and `StationSession` + `OrderTab` in `scripts/stations/session/`): 
```csharp
public static class QualityMap { public static double ToAccuracy(double orderScore); }             // score / 100 clamped 0..1
public static class FriendshipRule { public static bool EarnsChatPoint(Stars stars, bool isRegular); }  // three stars on a regular
public sealed class PastryStock { public double QualityOf(ItemId p); public void AddBatch(ItemId p, int count, double quality); public void SetPlain(ItemId p, int count); public double Take(ItemId p); public void Clear(); }
public static class OrderRouting { public static OrderRoute For(ItemId item, bool isSpecial); }   // enum OrderRoute { CoffeeStations, BakeryMadeToOrder, FromStock }
// scripts/stations/session/StationSession.cs (NOT under integration/, which the test project compiles):
public partial class StationSession : Node { /* Godot part: builds the shell, screens, the day's Oven; ticks it; exposes Finished(OrderScore, Stars) (real code: OrderFinished(OrderOutcome), see Deviations after WP-H to WP-O) */ }
```
`GameState` additions: `HashSet<StationUpgrade> OwnedUpgrades` (reset in `NewGame`, kept across days; dev toggle `SetUpgrade`), `bool RelaxedMode` (kept across `NewGame`), `PastryStock PastryQuality` (reset each day), `Oven DayOven` (recreated each day), `Difficulty CurrentDifficulty()`; all reset alongside `Plan`/`LastSummary`. Buying upgrades is out of scope. Smoke and tests per the WP-O prompt.

## Deviations recorded after merging WP-H to WP-O
Source: `docs/reports/WP-H.md` to `WP-O.md` (including their "Review fixes"). The signatures above are the intended API; the code differs in the ways below. Items marked **(check)** look like things you may want to decide on rather than settled design.

**WP-H (contracts, rules, art keys)**
- `OrderScore` as a property name was renamed `FinalScore` on `CoffeeOrderRun`, `BakeryOrderRun` (and `BatchBake.Quality` is its own name), because a property called `OrderScore` would shadow the `OrderScore` class.
- `ToppingKind` gained `Berries`; exactly one topping is scored per order (Cake = Berries, frosting is cosmetic). Place coordinates are normalised 0..1 over the pastry sprite.
- `CozyBrew.Tests.csproj` got two globs (`scripts/stations/logic/**`, `scripts/stations/integration/**`), a one-line deviation from the WP-E ownership of that file.
- `StationSession` lives in `scripts/stations/session/`, never in `integration/`, because the test project compiles `integration/` and the session is a Godot node.
- Iced coffee uses Grind, Tamp, Pull (no milk or ice step) although the menu says cold brew + ice + milk **(check)**. Flat white and cappuccino foam targets exist as constants but those drinks are not on the menu.
- The v2 art pack replaced the first pack (see art/ART_MANIFEST.md); `StationArtKeys` holds 128 assets and anchor names follow `layout.json`.

**WP-I (core logic)**: no contract deviations.
- Choices: `Band` is a hand-written readonly record struct (constructor swaps reversed Min/Max, no `Deconstruct`); `Band.Scale` with NaN or factor <= 0 gives a zero-width band at the centre; `Difficulty.WeekOf` treats day < 1 as week 0; `OrderScore.Weights` is a read-only wrapper and `Compute` clamps scores and treats a duplicate `required` entry as one step; `TracePath` with an empty ghost has Coverage 0 and Spill 1 (if samples).

**WP-J (coffee logic)**
- `WhiskModel` uses `StirTracker(WhiskPerCircle)`; the shot `Window` is `Difficulty.Apply(Pull, 25..30)` then the dose/tamp shift, and `TigerEnd` is not scaled (contract wins over prompt).
- Extras: `TampModel.PressureBand`, static `TampModel.QualityOf(score)`, `WhiskModel.Clumped/FullCircles`, `PourModel.IsFull`, `SteamModel.BubblyFraction`; the `CoffeeOrderRun` constructor throws for pastries and the `TampModel` constructor throws on a null rng.
- `Steer(dx, dy)` sets this frame's input and is consumed by the next `Tick`, so callers must re-send it every frame while a key is held.
- `ShotModel.Stage` includes the Channel flicker (returns Blonde on a flicker frame); `Flickering` is the state flag. `CoffeeOrderRun.Current` returns the last step once done; `FinalScore` throws `InvalidOperationException` until done. Dose comes from `Grind.Grams` and tamp quality from the submitted Tamp score.
- Steam Bubbly is proportional (`BubblyFraction`: foam made below depth 0.05, foam score x (1 - 0.5 x fraction)), not latched. Zero foam reports Cold.
- **Whisk has no Tough cap**: past `ClumpedFrom` 0.9 it only uses the band falloff, while Mix caps at `ToughMaxScore` 30 **(check; tune after playtest)**. Under Relaxed the tamp ring (7 px) is larger than the level half-size (4.5 px), so the level score is always 100 (accepted).

**WP-K (bakery logic)**
- No nullable annotations in the project, so `BakeSlot?` is written `BakeSlot` (null still means an empty slot). `BakeSlot` has get-only properties; `Fraction` is clamped to 1.
- `BakeryOrderRun.FinalScore` and `BatchBake.Quality` throw until done; `BatchBake.MixQuality` (double?) was added for `Oven.Insert`; the `BatchBake` constructor's `rng` is unused.
- **`Oven.GoldenBand` is clamped to 0.35..0.93** (Under start and Burnt start) so Relaxed + Oven light cannot overlap Burnt; `BakeSlot.Stage` follows it (Golden from `GoldenBand.Min`, set from the oven at Insert), so a 100-scoring pastry is never Under. Added `Oven.ScoreAt(fraction)` and the `WaitingItem` record.
- `Oven.Tick` is one clamped add (`Elapsed = min(Seconds, Elapsed + dt x SpeedMultiplier)`); NaN or non-positive dt is a no-op; infinity clamps to `Seconds`. No substeps.
- **`MixModel.ToughMaxScore` = 30**: a Tough bowl (Value >= max(0.90, Band.Max)) never scores above 30 (falloff alone gave about 50). Bowl state Smooth covers 0.78..0.90 (the gap in the original rules table).
- `Oven.Enqueue` never auto-inserts; the player (or WP-O) calls `InsertFromWaiting`. Drizzle and place radii use `Difficulty.ScaleRadius(StepId.Top, ...)`. `ToppingModel.DustRatePerSecond` 0.25, `DrizzleGhostPoints` 24, `PlaceJitter` 0.05 are assumptions. Extra accessors: `SpotsHit`, `ExtraClicks`, `DustBand`.

**WP-L (shell and widgets)**
- `TicketPanel`, `StepTracker`, `InstructionPanel` derive from `PanelContainer` (a `Control`), same API. `StationShell` is a fixed 320x180 `Control` (the viewport already scales by whole numbers); `IntegerScaleFor(Vector2)` exists for other hosts.
- `AddScreen`: any `Control` is accepted for `Tab.Order` (Bind only if it implements `IStationScreen`); a non-`IStationScreen` on a station tab, `null`, or a second screen on one tab throws. The shell changes its own background per tab (no background API) and does not set tab alerts by itself (WP-O drives `Tabs.SetAlert`).
- Layout: ticket is two rows at most 84x32 (about 8 characters per row with icon, 11 without; long names are clipped, WP-O shortens "Croissant" to "Croiss." and "Iced coffee" to "Iced"); tracker 12 px high; `InstructionPanel.SetCompact(bool)` gives Mix a one-row strip at y146 (`StationShell.InstructionsRectFor(tab)`), other tabs 45 px at y119; `KeyChip.ChipHeight` 16.
- **StationShell MouseFilter**: the root keeps the default `MouseFilter.Stop`, so a left click never reaches the screens' `_UnhandledInput` (`station_hold` includes left mouse). WP-O works around it by setting `Shell.MouseFilter = Ignore` on its own instance; WP-L may later set it in its constructor **(check)**. Screens must handle `station_hold` only while their tab is current and prefer `_UnhandledInput`.
- No `scenes/stations/widgets/*.tscn`: widgets are code-only. Extras (test hooks): `CycleTab`, `ScreenOf`, `ScreenSlot`, `Background`, `TabsBar.Press/SetSelected/HasAlert/IsEnabled/IsSelected`, `StationLayout.Parse(json)` (throws `FormatException` naming the missing key).
- **No nested Godot script classes.** A private nested `partial class Marker : Control` made Godot-mono log "Handle is not initialized" when freed natively; it is the top-level `StepMarker`. Keep every Godot script class top-level, one per file. In a synchronous smoke, free removed children with `Free()`, not `QueueFree()`.
- `DummyStationScreen` moved to `scripts/dev/`.

**WP-M (coffee screens)**
- `EspressoStation` and `MilkStation` derive from a shared abstract `CoffeeStationBase : Control, IStationScreen`; helper top-level Controls `PitcherView`, `SteamPuffs`, `TampBubbleView`, `PourCupView`.
- `Setup` with a run that lacks the screen's steps is allowed: the screen says "nothing to do here" and never raises `Finished`.
- The pour pattern art is recognised by comparing the run's ghost with each `PourPattern`'s ghost, because `CoffeeOrderRun` does not expose its pattern **(check; a `CoffeeOrderRun.Pattern` property would be cleaner)**. Whisk reuses the thermometer and cup rects and the `part_mix_whisk` art.
- Pull pauses while its tab is not active (and its 6 s auto-stop after the tiger end only runs while active); leaving mid-Tamp finishes the tamp, leaving mid-Grind/Steam releases without finishing.
- Public test hooks on `CoffeeStationBase`: `HoldPressed`, `HoldReleased`, `SetSteer`, `SetPointer`, `Stage`, `HasWork`, `IsFinished`, `Active`, `Pointer`; plus key/cup helpers on each screen. Steam wand: a real mouse move drives the depth, arrows drive it until the mouse moves again.

**WP-N (bakery screens)**
- **`OvenStation.Finished` is never raised.** The event is inherited and kept, but bake results come only from `oven.Pulled` (`BakeSlot.OrderId`). Do not subscribe to it.
- **The drizzle guide is `ToppingModel.Ghost`**, not `layout.json`'s `drizzle_path_muffin` (the model scores against its own random ghost); `StationLayout.DrizzlePathMuffin` is unused. The guide is drawn by `TopOverlay`; `TraceView` draws the player's line; `PartTopHeldTool` is unused.
- Hero pastry for non-muffins is the `golden` 16 px sprite scaled 4x regardless of how it baked (the muffin has real hero art). Sprinkles are selectable but decorative.
- Input is polled in `Tick` between `Enter` and `Exit`; the click that selects the tab is swallowed. Done is a 52x16 button (Mix (258,124), Top (262,17)) or `confirm`. Keyboard backup: arrows/WASD move the pointer at 90 px/s, Space holds (not covered by smoke; needs a windowed playtest).
- Mix: stir pointer paths are resampled every 3 px, y is scaled by rx/ry so the ellipse is a perfect circle for `StirTracker`; shelf items the recipe still needs show a Lamplight pip. The Oven screen shows at most two waiting batters plus "+N".
- Test hooks: `ScriptedInput`, `SetPointer`, `SetDown`, `Done()`, `IsActive`, `DoneButtonVisible()`, `DoneButtonPosition()`, `ShellInstruction()`, read-only state (`BowlKey`, `SlotKey`, `RackKey`, ...).

**WP-O (integration)**
- **`StationSession` raises plain C# events, not `Finished(OrderScore, Stars)`**: `OrderFinished(OrderOutcome)` with `OrderOutcome(Score, Stars, Accuracy)`, `Cancelled`, and `BatchStocked(ItemId, double, BatchStocking)` (payloads are not Godot Variants). Built through `StationSession.ForDrink/ForPastryOrder/ForBatch` (`SessionKind`). Its public screen properties are test hooks, as is `CafeScreen.EnqueueArrivalForTests`.
- Serving is explicit: the Order tab opens when the last step is in and the player presses Serve (or Z/Enter). "Cancel order" (Leave for a batch) is an addition; cancelling discards progress and returns the customer to waiting.
- `PastryStock.AddBatch(p, count, quality, replacing = 0)` has an extra optional parameter; `Take` returns the average quality and decrements; `SetPlain(p, count)` sets the total (extra units plain Q75); `QualityOf` exists. New Godot-free types not in the contract: `StockPlanner` (+ `BatchStocking`), `BatchQuality`, `OrderOutcome`, `OrderEvaluator`, `PourUnlocks`, `OvenPolicy`, `TicketText`. `OrderTab` and `PatienceStrip` (plus `StationSession`) are the Godot types in `scripts/stations/session/`.
- `StockPlanner.ApplyBatch` fills free room with any quality and replaces older units only if the batch quality is strictly higher than the current average (review fix); `StockPlanner.ReturnOne` returns a cancelled special as Q75, dropping the lowest-quality unit if the case is full.
- **Made-to-order specials** (review fix): `StationSession.WaitingOnBake` makes `OvenPolicy.Speed` run the shared oven at `Oven.PrepOvenSpeed` (4x) and `OvenPolicy.PatienceDrains` pause that customer's patience until the pull. Mix and Top still cost patience.
- Oven HUD icon in the café (`icon_clock`, 10x10 at x155 y6, `CafeScreen.OvenIconVisible`); the day-1 `HintBar` filter is set to Ignore while a session is open. `GameState.SetRelaxed`/`SetUpgrade` rebuild the oven (slots, waiting list, `Paused`, `SpeedMultiplier` copied); call them outside a session (a session subscribes to the old instance).
- `GameState`: the added members are `OwnedUpgrades`, `SetUpgrade`, `RelaxedMode`, `SetRelaxed`, `PastryQuality`, `DayOven`, `CurrentDifficulty()` (as contracted); `RelaxedMode` survives `NewGame`, `OwnedUpgrades` survives `AdvanceDay`.
- `CafeScreen.UseStations` (default true) keeps the old `BrewPanel` path for the old suites (`LoopSmoke`, `TutorialSmoke`, `ScreenshotTool` set it false). Prep layout: "Open shop" moved onto the Special row to fit the Bake row (min size 298 x 137).
- Known stale items left alone (not WP-O files): `Hints` (Brewing hint says "click", Prep hint does not mention baking) and `CafeEconomySimulationTests` (pastry accuracy 1.0).
