# WP-G review

Verdict: **APPROVE** (0 Blocker, 3 Should fix, 5 Nit)

Checked: `dotnet build` 0 warnings / 0 errors; `dotnet test` 113 passed; headless smoke `SMOKE OK (243 checks)`; `git status` clean; new `.uid` files committed (Hints, HintBar, ScreenshotTool, TutorialSmoke, HintsTests). Read all changed code, the logic diffs, theme, screens, views and docs. Looked at `d_prep_x4.png`, `c_brew_x4.png`, `c_dialogue_x4.png`: text is legible, HUD / hint strip / ticket / dialogue do not overlap, brew panel is on screen.

What I verified without findings:
- Font size: `CafeTheme.BodySize/TitleSize` (CafeTheme.cs:25-26) are the only size definitions; no other `FontSize`/`font_size` use in non-dev scripts or scenes. `theme/cafe_theme.tres` just points at the script. Bold only for TitleLabel (CafeTheme.cs:63). Font import settings not touched by the diff.
- Hints.cs is Godot-free and pure; Day-1-only logic and priority order tested (HintsTests.cs). HintBar never takes focus (`FocusMode.None`), covers only its own rect, dismiss by click or X.
- Title help: `ShowHelp` refuses when `_starting`, Back gets focus, X closes (TitleScreen.cs:66-83).
- TimingBarMath day overload is optional and backward compatible (`Begin(..., int day = NoEasingDay)`); day 3+ equals the old config (tested). Max zone half-width at grind 1.0 on day 1 is 0.15, well under `ZeroAccuracyDistance` 0.35, so the span never goes non-positive. Perfect still means "inside the drawn zone".
- Spawner: deterministic per seed (fresh `Random`), first pinned to 6 s (capped at 10% of the day), min gap, 90% cutoff, no same regular twice in a row; tests cover first arrival for 200 seeds x 4 days.
- Economy tests were not widened (15..50 band kept; new test adds a 30..55 ceiling pin and records mean accuracy per day). The easing barely moves the sim, as the report says.
- BrewPanel root-size fix (`SetAnchorsAndOffsetsPreset`, BrewPanel.cs:51) is correct.
- No Godot 3 API, no new autoload signal subscriptions; no leftover expectations of name labels / "ORDER #" / tagline in docs or tests (`Customer.ShowName` remains but is only dead code, see Nit).

## Blocker
None.

## Should fix

1. `scripts/cafe/logic/CustomerSpawner.cs:90-98` (`SpaceOut`), no test. For a very short day the backward pass can drive early arrival times negative. Example: `DayLengthSeconds = 12`, 8 customers, `MinGapSeconds = 6`: limit is 10.8, so times become 10.8, 4.8, -1.2, -7.2 ... Negative times mean "arrives before the café is open" (all spawn on the first frame) and also breaks the pinned 6 s / 10% first arrival (times[0] is overwritten again by the spacing). This pre-dates WP-G (the 8 s gap had the same problem), but WP-G rewrote the schedule and added a "short day" cap for the first customer, so the case is now half-handled. Failure scenario: a smoke or test day of about 12 s produces a negative first arrival; harmless today only because the smoke suite does not assert on it. Fix: clamp times to >= 0 and/or shrink the gap to fit (`min(MinGap, limit / count)`), and add a test with `Day = 12` asserting all times are in [0, 0.9 * day] and sorted.
2. `scripts/screens/PrepScreen.cs:16-17`. Day-1 Prep: panel and hint strip are tight against each other and the panel's bottom edge (screenshot `d_prep_x4.png`: the Open shop button touches or overlaps the panel's lower border and the panel spans nearly the full 316 px width). It fits in the measured LayoutSmoke numbers, but there is zero slack: any wider pastry label (a longer item name, or a locale change) pushes it off screen. Add a layout margin or a LayoutSmoke assertion with the real day-5 state against `Center.OffsetBottom` so a future item cannot silently overflow.
3. `scripts/ui/HintBar.cs:61-67` / `scripts/screens/PrepScreen.cs:116-121`. Hint dismissal via X is the only affordance and is not mentioned anywhere on screen except the tiny "x"; the Prep branch also swallows `cancel` (`SetInputAsHandled`) once `_hint != null` even after the hint was already dismissed. Harmless now, but if Prep later gains a use for X (e.g. Back), a dismissed hint will still eat it. Check `_hint.Showing` instead of `_hint != null`.

## Nit

1. `scripts/screens/PrepScreen.cs:16-17`: a stale `// how long the grind result stays on screen` comment was glued to the end of the `HintHeight` line, and `ResultSeconds` lost its comment. Fix the comment placement.
2. `scripts/cafe/view/Customer.cs` (`ShowName`) is now unused; dead code (the report acknowledges this).
3. `scripts/brew/BrewPanel.cs` (`LabelFor` wrapper): kept only for a contract extra; fine, but it now forwards to `BrewRecipes.NameFor`. Consider deprecating it in docs.
4. `scripts/cafe/logic/Hints.cs:6-8`: the class comment says hints are about 48 characters, but tests cap at 40 (HintsTests.cs). Make them agree.
5. `scripts/dev/ScreenshotTool.cs` and `scenes/dev/Screenshot.tscn`: a dev tool beyond the package scope; acceptable and documented in the README, but note it is extra surface to maintain. The brew screenshot also shows an unlabeled empty quality bar under the cup (BrewPanel.cs ~line 70), which a new player may not understand (tooltip only).

## Docs consistency
GAME_RULES, CONTRACTS and README match the code (spawner windows 0.02-0.20 / 0.28-0.52 / 0.60-0.88, 6 s gap, 65% / +0.05 easing, 0.8 s feedback, 0.9 s pause, 243 checks, 113 tests). No doc expects the removed name labels, "ORDER #" or the tagline.
