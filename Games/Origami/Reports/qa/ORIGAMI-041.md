# QA — ORIGAMI-041 (v3 design-doc crosscheck cleanup, 039 ↔ 040)

- QA: qa-engineer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo · Judged at HEAD 08bebfa (current merged docs, after ORIGAMI-039/040 QA)
- Inputs: AGENTS.md, Tasks/ORIGAMI-041.json, Reports/review/ORIGAMI-041.md (APPROVED_WITH_WARNINGS), Docs/research/2026-11-30-v3-brief.md, Docs/research/2026-11-30-v3-crosscheck.md, DECISIONS 2026-11-30 rows (v3 adoption, rulings 1/2/3), Reports/qa/ORIGAMI-039.md, Reports/qa/ORIGAMI-040.md
- **Result: FAIL → FIX_REQUIRED.**
  - AC-1 (crosscheck items) passes.
  - AC-2 (balance gates and tables) passes.
  - AC-3 fails. GAME_RULES and FEATURE_SPECS still conflict on one rule: F-008 AC-05 expects a rejection reason that R-025/R-014 cannot produce (BUG-1).
  - The extra check "every [Core] AC is testable with exact expected values" also fails: BUG-1, BUG-2 and BUG-3.
  - ORIGAMI-039 QA found the same defects at 20248c8. They are still present at HEAD, and they sit inside this task's scope (`Docs/design/`).

## Commands run by QA (TMPDIR = scratch, empty cache)
| Command | Result |
|---|---|
| `balance_check.py recog` | exit 0. PASS recog-topn-needed / recog-invariance / recog-snap / recog-test-states / recog-pairs (max 0.772 < 0.80). ALL PASS |
| `balance_check.py shortcut` | exit 0. PASS shortcut (paid + dragon < 0.91) |
| `balance_check.py errors --fresh` | exit 0. PASS errors-star3-sigma1 / errors-recognised-sigma2 |
| `balance_check.py confusion` | exit 0. PASS confusion-sigma3 (< 1%) |
| `balance_check.py econ` | exit 0. PASS econ-median-margin / econ-weak-fails / econ-careful-left |
| `balance_check.py boss` | exit 0. PASS boss-median-win (86.8% in 80–92%) |
| `balance_check.py steps`, `books` | exit 0. ALL PASS |
| `balance_check.py all` | exit 0. All 13 gates PASS, ALL PASS |
| `balance_check.py v2-econ`, `v2-recog`, `v2-steps` | exit 0 ("경제 검증 OK", "판정 검증 OK") |
| QA's own table diff: every `|` block from the 8 fresh v3 mode outputs is searched for verbatim in CONTENT_SPECS.md | 41 tables, 0 missing |
| `tools/check_content_tables.py --fresh` | "표 41개 중 문서에 있음 41개 / OK", exit 0 |
| QA script: every `CONTENT_SPECS[.md] §x[.y]` reference in the 4 docs is checked against the CONTENT headings | 0 unresolved |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Every crosscheck mismatch resolved per the rulings | **PASS** | Ruling 1 is applied: B5 200 / total 590 (GR l.21, GD l.70, CONTENT §3.1/§9.1), and BOSS_SHEETS 9 / 11 with oil (GR l.29, R-025 l.332, F-016 AC-01/06/07, F-006 AC-07). Ruling 2 is applied: window not an E target, door "E: 편지 보기", S6 from day 8 to run end at (2.5, 1.005, −2.5), the name 등불 기름, and 13일 "E: 마지막 밤". Ruling 3 is applied: fish has 4 actions, B4 is 2/7/13/19 with 26 pages, and GAME_DESIGN quotes §9 values. These match the review's itemized table, and QA re-checked them in the docs |
| 2 | All balance_check v3 modes exit 0 with PASS; CONTENT tables equal fresh output | **PASS** | See the commands table above |
| 3 | No remaining value conflict between GAME_DESIGN / GAME_RULES / FEATURE_SPECS / CONTENT_SPECS | **FAIL** | Constants, IDs and § references all agree (spot checks below). But F-008 AC-05 contradicts GAME_RULES R-025 and R-014 (BUG-1) |
| QA check | Every [Core] AC is testable with exact expected values | **FAIL** | BUG-1 states a wrong expected value. BUG-2 and BUG-3 are not exact scripts |

