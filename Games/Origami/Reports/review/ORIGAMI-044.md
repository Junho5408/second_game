# Review ORIGAMI-044 — v3 Core: book catalogue and book pages (add-only) — round 1

**Result: APPROVED_WITH_WARNINGS**

Reviewed commits: `d9c52c5` (implementation), `b46b04b` (task status). Base `62123144`.

## Verification (run by reviewer)
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-044` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 819/819 (baseline 735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |

## Checklist
1. **Spec / contract (C-320, C-321)** — public surfaces of `BookIds`, `BookDefinition`, `BookCatalog`, `ModelIds` (+20), `ModelDefinition` (+`BookId`, `Sellable`, `ReferenceState`, `StateBeforeStep`), `BookPageKind.Note = 5`, `BookPages.Get(string,int,IEnumerable)`, `BookPage` (+`BookId`, `Book`, `NoteBeatId`), `BookContents`, `ContentsEntry` (+`Silhouette`, `RotationDeg`) match INTERFACE_CONTRACTS exactly; the two surface tests pin them. `Origami.Core.Catalog.Books` has no public type (pinned).
   - Book rows = CONTENT §3.1/§3.2: names, prices 0/30/60/100/200/200/0, Teaches lines, S4 (B3) / S10 (BOSS) literal beat IDs, Order 1..7, only B1 initially owned, only BOSS not sellable.
   - B1 = plane, house, envelope, hat; 27 pages, covers 2/10/17/22. Envelope/hat steps, lines, magnets and texts equal CONTENT §2; difficulties equal §4.4 (3/2/1/1, dog 3, tulip 3, cicada 4); base prices tulip 36, cicada 52.
   - plane/house/dog/tulip/cicada step sequences and texts are identical to the v2 `ModelCatalog` literals (same `K`/`X0` expressions and 6-digit drop literals) — CONTENT C-1 holds; a test asserts it.
   - B2/B4/B5/BOSS empty; page counts and covers always computed from the formula; popular-book table = R-015, day 13 → null, other days throw; `ModelIdsOf` catalogue order ignoring null/unknown/duplicates, null → ANE.
   - `BookPages.Get`: unknown/null book → ArgumentException, page range → AOORE, null owned → ANE; locked book page 0 = Contents with Owned false, Buyable = Sellable, silhouettes; every other page Sealed with null drawing data but Kind/ModelId/step numbers kept; BOSS readable without owning, page 0 = Note with NoteBeatId "S10". F-007 AC-02 expectations (B1 p6 plane step 4, B1 p3 Crease, B6 tulip step 4 Layers 2, B2 p0/p1, B3 MarginBeatId S4) are tested.
2. **Architecture / conventions** — Core only, no UnityEngine; Catalog does not reference Story (literal beat IDs as the contract requires); one file per book so T6/T7/T8/T9 edit only their own book file (BUG-042-2 satisfied).
3. **Add-only rule A3-2** — no existing public member, value or signature changed. v2 `ModelCatalog.cs` untouched. v2 `BookPages.Get(int, …)` behaviour unchanged: only the private `Diagram` helper now takes a state function (v2 path still passes `ModelCatalog.StateBeforeStep`), and v2 contents entries additionally fill the new `Silhouette`/`RotationDeg`. The internal `BookPage`/`ContentsEntry` constructor changes are internal. Only the two listed surface test files were edited among existing tests (`BookPagesTests`, `BookLayoutTests`, `ModelCatalogTests` untouched). No `[Obsolete]` added, so no CS0618 in `GT/`.
4. **Null / invalid states** — handled per contract (see 1). `BookDefinition.ClampToSpread` never throws.
5. **Performance / memory** — reference states computed once per instance (`Lazy`, thread-safe); catalogue built once statically. The v2 instances also get an unused `Lazy` field (negligible).
6. **Abstractions / duplication** — the temporary double model instances (v2 `ModelCatalog` vs `BookCatalog`) are the documented T3–T5 coexistence (C-320). `BookAuthoring` helpers are small and mirror `balance_check.py` names.
7. **Regression risk** — low; all 735 previous tests still pass unchanged.
8. **Tests** — 84 new tests: B1 literals (layout, §1, §2 lines ±1e-4, magnets, texts, star3 at exact input), formula checks for every book, every-page layout/readability sweep, exception cases, read-only lists, determinism. The v2 `BookPagesTests` properties have v3 counterparts in `BookPagesV3Tests` (AC-02 diagrams, contents, covers, complete pages, all step diagrams, line-magnet anchors, owned-list handling, range/null exceptions), as §15.9 asks.

## Findings

### W-1 (warning) — `Techniques` drops the CONTENT §1 provenance prefix
- **Where:** `Core/Catalog/Books/Book1.cs` (plane, house), `Book3.cs` (dog), `Book6.cs` (tulip, cicada) — `Techniques` argument; asserted in `BookCatalogTests.V3Techniques_AreTheContentOverview` / `Book1CatalogTests.B1Models_MatchContentSection1`.
- **Problem:** C-320 / D-311 say `Techniques` = the CONTENT §1 "접기 개요" text. For the five v2 models that cell starts with "v2 그대로(튜토리얼):" / "v2 그대로:", which the developer removed (assumption recorded only in the task notes).
- **Impact:** None on rules; display text on covers. The interpretation is sensible (the prefix is designer provenance, not player text) but it is not recorded anywhere a later task (T13 content pass, T5 test rewrite) will read.
- **Correction:** Orchestrator records the assumption in `Docs/DECISIONS.md` (or game-designer marks the prefix as non-player text in CONTENT §1). No code change needed.

### N-1 (nit) — double copy of contents entries
- **Where:** `Core/Book/BookPages.cs`, `Get(string,int,…)` Contents/Note case.
- **Problem:** entries are copied from `BookContents.Entries` into a new array, which `BookPage` then clones again.
- **Impact:** a few small allocations per page-0 call; harmless.
- **Correction:** optional; can be left for T5/T11.

### Info — temporary book colours
`ColorHex` values are placeholders (distinct, `#RRGGBB`); T13 finalises them (A3-13, D-310). As specified.

## Status
APPROVED_WITH_WARNINGS → task set to QA (`review=pass`).
