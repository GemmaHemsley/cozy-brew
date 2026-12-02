# Little Bean Café

A cozy pixel-art café sim. Run the counter, pull espresso shots and steam milk in short timing minigames, bake pastries, and chat with the regulars. Quick, accurate service earns tips, and every regular has a friendship track to grow. There is no fail state: a slow day just means fewer tips. Made with Godot 4.7 (.NET / C#) at 320x180, integer-scaled.

![The café: Juniper has just been served, with Biscuit the shop cat on the counter](docs/reports/WP-O-serve-dialogue.png)
![The espresso station: hold to grind until the dose hits the green zone](docs/reports/WP-O-order-shell.png)

**Built with an AI-agent workflow I designed:** parallel work packages, each built by its own agent against shared API contracts, then put through independent review and verify passes (build, unit tests, headless smoke test) before merging. The design docs, contracts, prompts and agent definitions in this repo are that workflow, kept in the open on purpose.

## For agents and contributors
Read [CLAUDE.md](CLAUDE.md) first: it is the source of truth for the game design, palette, art specs and code conventions.

## Docs
| File | What it is |
|---|---|
| [CLAUDE.md](CLAUDE.md) | Game design, palette, conventions (read by every agent) |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Architecture: autoloads, scenes, scripts, flow, phase 2 stations, build status |
| [docs/CONTRACTS.md](docs/CONTRACTS.md) | The exact APIs work packages must provide/consume so parallel work fits together |
| [docs/GAME_RULES.md](docs/GAME_RULES.md) | Every tuning number (tips, patience, spawn waves, minigames, stations) |
| [docs/AGENTS_GUIDE.md](docs/AGENTS_GUIDE.md) | How to use the agents and prompts in this repo |
| [docs/prompts/README.md](docs/prompts/README.md) | The runbook: which prompt to paste, in what order |
| [art/ART_MANIFEST.md](art/ART_MANIFEST.md) | Measured sizes and frames of every PNG |
| [art/DESIGN_REFERENCE.md](art/DESIGN_REFERENCE.md) | UI layouts from the design artifact |

## Commands
Run from the repo root. Set the Godot path once per terminal (adjust it to wherever your Godot .NET editor build lives):

```sh
export GODOT="/Applications/Godot_mono.app/Contents/MacOS/Godot"

dotnet build                                   # the game; must be 0 errors, 0 warnings
dotnet test tests/CozyBrew.Tests               # Godot-free logic tests (fast, no editor needed)
$GODOT --headless --path . --import            # (re)import assets; needed once in a fresh checkout/worktree
$GODOT --headless --path . res://scenes/dev/SmokeTest.tscn   # headless smoke test (all suites); exit code 0 = pass
$GODOT --path .                                # play the game (needs a display): Main -> Title -> Prep -> Open -> Close -> next day
$GODOT --path . res://scenes/dev/RoomPreview.tscn   # view the café room with barista, cat, customers, ticket and dialogue box
```

Smoke suites (`scripts/dev/*Smoke.cs`, each an `ISmokeSuite`, all run by `SmokeTest`): Foundation, CafeLogic (WP-A), Shell (WP-B), World (WP-C), Brew (WP-D), Loop (WP-E), Robustness (WP-F), Layout and Tutorial (WP-G), StationShell (WP-L), CoffeeStation (WP-M), BakeryStation (WP-N), StationIntegration (WP-O). Currently `SMOKE OK (624 checks)`; `dotnet test` runs 342 tests.

To SEE the game, run `scripts/dev/ScreenshotTool` windowed: `$GODOT --path . res://scenes/dev/Screenshot.tscn --quit-after 900 -- mode=prep out=/tmp/shot` (modes: title help prep grind open dialogue brew brewstop served close; `day=N`), which writes `/tmp/shot.png` and a nearest-neighbour `/tmp/shot_x4.png`. The tool sets `CafeScreen.UseStations = false`, so the `brew`, `brewstop` and `served` modes show the old timing-bar panel, not the stations. The smoke run is synchronous, so layout and timing are not checked by eye: playtest in a window too.

**Playing the stations** (phase 2, on by default): run `$GODOT --path .`, New day, then in Prep use the "Bake batch" row (pick a pastry, "Bake x4") and the "Relaxed" toggle, "Open shop", click a customer and "Start brewing". Drinks open the Espresso/Milk station shell; today's special pastry opens Mix/Oven/Top; other pastries are served from the case with no minigame. Q/E switch tabs, Space or the mouse button holds. **The click-by-click manual playtest checklist is in [docs/reports/WP-O.md](docs/reports/WP-O.md)** ("MANUAL PLAYTEST CHECKLIST" and "MANUAL PLAYTEST ADDITIONS"). The older MVP click path is in [docs/reports/WP-E.md](docs/reports/WP-E.md) ("Manual test path"). `CafeScreen.UseStations = false` brings back the old BrewPanel flow (used by LoopSmoke and TutorialSmoke).

## Layout
```
art/        PNGs, fonts, ART_MANIFEST.md        scripts/    C# (core, data, art, ui, screens, cafe, brew, stations, dev)
scenes/     .tscn files (dev/ = test scenes)    theme/      cafe_theme.tres (project-wide UI theme)
audio/      empty (hooks only)                  tests/      xUnit project for Godot-free logic
docs/       design + agent docs, reports/       .claude/    agent definitions
art/stations/  phase 2 pack: 1x/4x sprites, screens/ backgrounds, stations/ parts + layout.json
```

## Rules of thumb
- Godot 4 API only. All art through `ArtCatalog`. Colours from `Palette`. UI from `CafeTheme`.
- Logic that doesn't need Godot goes in Godot-free folders (`scripts/data`, `scripts/cafe/logic`, `scripts/brew/logic`, `scripts/stations/logic`, `scripts/stations/integration`) so it can be unit tested.
- Build only what the current prompt asks for; note ideas for later instead.
