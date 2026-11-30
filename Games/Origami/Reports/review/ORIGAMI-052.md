# Review ORIGAMI-052 (round 2) — v3 T11 Runtime: story props, receipts, result/settlement screens, lamp oil + §15.6 shim deletion

**Result: BLOCKED** (scope only, same as round 1: B-1 is still open because `file_scope` was not extended. The code is approvable.)

Base `881051d`. Commits reviewed: `6e7f2e0` (implementation, reviewed in round 1), `5ad84b9` (fix r1), `b269ad7` (task → REVIEW).
Branch `worktree-wf_8aeee9df-5eb-1`.

## Verification run by the reviewer (round 2)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-052` | **2 files out of scope (unchanged):** `Tests/EditMode/Core/Game/V3ShimTests.cs` and `V3ShimTests.cs.meta` (deleted) |
| `bash studio/scripts/verify_core.sh Origami` | PASS: 1165/1165 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep -rn Obsolete Games/Origami/Unity/Assets/Game/Core` | 0 hits (AC met) |
| Scratch compile against the CI-build Unity DLLs (`ci12` Managed/): Core + `Scripts/**` as `Origami.Runtime`, then `Tests/PlayMode/**` (excluding Render) against it | both **Build succeeded, 0 errors** (this includes the new/changed SoundBoard tests) |

Task file: `file_scope` is identical to round 1, and the Orchestrator has made no scope commit since `38bf95f`. The fix commit touched only files inside the scope.

## Round-1 findings: what changed

- **W-1 (S1 letter silent at boot / new run): resolved.** `SoundBoard.Bind` sets `_announceCard`. In `Observe`, the base-taking branch now plays one `paper_unfold` when the first observation after Bind, or a sheet-change Reset after a base exists, has a story card open (`_storyCard != null`). `Rebaseline()` clears `_announceCard`, so `DebugApplyState` stays silent. Logic checked:
  - The flag is consumed by the `Rebaseline()` call inside the same branch, so the sound cannot repeat.
  - Default `WorkshopRig` (ackStory = true) acknowledges S1 before any frame runs, so `_storyCard` is null at the first Observe. Existing tests that count total requests are unaffected (the only `Sound.Requests.Count` assertions are in SoundBoardTests).
  - Tests: the renamed `F014_NewRunAndDebugState_OnlyTakeBaseValues_ExceptTheS1LetterUnfold` covers new run (exactly 1 request = 1 paper_unfold, closing is silent) and debug jump (0). The new `F014_W1_BootS1Letter_UnfoldsOnce` covers boot (1), a second idle (still 1) and a manual `Rebaseline` (still 1). Both make concrete assertions.
- **W-2 (quota emphasis keyed on the "빚 " prefix): open.** Needs a Core contract change outside scope; follow-up.
- **W-3 (oil button spelling): resolved for the button.** It now reads `"기름 사기(" + LampOilPrice + ")"` = "기름 사기(100)", the same as CONTENT §6.8/§6.10. The test, the OrigamiGui doc and the UI README were updated. The other Runtime-only labels ("편지", "밤손님", "영수증 · Q원") and the C-394 "등불 기름 100" wording still need a doc decision (designer/architect).
- **W-4 (leftovers outside scope): open.** `ShimAssert.cs` is unused; the `Core/Book/BookPage.cs` doc comment still mentions the deleted shim; INTERFACE_CONTRACTS C-120/C-350/C-351/C-371 are not yet updated.

## Findings

### B-1 (blocking, scope) `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/V3ShimTests.cs` (+ `.meta`) deleted outside `file_scope`
- Problem: still reported by `check_scope.py`. Under the reviewer procedure, any out-of-scope file means BLOCKED, and the Orchestrator's scope extension recommended in round 1 has not been applied.
- Impact: process only. The deletion itself is correct and required, because the file tested only the §15.6 shims this task deletes.
- Correction (**Orchestrator, not the developer**): add `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Game/V3ShimTests.cs` (and preferably `ShimAssert.cs`, W-4) to ORIGAMI-052's `file_scope`, then re-dispatch the review. Do not send this back to the developer: no code change is needed, and it would consume retry budget (retry_count is already 1). Once `check_scope` reports OK, the expected verdict is **APPROVED_WITH_WARNINGS** (W-2, W-3 remainder, W-4, W-5).

### W-5 `Games/Origami/Unity/Assets/Game/Scripts/Audio/README.md` line 11: stale after the W-1 fix
- Problem: the line still says the first observation after a new run (Reset) takes base values only. Since `5ad84b9` it also plays one `paper_unfold` for the S1 letter. The file is outside `file_scope` (only `Scripts/Audio/SoundBoard.cs` is in scope); the developer noted this.
- Impact: misleading doc for T12/T14. The code's own XML doc is correct.
- Correction: include it in the same Orchestrator scope extension (one-line doc fix by the developer), or in the W-4 follow-up doc task.

### Notes (no action)
- Rest of the spec compliance (R-024 texts from `StoryCatalog`, A3-16 overlay order, A3-17 Enter = "이 장 다시 하기", door 1.1 m "E: 편지 보기" with no rule state change, day-13 "E: 마지막 밤" / no bed prompt, F-016 AC-08 counter oil, shim deletion) was checked in round 1 and is unchanged by the fix commit.
- Unity execution (unity-compile/editmode/playmode) is CI-only and still pending.

## Resolution
BLOCKED for B-1 only. This is an Orchestrator action (extend `file_scope`), not a developer fix.
