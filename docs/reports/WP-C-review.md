# WP-C review

Verdict: **CHANGES REQUESTED** (0 blockers, 4 should-fix, 4 nits)

Checked: `dotnet build` (0 warnings, 0 errors), `dotnet test` (14 passed), headless smoke (SMOKE OK, 33 checks; the only warnings come from FoundationSmoke's deliberate missing-art checks). Scope: only owned files changed, and contract signatures match CONTRACTS.md (extra public members are listed in the report). No Godot 3 API, no raw colours, no debug prints, no cross-package types. All sprite and node positions are whole pixels (`Vector2I` integer halves, tween output rounded). Y-sorting logic is sound: the room's direct children sort by feet, and the barista at y=80 draws behind the counter at y=100 while customers at y=118 draw in front. Missing art goes through ArtCatalog placeholders.

## Blocker
None.

## Should fix

1. `scripts/cafe/view/DialogueBox.cs:107-118, 91-98` - keyboard focus depends on call order and is re-stolen.
   - `Show()` never grabs focus. `SetButtons()` grabs focus only `else if (Visible)`.
   - Failure: a screen calls `SetButtons(true,true)` and then `Show(...)`. Nothing is focused, so Z (which needs a focused button, line 140) and Enter do nothing, and the keyboard backup is dead until the next `SetButtons`.
   - Conversely, `SetButtons` calls `GrabFirstFocus()` every time. If a screen calls it on every state change, focus jumps from Chat back to Start brewing each time while the player is arrowing between buttons.
   - Fix: grab focus in `Show()` as well, and in `SetButtons` only when the focused button just became disabled or nothing is focused.

2. `scripts/cafe/view/Customer.cs:88-97` - `WalkTo`/`Leave` before the node is in the tree.
   - `Setup`, `SetPatience` and `ShowPatience` are made safe before `_Ready` through `EnsureBuilt`. `Slide` is not safe in the same case.
   - `Node.CreateTween()` returns null with an error when the node is not in the tree (from Godot source; not run here), so `_tween.TweenMethod` would throw a NullReferenceException.
   - Failure: a spawner does `var c = scene.Instantiate<Customer>(); c.Setup(...); c.WalkTo(...); room.AddChild(c);`.
   - Fix: guard with `IsInsideTree()` (snap to the target and emit the signal, or defer), or document it. The smoke test does not cover this.

3. `scripts/cafe/view/Customer.cs:88-97` - a superseded slide emits no signal.
   - Calling `WalkTo` and then `Leave` (or `WalkTo` twice) kills the first tween, so `Arrived` never fires for the first call. The requested "called twice, emitted exactly once" behaviour holds only in that sense, and it is undocumented.
   - Failure: a customer's patience runs out mid-walk and the owner calls `Leave`. Any logic awaiting `Arrived` (e.g. "now show the dialogue") hangs, or fires for the wrong move.
   - Fix: document it in the XML comment (the owner must treat `Left` as terminal).
   - Also, `WorldSmoke.cs` does not test a double call, `_ExitTree` killing the tween, or that each signal fires exactly once (it only sets a bool). Add a counter, a `WalkTo`-then-`Leave` case, and a removal-mid-walk case.

4. `scripts/cafe/view/BlinkTimer.cs` - Godot-free logic with no tests.
   - It is a public class with `Blinking`, `Update`, the 3-5 s interval and the 0.12 s duration, but no test in `tests/CozyBrew.Tests` (the tests folder is untouched).
   - Fix: add a unit test (the seeded `Random` constructor already makes this easy) or link the file into the test project. Cover: no blink before 3 s, a blink by 5 s, a blink lasting 0.12 s, a large delta toggling only once per call, and `Update` returning true only when the state changes.

## Nit

1. `scripts/cafe/view/DialogueBox.cs:35, 64` - the panel is a fixed 304x57 at y=118 (bottom 175). Its content minimum is about 56 px with a 20 px line. A line that wraps to 3 or more lines makes the PanelContainer grow past its set size and run toward or past y=180. Neither the code nor the smoke test limits line length. Eyeball it in RoomPreview with a long line, and consider clipping or capping the line to 2 lines. Not verified visually.

2. `scripts/cafe/view/DialogueBox.cs:139` - Z is matched by hardcoded `PhysicalKeycode: Key.Z` rather than the project's `confirm` action. The action also contains Enter, which `ui_accept` already handles, so using it would double-fire. The hardcoding is therefore defensible, but if the Z binding changes this will silently diverge. Add a comment saying so.

3. `scripts/cafe/view/Customer.cs:21` - the public `ActiveTween` getter exists only for the smoke test and is not in the contract. It is documented, which is acceptable. Consider `internal` plus `InternalsVisibleTo`, or leave it as is.

4. Housekeeping:
   - The `.uid` files for the 9 new scripts (`scripts/cafe/view/*.cs.uid`, `scripts/dev/WorldSmoke.cs.uid`) are not committed, although existing scripts commit theirs. They appear after import and will cause merge noise.
   - The OrderTicket is 86 px wide, not 80 (disclosed in the report).
   - `ShowName` has no use in this package.
