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
