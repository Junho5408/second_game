# Review: ORIGAMI-041 — v3 design doc crosscheck cleanup (039 ↔ 040) — fix pass 2 (last retry)

- Reviewer: code-reviewer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo
- Base: c70250b · Fix commit under review: f9214d5 (task file f40561b). Earlier passes: 835b469 APPROVED_WITH_WARNINGS; d319483 CHANGES_REQUESTED (R1, R2). The crosscheck table from the first pass and the 9 fix-1 items from the second pass still hold. They are not repeated here.
- Inputs: AGENTS.md, Tasks/ORIGAMI-041.json, the previous review report, GAME_RULES.md (R-002/003/006/007/009/010/014/016/017/019/022/023/025/026), FEATURE_SPECS.md (whole file), CONTENT_SPECS.md §1/§3.1.
- **Result: APPROVED.** R1 and R2 are fixed. Every AC that f9214d5 changed checks out by hand. I replayed all [Core] AC scripts in F-001..F-016 against the GAME_RULES rejection orders and start states, and found no remaining contradiction.

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-041` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff d319483 f40561b --stat` | FEATURE_SPECS.md (+34/−34), plus the task, review and 039 task files only. CONTENT_SPECS and balance_check are untouched, so the gates and tables from pass 2 still apply |

## R1 / R2 (from pass 2)
| Item | Verdict | Hand check |
|---|---|---|
| R1 F-016 AC-08 | **Fixed** | `Eve(99)`, `Interact(counter)` (walking → counter view), `BuyLampOil`: RunEnded no, WrongMode no (counter view, day 13), AlreadyOwned no, then 99 < 100 → **NotEnoughMoney**, money 99. New boundary case `Eve(100)` → allowed, money 0, oil cost 100 (R-026 "= 100이면 허용"). `Day(5,500)`, `Interact(counter)` → counter view on day 5 → WrongMode (일차 ≠ 13), money 500. `Eve(150)` while walking → WrongMode (판매대 보기가 아님). The self-contradiction is gone |
| R2 F-008 AC-03 | **Fixed** | The start state is AC-02's day-2 morning: `Ref(plane)`×6 gives 20−10 = 10, then 13+7+3+3+3+3 = 32 → 42, walking. `BuyBook(B2)` and `BuyBook("B7")` while walking → WrongMode (it comes before UnknownBook). `Sit` with the book closed → WrongMode. `OpenBook(null)` → book visible, `BuyBook(B2)` → 42−30 = **12**, owns {B1,B2}. `Day(2,0,{B1})`, `Shelf`, `BuyBook(B1)` → AlreadyOwned (before money). `BuyBook(B2)` → NotEnoughMoney, money 0 |

## Other ACs changed in f9214d5
I checked each one by hand.
- **F-001 AC-13.** `Night` (walking → day 2) → `Sit` → `TakeSheet` (the first sheet is still free on day 2, R-008) → `Fold` → `NewRun`, which equals AC-01. OK.
- **F-003 AC-02.**
  - `Sit` then `Interact(bookshelf)` → WrongMode.
  - `Stand` (walking) then `TakeSheet`, `Fold`, `StandUp`, `OpenBook(null)` → WrongMode each.
  - `Shelf` then `Interact(bed)` → WrongMode.
  - OK.
- **F-003 AC-03.** While walking, `Interact(null)` and `Interact(door)` → UnknownTarget (R-019). `Sit` then `Interact(null)` → WrongMode first. OK.
- **F-003 AC-04.** `OpenBook(null)` twice is idempotent (R-003). `Stand` closes the book, and `Sit` gives "book closed". OK.
- **F-003 AC-08.** `Day(13,50)`:
  - table and bed → WrongMode (the R-003 day-13 rule).
  - `Shelf` → reading, then `CloseBook` → walking.
  - `Interact(counter)` → counter view, then `CloseCounter` → walking.
  - `Interact(door)` → UnknownTarget.
  - The added `CloseCounter` fixes a real WrongMode contradiction. The parenthetical "판매대 보기에서 보내면 WrongMode가 먼저" is correct.
- **F-005 header start state** ("`NewRun`, `Sit` 직후", "새 종이" = Discard → TakeSheet). Each AC follows from it:
  - AC-03: the drag of 0.02 is < MIN_DRAG 0.03. The bisector of (−1,1)–(−3,3) is y = x + 4, which misses the paper. layers −1 → InvalidFold.
  - AC-05: plane §2 steps 1..4 are 1 crease + 3 folds, consistent with F-007 AC-02 (state before step 4 = 2 folds, 1 crease).
  - AC-06: the mountain-fold layer is 0 and the valley-fold layer is 1. The outline is y ∈ [−1,0].
  - AC-07: the second fold (−1,0)→(1,0) has bisector x = 0, so the fold count is 2.
  - AC-08: seated with no sheet → NoSheet (WrongMode passes).
  - AC-09: the second sheet is not the tutorial sheet.
  - AC-11: the two crease segments in original-paper coordinates are correct.
  - AC-12..15: `Undo` back to the diamond base is valid.
  - AC-16: the first case is on the tutorial sheet. The guide target (0,0) is 0.202 from d (0.03,0.2), which is more than 0.08, so the guide snap does not pre-empt M.
