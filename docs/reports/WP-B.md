# WP-B: screen shell

## Summary
App boots Main -> SceneRouter.GoTo(Title). Title -> Prep -> Open -> Close -> Prep works with stub screens, a 0.2 s Espresso fade each way, and a HUD on the Open screen. No gameplay.

## Files added/changed
- Changed: `project.godot` (SceneRouter autoload only), `scripts/Main.cs`
- Added: `scripts/core/SceneRouter.cs`, `scripts/core/Screen.cs`, `scripts/screens/{ScreenKit,TitleScreen,PrepScreen,CafeScreen,CloseScreen}.cs`, `scenes/{Title,Prep,Open,Close}.tscn`, `scenes/ui/Hud.tscn`, `scripts/ui/Hud.cs`, `scripts/dev/ShellSmoke.cs`

## Scene node trees (UI is built in code in `_Ready`; .tscn files are root + script)
- Common root: `Control` (full-rect) > `Background` ColorRect, `Center` CenterContainer > `Panel` PanelContainer > `Stack` VBoxContainer > children.
- Title (TitleScreen), DarkRoast bg: Title "Little Bean" (TitleLabel), Subtitle "Café" (HeadingLabel), Tagline "A cozy café sim" (SecondaryLabel), NewDayButton (grabs focus).
- Prep (PrepScreen), Latte bg: Heading "Prep", Description, OpenshopButton "Open shop" (focused).
- Open (CafeScreen), Cream bg: Background, Hud instance (CanvasLayer), Center > Panel > Stack: Heading "Open", Description, CloseshopButton "Close shop". `_Ready` calls `StartDay()`.
- Close (CloseScreen), DarkRoast bg: Heading "Close", Description, NextdayButton "Next day" -> `AdvanceDay()` then Prep.
- Hud (CanvasLayer): CoinPanel (PanelContainer at 5,5) > Row HBox > Icon TextureRect (icon_coin, 10x10) + Value Label; ClockPanel (anchored top-right, 5 px margin, grows left) > Row > Icon (icon_clock) + Value "Day N · 9:40 AM". Updates from CoinsChanged/DayChanged/GameReset; clock text refreshed once per second in `_Process`; unsubscribes in `_ExitTree`.
- SceneRouter: autoload Node > CanvasLayer (layer 100) > ColorRect (Espresso, modulate alpha tweened; blocks mouse during fade).

## How verified
- `dotnet build`: 0 errors, 0 warnings.
- `dotnet test tests/CozyBrew.Tests`: 14 passed.
- Headless smoke: `SMOKE OK (23 checks)` including the Shell suite (router autoload, 4 scenes load/instantiate, HUD coins/clock update, GoTo starts a transition and a second call is ignored).
- `$GODOT --headless --path . --quit-after 120` boots Main -> Title with no errors.
- Not verified visually (headless): layout, focus ring, and the click-through fade. Needs a playtest.

## Deviations from the contract
- Added `scripts/screens/ScreenKit.cs` (shared UI helpers) inside the owned `scripts/screens/**`.
- Screens build their children in code rather than in the .tscn, so the editor shows only the root node.
- Close stub also calls `SetClockRunning(false)`.
- `SceneRouter.PathOf(Screen)` is public (used by the smoke suite).

## Needs from other packages
- None. Note `Z` (`confirm`) is not bound to Godot's `ui_accept`, so screens forward it from `_UnhandledInput` via `ScreenKit.HandleConfirm`; WP-E/F screens that add buttons should do the same (or the foundation could add Z to `ui_accept`).

## Open questions
- Hearts in the HUD (see DESIGN_REFERENCE) were left out as undecided.

## Ideas for later
- Fade-in on first boot is skipped nowhere: Main fades out of a blank screen for 0.2 s; could add an instant-first-load path.
- Continue/Settings buttons, Title background from the café reference, HUD on Prep/Close.

## Review round 1
- Blocker: `ScreenKit.AddButton` and `ScreenKit.HandleConfirm` now ignore presses while `SceneRouter.IsTransitioning` (no action, no Confirm sound), so a double Z/Enter cannot run `AdvanceDay()`/`NewGame()` twice.
- Hud: the per-frame `_Process` counter is replaced by a 1 s `Timer` child; `_Ready` null-guards `GameState.Instance`; `Refresh`/`RefreshClock` guard too.
- SceneRouter: the fade layer is built in `_EnterTree`, so `GoTo` is safe before `_Ready`. A failed `ChangeSceneToFile` logs an error, stays on the current screen, and the tween fades back in and clears `IsTransitioning`. Added public `ResetTransition()` as a dev/test hook.
- ShellSmoke: checks Prep's first button has focus, Z activates the focused button, presses are ignored during a transition (regression for the blocker) and work again afterwards; the suite calls `ResetTransition()` so no tween is running at exit. Now 27 checks, SMOKE OK; build 0 warnings; 14 unit tests pass.
- Nits not changed (visual verification of odd-pixel centring, node-name ASCII, HUD on Prep/Close).
