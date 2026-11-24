# WP-E review (branch wp-e vs integration)

## Verdict: APPROVE

Blockers 0, Should fix 3, Nit 6.

Verified: `dotnet build` 0 warnings / 0 errors, `dotnet test` 97 passed, headless smoke `SMOKE OK (128 checks)`.

## What I checked
- The CafeScreen state machine, path by path: Arriving, Waiting, Ordering, Brewing, Served, Chat, Leaving.
  - Slots are released only in `OnLeft` (CafeScreen.cs:215), and `Left` fires once per Leave. `BeginLeave` is guarded by `State == Leaving` (:224). `CounterSlots.Release` is idempotent anyway. No leak and no double release found.
  - Walkout while Ordering closes the dialogue first (:225), then goes to Leaving.
  - Walkout while Brewing frees the BrewPanel and the ticket (:226, :230). A late `BrewFinished` is ignored by the state guard (:321).
  - Door queue: a queued customer has no patience until it gets a slot. Every present customer either is served (then lingers 6 s), walks out, or leaves, so the day cannot hang.
  - `FinishDay` runs once (`_finished`, :147/:452). `LastSummary` and `NewUnlocksTomorrow` are set before `NavigateHook`/GoTo (:456-458). `AdvanceDay` runs only in `CloseScreen.NextDay`, after the summary is rendered.
- Money:
  - `AddCoins(tip.Total)` is always at least the item price, so it is positive. `RecordServed(tip)` uses the same `TipResult`, so DaySummary totals equal coins gained (also asserted in LoopSmoke).
  - `TipCalculator` is unchanged and matches GAME_RULES: 0.5/0.5 quality, 0.75 factor, half away from zero, +1 special.
  - `IsSpecial` is passed (:335).
  - Pastry stock uses `TryTakePastry`. Chat gives one point per visit (`Chatted` flag, :356).
- Signals and cleanup: CafeScreen connects no GameState or autoload signals. The lambdas on Customer, BrewPanel and DialogueBox live and die with the screen's own children. Customer and BrewPanel kill their own tweens and timers in `_ExitTree`. PrepScreen's timer is token-guarded (:162-166).
- Double-press during a fade: `ScreenKit.AddButton` rejects presses while `IsTransitioning` (ScreenKit.cs:48), and `HandleConfirm` does too (:64). `NextDay` therefore cannot run `AdvanceDay` twice. CafeScreen input also returns during a transition (:423).
- Z handling: DialogueBox handles Z itself for its buttons (DialogueBox.cs:142-152) and marks the event handled, so there is no double fire. PrepScreen, CloseScreen and CafeScreen forward Z through `ScreenKit.HandleConfirm`. Prep's grind overlay lets TimingBar take Z.
- Godot 4 API only. Whole-pixel positions (tickets, marker `.Round()`, slots). Colours come from `Palette`. No debug prints. No `using Godot` in Godot-free folders.
- Ownership: only owned files plus the tests csproj and `docs/CONTRACTS.md` changed. Nothing outside the owned set. The report's "Touched outside my files: None" is accurate.

## Blocker
None.

## Should fix

1. **LoopSmoke does not cover the risky paths the prompt calls out** (`scripts/dev/LoopSmoke.cs`).
   - Not exercised: patience hitting zero mid-brew, clicking a different customer while one is Ordering or Served (CafeScreen.cs:265-269), X on a Served customer (only the dismiss helper is used), the out-of-stock pastry safety net (:301-305), and several customers present at day end.
   - Failure scenario: a regression in `BeginLeave`'s `FreeBrew` or `CloseDialogue` ordering leaves a ghost BrewPanel or a stuck `_brewing`. The panel is modal (Stop filter), so the player can never click again, and smoke still passes.
   - Add scripted cases for walkout mid-brew (assert `ActiveBrew == null`, `TicketCount == 0`, `WalkedOut` +1), and for switching customers mid-conversation.

2. **Prep layout on day 5 is unverified** (PrepScreen.cs:47-75).
   - With 4 pastry rows the stack is about 9 rows, about 155 px of content plus panel margins in a 180 px screen, so it is very tight. The report admits it was not checked visually.
   - Failure scenario: "Open shop" is clipped or overlaps the panel edge on day 5, and the player cannot start the day by mouse.
   - Playtest day 5, or assert the panel's `Size.Y <= 180` in the smoke suite.

3. **`.uid` files for the new scripts are not committed** (`scripts/dev/LoopSmoke.cs`, `tests/.../BlinkTimerTests.cs`).
   - Every other script has a committed `.uid`. Without one, Godot generates a different uid on each fresh checkout or import and the repo shows churn.
   - Run an editor import and commit them. The report itself hedges "if present".

## Nit
1. CafeScreen.cs:154 and :396 allocate a list every frame (`_visits.ToList()` and the LINQ in `Waiting()` from `UpdateFocus`). Fine at 3 slots, but it is per-frame garbage.
2. CafeScreen.cs:251 compares `GetGlobalMousePosition()` against room-local positions. This is correct only while CafeRoom sits at the origin. Use `_room.GetLocalMousePosition()`.
3. CafeScreen.cs:106 hard-codes Biscuit's position (280,101), and `:128` hard-codes the ticket host (4,24). Move them to named constants or CafeRoom.
4. CafeScreen.cs:47 exposes `NavigateHook` as a public mutable field, a test seam in production code. It is documented, but a property or an internal visibility would be tidier.
5. While the Prep grind overlay is open, no control is focusable (PrepScreen.cs:139-142, :193). It is keyboard-playable through Z/X, but it technically breaks "never without a focusable control". If the overlay has no focusable control, Tab or arrows do nothing.
6. `WorldSmoke` still duplicates the BlinkTimer checks (noted in the report), and the ARCHITECTURE/README status docs are stale. Both are for docs-keeper.

## Notes (not defects)
- Behaviour decisions match the prompt and GAME_RULES: the clock keeps running while brewing, and a customer who runs out of patience mid-brew loses the brew.
- `GameState.Instance` is dereferenced without a null guard (CafeScreen.cs:84, PrepScreen.cs:42). That is safe because it is an autoload.
- CafeScreen has no `_ExitTree`. That is fine because nothing global is connected, but if the scene were ever freed mid-day the GameState clock would keep running.
