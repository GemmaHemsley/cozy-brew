# WP-E review, round 2 (branch wp-e, commit d53ff5a, base integration)

## Verdict: APPROVE

Blockers 0, Should fix 0, Nit 3 (carried over or minor).

Verified: `dotnet build` 0 warnings / 0 errors; `dotnet test` 97 passed; headless smoke `SMOKE OK (156 checks)`. The Prep day-5 info line prints `(188, 166)`. Worktree clean after the run.

## Round 1 findings: resolved or not

| Finding | Status |
|---|---|
| Should 1: LoopSmoke lacks risky paths | Resolved. `CheckPaths` asserts concrete state, not just "no crash" (see below). |
| Should 2: day-5 Prep layout unverified | Resolved. `PrepScreen.PanelMinimumSize` (PrepScreen.cs:40-41) is the combined min size of `Center/Panel`, so it includes the panel stylebox. 188x166 gives about 7 px margin top and bottom, and the panel is centred. Smoke asserts size <= 320x180, whole pixels, and that every child fits. Not eyeballed, but the number is real. |
| Should 3: `.uid` files missing | Resolved. `LoopSmoke.cs.uid` and `BlinkTimerTests.cs.uid` are committed. |
| Nit 1: per-frame allocations | Resolved (see loop analysis below). |
| Nit 2: mouse coordinate space | Resolved (see below). |
| Nit 4: public `NavigateHook` | Resolved. It is now `internal` (CafeScreen.cs:47). LoopSmoke is in the same assembly (the Godot C# project), so it compiles, as the build confirms. |
| Nit 3: hard-coded Biscuit and ticket positions | Not fixed (accepted, still a nit). |
| Nit 5: no focusable control while the grind overlay is open | Not fixed (accepted; Z/X work). |
| Nit 6: stale docs and WorldSmoke duplicates | Not fixed (docs-keeper). |

## Checks on the fixes

- **`ClickAtGlobal`** (CafeScreen.cs:248-249): `_room.ToLocal(globalPoint)` uses the room's full global transform, so offset and scale are handled. `ClickAt` compares against `v.Node.Position`, which is room-local, so the spaces now match. The real input path uses it (CafeScreen.cs:438, `ClickAtGlobal(GetGlobalMousePosition())`). The smoke test clicks with the room at (20,10) and scale 2, and asserts that empty space (1,1) hits nothing.
  - `GetGlobalMousePosition()` on a Control is in viewport/canvas coordinates, which is correct under `viewport` stretch mode. The room is a child of the screen in the default canvas.
- **Tick loop** (CafeScreen.cs:155-160): reverse index loop with a bounds guard. Behaviour is the same as before. Nothing is removed inside the loop: removal happens only in `OnLeft`, driven by the tween's `Left` signal, never from `Walkout` or `BeginLeave` in Tick. Visits are only appended by `SpawnVisit`, before the loop. The only observable difference is iteration order (highest index first), which does not matter because visits are independent. The guard is redundant but harmless.
- **`UpdateFocus`**: the leftmost waiting customer is picked by lowest `Slot`, identical to the earlier `OrderBy(Slot).First`. It only recomputes when focus is invalid. `Waiting()` is still used by `MoveFocus`, which is event-driven, so it is fine.
- **New smoke cases assert real outcomes.**
  - Switching customers mid-order: the dialogue name changes, ticket count is 2, brew enabled.
  - Switching to another customer while one is Served: `VisitCount` drops by one (the served customer left).
  - X on Served: the dialogue is hidden, `VisitCount` falls and `Served == 2`.
  - Mid-brew walkout: asserts `ActiveBrew == null`, `IsQueuedForDeletion`, `WalkedOut` increased, tickets 0, dialogue hidden, all visits gone, and a queued customer takes a freed slot.
  - Out of stock: stock is zeroed after the schedule is built; asserts a walkout, no modal, and stock still 0.
  - Day end: with customers present after time is up, `Finished` is false and nav count is 0; afterwards nav count is exactly 1 and Served + WalkedOut equals the schedule.

## Blocker
None.

## Should fix
None.

## Nit
1. The out-of-stock case is a loose loop (up to 8 rounds), and `WalkedOutCount >= 1` would also be satisfied by a patience walkout. It is deterministic (seeded) and passes now, but it is slightly fragile if the spawner weights change.
2. Round 1 nits 3, 5 and 6 remain: hard-coded Biscuit/ticket positions, no focusable control while the grind overlay is open, stale docs and duplicate WorldSmoke checks.
3. The Prep day-5 fit is verified by minimum size only. A quick visual check on day 5 is still worthwhile at playtest.
