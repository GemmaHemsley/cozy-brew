# WP-G report: polish round 2 (playtest notes)

Playtest notes: "the font is not readable", "no tutorial", "just trying to hit a green area?", "first customer took a long time", "I didn't play the whole day".

## Summary
1. **Legibility:** body font 8 -> 12 px, title 16 -> 24 px, all screens re-laid out and checked against real screenshots.
2. **Onboarding:** Title "How to play" panel; Day-1 one-line hint bars on Prep and Open driven by the state machine.
3. **Mechanics clarity:** brew panel shows item art, step name, plain instruction, keys, quality bar and a coloured Perfect/Good/Miss; Day 1 (and 2) are slower and wider.
4. **First customer:** arrives at exactly 6 s; waves re-spaced and stratified so the early day is less sparse.

## What I could see (screenshots)
A windowed run works here, so every claim below comes from looking at PNGs (320x180 plus a x4 nearest copy). All under `/private/tmp/claude-501/-Users-gemmajoy-cozy-brew/5c2a40c9-2a85-40bf-ab29-b48ad360c8c1/scratchpad/shots/`:
- `b8_prep_x4.png`, `b8_dialogue_x4.png`, `b8_brew_x4.png`, `b8_title_x4.png`, `b8_close_x4.png`: BEFORE, 8 px. "Grind beans" reads "Crind beans", "Day 1 prep" is a smear, the dialogue is barely there. Confirms the note.
- `s10_prep_x4.png`: 10 px. Better but 8/6 and O/C still confuse ("Oroissant", "Oookie"). `s12_prep_x4.png`: 12 px. Clean. `s16_prep.png`: too big to lay out.
- `fonts_x4.png`: weights at 12 and 13 px. Regular is crisp; Medium, SemiBold and Bold clog ("Bold" reads "Gold"). Also shows **a capital Z is drawn like a 2** in Pixelify Sans.
- After: `c_title_x4.png`, `c_help_x4.png`, `c_prep_x4.png`, `d_prep_x4.png` (day 1 with hint), `d_prep5_x4.png` (day 5, four pastries), `c_grind_x4.png`, `c_open_x4.png`, `c_dialogue_x4.png`, `c_brew_x4.png` / `d_brew_x4.png`, `c_brewstop_x4.png` (feedback "Miss"), `c_served_x4.png`, `c_close_x4.png`. All text legible, nothing clipped, nothing overlapping.
- Bugs found only by looking: the HUD clock panel stretched across the whole top (anchors without offsets), the BrewPanel root was 0x0 so the panel was drawn off-screen (top-left, cut off; since WP-D), the ghosted customer name labels were unreadable on the counter wood, and bold headings were blobs at 12 px.

## Files added/changed
Added: `scripts/cafe/logic/Hints.cs`, `scripts/ui/HintBar.cs`, `scripts/dev/ScreenshotTool.cs` + `scenes/dev/Screenshot.tscn`, `scripts/dev/TutorialSmoke.cs`, `tests/CozyBrew.Tests/HintsTests.cs` (+ `.uid` files).
Changed:
- Theme: `scripts/ui/CafeTheme.cs` (sizes, Regular weight for headings/buttons, button vertical margins 2 -> 1). `theme/cafe_theme.tres` needed no edit (it just points at the script).
- Screens: `TitleScreen.cs` (How to play, tagline removed), `PrepScreen.cs` (two-column pastry grid, hint bar, tight panel, grind overlay keys line, easing), `CloseScreen.cs` (tighter), `ScreenKit.cs` (`TightenPanel`), `CafeScreen.cs` (hint bar, new ticket/hint constants, brew gets the day, no in-world name labels).
- Views: `Hud.cs` (one full-width HBox row, margin 2), `OrderTicket.cs` (102 px, "#01"), `DialogueBox.cs` (name, bar and buttons on one row), `brew/BrewPanel.cs` (new layout, quality bar, fixed root size), `brew/TimingBar.cs` (sizes, coloured feedback, `Config`, `LastFeedback`).
- Logic: `brew/logic/TimingBarMath.cs`, `brew/logic/BrewRecipes.cs`, `cafe/logic/CustomerSpawner.cs`.
- Tests/smoke: `LayoutSmoke.cs` (rewritten constants and new text-width checks), `WorldSmoke.cs` (ticket width), `CafeSpawnerTests.cs`, `BrewLogicTests.cs`, `CafeEconomySimulationTests.cs`.
- Docs: `GAME_RULES.md`, `CONTRACTS.md`, `README.md`, `art/DESIGN_REFERENCE.md` (legibility note).

