# Review ORIGAMI-052 (round 3): v3 T11 Runtime, story props, receipts, result/settlement screens, lamp oil, §15.6 shim deletion

**Result: BLOCKED** (scope only, third time. B-1 is still open because `file_scope` was never extended. The code is approvable.)

Base `881051d`. Commits: `6e7f2e0` (implementation), `5ad84b9` (fix r1), `2a2f3a8` (fix r2: task file only, no code change).
Branch `worktree-wf_8aeee9df-5eb-1`.

## Verification (round 3, run by the reviewer)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-052` | **2 files out of scope (unchanged):** `Tests/EditMode/Core/Game/V3ShimTests.cs` and `V3ShimTests.cs.meta` (deleted) |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 1165/1165 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep -rn Obsolete Games/Origami/Unity/Assets/Game/Core` | 0 hits (AC met) |
| `git diff b269ad7 --stat` | only the review report and the task file changed since round 2. Production and test code are identical to the code that compiled in round 2 against the CI Unity DLLs (0 errors). |
| `.meta` GUID check | git shows two "renames" (`BookLayout.cs.meta` to `StoryPropsView.cs.meta`, `V3ShimTests.cs.meta` to `WorkshopStoryScreensTests.cs.meta`). This is only git's similarity heuristic: the GUIDs differ (`9f6760ff…` to `2eb85af4…`, `9c6c9fd3…` to `fa900bc6…`). No GUID was reused. |

Spot re-check of the spec strings in code: door "E: 편지 보기", 13-day table "E: 마지막 밤", no bed prompt on day 13, "이 장 다시 하기 (N장)", and the oil button "기름 사기(100)" all match the specs. These are unchanged since round 1/2, which covered R-024, A3-16 and A3-17 in full.

## Findings

### B-1 (blocking, scope): `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/V3ShimTests.cs` (+ `.meta`) deleted outside `file_scope`
- Problem: `check_scope.py` still lists both files. The task's `file_scope` is unchanged from rounds 1 and 2, and the Orchestrator has made no scope commit.
- Impact: process only. The deletion is correct and necessary, because the file only tested the §15.6 shims this task removes.
- Correction (**Orchestrator only**): add `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/V3ShimTests.cs` (and `ShimAssert.cs`, `Scripts/Audio/README.md` for W-4/W-5) to ORIGAMI-052's `file_scope` with an `orchestrator:` commit, then re-dispatch review. **Do not send this back to the developer.** retry_count is already 2 (the limit), and no developer fix exists. Another FIX_REQUIRED round to the developer would exhaust the retries with nothing to change. Once `check_scope` prints OK, the expected verdict is APPROVED_WITH_WARNINGS.

### Open warnings (carried over, non-blocking, outside scope)
- W-2: the quota emphasis keys on the "빚 " text prefix and needs a Core GameTexts contract change. Follow-up.
- W-3 remainder: the Runtime-only labels ("편지", "밤손님", "영수증 · Q원") and the C-394 "등불 기름 100" wording need a designer/architect doc decision.
- W-4: `ShimAssert.cs` is unused; the `Core/Book/BookPage.cs` doc comment mentions the deleted shim; INTERFACE_CONTRACTS C-120/C-350/C-351/C-371 still list the shims.
- W-5: `Scripts/Audio/README.md` line 11 does not mention the S1 `paper_unfold` on boot or new run (added in fix r1).

## Resolution
BLOCKED for B-1 only. This needs an Orchestrator action (extend `file_scope`), not a developer fix. Unity items (compile/editmode/playmode) remain CI-only.
