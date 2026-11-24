# WP-F report: tuning and polish (round 1, no playtest notes yet)

## Summary
Economy simulation test added (no constants needed changing), robustness checked (missing art/fonts only warn; double activation guarded; no signal or tween leaks), two real layout overlaps found and fixed (dialogue box overflowed the screen bottom by 1 px; ticket strip overlapped the HUD by 2 px), dead BlinkTimer checks removed, two new smoke suites added.

## Files added/changed
- Added: `tests/CozyBrew.Tests/CafeEconomySimulationTests.cs` (6 tests; csproj already linked all needed Godot-free folders, no csproj edit), `scripts/dev/LayoutSmoke.cs`, `scripts/dev/RobustnessSmoke.cs` (+ `.uid` files).
- `scripts/cafe/view/DialogueBox.cs`: panel `(8,118) 304x57` -> `(8,115) 304x63`.
- `scripts/screens/CafeScreen.cs`: ticket strip top y 24 -> 28 (new const `TicketTop`); comment updated.
- `scripts/screens/CloseScreen.cs`, `TitleScreen.cs`: re-entrancy guard on `NextDay` / New day (they previously relied only on the button wrapper).
- `scripts/dev/WorldSmoke.cs`: removed duplicate BlinkTimer checks (xUnit covers them).
- Docs: `README.md` (counts), `docs/ARCHITECTURE.md` (status), `docs/CONTRACTS.md` and `docs/prompts/WP-E-integration.md` (dialogue y 115), `docs/GAME_RULES.md` (economy note).

## Tuning constants: before / after
None changed. Day-1 average player landed in range with the existing numbers.

Simulation (30 seeds averaged, every customer served, pastries accuracy 1.0, default plan):

| Player (accuracy / patience left) | Day 1 | Day 2 | Day 3 | Day 4 | Day 5 |
|---|---|---|---|---|---|
| 0.95 / 0.8 | 49.1 | 62.8 | 75.4 | 87.1 | 104.3 |
| 0.70 / 0.6 | 44.3 | 56.6 | 68.0 | 78.4 | 95.2 |
| 0.40 / 0.5 | 40.8 | 52.6 | 62.7 | 73.1 | 88.5 |

Assertions: day 1 at 0.7/0.6 within 20..45 (44.3: close to the top, so day 1 is on the generous side); each day beats the previous for all three skills; better play earns more; a bad player (0.4 / 0.3) earns > 0 on every day 1-5 for 30 seeds. Note: the sim assumes nobody walks out; the real day-1 total will be lower for a slow player. Sales are paid regardless of tips, so there is no fail state.

## How verified
- `dotnet build`: 0 errors, 0 warnings. `dotnet test`: 103 passed (97 + 6 new). Headless smoke: `SMOKE OK (173 checks)` (was 156; +21 new, -4 removed BlinkTimer).
- Missing assets: moved `art/latte.png` (+ `.import`), and separately the Regular and Bold static fonts (+ `.import`) out of the tree, ran the full smoke (includes the real Open/Prep/Close loop). Result: exit 0 for the fonts run with `WARNING: CafeTheme: font ... not found, using the engine default` for both; for the art run the only failure is the intended "art keys load real art at manifest size (1 bad)" check plus `WARNING: ArtCatalog: 'res://art/latte.png' is missing`; no exception anywhere. (Renaming only the PNG is not enough: Godot serves it from the `.godot/imported` cache, so the `.import` file had to go too.) Files restored; `git status` clean afterwards, no `.import` side effects.
- Double activation: Title New day, Close Next day, Prep Open shop/Grind/Skip, dialogue Start brewing and Chat (state-guarded, read through), brew finish (state-guarded). `SceneRouter.GoTo` already ignores calls mid-fade; the screens now also guard themselves (`RobustnessSmoke`).
- Leaks: the only GameState signal subscriber is `Hud` (unsubscribes in `_ExitTree`; smoke-checked). `Customer` and `SceneRouter` kill tweens in `_ExitTree`; `BrewPanel`/`PrepScreen` timers use tokens that become no-ops after exit. Nothing else creates tweens or timers.
- Legibility (`LayoutSmoke`): all fonts come from `CafeTheme` (8 px body; no per-control font-size overrides on Title/Close/Prep). Panel minimum sizes: Title 101x85, Close (2 unlocks) 132x135, Prep day 1 188x147, Prep day 5 188x166, all within 320x180. DialogueBox min height was 63 vs the 57 declared, so with the panel at y=118 it ran to y=181: moved to y=115, size 63 (bottom 178). Ticket strip (86 px x3 + gaps = 266 px wide, 45 px tall) started at y=24 but the HUD panels are 21 px tall at y=5 (end y=26): moved to y=28. HUD coin/clock panels do not overlap even with 99999 coins. Tickets end at y=73, well above the dialogue (115).
- Keyboard-only: Title (New day focused) -> Prep (Open shop focused; arrows move between Grind/pastry +/-/special) -> Open (left/right move the yellow marker, Z/Enter takes the order, Start brewing is focused, Z/Enter stops bars, X backs out, served dialogue: Chat or Z/Enter to send off) -> Close (Next day focused). Verified through smoke focus checks, not by hand. The grind overlay deliberately has no focusable control: Enter/Z stops the bar (`TimingBar`), X skips, and a focusable Skip button would also fire on Enter (documented in code). `RobustnessSmoke` asserts focus returns to Open shop when the overlay closes.

## Deviations from the contract
DialogueBox position/size and ticket strip y changed (contract text updated to y=115). No signatures changed.

## Needs from other packages
None.

## Not verifiable without seeing the game window
- Whether the dialogue box at y=115 now hides the bottom 3 px of customers standing at y=118 (their feet); if it looks bad, move the slots up 3 px or shrink the line area.
- Real visual overflow/clipping of text inside the Prep, Close and dialogue panels (checked via minimum sizes only), pixel-font legibility at 8 px, and the look of the new ticket strip position next to the HUD.
- Real mouse/keyboard input and focus behaviour across scene changes; fade timing; whether the economy feels right (sim assumes perfect throughput, nobody walks out, patience remaining fixed).
- Whether day 1 (about 44 coins for an average player vs about 100 on day 5) is too generous; a second round after playtesting should decide.

## Open questions
- Should a customer's patience loss mid-brew really cancel the brew (from WP-E)? Not touched.

## Ideas for later
- Make the economy test use a fuller player model (walkouts from slot limits) once playtest notes exist.
- Move the HUD/ticket/dialogue positions into one layout constants class.
