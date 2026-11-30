# Review ORIGAMI-047 — v3 Core: 보스 밤·등불 기름·용·보스 기록 (round 3)

**Result: CHANGES_REQUESTED**

Base `06af5b8`. HEAD `589792a`. Earlier rounds: round 1 `67155a9`, round 2 `d14b31e`.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-047` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1040/1040 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff --stat d14b31e HEAD` | only `Tasks/ORIGAMI-047.json` changed (a developer note); no code changed |

The dispatch said the task was in REVIEW. The task file on this branch says `FIX_REQUIRED` (retry_count 1).

`file_scope` still does not include `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs`.

## Findings

### B-1 (blocking, AC-3) — `RunEndReason.Completed` still declared (carried from rounds 1 and 2)
- **Where:**
  - `Games/Origami/Unity/Assets/Game/Core/Economy/RunEndReason.cs:16` declares `Completed = 1`.
  - `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs:92` pins `"Completed=1"`.
- **Problem:** AC-3 (A3-9: delete `RunEndReason.Completed` and leave value 1 empty) is not met. The developer cannot fix it inside the current `file_scope`. The Orchestrator has not added the scope extension that rounds 1 and 2 asked for.
- **Impact:** the code and contract C-330 disagree. A v2 enum value stays on the public surface.
- **Fix:**
  1. Orchestrator: add `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Economy/EconomySurfaceTests.cs` to the ORIGAMI-047 `file_scope`.
  2. Developer: in one `ORIGAMI-047:` commit, delete the `Completed = 1` member and its doc comment, and change the pin to `"None=0", "Bankrupt=2", "QuotaFailed=3", "BossLost=4", "BossWon=5"`.
  3. Optionally assert `!Enum.IsDefined(typeof(RunEndReason), 1)`.
- **Process note:**
  - This is a scope blocker, not a developer defect, so it should not use up the developer's retry budget.
  - Do not re-dispatch review until the scope has been extended and the commit exists. A fourth round with no change will give the same result.

### Everything else
Everything else still holds as checked in rounds 1 and 2:
- C-355, C-350, C-371.
- The dragon and BOSS book values, recomputed against CONTENT §1 and §2.
- F-016 AC-01~10, F-012 AC-06, F-013 AC-01, A3-6.
- R-023 restore with oil and exact paper cost.
- The N-1 fix and its regression test.

There is no new Runtime code, so there is no new Unity compile risk.