- **F-006 header.** The first sheet is the tutorial sheet. AC-03 gives "다음 TakeSheet 18" and AC-04 gives "돈 20". OK.
- **F-007 AC-03.** The F-011 AC-01 end state is day 2, money 42, walking. `Shelf`, `OpenBook(B2)`, `BuyBook(B2)` → 12, then `TurnPage(2)` → 2. OK.
- **F-007 AC-04.** P_B1 = 27 (CONTENT §3.1), so 99 → 26.
  - `TurnPage(16)`, `OpenBook(B2)` → 0 (unowned), `OpenBook(B1)` → 16.
  - `CloseBook` → walking, then `Shelf` → B1 16.
  - `NewRun`, `Shelf` → 0.
  - OK.
- **F-007 AC-05.** Folding with the book open is allowed. `OpenBook(B3)` keeps the book open. `CloseBook` while seated → seated with the book closed. `TurnPage(2)` → WrongMode (R-003). OK.
- **F-007 AC-06.** Walking → WrongMode. Reading: "B7" and "" → UnknownBook, BOSS → NotAvailable (R-010). OK.
- **F-008 AC-04.** "돈 6" after `Ref(cup)` is 8 − 2. 3 sheets are used, so 3 are left. OK.
- **F-010.**
  - AC-02: after AC-01, `TakeSheet` → 18. After the rejected Finish the sheet stays, so `Fold`/`Undo`/`Flip` all apply.
  - AC-03: the tutorial sheet still gets normal judging, and T-01 house is 0.728.
  - AC-04: `Waste` uses the free first sheet, so money stays 20.
  - AC-05: 6 Refs cost 10 (the first is free), leaving money 10 and 0 sheets.
- **F-011.**
  - AC-03: from a new run, 18 + floor(12×0.6) = 7, + 2 = 27, so money 16 + 27 = 43.
  - AC-06: new run, `Night` → money 20, day 2.
- **F-016 AC-09.** `Eve(150)` walking: table and bed → WrongMode. After `StartBoss` in AC-01 (boss mode): `StandUp`, `Interact`, `BuyBook` → WrongMode (R-003/R-014). `StartBoss` again → WrongMode (already started, R-025). OK.

## Full [Core] replay F-001..F-016 (independent)
I replayed every [Core] script again against R-003/006/007/009/010/014/016/017/019/022/023/025/026, the 공통 표기 defaults and the new section start states. No contradictions. Values I recomputed:
- **F-001**
  - AC-05: NoSheetsLeft at 0 sheets / money 10. NotEnoughMoney with 1 sheet left / money 0. Bankrupt on day 3, 11 failures.
  - AC-06: day 3 with money 2 is not bankrupt, then QuotaFailed.
  - AC-07: `TakeSheet` at money 2 → 0. House day 2 = 12.
  - AC-08: 42 → 12, day 4, [S3].
  - AC-09: 18 + 12 = 30 → 0 → Bankrupt on day 4, the last snapshot is chapter 1.
  - AC-10: 28 < 30.
  - AC-11: 610 → 0, day 13, no bankruptcy check.
  - AC-12: 5 / Bankrupt day 6.
- **F-004 AC-07:** boss sheets 8.
- **F-010 AC-06:** [12, 10, 2].
- **F-011:** AC-02 56/66, AC-04 21/59.
- **F-012:** AC-04 (6th-night QuotaFailed, restore to day 4 with money 12), AC-06 (WrongMode, NoRetry and WrongMode per R-023).
- **F-013 AC-02:** all three HUD tuples.
- **F-015 AC-03:** S6, 300 → 40, 260 → 0 → Bankrupt day 10 with S7 recorded.
- **F-016**
  - AC-02: HP 12 → 9 → 6 → 3 → 0, 5 sheets used, GOOD, money 150.
  - AC-04: lamps 3 → 2 → 1 → 0, HP 12 → 9 → 7.
  - AC-06: ×9 / ×8.
  - AC-07: S10, then BossLost.
  - AC-10: 11 sheets, restored to money 150 with no oil.

## Notes (not blocking)
- N1: F-007 AC-03 and F-008 AC-02/03 reach the same state (day-2 morning, money 42) through different references (F-011 AC-01 / F-008 AC-02). The command sequence is identical, so this is consistent. A shared test fixture is the architect's choice.

## Checklist
1. Spec / AC: task AC-1..3 are met. The crosscheck items, gates and tables are unchanged since pass 2, and no [Core] AC contradicts the rules.
2. Conventions: docs only, inside `Docs/design/`.
3. Boundaries: scope OK.
4. Invalid states: the rejection-order expectations now match GAME_RULES throughout.
5. Performance: n/a.
6. Duplication: none.
7. Regressions: verify_core 735/735. CONTENT_SPECS and balance_check are untouched by f9214d5.
8. Tests: n/a (design docs). The [Core] ACs are now exact enough to be written as tests directly.

## Recommendation
Move to QA. This commit also carries ORIGAMI-039's re-review, so the fix applies to 039 as well.
