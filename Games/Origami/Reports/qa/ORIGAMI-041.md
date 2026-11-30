# QA — ORIGAMI-041 (v3 design-doc crosscheck cleanup, 039 ↔ 040) — re-QA after fix 2

- QA: qa-engineer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo · Judged at HEAD a808a01 (fix commits d319483 + f9214d5, review APPROVED)
- Inputs: AGENTS.md, Tasks/ORIGAMI-041.json, previous QA report (FAIL at 08bebfa), Reports/review/ORIGAMI-041.md (pass 3 APPROVED), GAME_RULES / FEATURE_SPECS / CONTENT_SPECS / GAME_DESIGN
- **Result: PASS → COMPLETED.** All 4 previous bugs are fixed. All balance gates and table checks pass. The [Core] AC values I spot-checked match GAME_RULES.

## Commands run by QA (TMPDIR = scratch)
| Command | Result |
|---|---|
| `balance_check.py recog` / `shortcut` / `errors --fresh` / `confusion` / `econ` / `boss` / `steps` / `books` | exit 0 each, "ALL PASS". The word FAIL appears 0 times in any output |
| `balance_check.py all` | exit 0, ALL PASS |
| `balance_check.py v2-econ` / `v2-recog` / `v2-steps` | exit 0 ("경제 검증 OK", "판정 검증 OK", steps listing completes) |
| `tools/check_content_tables.py --fresh` | "표 41개 중 문서에 있음 41개 / OK", exit 0 |
| `bash studio/scripts/verify_core.sh Origami` | Passed 735/735, "== Origami: PASS ==" |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |

## Previous bugs
| Bug | Status | Evidence |
|---|---|---|
| BUG-ORIGAMI-041-1 (F-008 AC-05 WrongMode vs AlreadyOwned) | **Fixed** | FEATURE_SPECS l.230 now runs `CloseBook` → walking before `StartBoss`, so the player enters boss mode and `BuyBook(B2)` → WrongMode (R-014: WrongMode is checked before AlreadyOwned). The parenthetical also states the case without `CloseBook` → AlreadyOwned, which matches R-025 l.348 and R-014 l.212 |
| BUG-ORIGAMI-041-2 (F-016 AC-10 Waste×9 with oil) | **Fixed** | l.403 now reads `Waste`×11 → BossLost, with "×10 → not ended, 1 sheet" as the boundary. Matches R-026 (9 → 11). The restore goes to money 150 with no oil, because the boss-eve snapshot is taken before the oil is bought (R-026) |
| BUG-ORIGAMI-041-3 (F-015 AC-04 inexact script) | **Fixed** | l.373 now has an exact daily command list. QA recomputed it with R-015: plane ★3 floor(6×150/100)=9, then the 2nd sells at floor(9×0.6)=5. house 12, then 7. envelope and hat floor(5×1.5)=7. The sum is 47. Paper costs 6×2 = 12 a day (the first-free sheet was already used). Day 4: 12→0→47. Day 5: 35→82. Day 6: 70→117, then Q2 100 → 17. Quotas paid 2 / total 130 (30+100), with [S5] triggered. All match |
| BUG-ORIGAMI-041-4 (GD cut list 22종) | **Fixed** | GAME_DESIGN l.129 reads "판매 23종 + 용" |
| Carried notes (review W1/W2, BUG-039-4, BUG-040-1/2) | Fixed in d319483 per review pass 2; not blocking | — |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Every crosscheck mismatch resolved per the rulings | **PASS** | Unchanged since the previous QA, which passed this criterion. f9214d5 touches only FEATURE_SPECS AC scripts (review diff stat) |
| 2 | All balance_check v3 modes exit 0 with PASS; CONTENT tables equal fresh output | **PASS** | Commands table above (41/41 tables) |
| 3 | No remaining value conflict between GD / GR / FEATURE / CONTENT | **PASS** | BUG-1 (the only rule conflict) is fixed. Spot checks below found no new conflict |
| QA check | [Core] ACs testable with exact expected values | **PASS** | BUG-1..3 are fixed. The spot checks below were recomputed against the rules |

## [Core] AC spot checks against GAME_RULES (this pass)
1. **F-008 AC-05.** `Eve(250,{B1..B5})`, then `Shelf`, then `BuyBook(B6)` → 50 (B6 costs 200). `StartBoss` is allowed from walking on day 13 (R-025 l.348). Boss mode allows `OpenBook` (R-025 l.334). `BuyBook` → WrongMode.
2. **F-016 AC-08.** R-026 check order is RunEnded → WrongMode (not in counter view, or day ≠ 13) → AlreadyOwned → NotEnoughMoney (= 100 is allowed). The AC cases give 99 → NotEnoughMoney, 100 → allowed with 0 left, `Day(5)` counter → WrongMode, and walking → WrongMode. All consistent.
3. **F-016 AC-01 / AC-06.** Boss sheets 9 and HP 12 (GR constants l.27–29, R-025 l.332). `Waste`×9 → BossLost and ×8 → 1 sheet left.
4. **F-016 AC-10.** 11 sheets with oil, restored to 150 with no oil (see BUG-2).
5. **F-015 AC-04.** Recomputed in full (see BUG-3).
6. **R-006 / F-006 AC-05.** Only the run's first sheet is free (R-006 l.124), so the 12-per-day paper cost in F-015 AC-04 is correct.

## Bugs
None open.

## Untested / out of reach
- [Unity] ACs are design text only. This task has no CI items (verification: `review`).
- I did not hand-replay every [Core] AC. This pass covered F-006, F-008, F-015 and F-016. The full F-001..F-016 replay is the reviewer's (pass 3 report). The previous QA spot set and the 039/040 QA reports cover the rest.
