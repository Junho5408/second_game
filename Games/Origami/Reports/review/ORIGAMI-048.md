# Review ORIGAMI-048 (round 3): B2 「문방구」 and B3 「동물 얼굴」 models

**Result: CHANGES_REQUESTED.** Nothing has changed since round 2. HEAD is `79442e2` (the round-2 review commit), there are no new `ORIGAMI-048:` or `orchestrator:` commits, and the working tree is clean. The blocking finding F-1 is still open, and `verify_core.sh` is still red. Note also that the task is in `IN_PROGRESS`, not REVIEW.

Base `06af5b8`, implementation commits `f80b9e1`, `21eca57` (unchanged since round 1).

## Verification (round 3, re-run)
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-048` | OK |
| `check_meta.py Games/Origami/Unity` | OK |
| `verify_core.sh Origami` | **FAIL**: 982/983 |
| `dotnet test --no-build` (Core.Tests) | `F007F008BookTests.F007_AC03_AfterBuying_TheBookTurnsPages`: Expected 20, but was 2, at `F007F008BookTests.cs:line 58` |
| `git diff --stat 06af5b8 HEAD -- Games/Origami/Unity` | Only Book2.cs, Book3.cs, Book2CatalogTests.cs and Book3CatalogTests.cs (with their `.meta` files), the same as round 1 |

## Spec compliance
This is unchanged from round 1. CONTENT §1, §2, §3.1 (B2 26 pages with covers 2/8/14/20; B3 28 pages), §4.1 similarity < 0.81, D-312 cup precision and F-008 AC-04 all hold. The in-scope code has not changed, so the round-1 recomputation still applies. There is no Runtime code in this task.

## Findings

### F-1 (blocking, still open: Core tests red, outside this task's scope)
- **Where:** `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/F007F008BookTests.cs:49` (comment "B3 (dog cover at 2)") and `:58` (`CoverPage(ModelIds.Dog)`).
- **Problem:** The stale T5 assertion expects B3 page 2 to be dog's cover. Under CONTENT §3.1 (now implemented by Book3.cs), page 2 is rabbit and dog's cover is page 20, so the test gets 20 where it expects 2.
- **Impact:** core-tests fail, so AC-2 is not met. The task cannot go to QA or be merged.
- **Fix:** This needs **Orchestrator action**. The file is outside every open task's scope, and a further review round cannot change the result. Do one of the following, then re-run `verify_core.sh`:
  - add `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/F007F008BookTests.cs` to ORIGAMI-048's `file_scope` and send the task back to the developer, or
  - commit the fix as an `orchestrator:` change.

  The fix is to replace line 58 with `Assert.AreEqual(BookCatalog.Find(BookIds.B3).CoverPage(ModelIds.Rabbit), h.Snapshot.BookPage);` and change the comment on line 49 to "(rabbit cover at 2)". ORIGAMI-047 (`6e85ea2`) also edits this file, on other lines, and does not fix line 58.

### W-1 (process)
- The task is still `IN_PROGRESS`. `task.py` does not allow `IN_PROGRESS -> FIX_REQUIRED`, so the status was left unchanged. The `review=fail` result stays.
- Do not dispatch another review round until F-1 has actually been fixed.

## Checklist
Items 1 to 6 and 8 are met. Item 7 (breakage) fails because of F-1.
