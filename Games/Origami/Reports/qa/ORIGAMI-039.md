# QA re-check — ORIGAMI-039 (after ORIGAMI-041 fixes d319483 + f9214d5)

- QA: qa-engineer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo · Judged at HEAD 8dae402 (review re-check APPROVED)
- **Result: PASS → COMPLETED.** BUG-039-1..4 are fixed. Task AC 1-4 still hold. Story text is within budget. verify_core passes.

## Regression commands (re-run)
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS: 735/735 (`== Origami: PASS ==`) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| Story text count (python over the R-024 table quotes) | S1 80 + S3 20 + S4 45 + S5 26 + S7 21 + S8 42 + S9 72 + S10 23 + S11 10 = **339** (= F-015 AC-01). Endings/epilogue 42+32+44+48+22 = 188. Title 「마지막 쪽 — 용」 = 9 (the first QA pass counted 8). Total **536 ≤ 600** |

## Bug re-check
| Bug | Status | Evidence |
|---|---|---|
| BUG-039-1 F-008 AC-05 | **Fixed** | FEATURE_SPECS line 230: `CloseBook` → 걷기 is now before `StartBoss`, so `BuyBook(B2)` → WrongMode (boss mode, checked before AlreadyOwned in R-014). The bookshelf-mode case is spelled out as AlreadyOwned. Matches R-025/R-014 |
| BUG-039-2 F-016 AC-10 | **Fixed** | Line 403: explicit `Interact(counter)`, `BuyLampOil`, `CloseCounter`, `StartBoss` (11 sheets), `Waste`×11 → BossLost, `Waste`×10 → not ended (1 left). Restore → day 13, money 150, no oil (snapshot taken before the oil purchase) |
| BUG-039-3 F-015 AC-04 | **Fixed** | Line 373 now gives an exact daily script. Recomputed by hand: on days 4/5/6 the popular books are B3/B2/B4, so B1 is at 100%. plane ★3 floor(6×150×100/10000) = 9, second 5. house ★3 12, second 7. envelope/hat ★3 floor(5×1.5) = 7. Sales 47/day, paper 6×2 = 12. 12→0→47, 47→35→82, 82→70→117. The day-6 quota of 100 is paid, so day 7 starts with money 17. Quotas paid 2 for a total of 130, and S5 fires. Every value matches the AC |
| BUG-039-4 R-009 wording | **Fixed** | GAME_RULES line 169: "WrongMode(앉음도 보스도 아님)". Line 167 points boss Finish/Discard to R-025 |

## Acceptance criteria (re-check at HEAD)
| # | Result | Note |
|---|---|---|
| 1 D1-D18 | PASS | Unchanged from the first pass. Deviations #9/#10/#11 are still recorded in the GAME_RULES deviation table |
| 2 R-022..R-026, F-015, F-016, replacements | PASS | Present, and the rejection orders are unchanged. The fixed ACs now agree with them |
| 3 Story text ≤ ~600 | PASS | 536 chars (above) |
| 4 v2 mapping | PASS | The v2 → v3 mapping table is still present (R-009 row line 391 etc.) |
| QA check: exact [Core] ACs | PASS (spot) | The three ACs that were wrong or inexact are now exact. The ORIGAMI-041 review replayed all of F-001..F-016 [Core] with no contradictions. QA repeated only the fixed items |

## Untested
- [Unity] ACs are design text only, and no CI applies to this task (verification: review).
- QA did not replay every [Core] AC itself. That relies on the ORIGAMI-041 review replay and the ORIGAMI-041 QA spot checks.

---

# First QA pass (superseded)

## QA — ORIGAMI-039 (v3 기획: GAME_DESIGN / GAME_RULES / FEATURE_SPECS)

- QA: qa-engineer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo · Judged at HEAD 20248c8 (after the ORIGAMI-041 reconciliation)
- Inputs: task file, `Reports/review/ORIGAMI-039.md` (APPROVED_WITH_WARNINGS, W-1..W-5), brief `Docs/research/2026-11-30-v3-brief.md`, DECISIONS 2026-11-30 rows (v3 adoption + rulings 1/2/3), crosscheck, ORIGAMI-041 review.
- **Result: FAIL → FIX_REQUIRED.** All four task acceptance criteria are met. The extra check this QA was told to run is "every [Core] AC is testable with exact expected values", and it fails. One [Core] AC states an expected result that contradicts the rules (BUG-1). Two more are not exact command scripts (BUG-2, BUG-3). The review raised all three as W-1..W-3. Neither ORIGAMI-039 nor ORIGAMI-041 fixed them, and they are still at HEAD.

