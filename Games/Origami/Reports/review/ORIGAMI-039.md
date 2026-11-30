# Review — ORIGAMI-039 (v3 기획: GAME_DESIGN / GAME_RULES / FEATURE_SPECS)

- Reviewer: code-reviewer · Date: 2026-11-30 · Base: 654a469 · Head: 49613fc
- **Verdict: APPROVED_WITH_WARNINGS**

## Verification
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-039` | OK (3 design docs + task file only) |
| `verify_core.sh Origami` | PASS (735/735; doc-only change, no code touched) |
| `check_meta.py Games/Origami/Unity` | OK |
| Story-text count (script over R-024 / R-018 「」 quotes) | S1–S11 = 339, endings + epilogue = 188, 「마지막 쪽 — 용」 = 8 → 535 ≤ 600 (matches doc claim) |

## Acceptance criteria
1. **D1–D18 as rules/constants** — met. WORK_DAYS 12 / BOSS_DAY 13, DAILY_SHEETS 6, QUOTA 30/100/260/610, BOOK_PRICE 0/30/60/100/150/200, POPULAR 150 per book + SAT 100/60/30, price tag (F-010) + calendar ring (F-013), story S1–S11, boss HP 12 / lamps 3 / sheets 8 / oil 100 → +2, 4 endings, no new ops, D15 gates, D16 landmark crease, D17 kept values, D18 no disk save. All 8 deviations are in the GAME_RULES "브리프와 다른 점" table with reasons (window not an E target, beats = trigger log only, S4 without owning B3, no retry after BossWon, boss outcomes not in records, BuyBook on day 13, locked book = spread 0 only, HP clamps at 0).
2. **R-022..R-026, F-015, F-016; R-014/R-018/F-008/F-012 replaced** — met. Every new rule has expected behaviour, edge cases and an explicit rejection order (BuyBook: RunEnded → WrongMode → UnknownBook → AlreadyOwned → NotEnoughMoney, as in the brief; BuyLampOil; StartBoss; RestoreChapter WrongMode → NoRetry; OpenBook … → NotAvailable). AC are tagged [Core]/[Unity].
3. **Story text in Korean within budget** — met. S1–S11 and ending lines match the brief verbatim; 535 chars (counted independently). Korean is natural and consistent in tone.
4. **v2 mapping, nothing removed without mapping** — met. Tables in GAME_RULES (R-001..R-021 + commands + end reasons) and GAME_DESIGN "v2에서 바뀐 것"; removed constants TOTAL_DAYS / TYCOON_MONEY / TULIP_GARDEN and UnknownModel are mapped to their replacements.

## Numeric spot checks (all correct)
Prices (R-015): plane★3 d1 13→7→3, house★3 18→10→5, order examples 24 / 27. F-001 AC-05..AC-12 (money, day, end reason), F-008 AC-02/04, F-011 AC-01..04 (32, 56, 24/27, 21), F-013 AC-02 HUD tuples, F-015 AC-03 (Day 9 300→40; 260→0→Bankrupt), F-016 AC-01 demand list incl. tie case [cat, dog, plane, house], AC-02 HP 12→9→6→3→0 / 5 sheets, AC-04 lamps 3 lost, AC-06/07 sheet-out losses, F-012 AC-03..07 retries. Chapter popular-book columns in GAME_DESIGN match the R-015 table; median purchase days match the brief §5 curve.

## Findings (warnings — none blocks QA)

**W-1 — FEATURE_SPECS.md F-008 AC-05: scenario cannot produce the stated result.**
`Eve(250,…)`, `Shelf`, `BuyBook(B6)`, `StartBoss` … — after `Shelf` the mode is 책장 읽기, and R-025 accepts `StartBoss` only in 걷기, so `StartBoss` is rejected (WrongMode); then `OpenBook(null)` is accepted in bookshelf mode and `BuyBook(B2)` returns **AlreadyOwned** (B2 owned), not WrongMode.
Impact: a developer writing this test literally gets a failing/contradicting test.
Fix: insert `CloseBook` before `StartBoss` (→ boss mode, then `OpenBook(null)`, `BuyBook(B2)` → WrongMode).

**W-2 — FEATURE_SPECS.md F-016 AC-10: "AC-06처럼 패배" is ambiguous with oil.**
With lamp oil the boss has 10 sheets, so AC-06's `Waste`×8 does not lose.
Fix: write `Waste`×10 explicitly.

**W-3 — FEATURE_SPECS.md F-015 AC-04: second half not an exact scenario.**
"`Night`×3으로 6일 할당량을 내면(돈이 되도록 판매한 경우)" — from 4일 money 12 a plain `Night`×3 fails Q2 (F-012 AC-04). No exact command list.
Fix: give a concrete script (e.g. `Day(6, 100, {B1})` → `Night` → [S5]) or the exact sales commands.

**W-4 — GAME_RULES.md R-009: boss-mode rejection order for Finish/Discard is implicit.**
R-009's WrongMode reads "앉음 아님"; boss inclusion is stated only in R-007's v3 note ("아래 앉음은 보스 모드도 포함") and R-025's allowed-command list.
Impact: low; architect could mis-read Finish in boss as WrongMode.
Fix: in R-009 say "WrongMode(앉음·보스가 아님)" as R-006 already does.

**W-5 — Cross-task dependency on ORIGAMI-040 (CONTENT_SPECS).**
The docs reference CONTENT sections by v3 names (§5 "가격·인기 책·포화", §3 BOSS page layout, §4 dragon ★1 row and "반으로 접은 직사각형" row, §6 door point, §8 ending table identical to R-018, story texts identical to R-024). The CONTENT_SPECS in this worktree is still v2 (§5 "가격 · 인기 작품", §7 phase 2). F-007 AC-01 also fixes house pages 10–16 and F-001/F-011 rely on base prices plane 6 / house 8.
Impact: if ORIGAMI-040 renames sections or changes those values, references break silently.
Fix (Orchestrator, at merge): check section titles, plane/house base prices, ending/story texts and the dragon ★1 row against ORIGAMI-040's output.

## Checklist
- Spec/AC satisfied: yes · Conventions/ownership: yes (docs only, in scope) · Boundaries: Core/Unity split marked per AC · Invalid states: rejection orders given for every new command · Perf: n/a · Duplication: model data not duplicated (references by section only) · Regression risk: v2 kept rules unchanged in wording; mapping complete · Testability: exact values throughout except W-1..W-3.

---

# Re-review — ORIGAMI-039 after QA FIX_REQUIRED (fixes carried by ORIGAMI-041)

- Reviewer: code-reviewer · Date: 2026-11-30 · Branch: claude/serene-fermat-4bwjlo · Head: c1162ef
- Carrier: ORIGAMI-041 commits d319483 (QA/review items) and f9214d5 (fix 2). ORIGAMI-041 is COMPLETED (review pass, QA pass); its scope is `Docs/design/`, which covers 039's three files.
- **Verdict: APPROVED**

## Verification
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-039` | OK |
| `verify_core.sh Origami` | PASS: 735/735 |
| `check_meta.py Games/Origami/Unity` | OK |
| Quote count in GAME_RULES R-024 + R-018 (all 「」 strings, including labels) | 357 + 220 = 577 ≤ 600. Upper bound; the beat and ending texts alone stay at 535 |

