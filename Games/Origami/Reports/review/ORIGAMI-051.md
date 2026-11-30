# Review ORIGAMI-051 — round 2 (fix 1)

**Result: APPROVED_WITH_WARNINGS**

Reviewed commits: `a2d76f0` (fix BUG-051-1 / BUG-051-2), `ced9ec0` (task → REVIEW). Base 06af5b8. Earlier review (round 1) stands for the original implementation; this round covers the fix only.

## Commands
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-051` | OK |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1137/1137 |
| grep for stale `0.8f` / "five sheets" literals in scope PlayMode tests | no dusk/sheet-related hits remain (others are unrelated geometry/opacity) |

## BUG-051-1 — evening band (WorkshopArtTests.cs:175-179)
- Spec: CONTENT §6.6 opacity = 1 − used/DailySheets (0..6); ARCHITECTURE §15.9 rule 3 (5 → DailySheets).
- Recomputed: DailySheets = 6 (`Core/Economy/RuleConstants.cs:15`), 1 used → 1 − 1/6 = 0.83333; production `WorkshopView.cs:448-449` computes the same. CI actual was 0.833333 → the new assertion matches.
- Both asserts (DuskAlpha and band material alpha) still compare exact values with 1e-4 tolerance; not weakened. Expression is derived from the constant, so it stays correct if the constant changes (and still fails if production uses a literal 5).

## BUG-051-2 — calendar paid area (WorldPropsTests.cs:96-109)
Recomputed geometry (CalendarView.cs): header = round(0.08/0.55·550) = 80, top = 460, cell = 96 × 224 px.
- Today frame (`WorldCanvas.Frame`, inward): xMin+1..xMin+10, yMin+1..yMin+10, xMax−10..xMax−1 (integer coords, no AA).
- New PaidArea = [xMin+12, xMax−12] × [yMin+12, yMin+64] (72 × 52 px) → 2 px clear of the frame on all sides; top yMin+64 is unchanged from before and below the past-day X lower end (~yMin+67.7 incl. round cap).
- Paid X strokes run (xMin+10, yMin+6)→(xMax−10, yMin+74), 6 px wide: both diagonals cross the new area's interior (tens of pixels), so `Greater(red, 20)` for paid quotas still discriminates.
- Open-quota assertion stays `AreEqual(0, red)` (§15.9 rule 2 respected; QA option (a) applied). The region uses `CalendarView.TodayFrame`, so it tracks the layout constant.
- Production code unchanged; fixing the measurement region is correct because the overlap was a test-region error (QA report: glyphs not covered).

## Findings
- **W-1 (low, carried, out of scope)** `Games/Origami/Docs/tech/ARCHITECTURE.md:212` still says the evening band is "1 − 오늘 쓴 종이/5". Impact: doc/code mismatch could mislead future tasks. Fix: architect task to change it to `/DailySheets`.
- **W-2 (info)** `unity-playmode` is still `fail` in the task result; the fix is only verified by recomputation. It must be confirmed by a new `unity` CI run containing `a2d76f0` (QA/AWAITING_UNITY).

No correctness, scope or test-weakening issues.
