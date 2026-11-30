# QA ORIGAMI-050: B6 「여름밤」 나머지 (blintz·star) + 전체 카탈로그 시험

- Commits under test: 605db70, bcda24b (review 6f419ff, APPROVED_WITH_WARNINGS)
- Result: **PASS**, status set to **COMPLETED** (verification items: core-tests, review; no unity-* items)

## Commands run
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` (before QA tests) | PASS, 1168/1168 |
| `bash studio/scripts/verify_core.sh Origami` (with the QA tests) | PASS, 1172/1172 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 Docs/design/balance_check.py recog` | ALL PASS (pairs max 0.772, topn-needed, invariance, snap, test-states) |
| QA script: recompute the §5 prices from the R-015 formula `floor(floor(base×grade×demand/10000)×sat/100)` and compare with the test literals and the CONTENT §5 table | 24 rows × 18 cells, 0 mismatches against both |
| QA script: recompute difficulty with the §4.4 formula `1+(actions≥5)+(actions≥8)+(σ2 ★3<50%)` for all 25 rows in `CatalogCompleteTests.Section1`, and compare with the §4.4 ★ column | 25/25 equal |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-050 --role qa` | OK |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1a | blintz·star built to the T7 standard | PASS | QA transcribed CONTENT §2 independently (grab, drop, layers, mountain). `CatalogueSteps_EqualQaTranscriptionOfContentSection2` matches it to 1e-9. The star flap fold lines pass through the CONTENT endpoints (perpendicular-bisector check). The QA transcription with B6 owned gives ★3 100 %. The step texts were compared with CONTENT §2 by reading and match exactly. Name, base price, ★ and technique also match. |
| 1b | B6 41 pages, covers 2·10·17·29 | PASS | `F007_AC01_B6Layout` and `Books_PageTableIsContentSection3_1` pass. |
| 1c | 25 models = 24 sellable + dragon, order = §1 | PASS | `Catalogue_Is25Models_...` passes. Its tuple table matches CONTENT §1 and §4.1 (difficulty recomputed by QA). |
| 1d | All 7 book page tables = §3.1 | PASS | The literal table matches §3.1 (pages, spreads, covers, prices; the shelf sum is 590). |
| 1e | 25×25 = §4.1 ±0.01; all 300 pairs < 0.81 | PASS | `F009_AC02_...` passes. `balance_check recog` reports max 0.772. The reviewer recomputed the 96 B6 pairs independently. |
| 1f | F-009 AC-01 (J rows ±0.01) | PASS | J-01/J-12/J-13 v3 and J-02..J-18 rows match the values in §4.3. T-01/T-02 also pass. |
| 1g | F-009 AC-03 (translate, 90° rotate, mirror = 1.0) | PASS | All 25 × 3 raw transformed states pass. |
| 1h | F-009 AC-07 (dragon) | PASS | Against the 24 sellable models: crumpled. Against 24 + dragon: dragon ★3 100 %. See note N-2. |
| 1i | F-016 AC-01 example → [cat, dog, plane, house] | PASS | `F016_AC01_CatDogDemandExample` passes. |
| 1j | F-011 AC-05: every cell of §5 | PASS | 432 cells. Checked by the test and separately by QA's formula recompute. |
| 1k | 4 위 N겹 models (§4.2) | PASS | The set is exactly {sailboat, tulip, star, cicada}. Each layered step is needed (star → invalid off-paper, cicada → invalid, the other two score < 0.85). This matches the `balance_check` output. |
| 2 | check_scope OK, verify_core PASS, .meta OK | PASS | See the commands table. |

## Tests added (QA)
`Unity/Assets/Game/Tests/EditMode/Core/Qa/B6BlintzStarQaTests.cs` (+ .meta), 4 tests, all passing:
- `CatalogueSteps_EqualQaTranscriptionOfContentSection2`: blintz and star steps equal QA's own transcription of CONTENT §2.
- `StarFlapFoldLines_PassThroughContentEndpoints`: the star step 7–10 drops are consistent with the §2 line endpoints.
- `QaTranscription_IsRecognisedStar3Of100_WithB6Owned`: blintz and star from the QA transcription are ★3 100 %.
- `PartlyFinishedStar_IsNeverTheStar`: blintz plus 0–3 flaps is never recognised as the star (with all 24 as candidates). Blintz plus 0 flaps is the blintz.

## Bugs
None.

## Notes (not defects)
- N-1 (= review W-1): after the magnets, tulip and cicada are ★3 at 99 % (v2 6-digit literal drops, D-111). The T7 "100 % after the magnets" requirement applies to blintz and star, and both reach it.
- N-2 (= review W-2): the dragon's best candidate among the 24 sellable models is fish (engine) rather than bird (CONTENT grid). The two are 0.002 apart and inside the ±0.01 tolerance. AC-07 only requires the crumpled result. Any UI that shows "가장 비슷한 작품" for the dragon may name fish.

## Untested areas
- Unity-side presentation of B6 pages (book UI rendering) is outside this task, which has no unity-* items. CI has not verified it here.
- Human-error simulation rates (§4.4 σ columns) are checked by `balance_check errors`, not by Core tests. QA used only the ★ column, through the formula check.