## Regression commands
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS: 735/735 (doc-only task, no code touched) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| Story text count (python over 「」 quotes in R-024 / R-018) | S1–S11 = 339, endings + epilogue = 42+32+44+48+22 = 188, 「마지막 쪽 — 용」 = 8 → **535 ≤ 600** |
| Brief beat/ending quotes vs GAME_RULES (python substring check) | all 10 beat texts + 5 ending/epilogue texts present verbatim in GAME_RULES. CONTENT §3.4 / §8 carry S4, S10 and the endings verbatim |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | D1–D18 appear as rules/constants with the brief's values (or a recorded deviation) | **PASS** | D1 WORK_DAYS 12 / BOSS_DAY 13. D2 DAILY_SHEETS 6. D3 QUOTA 30/100/260/610, DEBT_TOTAL 1000. D4 R-022 QuotaFailed → BAD-1. D5 R-023. D6 R-013/R-014, ID list. D7 BOOK_PRICE with B5 150 → 200, recorded as deviation #9 + DECISIONS ruling 1. D8 POPULAR 150 / SAT 100/60/30 and the popular-book table, identical in R-015 and CONTENT §5 (line 594). D9 F-010 price tag + F-013 calendar. D10/D11 R-024/R-025. D12 HP 12 / lamps 3 / sheets 8 → 9 (deviation #10 + ruling 1), oil 100 / max 1 / +2. D13 R-018. D14 R-007 note. D15 constants block. D16 GAME_DESIGN §구조 + deviation #11 (fish), ruling 3. D17 kept constants. D18 R-023 "디스크 저장 없음" |
| 2 | R-022..R-026, F-015, F-016 exist with behaviour, edge cases and rejection order; R-014/R-018/F-008/F-012 replaced | **PASS** | All present, each with 설명/기대 동작/예외 상황. Rejection orders: BuyBook RunEnded → WrongMode → UnknownBook → AlreadyOwned → NotEnoughMoney (= brief §9). BuyLampOil … → AlreadyOwned → NotEnoughMoney. StartBoss RunEnded → WrongMode. RestoreChapter WrongMode → NoRetry. OpenBook … → UnknownBook → NotAvailable. AC tagged [Core]/[Unity] |
| 3 | Story S1–S11 and ending texts in Korean, within ~600 chars | **PASS** | 535 chars (counted above). Texts match the brief verbatim |
| 4 | v2 mapping table; nothing removed without mapping | **PASS** | GAME_RULES "v2 → v3 규칙 매핑" maps R-001..R-021, BuyPage, OpenBook and the "완주" end reason. Removed constants TOTAL_DAYS / TYCOON_MONEY / TULIP_GARDEN and UnknownModel are listed with their replacements. GAME_DESIGN "v2에서 바뀐 것" also covers them |
| QA check | Every [Core] AC testable with exact expected values | **FAIL** | BUG-1 (wrong expected value), BUG-2, BUG-3 (not exact). See below |

## Spot-verified values (computed by hand from the rule formulas; all consistent unless noted)
1. R-015 price formula on CONTENT §5 rows: plane★3 popular 13/7/3, house★3 popular 18/10/5, house★2 popular 12, house★1 popular 7, house★3 normal 12, plane★3 normal 9. All equal to the CONTENT §5 table cells.
2. F-001 AC-05: 5 paid sheets → 10; day 2 ×5 → 0; NotEnoughMoney with 1 sheet left; Bankrupt on day 3; failures 11; paper cost 20 (= F-012 AC-08).
3. F-001 AC-08: 10 + 32 = 42 → day 3 quota → 12 on day 4. F-001 AC-09: 12 + 18 = 30 → 0 → Bankrupt on day 4. AC-10: 10 + 18 = 28 < 30, QuotaFailed, money stays 28.
4. F-011 AC-02: 13+18+7+10+5+3 = 56 → 66. AC-03: 12+10+2 = 24 → 40 and 18+7+2 = 27 → 43. AC-04: 12+9 = 21 → 59.
5. F-013 AC-02 HUD tuples (2,42,6,B2,(3,30)), (4,12,6,B3,(6,100)), (13,0,0,–,–) agree with the popular table and NextQuota.
6. F-015 AC-03: 300 − 260 = 40. 260 → 0 → Bankrupt on day 10, S7 kept.
7. F-016 AC-01 demand lists: {house3, plane3, cat5, dog5, tulip1} → [cat, dog, plane, house] (catalogue order cat < dog, plane < house). {tulip2} → [tulip, plane, house, envelope].
8. F-016 AC-02/04/06/07 with BOSS_SHEETS 9: 5 sheets used, 4 left. Waste×9 loses, ×8 does not. 5 + 4 = 9 makes HP 0 on the last sheet → BossLost. AC-08: 150 − 100 = 50, sheets 11.
9. F-007 AC-01 page layout vs CONTENT §1/§3.1: B1 plane 6 actions → 2..9, house 5 → 10..16, envelope 3 → 17, hat 3 → 22, P = 27. B4 sailboat 3 → 2, fish 4 (with D16 crease) → 7, whale 4 → 13, boat 5 → 19, P = 26. All match.
10. Book price total 0+30+60+100+200+200 = 590 (GAME_RULES, GAME_DESIGN, CONTENT §3.1 agree). Quotas sum to 1000.
11. F-012 AC-01/02 ending function incl. epilogue threshold 300 inclusive, consistent with R-018 and CONTENT §8.
12. F-010 AC-03 / F-016 AC-05 references resolve to CONTENT §4.3 T-01 (house 0.728) / T-02 (dragon 0.888 ★1).

