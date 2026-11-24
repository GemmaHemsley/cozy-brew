# WP-G review (round 2, after commit 553f02c)

Verdict: **APPROVE** (0 Blocker, 0 Should fix, 2 Nit)

Verification: `dotnet build` 0 warnings / 0 errors; `dotnet test` 115 passed; headless smoke `SMOKE OK (248 checks)`; `git status` clean afterwards. Re-read the changed files and the diff 50a2a6c..553f02c. Looked at `e_prep_x4.png`, `e_prep5_x4.png`, `e_brew_x4.png`.

## Round 1 findings: resolved or not
| Finding | Status | Evidence |
|---|---|---|
| S1 negative arrival times on short days | Resolved | CustomerSpawner.cs:74-93: gap = `min(6, (limit-first)/(n-1))` (>= 0), first arrival passed in, `times[0] = max(times[0], 0)`. Backward pass bottoms out at exactly `first`. New theory for 12 s and 30 s, 100 seeds x 3 days, asserts sorted, pinned first, within [first, 90%] (CafeSpawnerTests.cs:84-101). |
| S2 Prep zero slack | Resolved | Panel 298x137; screenshots show clear space under the Open shop button on day 1 and day 5 (cake row fits). LayoutSmoke.cs:136-147 asserts >= 2 px free on every side inside the Center area and that the stack plus real content margins (>= 4 px bottom) fit the panel, for Prep day 1 and day 5. |
| S3 Prep swallows X after dismiss | Resolved | `PrepScreen.TryDismissHint` (PrepScreen.cs:123-128) fires only while `_hint.Showing`; TutorialSmoke.cs:67 asserts a dismissed hint does not consume X. |
| N1 stale comment | Resolved | PrepScreen.cs:14-16. |
| N2 `Customer.ShowName` dead | Withdrawn | Builder is right: `CafeScreen.BeginLeave` still calls `ShowName(false)` and CONTRACTS lists it. |
| N4 Hints 48 vs 40 chars | Resolved | Hints.cs:9. |
| N5 unlabeled quality bar | Resolved | "Quality" caption; `e_brew_x4.png` shows icon, bar and caption centred in a 52 px column, no overlap with the title or bar, panel fully on screen. |
| N3 ScreenshotTool scope | Accepted | Documented in README. |

## Specific checks requested
- Normal 360 s day is unchanged: first = 6, limit = 324, so `(limit-first)/(n-1) >= 318/19 = 16.7 > 6` for every n up to 20; gap stays 6 and the `times[0] = max(.., 0)` line is a no-op. The existing 360 s tests (gap >= 6, <= 90%, determinism, first = 6 for 200 seeds x 4 days) still pass, and economy numbers are identical.
- Determinism, sortedness, first pinned, end by 90%: no new randomness; the forward pass keeps order, the backward pass clamps to `limit`; covered by the new theory.
- LoopSmoke change (LoopSmoke.cs:243): `TickClock(20)` on a 12 s day makes the remaining schedule due, so "a queued customer can take a freed slot" is still exercised. See Nit 1.
- Prep size 298x137 and LayoutSmoke assertions for day 1 and day 5 are real (measured minimum sizes, not constants).
- Fonts: the digit-5-like-S and "ffi" ligature quirk is a font property; leaving it is reasonable.

## Blocker
None.

## Should fix
None.

## Nit
1. `scripts/dev/LoopSmoke.cs:243`: a 20 s jump also makes the 12 s day "time up" and makes every queued arrival due at once, so the check no longer isolates "a freed slot lets the next customer in". Optional: also assert the visit count never exceeds the slot cap.
2. Digits 5 and 9 read like S and 8 in Pixelify Sans at every size (builder documented it); consider a later fix for the Close screen coin counts. Not a WP-G blocker.
