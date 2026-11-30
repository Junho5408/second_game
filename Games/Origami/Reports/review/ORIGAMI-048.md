# Review ORIGAMI-048 (round 2): B2 「문방구」 and B3 「동물 얼굴」 models

**Result: CHANGES_REQUESTED.** Nothing has changed since round 1. HEAD is the round-1 review commit `e530181`, and no new `ORIGAMI-048:` commits exist. The blocking finding F-1 is still open, and `verify_core.sh` is still red.

Base `06af5b8`, commits `f80b9e1`, `21eca57` (unchanged since round 1).

## Verification (round 2, re-run)
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-048` | OK |
| `verify_core.sh Origami` | **FAIL**: 982/983. Failing test: `F007F008BookTests.F007_AC03_AfterBuying_TheBookTurnsPages` |
| `check_meta.py Games/Origami/Unity` | OK |
| `git diff --stat 06af5b8 HEAD` (code) | Only Book2.cs, Book3.cs, the 2 new test files and their `.meta` files, the same as round 1 |

## Spec compliance
This is unchanged from round 1 (CONTENT §1, §2, §3.1, §3.2, §4.1, D-312 ④, F-008 AC-04 all met). The in-scope code is unchanged, so the round-1 recomputation still holds. Spot check: pencil = 10 base price, "반 → 오른쪽 모서리 둘을 가로 가운데로 → 왼쪽 끝 3cm", B2 covers 2/8/14/20, 26 pages, which matches CONTENT lines 31 and 324.

## Findings

### F-1 (blocking, still open: Core tests red, outside this task's scope)
- **Where:** `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/F007F008BookTests.cs:49` (comment "B3 (dog cover at 2)") and `:58` (`CoverPage(ModelIds.Dog)`).
- **Problem:** The stale T5 assertion still expects B3 page 2 to be dog's cover. Under CONTENT §3.1, page 2 is rabbit and dog's cover is page 20.
  - The ORIGAMI-047 branch commit `6e85ea2` (worktree-wf_6b061817-9ae-1) edits this file but does **not** fix line 58. Merging 047 will not clear the failure.
- **Impact:** core-tests fail, so AC-2 is not met and the task cannot go to QA or be merged.
- **Fix:** This needs Orchestrator action because the developer cannot do it within the current scope. Do one of the following, then re-run `verify_core.sh`:
  - add `GT/Game/F007F008BookTests.cs` to ORIGAMI-048's `file_scope`, or
  - commit the fix as an `orchestrator:` change.

  The fix is to replace line 58 with `Assert.AreEqual(BookCatalog.Find(BookIds.B3).CoverPage(ModelIds.Rabbit), h.Snapshot.BookPage);` and change the comment to "(rabbit cover at 2)". When 047 is merged, watch for a merge conflict, because 047 also edits this file (lines 11 and 239 only, so the conflict is not near line 58). No change to Book2.cs, Book3.cs or the new tests is needed.

### W-1 (info)
- The task is still `IN_PROGRESS`. `task.py` rejects `IN_PROGRESS -> FIX_REQUIRED`, so the status was left unchanged. The `review=fail` result stays.

## Checklist
The checklist is the same as round 1: items 1 to 6 and 8 are met. Item 7 (breakage) fails because of F-1.