## Before / after
| Constant | Before | After |
|---|---|---|
| `CafeTheme.BodySize` | 8 | **12** |
| `CafeTheme.TitleSize` | 16 | **24** |
| Heading / button font weight | Bold | Regular (Bold only for the 24 px title) |
| `CustomerSpawner.FirstArrivalSeconds` | (none; 14-86 s, avg 32) | **6** (new) |
| `CustomerSpawner.MinGapSeconds` | 8 | 6 |
| Wave windows (fraction of day) | 0.04-0.24 / 0.40-0.60 / 0.68-0.88 | 0.02-0.20 / 0.28-0.52 / 0.60-0.88 |
| Arrivals inside a wave | independent uniform | stratified (1 per slice) |
| Day-1 second customer (avg / max over 200 seeds) | 51 s / 88 s | 40 s / 50 s |
| Day-1 longest idle gap (max) | 164 s | 104 s |
| Day-1 shot speed (cycles/s) | 0.70 | **0.455** (x0.65; day 2 x0.85; day 3+ x1) |
| Day-1 perfect half-width (grind 0.75) | 0.085 (zone 17%) | **0.135** (zone 27%; day 2 +0.025) |
| `TimingBar.FeedbackSeconds` | 0.5 | 0.8 |
| `BrewPanel.StepPauseSeconds` | 0.6 | 0.9 |
| `TimingBar.BarWidth` | 208 | 224 |
| Feedback word for a bad stop | "Missed" | "Miss" |
| Ticket width / gap / top | 86 / 4 / 28 | 102 / 3 / 42 |
| HUD margin | 5 | 2 |
Day 3+ brewing numbers are unchanged. Min text-line height at 12 px is 16 px (buttons 20).

**Economy (before / after):** the simulation numbers are identical (day 1 average player 44.3 coins; 0.95/0.8 player 49.1; 0.4/0.5 player 40.8; days 1-5 at 0.7/0.6: 44, 57, 68, 78, 95) because earnings depend on who orders what, not when, and the customer count is unchanged. The test band was NOT widened (still 15..50). I added a test that pins the day-1 ceiling (perfect brews, 0.8 patience: 49.4 coins, band 30..55) and one that records the effect of the easing: mean accuracy of a uniformly random stop 0.435 (day 3+) -> 0.460 (day 2) -> 0.484 (day 1). The real effect of easing is on how often a human lands in the green (zone 1.6x wider, marker 35% slower), which the sim cannot measure.

