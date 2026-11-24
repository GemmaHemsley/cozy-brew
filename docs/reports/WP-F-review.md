# WP-F review, round 2 (commit 3174f4e)

Verdict: **APPROVE** (0 blockers, 0 should fix, 3 nits)

Verified: `dotnet build` 0 warnings / 0 errors; `dotnet test` 103 passed; headless smoke `SMOKE OK (178 checks)`, no FAIL lines; `git status` clean afterwards.

## Round 1 findings: resolved or not
| # | Finding | Status |
|---|---|---|
| S1 | Economy band 20-45 vs measured 44.3, ignores walkouts | Resolved. `CafeEconomySimulationTests.cs:36-38` now asserts 15..50, and the comment honestly says the sim is a ceiling (everyone served) and that the real target is 20-45. |
| S2 | Layout constants hard-coded in LayoutSmoke | Resolved. `LayoutSmoke.cs:56` reads `CafeScreen.TicketTop/TicketWidth/TicketGap/MaxTickets` (now `internal const`) and `Hud.Margin`. It also checks the measured ticket width against `TicketWidth` (+-1). |
| S3 | Dialogue box zero slack | Resolved. Row separation 1 -> 0 (`DialogueBox.cs:38`), a local override on that VBox, so no other theme consumer is affected. The smoke asserts min height <= panel height - 1. |
| S4 | Customer feet covered by the dialogue box | Resolved. `CafeRoom.StandY` 118 -> 114 (`CafeRoom.cs:22`). Slots and `DoorPosition` both derive from `StandY`, so `CafeScreen` and `Customer` walk targets follow. The new LayoutSmoke check asserts slots, door and barista feet are above the dialogue top (115). The comment and `CONTRACTS.md:189` are updated, and no stale 118 remains in code or docs. |
| N1 | Tautological `t.That(true)` for the HUD | Resolved. `RobustnessSmoke.cs:62-66` asserts `hud.CoinText` does not change after leaving the tree and `AddCoins(7)`. State is restored. |
| N2 | Ticket width 85 vs 86 | Resolved (width check added). The font-size override scan still covers only Title/Close/Prep. |
| N3 | Docs wording | Resolved. `ARCHITECTURE.md` says "pending merge"; README counts updated to 178. |

## Blocker
None.

## Should fix
None.

## Nit
1. `scripts/cafe/view/Customer.cs:126-128` with `CafeScreen.TicketTop`. At feet y=114 the name label sits at y=74, and the ticket strip ends at y=73 (28 + 45) and spans x 4..270, over the slots at x 96/160/224. That is a 1 px gap with no overlap. A taller ticket (a wrapped item name) would touch the name of a customer in the slot beneath. Nothing asserts this spacing; check it in a window. The patience bar (y=84) and heads (y=90) are clear.
2. `scripts/cafe/view/CafeRoom.cs:78-79`. The chairs were already at y=114, now the same y as customer feet. They are at x 12 and 44, so there is no overlap with the slots, but a customer walking in from the door (-16, 114) ties on sort order when passing them, so the draw order is arbitrary. Cosmetic.
3. `CafeEconomySimulationTests.cs:38`. The 15..50 band has only about 6 coins of headroom above 44.3 and a very loose floor. It catches big breakages but not drift toward generosity. This is a documented trade-off.

## Checked, no issue
- The counter at y=100 still sorts behind customers (feet 114). Patience bar and name positions are relative to feet, so they move with the slots.
- The new `CafeRoom` instance in LayoutSmoke is freed, and `gs.NewGame()` is restored at the end.
- No dead code, debug prints or secrets introduced.
