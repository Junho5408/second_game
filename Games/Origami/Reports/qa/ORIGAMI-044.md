# QA ORIGAMI-044 — v3 Core: book catalogue and book pages (add-only)

**Result: PASS → COMPLETED** (no unity-* verification items; core-tests + review only)

Commits checked: `d9c52c5` (implementation), `b46b04b` (status), `8577fff` (review). Base `6212314`.

## Regression / build
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS — Failed 0, Passed 819, Total 819 (baseline 735, +84) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-044` | OK |
| `git diff --name-status 6212314 HEAD -- .../Tests` (non-added) | only `Book/BookSurfaceTests.cs`, `Catalog/CatalogSurfaceTests.cs` modified — the two allowed surface files |

## Acceptance criteria
| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1a | C-320/C-321 surfaces | PASS | Surface tests pin the new types/members; `BookDefinition.DisplayName` without 「」 matches INTERFACE_CONTRACTS l.1548 ("낫표 없이"). |
| 1b | 7 books: name/price/order/Teaches = CONTENT §3.1/§3.2 | PASS | Recomputed by hand from CONTENT §3.1/§3.2: B1 첫걸음 0, B2 문방구 30, B3 동물 얼굴 60, B4 바다 100, B5 연 접기 200, B6 여름밤 200, BOSS 마지막 쪽 (not sold); Teaches lines identical to §3.2 table; shelf sum 590. `Books_MatchContentTable`. |
| 1c | B1 = plane, house, envelope, hat; §2 steps/lines/magnets; 27 pages, covers 2/10/17/22 | PASS | Book1.cs read against §2 tables: plane drop (0,K), K = 1−√2 = −t, X0 = 2·tan(π/8) = 2t; envelope = plane 1–3; hat Tri/Diag/F(C,(0.2,0.2)). Page layout recomputed: 2 + (6+2)+(5+2)+(3+2)+(3+2) = 27, covers 2, 10, 17, 22. `F007_AC01_B1Layout`, `B1Steps_*`, line ±1e-4 test. |
| 1d | dog in B3, tulip/cicada in B6, v2 sequence letter for letter (C-1) | PASS | Independent text diff: every v2 `ModelCatalog` step text appears unchanged in Book1/3/6; every v2 `F(V…)/Cr(V…)` literal line appears in the book files. `V2Models_KeepTheirReferenceSequenceLetterForLetter` asserts bitwise-equal grab/drop, kind, layers, texts and v2 recognition score 1.0. |
| 1e | B2, B4, B5, BOSS have no models | PASS | Book2/4/5/BossBook.cs `new ModelDraft[0]`; `T3Contents_B1Complete_V2ModelsInTheirV3Books_OthersEmpty`. |
| 1f | Popular table 1–12 = R-015, day 13 null | PASS | GAME_RULES R-015 table B1 B2 B1 B3 B2 B4 B3 B5 B4 B6 B5 B6 = code; 13 → null; 0/14/−1/min/max → AOORE. |
| 1g | `ModelIdsOf` catalogue order | PASS | `ModelIdsOf_IsCatalogueOrder_IgnoringNullUnknownAndDuplicates`, null → ANE. |
| 1h | `BookPages.Get(b,p,owned)`: AC-02 diagrams, locked page 0 contents + page 1 sealed, B3 margin S4, ranges/null throw | PASS | `F007_AC02_*` (B1 p6 plane step 4, B1 p3 Crease, B6 tulip step 4 Layers 2), `LockedB2_*`, `LockedB6_*`, `B3Contents_AlwaysCarriesTheS4MarginNote`, `Boss_Page0IsTheMastersNote_*`, `Get_PageOutOfRangeThrows_ForEveryBook`, `Get_UnknownBookThrows`, `Get_NullOwnedThrows`. |
| 1i | Existing v2 behaviour/tests unchanged | PASS | `ModelCatalog.cs` not in diff; all 735 pre-existing tests pass; only the 2 surface test files edited. |
| 2 | Book2..Book6.cs + BossBook.cs exist, BookCatalog reads them | PASS | Files present under `Core/Catalog/Books/`; `BookCatalog.CreateBooks()` calls Book1..Book6, BossBook. |
| 3 | check_scope OK, verify_core PASS, .meta present | PASS | see table above. |

## Tests added by QA
None — every criterion is already covered by the implementer's 84 new tests (checked against hand-recomputed values above).

## Bugs
None found.

## Notes / untested areas
- Review W-1 (Techniques without the "v2 그대로(…):" prefix) confirmed present; display text only, not a rule defect — Orchestrator should record the assumption in DECISIONS.md.
- Book colours are placeholders (T13). Unity compilation of the new Core files is not verified here (task has no unity-* items); Core builds against netstandard2.1/C# 9 via verify_core.
- Runtime presentation of locked pages (next quota, buy button dimming) is out of this task's Core scope.