## How verified
- `dotnet build`: 0 errors, 0 warnings. `dotnet test`: 113 passed (103 at start; +6 hints, +2 brew easing/text, +2 spawner, +1 economy, -1 removed timing-gap constant edit counted in place).
- Headless smoke: `SMOKE OK (243 checks)` (178 at start). `LayoutSmoke` now checks measured panel minimum sizes (Title 147x104, Title help 284x143, Close 185x161, Prep day 1/5 302x140 plus the 37 px hint strip, dialogue min 219x59 in a 63 px panel, ticket 102x42 ending above the customers' patience bars, HUD 60x20 and 103x20, brew panel 274x90) and the real pixel width of every hint, how-to-play line, brew instruction and the keys line against its container. `TutorialSmoke` (new, 37 checks): title help open/close/focus/X, Prep hint show/X/click/off on day 2, the whole Open walkthrough step by step, first arrival exactly at 6 s of game time, X yields to the dialogue, dismissed hint stays hidden and does not block customers, brew panel text/keys/feedback/day-1 easing.
- Keyboard-only: Title (New day focused; How to play via arrows; Back focused in help; X closes), Prep (Open shop focused after the hint is dismissed), Open and Close unchanged; checked through smoke focus assertions, not by hand. Double-press guards unchanged (`RobustnessSmoke` still passes; `ShowHelp` also refuses once New day was pressed). No new signal subscriptions: `HintBar` and the help panel only use local node signals.

## Deviations from the contract
- `BrewPanel.Begin` gained an optional `int day` (default = no easing); `TimingBarMath.ConfigFor` has a new overload with `day`. Existing callers compile unchanged.
- Customers no longer show a name label above their heads (it collided with the tickets and was unreadable at 12 px); the ticket and dialogue show the name. `Customer.ShowName` still exists, just unused.
- OrderTicket now says "#01" instead of "ORDER #01"; DialogueBox lost the "Patience" caption (tooltip instead); Title lost the "A cozy café sim" tagline (space).
- Hint text for the Prep screen is shorter than the wording suggested and says "stop the marker in the green" rather than "press Z", because of the Z glyph below.

## Needs from other packages
None.

## Proposed CLAUDE.md change (not applied)
Under Display: "Font: Pixelify Sans (`art/fonts/`), antialiasing off. **Body text 12 px, titles 24 px (`CafeTheme.BodySize/TitleSize`); 8-10 px is unreadable at 320x180. Use the Regular weight below 24 px (Bold clogs). A capital Z looks like a 2 in this font, so key hints say Enter or a lowercase z.**" Also the panel/HUD layout numbers in the art section are for the old 8 px size.

## Could not verify
- Real mouse and keyboard play, and whether a human finds the day-1 green zone easy now. I changed the numbers on reasoning and tests only (65% speed, +0.05); the first real playtest should confirm, and `TimingBarMath.SpeedMultiplier/WidthBonus` are the knobs.
- I only looked at screenshots of states I could script (first customers, an order, a brew stop, serving); no screenshot of a full 3-ticket strip, Close after a real day, or day 2+ Open.
- The "x" at the right of the hint bar is the only dismissal affordance; players might not notice it (also documented on the help panel? no, it is not). Idea below.

## Open questions
- Is dropping the in-world customer names acceptable, or should the ticket strip move so they can return?
- Z shown as "Enter / z": do you want a different confirm key to avoid the Z/2 glyph?

## Ideas for later (3 ways to make minigames less same-y, not built)
1. **Different bar shapes per step:** Shot = a moving target zone you must stop the marker in (current), Milk = hold a button to fill and release in the zone (steam pressure), Ice = three quick taps in rhythm, Matcha = stay inside a wobbling zone for 2 s. Same accuracy 0..1, so tips and logic are untouched.
2. **A moving target and a perfect-streak bonus:** the green zone drifts slowly, and consecutive Perfects across customers add a small tip multiplier (shown as a streak counter), so skill is rewarded beyond one stop.
3. **Pour art as the Latte finisher:** a short draw-the-heart trace (follow a dotted path with the mouse) replacing Milk for Latte only, with a cup sprite that shows the finished art on the ticket; costs art but gives the game its signature moment.
Other: show "Hide hint: X" the first time the hint appears; move the in-world names back once the ticket strip is shorter.

## Review round 1
Fixed all 3 Should-fix items and the trivial nits.
- **S1 spawner on short days:** `SpaceOut` now takes the pinned first arrival, shrinks the gap to `min(6, (limit - first) / (n - 1))` and clamps to >= 0, so a 12 s or 30 s day is sorted, non-negative, starts at the pinned first arrival and ends by 90% of the day. A normal 360 s day is unchanged (gap stays 6; the economy sim numbers are identical). New xUnit theory for 12 s and 30 s over 100 seeds x 3 days (tests 113 -> 115). `LoopSmoke`'s mid-brew-walkout check had relied on the old bunched-at-t<=0 schedule; it now advances the clock 20 s so the rest of the schedule is due.
- **S2 Prep slack:** vertical separation 2 -> 1, panel margins (6,4), pastry column gap 10 -> 6. Prep panel is now 298x137 (was 302x140). Day 1 has 6 px free vertically (3 above and below) above the hint strip, day 5 has 43; 22 px free horizontally. `LayoutSmoke` asserts, for day 1 and day 5, >= 2 px free on every side of the panel inside the Center area (read from `Center.OffsetBottom`) and that the stack plus the panel's real content margins (>= 4 px bottom) fit the panel. Screenshots re-taken and looked at: `e_prep_x4.png` (day 1), `e_prep5_x4.png` (day 5), `e_brew_x4.png`; the Open shop button now has clear space inside the panel border.
- **S3 cancel swallowed:** new `PrepScreen.TryDismissHint` only consumes X while the hint is `Showing`; smoke asserts a dismissed hint no longer consumes it (smoke 243 -> 248 checks).
- **Nits:** stale comment moved back onto `ResultSeconds`; `Hints.cs` comment now says 40 characters like the tests; the brew quality bar now has a "Quality" caption (left column widened, brew panel 294x90). `Customer.ShowName` is NOT dead (`CafeScreen.BeginLeave` still calls `ShowName(false)` and `docs/CONTRACTS.md` lists it), so I left it. `LabelFor` and `ScreenshotTool` kept as asked (README documents the tool).
- **Digits and "ffi":** checked in `fonts2_x4.png` (Regular and Bold at 12, 14, 16 and 24 px). The digit 5 is drawn like an S (and 9 like 8) at every size, and "ffi" in "Muffin" is a ligature glyph at every size; hinting is already off and a different size does not fix it. It is a **known Pixelify Sans quirk**, not a rendering problem. I did not change the heading size (the 24 px title is still the S-like 5). Context keeps it readable ("Day 5 prep"), but if it bothers you the options are a different font for digits or writing the day as a word.
- Verification: build 0 warnings/errors, `dotnet test` 115 passed, headless smoke `SMOKE OK (248 checks)`.
