# WP-B review

Verdict: **CHANGES REQUESTED**

Checked: `dotnet build` (0 warnings, 0 errors), `dotnet test` (14 passed), all 17 changed files, ownership, the contract signatures, Godot 4 API, the signal disconnects, and the router and focus behaviour. I did not run the headless smoke.

## Blocker

1. `scripts/core/SceneRouter.cs:55-57`, `scripts/screens/CloseScreen.cs:13-17`, `scripts/screens/TitleScreen.cs:13-17`: the fade blocks the mouse but not the keyboard or `confirm` input.
   - `GoTo` only sets `_fade.MouseFilter = Stop`. The screen's button keeps focus for the 0.2 s fade-out, and the old scene stays alive until the tween callback runs.
   - Failure scenario: the player taps Z or Enter twice on "Next day". `AdvanceDay()` runs twice (Day 1 becomes Day 3), because only `GoTo` is guarded, not the callback. The same double press on Title's "New day" calls `NewGame()` twice. `NewGame()` resets state, so a press during the fade-out wipes nothing yet, but the same flaw applies to anything that mutates state.
   - Fix: have each screen ignore presses while `SceneRouter.Instance.IsTransitioning`. The shared place is `ScreenKit.AddButton` and `HandleConfirm`. Or call `GoTo` first and mutate state only if it was accepted. Alternatively make `GoTo` return a bool. The contract signature is `void`, so prefer the `IsTransitioning` check in `ScreenKit`.

## Should fix

1. `scripts/screens/ScreenKit.cs:45-49`: `Pressed` fires `PlaySfx(Confirm)` and the action even when the router is transitioning (see the blocker). It also plays the sound on a rejected press.
2. `scripts/ui/Hud.cs:47-55`: `_Process` runs every frame to count a 1 s timer. The prompt says "no work in `_Process` that can be event-driven". Use a child `Timer` (`OneShot=false`, `WaitTime=1`) or `GetTree().CreateTimer`. The clock only needs a once-per-second refresh.
3. `scripts/ui/Hud.cs:31-35`: no `GameState.Instance` null guard in `_Ready` (`_ExitTree` has one), and `Refresh()` runs before the connections are made. It is harmless with the autoload, but `_Ready` and `_ExitTree` are inconsistent.
4. `scripts/core/SceneRouter.cs:58-67`: no failure path. If `ChangeSceneToFile` errors, the tween still fades back in and leaves the user on the old screen with only a pushed error. The scene swap itself is safe in a tween callback, since Godot defers the change. `GoTo` also runs before `_Ready` creates `_fade` only if called from another autoload's `_Ready`. `Main` defers its call, which is fine, but `GoTo` would throw a `NullReferenceException` in that case. Add a null guard or create the fade in `_EnterTree`.
5. `scripts/dev/ShellSmoke.cs:36-42`: the smoke suite leaves a live transition running at exit, so it kills the tween mid-flight and then swaps scenes during quit. It does not assert that the swap lands on Title, and it does not exercise any screen's `_Ready` (focus, `StartDay`). Coverage of "Z activates the focused button" is zero. Add a check that `GuiGetFocusOwner` is the first button after adding a screen to the tree.

## Nit

1. `scripts/screens/ScreenKit.cs:20-25`: `CenterContainer` places the panel at `(size - min) / 2`. With an odd panel size this can fall on a half pixel. I could not confirm the rounding Godot applies, so verify it visually, or set the panel's `CustomMinimumSize` to even values.
2. `scripts/screens/ScreenKit.cs:44`: the name is `text.Replace(" ", "") + "Button"`, so "Café" or other non-ASCII text would give odd node names. Only a risk for later reuse.
3. `scripts/screens/ScreenKit.cs:63-66`: `HandleConfirm` emits `Pressed` directly, so the focused button shows no pressed visual. Calling the button's `PressedAction` is not a real option, so this is acceptable. Z also fires while a modal element has focus elsewhere, which does not matter today.
4. Screens build their UI in code, and the scenes contain only a root plus script. This is allowed ("simple scenes"), but the node tree is not editable in the editor. It is documented in the `Hud.cs` summary only.
5. `scripts/screens/PrepScreen.cs`, `CloseScreen.cs`: no HUD on Prep or Close (optional per contract). Coins are invisible on those screens.

## What I checked and found clean

- Ownership: only B-owned files changed. `project.godot` gained only the `SceneRouter` autoload line. `GameState`, `ArtCatalog` and `CafeTheme` are untouched.
- Contract: `Screen`, `SceneRouter.Instance`, `GoTo` and `IsTransitioning` match. Scene paths and root classes match.
- Godot 4 API only: no `yield`, old `connect`, or `export var`.
- `Hud` signal disconnects (`CoinsChanged`, `DayChanged`, `GameReset`) are in `_ExitTree`. The router kills its tween in `_ExitTree`. `GoTo` is re-entrancy safe (`IsTransitioning`), and the mouse is blocked during the fade.
- Colours come from `Palette`. Art comes via `ArtCatalog`. No debug prints. Fade layer 100 sits above the HUD.
- Hud panel positions and the 10x10 icons are whole pixels. The right panel is anchored with `GrowBegin`.
