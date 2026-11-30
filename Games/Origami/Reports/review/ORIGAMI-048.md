# Review ORIGAMI-048 (round 1): B2 「문방구」 and B3 「동물 얼굴」 models

**Result: CHANGES_REQUESTED** (FIX_REQUIRED). The in-scope code and tests are correct. The task's acceptance criterion "verify_core.sh PASS" is not met because one out-of-scope test now fails, and the task cannot pass to QA while Core tests are red.

Base `06af5b8`, commits `f80b9e1`, `21eca57`.

## Verification
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-048` | OK |
| `verify_core.sh Origami` | **FAIL**: 982/983. Failing test: `F007F008BookTests.F007_AC03_AfterBuying_TheBookTurnsPages` (Expected: 20, But was: 2, line 58) |
| `check_meta.py Games/Origami/Unity` | OK (both new test files have a `.meta`) |
| `dotnet build` CS0618 warnings in `GT/` | 0 |
| `UnityEngine` in Book2.cs/Book3.cs | 0 |
| `balance_check.py` `REF[...]` for the 7 models | matches the C# grab/drop points exactly (cup steps 3 and 4 use the same 17-digit repr; rocket −t = `Math.Sqrt(2)-1` = 0.41421356237309515) |

## Spec compliance (recomputed against CONTENT)
- §1: id, name, base price (10/9/11/12, 15/16/17), the star difficulty from the §4.4 "책 난이도" column (1/2/2/1, 2/1/1), techniques, and action/fold counts are all correct. Catalogue order is 5 to 11.
- §2: every grab and drop point matches the CONTENT literal. Cat step 2 is a mountain fold. Layers are 0 everywhere, so no model is a "위 N겹" model. All 28 step texts are verbatim. The tests also check lines (±1e-4), magnet kinds (P/M/L/−) and that the magnet does not move the fold line (1e-5).
- §3.1: B2 is 26 pages with covers 2/8/14/20. B3 is 28 pages with covers 2/8/14/20 (dog runs 20..27). Clamp values are checked.
- §3.2: rocket equals plane steps 1 and 3 to 5, and pencil step 1 equals crown step 1. Both are asserted exactly.
- D-312 ④: the exact reference input gives ★3 100%, and so does the magnet-snapped input.
- §4.1 / F-009 AC-02: every new model is < 0.81 against every model already present, and the listed nearest/pair values match within ±0.01. Pairs whose other model is still missing (T8 books) are skipped on purpose.
- F-008 AC-04 (pencil and cup) is tested at game level with the exact money and failure sequence in the spec: 42 → 40, crumpled, 38 → buy 8, pencil ★3, 1 failure, cup ★3, 6.

## Findings

### F-1 (blocking: Core tests red, outside this task's scope)
- **Where:** `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/F007F008BookTests.cs:49` (comment "B3 (dog cover at 2)") and `:57-58`.
- **Problem:** T5 wrote this test against the old one-model B3. It asserts that after `TurnPage(2)` on B3 the page is `CoverPage(dog)`. Under CONTENT §3.1, B3 page 2 is now rabbit and dog's cover is page 20. The developer's catalog is correct and the test assumption is stale. The line 57 check (`2 == BookPage`) still matches F-007 AC-03.
- **Impact:** `verify_core.sh` fails (core-tests=fail), so the task's AC-2 is not met and the task cannot go to QA or be merged.
- **Fix:** the Orchestrator has to assign the file, because `GT/Game/` is not in this task's `file_scope`. Either add it to ORIGAMI-048's scope or give it to the task that owns `GT/Game/`. Replace line 58 with `Assert.AreEqual(BookCatalog.Find(BookIds.B3).CoverPage(ModelIds.Rabbit), h.Snapshot.BookPage);` and change the comment to "(rabbit cover at 2)". Then re-run `verify_core.sh`. No change to Book2.cs, Book3.cs or the new tests is needed.

### W-1 (info)
- The task file `status` is still `IN_PROGRESS` (the developer deliberately did not move it to REVIEW). The review was run at the Orchestrator's request.

## Checklist
1. Spec/AC: content is fully met; AC-2 fails only because of F-1.
2. Conventions: met. Core only, no UnityEngine, namespace `Origami.Core.Catalog.Books`, uses the `BookAuthoring` API (D-312) without changing it.
3. Boundaries: met. Only the 4 scoped files and their `.meta` files changed.
4. Null/invalid states: not applicable. This is static data; the tests use `Single` and `Find`.
5. Performance: the similarity test computes every model pair against the full catalogue, which is acceptable for Core tests.
6. Duplication: the helpers are copied in both test files (`Close`, `LineIs`, `Reflect`). This is acceptable because the scope does not allow a shared file.
7. Breakage: F-1. No other test failed.
8. Tests: strong and spec-driven, using literals from CONTENT and Python.
