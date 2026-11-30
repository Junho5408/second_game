# QA ORIGAMI-045: v3 Core run calendar, quotas, saturation, night settle, endings, story table

**Result: PASS** (status → COMPLETED). One Low documentation/comment defect, which does not block.

Branch: worktree-wf_190a073a-fb6-3 · Base b4b3dc1 · Commits d3265d4, 20245c4, review 01bbf3e
Verification items: `core-tests`, `review`. There are no `unity-*` items, so no CI judgement is needed.

## Commands run
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS: 840/840 passed, 0 failed (Core.Tests net8.0; netstandard2.1/C# 9 Core build OK) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-045` | OK |
| Independent script (scratchpad `qa045.py`): parses GAME_RULES R-018/R-024, CONTENT §5/§8 and the Core sources | see below |

## Independent recomputation
- **CONTENT §5 price table**: I parsed all 24 rows and recomputed each of the 18 cells as `floor(floor(base × G × D / 10000) × SAT / 100)`, with G = 150/100/60, D = 100/150 and SAT = 100/60/30. All 432 cells match, so the doc is consistent with the formula. The reviewer confirmed the test literal table cell by cell, and `Pricing.SalePrice(int, Grade, bool, int)` passes it.
- **R-024 texts**: The 9 non-empty texts in `StoryCatalog` are identical to the R-024 table. My script flagged one false mismatch for S4 because its regex captured the `"B3"` argument. I checked S4 by eye and it is identical. The 9 texts sum to **339** characters (F-015 AC-01). Rereadable = S1·S3·S5·S7·S8, as in C-340.
- **Ending texts**: BAD-1, BAD-2, TRUE and GOOD in `EndingCatalog` are identical to both R-018 and CONTENT §8. The epilogue line is identical too. Endings plus epilogue come to 188 characters.
- `"마지막 쪽 — 용"` is **9** characters (see BUG-ORIGAMI-045-1).

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1a | C-330/C-331/C-335/C-340 surfaces | PASS | Surface tests (EconomySurfaceTests, RunSurfaceTests, EndingsSurfaceTests, StorySurfaceTests) pass. Review checklist item 1 agrees. |
| 1b | `RunCalendar`: chapter 1..12 → 1..4, 13 → 5; chapter start days; quota nights, amounts and numbers; `NextQuota` (F-013 AC-02: day 2 → (3,30), day 4 → (6,100), day 13 → null) | PASS | `RunCalendarTests` R005_ChapterOf, R023_ChapterStartDay, R022_Quotas_D315, R022_QuotaOn, R022_NextQuota, F013_AC02_NextQuotaValues. Code checked: ceil via `(d+2)/3`. |
| 1c | `Pricing` saturation overload + the full §5 table from base-price literals | PASS | `SaturationPricingTests` (24×18 table, R-015 examples 13/7/3, 18/10/5, 12, cicada 117/70). Recomputed independently as above. |
| 1d | `NightRules.Price`: F-010 AC-06 [12,10,2]; F-011 AC-02/AC-03 orders | PASS | F010_AC06_PriceTagValues, F010_AC06_TagValueNeverChangesWhenMoreIsDisplayed, F011_AC03_OrderChangesTheTotal (24 vs 27), F011_AC02_MixedModelsCountSeparately (56) |
| 1e | `NightRules.Settle`: R-016 steps 1-4; F-001 AC-03/08/09/10/11/12; money = Q pays; night 12 → 13 with no bankruptcy check | PASS | F001_AC03 (20<30, money kept, day 3), AC08 (42 → 12, day 4), AC09 (30 → 0 → Bankrupt day 4), AC10 (28, shortfall 2), AC11 (610 → 0, day 13, None; 609 → QuotaFailed day 12), AC12 (day 4 money 5 → day 5; day 5 money 1 → Bankrupt day 6). R016_Night12SalesCountBeforeQuota, R017_MoneyTwoIsNotBankrupt. The values match the FEATURE_SPECS text. |
| 1f | `EndingRules.Evaluate`: F-012 AC-01/AC-02; texts = CONTENT §8 | PASS | F012_AC01_Endings (6 cases), F012_AC02_Epilogue (300/299 boundary), F012_AC02_LampsLostDoNotChangeTheResult (lamps 0..3), EndingCatalogTests. Texts were compared by script. |
| 1g | `StoryCatalog`: 11 rows of R-024, sum 339, Fire (once only, table order) | PASS | StoryCatalogTests; the script compared the texts. Fire(DayMorning,1) = [S1,S2]; beats that already fired are skipped. |
| 1h | No change to existing v2 behaviour or tests | PASS | The diff b4b3dc1..HEAD only adds members to `Pricing`, `RuleConstants` and `RunEndReason`. The only existing test edited is `EconomySurfaceTests`, and only to add the new members to the surface pins. All 735 pre-existing tests still pass (840 total). No Runtime script references the new namespaces, and no type named `Run`, `Story` or `Endings` collides with them, so the new namespaces cause no ambiguity. |
| 2 | check_scope OK; verify_core PASS; new files have .meta | PASS | Commands above |

## Tests added
None. Every criterion is already covered by tests that use spec values, and I recomputed the documented values independently.

## Bugs
### BUG-ORIGAMI-045-1: LastPageTitle character count is wrong in a comment and the docs (Low, documentation)
- Feature: `StoryCatalog.LastPageTitle` (C-340, R-024 text budget)
- Severity: Low (the only effect is a wrong comment and wrong doc figures; behaviour is not affected)
- Preconditions: none
- Steps: count the characters of `"마지막 쪽 — 용"` with `python3 -c "print(len('마지막 쪽 — 용'))"`.
- Expected: the comment in `Core/Story/StoryCatalog.cs` and the figures in R-024/C-340 match the literal.
- Actual: the literal has 9 characters, but the comment and the docs say 8, with a 535-character total. The real total is 339 + 188 + 9 = 536, which is still within the 600 budget. The test pins length 9, which is correct.
- Reproducibility: always. This is the same issue as review W-1. Fix path: game-designer/architect update the docs; the comment is fixed in T5.

## Untested / out of scope
- Integration into `OrigamiGame` (Sleep/RestoreChapter, snapshots, story log, F-001 AC-01/13–15, F-012 AC-03..08, F-015 AC-02) belongs to T5. This task covers only the pure functions.
- Unity compile, EditMode and PlayMode are not verification items of this task. The Core is compiled for netstandard2.1/C# 9 by `verify_core.sh`, but the Unity editor did not compile it.
