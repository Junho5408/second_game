# Review ORIGAMI-052 (round 4): v3 T11 Runtime, story props, receipts, result/settlement screens, lamp oil, §15.6 shim deletion

**Result: APPROVED_WITH_WARNINGS**

Base `881051d`. Commits: `6e7f2e0` (implementation), `5ad84b9` (fix r1), `2a2f3a8` (fix r2: task file only).
Orchestrator scope extension: `93af2b4` (adds `Tests/EditMode/Core/Game/V3ShimTests.cs` (+`.meta`) to `file_scope`), `a76f261` (back to REVIEW).
Branch `worktree-wf_8aeee9df-5eb-1`.

## Verification (round 4, run by the reviewer)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-052` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 1165/1165 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep -rn Obsolete Games/Origami/Unity/Assets/Game/Core` | 0 hits (AC met) |
| `git diff 1c5d415 HEAD --stat` | only `Tasks/ORIGAMI-052.json` changed since round 3. Production and test code are identical to the code reviewed in rounds 1-3. |

## Findings

### B-1 (scope): resolved
`file_scope` now includes `V3ShimTests.cs` (+`.meta`). The deletion was correct, because the file only tested the removed §15.6 shims. `check_scope` prints OK.

### Open warnings (non-blocking, outside scope; the Orchestrator carries them to later tasks)
- W-2: the quota emphasis keys on the "빚 " text prefix. A proper fix needs a Core GameTexts contract change.
- W-3 remainder: the Runtime-only labels ("편지", "밤손님", "영수증 · Q원") and the C-394 "등불 기름 100" wording need a designer/architect doc decision.
- W-4: `Tests/EditMode/Core/Game/ShimAssert.cs` is now unused. The `Core/Book/BookPage.cs` doc comment still mentions the deleted shim. INTERFACE_CONTRACTS C-120/C-350/C-351/C-371 still list the shims as [Obsolete].
- W-5: `Scripts/Audio/README.md` line 11 does not mention the S1 `paper_unfold` on boot or new run (added in fix r1).

## Resolution
APPROVED_WITH_WARNINGS, so the task moves to QA. Unity items (compile/editmode/playmode) can be verified only by CI.
