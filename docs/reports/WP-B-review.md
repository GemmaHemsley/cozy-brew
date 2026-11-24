# WP-B review (round 2)

Verdict: **APPROVE** (0 Blocker, 0 Should fix, 3 Nit)

Checked: `dotnet build` (0 warnings, 0 errors), `dotnet test` (14 passed), headless smoke (SMOKE OK, 27 checks; the Shell suite is all ok). The ArtCatalog `PushWarning` stack in the smoke output comes from FoundationSmoke's deliberate unknown-key check and is not WP-B. I re-read every changed file in full, including the fixes.

## Round 1 findings
| Finding | Status |
|---|---|
| Blocker: keyboard/Z presses run state changes twice during the fade | Resolved. `ScreenKit.cs:48-49` (button handler) and `:64` (`HandleConfirm`) return while `SceneRouter.Instance?.IsTransitioning == true`, so there is no action and no sound. The smoke suite covers it (`ShellSmoke.cs:55-65`). |
| Confirm sound on a rejected press | Resolved (same guard). |
| Hud `_Process` per-frame counter | Resolved. A 1 s `Timer` child with `Autostart` (`Hud.cs:31-33`). The timer is a child, so it is freed with the Hud and needs no manual disconnect. |
| Hud null guards | Resolved. `_Ready`, `Refresh` and `RefreshClock` all check `GameState.Instance`. |
| Router `_fade` null before `_Ready` | Resolved. The fade layer is built in `_EnterTree` (`SceneRouter.cs:20-31`). |
| Router failed scene change | Resolved. It logs the error, and the tween still fades back in and clears `IsTransitioning` (`:70-78`). |
| Smoke: focus, Z, in-flight tween at exit | Resolved. Covers Prep focus, Z activation, a press during a transition and a press after it. `ResetTransition()` leaves no tween running. |

## New-code check
- `ResetTransition` (`SceneRouter.cs:81-87`) kills the tween, restores a transparent fade, mouse Ignore and idle state. If called after the fade-out but before the swap callback, no swap happens, which the doc comment states. If called after the swap, the new scene stays and the router goes idle. Both are safe.
- `_EnterTree` creation: `Instance` is set and the layer is added before any other autoload's `_Ready`. `GoTo` is safe from startup. `_ExitTree` kills the tween.

## Nit
1. `SceneRouter.cs:80-87`: `ResetTransition` is a public method that is not in the CONTRACTS WP-B signature. It is harmless and documented as a dev/test hook, but list it in the contract, or make it `internal`.
2. `ScreenKit.cs:20-25`: odd-sized panels in `CenterContainer` may land on half pixels (still unverified visually). Also `ScreenKit.cs:44` builds node names from button text, and Prep/Close have no HUD (optional). All unchanged and accepted by the builder.
3. `ShellSmoke.cs:46-66`: the `host` Control is not given a name or a screen, and the `confirm` action is simulated with an `InputEventAction`. This is fine, but the real `_UnhandledInput` path is not exercised.
