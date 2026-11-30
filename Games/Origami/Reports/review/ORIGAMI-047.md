# Review ORIGAMI-047 — v3 Core: 보스 밤·등불 기름·용·보스 기록 (round 2)

**Result: CHANGES_REQUESTED**

Base `06af5b8`. Commits reviewed: `6e85ea2` (implementation), `9c6b006` (notes), `3b31770` (fix r1: N-1). Round-1 report: commit `67155a9`.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-047` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1040/1040 (1039 + new N-1 regression test) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |

Task state when I picked it up: `IN_PROGRESS`. The developer left it there on purpose because B-1 is still open.

## Round-1 findings status
| ID | Status | Evidence |
|---|---|---|
| B-1 (AC-3: delete `RunEndReason.Completed`) | **OPEN** | `Core/Economy/RunEndReason.cs:15` still declares `Completed = 1`. `file_scope` still lacks `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs`, which pins `"Completed=1"` (line 92). The developer correctly did not edit outside scope. |
| N-1 (boss-eve hint flag on a rejected StartBoss) | **fixed** | `ScreenFlow.StartBoss()` now sets `_bossEveTableUsed` only when `r.Accepted`, and the flag is still reset on Restore and NewRun (lines 386 and 429). The regression test `BossFlowTests.N1_RejectedStartBoss_KeepsTheBossEveHint` goes to the counter, gets WrongMode, returns to Walking and asserts that the hint is visible. The test is meaningful: it would fail on the old code. |
| N-2 (info) | unchanged, no action | — |

## Findings

### B-1 (blocking, AC-3) — `RunEndReason.Completed` still declared (carried from round 1)
- **Where:** `Games/Origami/Unity/Assets/Game/Core/Economy/RunEndReason.cs:10-16`. The last reference is `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs:92`.
- **Problem:** AC-3 (A3-9 / C-330 `[T5 삭제]`) is not met. The fix depends on the Orchestrator, not the developer: the scope extension asked for in round 1 has not been made.
- **Impact:** the contract and the code disagree. The v2 value stays public, so old tests could pass by accident.
- **Fix:**
  1. Orchestrator: add `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs` to the ORIGAMI-047 `file_scope`.
  2. Developer: delete `Completed = 1` and the `"Completed=1"` pin in one `ORIGAMI-047:` commit. Optionally assert `!Enum.IsDefined(typeof(RunEndReason), 1)`.
- **Retry budget:** the task is at retry_count 1. If B-1 comes back again only because of scope, the Orchestrator should not count it as a developer failure.

### No new findings
The only code change since round 1 is the N-1 fix (`ScreenFlow.cs`, 4 lines) and its test.
- The change is Core-only, with no public surface change, so there is no Unity compile risk.
- Everything else was checked in round 1 and still holds: C-355/C-350/C-371, the dragon and BOSS book values recomputed against CONTENT §1/§2, F-016 AC-01~10, F-012 AC-06, F-013 AC-01, A3-6, and R-023 with oil.

## Required for re-review
1. Orchestrator extends `file_scope` (above).
2. Developer deletes the member and the pin, then reruns `verify_core.sh`.