## Bugs

### BUG-ORIGAMI-039-1: F-008 AC-05 expects a rejection reason the rules cannot produce
- Feature: F-008 책 구입 (FEATURE_SPECS.md line 230). Severity: **Medium**. A test written literally from this AC fails. Workaround: F-016 AC-09 already tests `BuyBook(B2)` in boss mode → WrongMode.
- Preconditions: `Eve(250, {B1..B5}, 없음)`.
- Steps: `Shelf`, `BuyBook(B6)`, `StartBoss`, `OpenBook(null)`, `BuyBook(B2)`.
- Expected (per AC): `BuyBook(B2)` → rejected (WrongMode), because the player is in boss mode.
- Actual (per GAME_RULES): after `Shelf` the mode is 책장 읽기. R-025 rejects `StartBoss` with WrongMode ("걷기가 아님"), so the mode stays 책장 읽기. `OpenBook(null)` is accepted there (R-003). `BuyBook(B2)` then passes the WrongMode check, because a book is visible, and is rejected **AlreadyOwned** (R-014).
- Fix: insert `CloseBook` before `StartBoss`.
- Reproducibility: always (deterministic rules). First raised as review W-1. Still unfixed at HEAD 20248c8.

### BUG-ORIGAMI-039-2: F-016 AC-10 "AC-06처럼 패배" is not exact when lamp oil is bought
- Feature: F-016 보스 밤 (FEATURE_SPECS.md line 403). Severity: **Low**.
- With oil the boss has 11 sheets. AC-06's literal script is `Waste`×9, and that leaves 2 sheets, so there is no loss and the following `RestoreChapter` is rejected (WrongMode).
- Expected fix: state `Waste`×11 explicitly. First raised as review W-2; the AC still says "AC-06처럼".

### BUG-ORIGAMI-039-3: F-015 AC-04 second half has no exact command list
- Feature: F-015 (FEATURE_SPECS.md line 373). Severity: **Low**.
- "`Night`×3으로 6일 할당량을 내면(돈이 되도록 판매한 경우) 발동 [S5]". From the restored day 4 with money 12, a plain `Night`×3 fails Q2 (F-012 AC-04), and the sales commands are not given. No exact expected state can be checked.
- Expected fix: give a concrete script, e.g. `Day(6, 100, {B1})` → `Night` → [S5], or the exact sales. First raised as review W-3.

### BUG-ORIGAMI-039-4: R-009 boss-mode WrongMode wording is implicit
- GAME_RULES.md line 169: "WrongMode" with no mode named, while line 167 and R-007's v3 note say boss mode also accepts Finish/Discard. Severity: **Low** (clarity only, no wrong value). First raised as review W-4. Suggest "WrongMode(앉음·보스가 아님)".

## Untested / out of QA reach
- [Unity] ACs (F-007 AC-08..10, F-010 AC-07, F-011 AC-08/09, F-013 AC-03..05, F-014, F-015 AC-06..08, F-016 AC-11/12) are design text only. No CI applies to this doc task.
- Content-gate numbers (IoU, confusion, econ/boss MC) are owned by ORIGAMI-040/041 and `balance_check.py`. They were not re-run here, apart from the cross-doc constants listed above.
- Not every [Core] AC was hand-checked. The spot set above covers F-001, F-007, F-008, F-010..F-013, F-015 and F-016.

## Recommendation
Return to game-designer for a small doc fix: BUG-1 (required), BUG-2 and BUG-3 (exact scripts), BUG-4 (wording). All four are in FEATURE_SPECS.md / GAME_RULES.md. ORIGAMI-041 (scope `Docs/design/`) is also open in QA, so the Orchestrator should pick the task that carries the fix so the two scopes do not edit at the same time.
