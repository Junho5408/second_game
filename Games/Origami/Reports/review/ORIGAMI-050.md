# Review ORIGAMI-050 — B6 「여름밤」 나머지 (blintz·star) + 전체 카탈로그 시험

- Round: 1
- Base commit: e8e3408b07612863259de75c845147ce2576085d
- Reviewed commits: 605db70, bcda24b
- Result: **APPROVED_WITH_WARNINGS**

## Verification run by reviewer
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-050` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1168/1168 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| Independent recompute: `balance_check._pair_table(grid(R_FINE))` vs the 96 B6 pair literals in `Book6CatalogTests.Pairs` | 96/96 equal at 3 decimals |
| Script comparison: `CatalogCompleteTests.PriceTable` vs CONTENT §5 table | 24 rows, 432 cells, 0 mismatches |

## Spec compliance (recomputed)
- blintz = `BookAuthoring.Blintz` = Python `_BLZ` (Cr C→TR, Cr B→A, F C/B/TR/A → O), matching CONTENT §2 steps 1–6. Name 방석, base price 30, ★2 (§4.4), cover rotation 0, overview text, and all 6 step texts are exactly as in CONTENT.
- star = `_BLZ` plus four `_flapout` steps. With k = 0.12 the fold line goes through (−0.88,0) and (0,0.88), so reflecting O across it gives exactly (−0.88, 0.88). The fold lines match the CONTENT §2 values (0.06,0.94)–(−0.94,−0.06) and so on. The layers are 1 and the magnets are −,−,−,L, which `B6Steps_LinesMagnetsAndTextsMatchContentSection2` asserts. Base price 44, ★3, 10 texts, all verbatim.
- B6 is 41 pages with covers at 2/10/17/29 (spreads 21). All 7 books match the §3.1 page table, and the shelf prices sum to 590.
- 25 models in CONTENT §1 order, made of 24 sellable plus dragon. Name, book, price, difficulty, action/fold/crease/위 N겹/mountain counts and outline area are checked for every row.
- F-009 AC-02: all 300 pairs score < 0.81 in both directions. Each model's nearest neighbour and the top-12 pairs match §4.1 within ±0.01, and the maximum is 0.772.
- F-009 AC-01: J-01/J-12/J-13 v3. The J-02..J-18 inputs are identical to `balance_check._v2_cases` (J-14/J-15/J-17 layer edits included). T-01 and T-02 are also covered.
- AC-03 (translate/rotate/mirror on the raw state = 1.0 ±0.01), AC-07 (dragon), F-016 AC-01 (C-355), F-011 AC-05 (every §5 cell) and §4.2 (the 4 위 N겹 models, with the full-layer replacement checked) are all present and pass.

## Findings

### W-1 (low) — tulip/cicada "snapped" check is looser than for blintz/star
- Location: `Book6CatalogTests.B6Models_ExactReferenceIsStar3Of100_AlsoAfterTheMagnets`
- Problem: for tulip and cicada, the version that applies the magnets only asserts the model, ★3 and score 1.0 ±0.01, not 100 %. The developer measured tulip at 99 % after the magnets, because the step-5/7 line magnet moves the v2 6-digit literal drop by < 1e-5.
- Impact: none for T9. The T9 criterion "T7 기준" (★3 100 %, also after the magnets) applies to blintz and star, which are asserted strictly. tulip and cicada are v2 literals that CONTENT C-1 and D-111 freeze. This is not a weakened existing test: the check is new, and the exact-input case still asserts 100 % for all four models.
- Recommendation: no code change. The Orchestrator or game-designer can note in DECISIONS that the v2-literal models show 99 % after the magnets, in case a player-facing "100 %" expectation exists elsewhere.

### W-2 (low) — dragon's best candidate among the 24 is asserted as {bird, fish}
- Location: `CatalogCompleteTests.F009_AC07_DragonIsOnlyRecognisedWhenItIsACandidate`
- Problem: CONTENT §4.1 lists bird 0.632 as dragon's nearest, but the exact engine picks fish. The two are within 0.002 of each other on the grid.
- Impact: AC-07 only requires the result to be 구겨진 종이 (no piece), which is asserted. `F009_AC02` still asserts dragon–bird = 0.632 ±0.01 and the row maximum = 0.632 ±0.01, so the CONTENT value is still covered.
- Recommendation: none. Any UI that shows "가장 비슷한 작품" for the dragon may show fish rather than bird. That is presentation-only and outside this task.

### W-3 (info) — test helper shared across test classes
- Location: `Book6CatalogTests.FullLayers` (internal static), used by `CatalogCompleteTests`.
- Impact: a small coupling between test files. Both files are in this task's scope.
- Recommendation: optional. Move the helper to a shared test utility in a later task.

## Checklist
1. Spec/AC: satisfied (see above).
2. Conventions: Core has no UnityEngine, C# 9, data only via `BookAuthoring`, and the namespace matches the other catalogue tests.
3. Boundaries: only Book6.cs and the two test files changed. `BookCatalog.cs` is untouched, as D-312/T3 requires.
4. Null/invalid states: not applicable (static data). The full-layer invalid paths are tested.
5. Performance: the 300-pair and 25×3 transform tests are heavy, but the whole suite takes about 36 s. Acceptable.
6. Duplication: blintz texts appear twice (blintz and star steps 1–6). That repeats CONTENT §2 deliberately, because the two models have different step-6 texts.
7. Regressions: the full suite passes and no existing tests were modified.
8. Tests: comprehensive and meaningful, and the expected values are CONTENT literals, checked independently.
