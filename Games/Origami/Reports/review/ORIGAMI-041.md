# Review: ORIGAMI-041 — v3 design doc crosscheck cleanup (039 ↔ 040) — fix pass 1

- Reviewer: code-reviewer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo
- Base: c70250b · Fix commit under review: d319483 (on top of qa df10d5c). First-pass review (835b469) was APPROVED_WITH_WARNINGS. That review's crosscheck table still holds and is not repeated here.
- Inputs: AGENTS.md, Tasks/ORIGAMI-041.json, Reports/qa/ORIGAMI-041.md, Reports/qa/ORIGAMI-039.md, Reports/qa/ORIGAMI-040.md, GAME_RULES.md, FEATURE_SPECS.md, CONTENT_SPECS.md §1/§5/§9.3
- **Result: CHANGES_REQUESTED.**
  - All 9 listed fix items are correct. I recomputed every changed AC value by hand.
  - The full [Core] AC scan turned up 2 more ACs of the same kind as BUG-041-1: read literally, the command script gives a different result from the one the AC expects under the GAME_RULES rejection order (R1, R2 below).
  - Both were there before this fix. They fall under task AC-3 and under the QA check "every [Core] AC is testable with exact expected values", so QA would fail them again.
  - Each needs about one line of text.

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-041` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `balance_check.py books`, `steps` | exit 0, ALL PASS |
| `tools/check_content_tables.py` (scratch TMPDIR) | 41 of 41 tables present, OK, exit 0 |
| `python3 -c ast.parse(balance_check.py)` | parses. The d319483 change to balance_check.py is a docstring and a comment only, so the gate logic is unchanged |

## Fix items (d319483)
| Item | Verdict | Hand check |
|---|---|---|
| BUG-041-1 / 039-1 F-008 AC-05 | **Fixed** | `Eve(250,{B1..B5})` → `Shelf` (책장 읽기) → `BuyBook(B6)` 250−200 = **50**, 6 books → `CloseBook` (책장 읽기 → 걷기, R-003) → `StartBoss` (day 13, walking, not started → 보스, book closed, R-025) → `OpenBook(null)` (allowed in boss mode) → `BuyBook(B2)`: RunEnded no, then WrongMode (boss mode, R-014) → **WrongMode**. Money 50, 6 books. The parenthetical case without `CloseBook` is also right: `StartBoss` gets WrongMode (걷기가 아님), the mode stays 책장 읽기, the book is visible, and B2 is owned → AlreadyOwned |
| BUG-041-2 / 039-2 F-016 AC-10 | **Fixed** | Oil: 150−100 = 50. `StartBoss` gives 9+2 = 11 sheets. Each `Waste` is a Discard, followed by the defeat check (R-025). After ×10, 1 sheet is left and the run continues. After ×11, there are 0 sheets and nothing on the table → BossLost. `RestoreChapter` (BossLost, so not NoRetry) → boss-eve snapshot = before oil: day 13, money 150, no oil, boss not started, retry 1 |
| BUG-041-3 / 039-3 F-015 AC-04 | **Fixed** | Start state is F-012 AC-04 restored: day 4, money 12, B1 only, free sheet already used. Popular books on days 4/5/6 are B3/B2/B4 (R-015), so B1 is at 100 every day. Base prices (CONTENT §1): plane 6, house 8, envelope 5, hat 5. At ★3 ×1.5 they are plane 9, house 12, envelope 7, hat 7. With saturation, the second plane is floor(9×0.6) = 5 and the second house is floor(12×0.6) = 7. Sales are 9+12+7+7+7+5 = **47**. Paper is 6×2 = 12, and the 6th TakeSheet happens at money 2, which is allowed (R-006). Day 4: 12→0→47. Day 5: 47→35→82. Day 6: 82→70→117 ≥ 100 → 17. Day 7 is not bankrupt (17 ≥ 2). Quotas paid 2, total 130, trigger [S5], record [S1,S2,S3,S5]. All match |
| BUG-041-4 GAME_DESIGN cut list | **Fixed** | 24 sellable models − 1 (B5 at 3 models) = 23, plus the dragon. The text now says "판매 23종 + 용" |
| BUG-039-4 R-009 | **Fixed** | "WrongMode(앉음도 보스도 아님)", consistent with l.167 and R-025 |
| BUG-040-1 docstring | **Fixed** | §9.4 → §9.7 (§9.7 is the v2 supersession section) |
| BUG-040-2 CONTENT §9.3 | **Fixed** | The table legend says "+Bn = 그날 아침 산 책". The median row reads night 7 "+B5" and night 8 "+B6", so the docs now say "8일 아침에 책 6권 (7일 아침 B5, 8일 아침 B6)", the same as GAME_DESIGN |
| Review W1 CONTENT §4.3 heading | **Fixed** | J rows are marked informational and T rows are marked as test expectations |
| Review W2 fish comment | **Fixed** | Correct: the step-3 crease has its drop point (0,−1) on the paper, so it has a P snap (matches the CONTENT §2 table). Step 4's drop point (0.3,0.3) is off the paper, so step 4 has no snap |

## Full [Core] AC scan, F-001..F-016, against the GAME_RULES rejection orders
I replayed every [Core] command script by hand and checked each against R-003, R-006, R-007, R-009, R-010, R-014, R-016, R-017, R-022, R-023, R-025 and R-026. No contradiction was found in any of these:
- F-001 AC-01..15
- F-003 AC-01..04 and AC-08
- F-004 AC-01..07
- F-005 AC-02/03/08/10
- F-006
- F-007 AC-03..07
- F-008 AC-01/02/04/05
- F-010
- F-011 AC-01..07
- F-012
- F-013 AC-02
- F-015 AC-02..05
- F-016 AC-01..07, AC-09 and AC-10

Examples of the values I recomputed:
- F-001 AC-05: NoSheetsLeft, then NotEnoughMoney with 1 sheet left, then Bankrupt on day 3 with 11 failures.
- F-004 AC-07: NoSheetsLeft cannot be reached in boss mode.
- F-016 AC-04: lamps 3→0 with hits plane and house ★2.
- F-016 AC-05: sheets 5→2, not ended.

Two exceptions, below.

### R1 (Medium) — F-016 AC-08: `Eve(99, {B1}, 없음)` → `BuyLampOil` → expects NotEnoughMoney, but the script gives WrongMode
- Location: FEATURE_SPECS.md l.401, the clause "`Eve(99, {B1}, 없음)`에서 `BuyLampOil` → 거부(NotEnoughMoney)".
- Problem: `Eve` is a walking state (공통 표기 l.26, "Day(13,…) … 걷기"). R-026's order is RunEnded → **WrongMode (판매대 보기가 아님)** → AlreadyOwned → NotEnoughMoney. The literal script therefore gives WrongMode. The same AC then asserts "13일 걷기에서 → 거부(WrongMode)", which is the same state and command, so the AC contradicts itself.
- Impact: a Core test written from the text either fails or quietly adds `Interact(counter)`. This is the same defect class as BUG-041-1.
- Fix: `Eve(99, {B1}, 없음)`, `Interact(counter)`, `BuyLampOil` → 거부(NotEnoughMoney), 돈 99. Optionally add the boundary case `Eve(100, …)` → allowed, money 0 (R-026 "돈 = 100이면 허용").

### R2 (Low–Medium) — F-008 AC-03: "앉음 + `OpenBook(null)` → `BuyBook(B2)` 허용" has no start state, and the default start rejects it
- Location: FEATURE_SPECS.md l.228.
- Problem: AC-03 gives no start state, so the 공통 표기 default applies (l.28: "따로 말하지 않으면 … `NewRun` 직후 … 돈 20"). With money 20, `BuyBook(B2)` (price 30) passes WrongMode, UnknownBook and AlreadyOwned, then fails **NotEnoughMoney** (R-014). It is not "허용". The last clause, "돈 0에서 `BuyBook(B1)` → AlreadyOwned", also has no exact state: it needs book-visible + money 0, which no script provides.
- Impact: the expected result contradicts R-014 under the documented default. The AC is not an exact script, so QA's exactness check fails.
- Fix: give the state. For example: "AC-02의 2일 아침(돈 42, B2 미보유)에서: 걷기 `BuyBook(B2)`/`BuyBook("B7")` → WrongMode; `Sit` → WrongMode; `OpenBook(null)` → `BuyBook(B2)` 허용, 돈 12". For the last clause: "`Day(2, 0, {B1})`, `Shelf`, `BuyBook(B1)` → AlreadyOwned (`BuyBook(B2)` → NotEnoughMoney)".

### Notes (not blocking)
- N1: F-001 AC-12 and F-015 AC-03 start from `Day(…)` test states. That is fine, since 공통 표기 lets the architect pick how to build them.
- N2: F-008 AC-04 relies on the pencil shape being < 85% against all B1 models (crumpled paper). CONTENT §4.1 gives the nearest B1 pair at < 0.80, so this holds.

## Checklist
1. Spec / AC: the fix items are all done. Task AC-3 is still not fully met because of R1 and R2.
2. Conventions: docs only, all inside `Docs/design/`.
3. Boundaries: scope OK, no code touched.
4. Invalid states: R1 and R2 are exactly this, rejection-order expectations.
5. Performance: n/a.
6. Duplication: none.
7. Regressions: verify_core 735/735, tables 41/41, and the balance_check gates are untouched (comment and docstring only).
8. Tests: n/a (design docs). The [Core] ACs are the future test spec, which is why R1 and R2 matter.

## Recommendation
Return to game-designer for a two-line FEATURE_SPECS edit (R1, R2). Nothing else needs to change. This would be the task's 2nd retry.
