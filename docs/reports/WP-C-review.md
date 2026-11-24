# WP-C review (round 2, commit e5431aa)

Verdict: **APPROVE** (0 blockers, 0 should-fix, 3 nits)

Checked: `dotnet build` (0 warnings, 0 errors), `dotnet test` (14 passed), headless smoke (SMOKE OK, 46 checks). Re-read the changed files in full (Customer, DialogueBox, WorldSmoke) plus the report. The `.uid` files are now committed and the worktree is clean.

## Round 1 findings

| # | Finding | Status |
|---|---|---|
| S1 | DialogueBox focus depends on call order and is re-stolen | Resolved. `Show()` and `SetButtons()` both call `EnsureFocus()` (`DialogueBox.cs:100,120,133-140`). It focuses the first enabled button only if no enabled button of ours already has focus, so either call order works and focus is not stolen mid-navigation. Smoke covers both. |
| S2 | `WalkTo`/`Leave` threw before the node was in the tree | Resolved (`Customer.cs:98-104`). It snaps to the target and emits the signal via `CallDeferred`. |
| S3 | Superseded slide semantics undocumented and untested | Resolved. The XML doc states the rules (`Customer.cs:83-90`), and smoke has counters for single emission, WalkTo-then-Leave, double WalkTo and removal mid-walk. |
| S4 | BlinkTimer untested | Acceptable for now (see below). |
| N1 | Dialogue line could overflow the panel | Resolved. `MaxLinesVisible = 2` with `TrimEllipsis` (`DialogueBox.cs:65-66`). |
| N2 | Z matched by hardcoded key | Resolved by the comment explaining why. |
| N3 | `.uid` files not committed | Resolved. |
| N4 | `ActiveTween` getter, 86 px ticket, `ShowName` | Left as is. Acceptable. |

## Specific questions

- **Deferred emit after the node is freed:** safe. Godot's message queue drops deferred calls whose target object is no longer valid. The smoke test exercises this indirectly, because `early.Free()` follows the early `WalkTo` and no error or crash results. If the node is only removed from the tree and not freed, the signal still fires once, which is correct.
- **Exactly once:**
  - In-tree path: the tween callback runs once, and `Kill` plus `_tween = null` prevent a second run. Smoke asserts this, including re-stepping a finished tween.
  - Deferred path: one emission per call.
- **Leave/Left safety for a future caller:** acceptable. The doc says to treat `Left` as terminal and that `Leave` does not free the node. The caller must free it and must not wait on `Arrived` after superseding. Removal from the tree mid-walk emits nothing, and smoke asserts that.
- **Focus logic:** `EnsureFocus` returns early if the node is not in the tree or not visible. It will not focus a disabled button. If focus sits on a button that has just become disabled, it moves to the first enabled one. `Hide` still releases focus.
- **2-line cap:** the panel can no longer grow off screen. Text beyond two lines is cut with "...", so a caller must keep lines short. The 20 px minimum height fits two lines only if the font line height is 10 px or less. I did not verify this visually, so check it in RoomPreview.
- **BlinkTimer coverage:** the smoke checks cover no blink before 3 s, a blink by 5 s, the Update return value, a huge delta toggling once, the 0.12 s duration and the 3 s minimum gap. This is acceptable for now. The file is Godot-free but lives in `scripts/cafe/view`, which the test csproj does not compile (`tests/CozyBrew.Tests/CozyBrew.Tests.csproj:25-28`). When the integrator (the WP-E merge) next owns the csproj, it should add `<Compile Include="../../scripts/cafe/view/BlinkTimer.cs" />` and port the checks to xUnit. Optionally move the file into a logic folder at the same time.

## Blocker
None.

## Should fix
None.

## Nit

1. `Customer.cs:98-104` - the deferred path does not honour the "superseded slide emits nothing" rule. Calling `WalkTo` then `Leave` before the node is in the tree emits both `Arrived` and `Left` on the next idle frame. This is an edge case, since nobody should slide a customer that is not in the tree, and the doc only promises the rule for slides in progress. Either note it in the doc comment or track a pending-signal token.
2. `Customer.cs:21` - `ActiveTween` is still a public test hook that is not in the contract. It is documented. Leave it.
3. The deferred-emission path is never observed firing in smoke, because the test frees the node before the frame ends. The `CallDeferred(MethodName.EmitSignal, ...)` call is therefore unproven. Verify it once in the first integration screen that spawns customers before adding them to the tree. Not a merge blocker.
