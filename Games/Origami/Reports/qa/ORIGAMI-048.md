# QA ORIGAMI-048: B2 「문방구」 and B3 「동물 얼굴」 models

**Result: PASS. Status COMPLETED.** No bugs found. The task has no `unity-*` verification items.

Branch `claude/serene-fermat-4bwjlo`. HEAD at QA start was `8548f4b`. Implementation commit `f80b9e1`.

## Commands run
| Command | Result |
|---|---|
| `python3 -I` with `balance_check.REF[...]` for the 8 models | identical to `Book2.cs`/`Book3.cs`. Cup steps 3 and 4 match the repr literals exactly. Rocket −t = 0.41421356237309515 |
| `python3 -I Docs/design/tools/check_content_tables.py` | OK (41/41 tables). CONTENT matches the latest balance_check run |
| `dotnet test --filter Books23SpecQaTests` (new QA tests) | 36/36 passed |
| `bash studio/scripts/verify_core.sh Origami` | PASS: 1137/1137 (1101 before + 36 QA) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-048` (implementer) | OK |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1a | CONTENT §1 values: name, base price, difficulty ★ (§4.4), action count and fold count, with catalogue order 5–12 | PASS | `Section1_RowsAndCatalogueOrder` plus dev `B2/B3Models_MatchContentSection1`. ★ values: pencil 1, rocket 2, crown 2, cup 1, rabbit 2, fox 1, cat 1, dog 3. These equal the §4.4 "책 난이도" values |
| 1b | CONTENT §2 values: order, grab/drop points, lines ±1e-4, magnet kinds, book text | PASS | QA transcribed the §2 "동작" column independently. `QaTranscription_EqualsCatalogueSteps` ×8 checks kind, mountain fold, layers = 0, and grab/drop to 1e-9. Dev tests `B2/B3Steps_LinesMagnetsAndTextsMatchContentSection2` check lines, magnets and texts. QA compared the texts with CONTENT §2 by eye |
| 1c | Cup steps 3 and 4 equal the Python precise values to 1e-9 (D-312) | PASS | Python REF output equals the C# literals. `QaTranscription_EqualsCatalogueSteps("cup")` checks this to 1e-9 |
| 1d | B2 has 26 pages and B3 has 28. Cover pages match §3.1 | PASS | `Section31_B2AndB3PageLayout`: page counts, 13/14 spreads, covers B2 2/8/14/20 and B3 2/8/14/20, step pages, complete pages, and clamping at both ends |
| 1e | Exact reference input gives ★3 100%, and still does after magnets | PASS | `J01_SpecSequence_IsStar3Of100_AgainstWholeCatalogueIncludingDragon` ×8 (QA sequence, every catalogue model as a candidate). `J13_…PlusFlip` ×8. Dev test `…MagnetSnappedInput_AreStar3Of100` covers the magnet case |
| 1f | None of the models is a "위 N겹" model | PASS | layers = 0 for every step (QA transcription test) |
| 1g | Similarity to every model now in the catalogue matches §4.1 ±0.01 and stays < 0.81 | PASS | `Section41_EveryPairWithAB2OrB3Model_BothDirectionsBelow081` checks each of the 8 models against all 22 others, in both directions. `Section41_NearestModelAndValue` checks 11 nearest-model rows: the measured argmax model and its value (house–crown, pencil–boat, rocket–pencil, crown–house, cup–fish, rabbit–cat, fox–bird, cat–dog, dog–cat, fish–cup, boat–pencil), plus 7 top-12 pairs (cat–dog, cup–fish, rabbit–cat, cup–cicada, rabbit–tie, fox–bird, pencil–boat) |
| 1h | F-008 AC-04 (pencil and cup, game level) | PASS | dev test `F008_AC04_BookCandidates_PencilCrumpledUntilB2IsBought_ThenCupToo` passes in verify_core. QA added `J12_NotOwnedBook_SpecSequence_IsCrumpled` ×8: with every shelf book except the model's own, the result is crumpled paper and the best score is ≤ 0.782 |
| 2 | check_scope OK, verify_core PASS, check_meta OK | PASS | see the commands above |

## Tests added
`Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Qa/Books23SpecQaTests.cs` (+ `.meta`): 36 cases.

## Bugs
None.

## Untested areas and notes
- `blintz` and `star` (B6) are not in the catalogue yet; they arrive with ORIGAMI-050, so the catalogue currently holds 23 models. The §4.1 rows checked here do not involve them. Pairs between B2/B3 models and blintz/star will be covered when ORIGAMI-050 adds those models.
- The §4.4 human-error success rates were not re-simulated in C#; only the difficulty ★ that comes from them was checked.
- The step texts were compared with CONTENT by eye and through the dev tests' literal copies. QA did not compare them byte for byte against the doc.
- Unity compile, EditMode tests and rendering were not checked, because the task has no unity items.