## Spot-verified values (12)
1. GAME_DESIGN §9 quotes match fresh `econ` output. Quota margins are ×3.52 / ×3.85 / ×1.92 / ×1.88, with 535 left, and careful play leaves 1377 (econ output l.49–50 = CONTENT l.835–843 = GD l.42–43/101).
2. Boss win rate is 86.8% and 97.3% with oil (fresh `boss`), matching GD l.44 and CONTENT l.856/862.
3. Playtime is 124 / 83 / 175 min at 5.6 actions per sheet with 72 sheets (fresh `econ`), matching GD l.18/40 and CONTENT §9.5.
4. BOOK_PRICE 0/30/60/100/200/200 sums to 590, and the quotas 30/100/260/610 sum to 1000. GR l.20–21, GD and CONTENT §9.1 agree.
5. GD l.64–65 lists the popular books for chapters 3–4 as B3·B5·B4 and B6·B5·B6. This matches the R-015 schedule B1 B2 B1 B3 B2 B4 B3 B5 B4 B6 B5 B6 for days 7–12. Purchases are B5 at night 7 and B6 at night 8, matching the econ median row "233 +B5", "267 +B6".
6. Fish (D16 crease) has 4 actions (3 + 1) and base price 22 in the books output, CONTENT §1/§2 and GR deviation #11. B4 covers are 2/7/13/19 with 26 pages, which equals 2 + (3+2)+(4+2)+(4+2)+(5+2). F-007 AC-01 cites the same numbers.
7. F-016 AC-02: 4 hits at ★3 against HP 12 give 12→9→6→3→0, using 5 boss sheets with 9 − 5 = 4 left (AC-02 states "보스 종이 8" after the first Ref). AC-04: house at ★2 does 2 damage, 9→7.
8. F-016 AC-06/07 with 9 sheets: Waste×9 → 0 sheets → BossLost, and Waste×8 → 1 left. Waste×5 plus 4 Refs uses 9 sheets, and HP reaches 0 on the last sheet. F-006 AC-07: 9 − 1 = 8.
9. Story text: QA's own count over the R-024 문구 column gives S1 80 + S3 20 + S4 45 + S5 26 + S7 21 + S8 42 + S9 72 + S10 23 + S11 10 = 339. That matches F-015 AC-01 and GR l.327.
10. S6 prop at (2.5, 1.005, −2.5) is the same in CONTENT §6.10 l.766 and GR S6 l.317 ("진열 칸 줄 뒤, 8일 아침부터 런 끝까지").
11. Window: GR R-004 and deviation #1 say it is not an E target. F-004 l.107/119 (door "E: 편지 보기", 13일 table "E: 마지막 밤", no prompt on the 13일 bed) matches CONTENT §6.1.
12. § references: every `CONTENT_SPECS.md §x[.y]` in the 4 docs resolves to one of the 38 CONTENT headings (0 unresolved). F-010 AC-03 → §4.3 T-01 (house 0.728) and F-016 AC-05 → T-02 (dragon 0.888 ★1). Both exist and pass as gate `recog-test-states`.

## Bugs

### BUG-ORIGAMI-041-1: F-008 AC-05 expects WrongMode where the rules give AlreadyOwned (rule conflict FEATURE ↔ GAME_RULES)
- Feature: F-008 책 구입, FEATURE_SPECS.md l.230. Severity: **Medium**. A Core test written from this AC fails or encodes wrong behaviour. Workaround: F-016 AC-09 already covers boss-mode BuyBook → WrongMode.
- Preconditions: `Eve(250, {B1..B5}, 없음)`.
- Steps:
  1. `Shelf`, `BuyBook(B6)`. The player is now in 책장 읽기 (GR l.89).
  2. `StartBoss`. R-025 l.348 rejects it with WrongMode ("걷기가 아님"), so the mode stays 책장 읽기.
  3. `OpenBook(null)`. Accepted in 책장 읽기 (GR l.95/173).
  4. `BuyBook(B2)`.
- Expected (per AC): `BuyBook(B2)` → WrongMode.
- Actual (per R-014 l.212, check order RunEnded → WrongMode → UnknownBook → AlreadyOwned): a book is visible and the mode is not boss, so the WrongMode check passes. B2 is owned, so the result is **AlreadyOwned**.
- Fix: insert `CloseBook` before `StartBoss`, or change the expected value to AlreadyOwned.
- Reproducibility: always (deterministic rules). Also reported as BUG-ORIGAMI-039-1 and ORIGAMI-039 review W-1.

### BUG-ORIGAMI-041-2: F-016 AC-10 "AC-06처럼 패배" is not exact once oil is bought
- FEATURE_SPECS.md l.403. Severity: **Low**.
- With oil the boss has 11 sheets (R-026). AC-06's script is `Waste`×9, which leaves 2 sheets and does not lose, so the following `RestoreChapter` would be rejected.
- Fix: write `Waste`×11 explicitly. Same as BUG-ORIGAMI-039-2.

### BUG-ORIGAMI-041-3: F-015 AC-04 second half has no exact command list
- FEATURE_SPECS.md l.373. Severity: **Low**.
- The AC says "`Night`×3으로 6일 할당량을 내면(돈이 되도록 판매한 경우) 발동 [S5]". It starts from the restored day 4 with money 12. A plain `Night`×3 fails Q2 (F-012 AC-04 l.303 says so). The sales are not specified, so there is no exact expected state.
- Fix: give a concrete script, e.g. `Day(6, 100, {B1})` → `Night` → [S5]. Same as BUG-ORIGAMI-039-3.

### BUG-ORIGAMI-041-4: GAME_DESIGN cut list model count "B5를 3작품으로(22종)"
- GAME_DESIGN.md l.129. Severity: **Low** (wrong arithmetic in a contingency note).
- There are 24 sellable models now. Cutting B5 to 3 leaves 23 (24 with the dragon), not 22. This is review I1.

### Carried-over notes (not blocking)
- Review W1: the CONTENT §4.3 heading still says "(정보 — 테스트 이전용)", but T-01/T-02 there are test expectations.
- Review W2: the fish comment in balance_check.py.
- BUG-ORIGAMI-039-4: R-009 WrongMode wording.
- BUG-ORIGAMI-040-1/2: balance_check docstring §9.4 → §9.7, and the §9.3 "9일에 책 6권" wording.

## Untested / out of reach
- [Unity] ACs are design text only. This task has no CI items.
- Not every [Core] AC was hand-recomputed. The spot set covers F-001, F-006, F-007, F-008, F-010, F-015 and F-016. The ORIGAMI-039/040 QA reports cover F-011, F-012 and F-013.

## Recommendation
Return the task to game-designer for a small FEATURE_SPECS/GAME_DESIGN edit: BUG-1 is required, BUG-2..4 are cheap. ORIGAMI-039 is FIX_REQUIRED for the same items, so one fix commit in `Docs/design/` can settle both tasks. The Orchestrator should pick a single carrier task so the two do not edit concurrently.