## Status of each item at HEAD
| Item | Where | Status | Evidence |
|---|---|---|---|
| BUG-039-1 / W-1 | FEATURE_SPECS F-008 AC-05 (l.230) | **Resolved** | `CloseBook` now comes before `StartBoss`. Expected `BuyBook(B2)` → WrongMode (boss mode, checked before AlreadyOwned in R-014 l.212). The note about the no-CloseBook path (StartBoss WrongMode, then AlreadyOwned) agrees with R-025 l.348. Money 250 − 200 = 50 checks out. |
| BUG-039-2 / W-2 | FEATURE_SPECS F-016 AC-10 (l.403) | **Resolved** | `Waste`×11 is now explicit: 9 + 2 sheets with oil, BossLost. It also states that ×10 does not end the run. Restore gives 13일, 돈 150, no oil (snapshot taken before oil, R-026 l.357). |
| BUG-039-3 / W-3 | FEATURE_SPECS F-015 AC-04 (l.373) | **Resolved** | There is now an exact daily script. I recomputed it from R-015: on days 4/5/6 the popular books are B3/B2/B4, so B1 sells at the normal price. plane★3 9 → 2nd 5, house★3 12 → 2nd 7, envelope/hat★3 floor(5×150/100) = 7, for a total of 47 per night. Paper costs 12. Money runs 12 → 0 → 47 → 35 → 82 → 70 → 117, the quota takes 100, leaving 17. S5 fires. All values in the AC match. |
| BUG-039-4 / W-4 | GAME_RULES R-009 (l.169) | **Resolved** | The text now reads "WrongMode(앉음도 보스도 아님)". |
| W-5 | CONTENT_SPECS cross-refs | **Resolved** | The §5 heading is now "가격 · 인기 책 · 포화" and §8 is the v3 ending table. ORIGAMI-040 and 041 QA confirmed that the values and texts agree. |

## Task acceptance criteria at HEAD
1. D1–D18 rules and constants (or recorded deviations): still met. The 041 edits changed AC scripts and wording only. Constants are unchanged apart from the BOSS_SHEETS 9 and B5 price deviations already recorded (DECISIONS ruling 1).
2. R-022..R-026, F-015, F-016 with rejection orders; R-014/R-018/F-008/F-012 replaced: still met.
3. Korean story text within budget: still met (see the count above).
4. v2 mapping table: still present (GAME_RULES l.396 onward).

## Findings
None new. ORIGAMI-041 review and QA already replayed the [Core] ACs against the rejection orders, and those replays found no remaining contradictions.
