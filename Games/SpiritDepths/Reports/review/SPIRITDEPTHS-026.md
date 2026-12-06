# Review — SPIRITDEPTHS-026 (계약 동기화 4: P05·P07·P12·PathBuffer·AD-35 후속) — re-review after fix pass 1

- Reviewer: code-reviewer
- Base commit: 13a7dc478a34113d4839aafbf4454ce1daec167d
- Reviewed fix commits: d39cf11 (docs), 8004b18 (status); fix diff `git diff da49a6a HEAD`
- **Result: APPROVED_WITH_WARNINGS**

## History
- Round 1 (ace9f02): CHANGES_REQUESTED — F-1 (must fix) IC-09c QA 025 O-1 note claimed `AutoStopped(Arrived)` → `RunEnded` on an arrived step; F-2 IC-18 write step ③ trigger over-broad; F-3 `rollback` warning kind missing; F-4 `.tmp` cleanup on a failed write lost. The rest of the sync (review 007/009/014/021/024/025, QA 006 OBS-2) was verified correct in round 1 and is unchanged.
- Round 2 (this report): all four fixed; one pre-existing ARCH wording warning.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-026` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (1812/1812) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

Fix diff touches only `Docs/tech/INTERFACE_CONTRACTS.md` (+8/-5, lines 1487 and 2457-2467) and the task file (status REVIEW + note). Nothing else changed.

## Round-1 findings, checked against the code
- **F-1 — fixed.** IC-09c line 1487 now says that any automation step whose `TurnEngine.Advance` ends the run drops the automation silently, whether or not the hero arrived (no event, `AutoStop` null, `State = RunEnded`). It adds that stop conditions are judged only on `HeroTurn`, gives the arrive-then-die example, and names the Travel auto-pickup path as the only `AutoStopped(Arrived)` → `RunEnded` sequence. This matches `GameSession.EvaluateAutomation` (RunEnded → `_auto = null; return null`), `AutoPickUp` (returns `TurnEngine.Advance` after `Execute`) and `StopAutomation` (emits before `Finish`, which adds `RunEnded` through `AnnounceRunEnd`).
- **F-2 — fixed.** IC-18 step ③ now applies only when the target existed and the Replace failed with an IOException or PlatformNotSupportedException, excluding UnauthorizedAccessException. The fallback steps are listed in order (delete any left-over .bak, Move target→.bak, Move tmp→target, delete .bak). Every other ①/② failure tries to delete the .tmp and then gives up with a `write` warning. This matches `FileSaveStore.Write`, including `if (!existed || e is UnauthorizedAccessException)`.
- **F-3 — fixed.** The warning kinds now list create, recover, read, write, delete, cleanup and rollback, which match every `Warn(...)` kind in FileSaveStore.cs. The text adds that a failed ③ cleanup gives only a `cleanup` warning and a failed rollback gives a `rollback` warning (the constructor restores the .bak). Both match `Write` and `RollBack`.
- **F-4 — fixed.** The text now says "쓰기는 .tmp를 지우려 한 뒤 포기". Every give-up path in `Write` calls `TryDelete(tmp)`.

## Warnings
### W-1 — ARCHITECTURE §8 FileSaveStore summary still states the broad ③ trigger (pre-existing, not changed by this task)
- **Where**: `Games/SpiritDepths/Docs/tech/ARCHITECTURE.md` line 247 ("③ ②가 `IOException`·`PlatformNotSupportedException`이면: …").
- **Problem**: This is the same over-broad wording that F-2 fixed in IC-18. The code takes the .bak path only when the target existed, the Replace failed and the exception was not UnauthorizedAccessException. The line also omits the `.tmp` delete on give-up. ARCH is a summary and IC-18 is the precise contract, and FileSaveStore is already implemented and tested, so no next task has to guess from it.
- **Impact**: Low. A reader who uses only ARCH could expect a fallback that never happens.
- **Fix**: In the next contract-sync task, align ARCH §8 with IC-18 lines 2460-2467 or point to them.

### Note for the Orchestrator (carried over, not a doc fault)
- AD-42 still has no row in `Docs/DECISIONS.md`.

## Summary
All round-1 findings are fixed and match the current code. The fix changed nothing else. Approved; W-1 can be folded into a later sync.
