# Review ORIGAMI-047 — v3 Core: 보스 밤·등불 기름·용·보스 기록 (round 4)

**Result: APPROVED**

Base `06af5b8`. HEAD `15bc658`.
- Fix commit: `c5e4f8f`.
- Main merge: `0165a35` (orchestrator).
- Scope extension: `4a17296` (orchestrator).
- Earlier rounds: r1 `67155a9`, r2 `d14b31e`, r3 `a89c93b`.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-047` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 1093/1093 (was 1040 before the main merge) |
| `dotnet build Games/Origami/Core.Tests` | 0 CS0618 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `grep RunEndReason.Completed` over `Unity/Assets/Game` | no hits; only `(RunEndReason)1` in `EndingRulesTests.cs:112` (out-of-range throw test) |

## Resolved
### B-1 (AC-3, A3-9) — resolved
- `Core/Economy/RunEndReason.cs`: the `Completed = 1` member and its doc comment are deleted. Value 1 is left empty, and the summary comment says so.
- `GT/Economy/EconomySurfaceTests.cs` `RunEndReason_Values`:
  - pins `None=0, Bankrupt=2, QuotaFailed=3, BossLost=4, BossWon=5`;
  - asserts `!Enum.IsDefined(typeof(RunEndReason), 1)`.
- `EconomySurfaceTests.cs` is now in `file_scope` (`4a17296`). The member and its pin were changed in one commit, as requested.
- No Runtime (`Scripts/`) code names `Completed`, so this adds no Unity compile risk.

### AC-5 / 048 review F-1 — `GT/Game/F007F008BookTests.cs:49-58`
- The test now expects B3 page 2 = `CoverPage(ModelIds.Rabbit)`.
- This matches CONTENT §3.1: the B3 「동물 얼굴」 row is `rabbit 2, fox 8, cat 14, dog 20`. It also matches the merged `Book3.cs` order (rabbit, fox, cat, dog).
- The test passes.

### Extra — `GT/Boss/BossRulesTests.cs:87-89`
- Adds the literal F-016 AC-01 example `{house 3, plane 3, cat 5, dog 5, tulip 1} → [cat, dog, plane, house]`. This is now possible because cat (B2) and dog (B3) are in the catalogue.
- The older equivalent-property case is kept.
- Correct.

## Regression after the main merge (048/049/051)
- `git diff a89c93b 0165a35` changes, under Core and Tests, only:
  - `Catalog/Books/Book2..5.cs` and their new catalog tests (owned by 048/049);
  - PlayMode tests (owned by 051).
- The merge changed no ORIGAMI-047-owned file (`Core/Boss`, `Core/Game`, `Core/Screens`, `Core/Texts`, `BossBook.cs`, or their tests).
- The full Core suite is green, including all of `GT/Boss`, `GT/Game`, `GT/Screens`, `GT/Texts` and `GT/Qa`.

## Previously approved items (re-confirmed, unchanged code, tests green)
- C-355, C-350 (boss commands), C-371 (boss keys).
- Dragon (CONTENT §2, 8 moves, exact values) and the BOSS book (12 pages, 0 memo, 2 covers).
- F-016 AC-01~AC-10 (AC-10 is the R-023 restore with `TotalOilCost`, `LampOil` and exact `TotalPaperCost`).
- F-008 AC-05.
- F-012 AC-01~02 and AC-06 (NoRetry).
- F-013 AC-01 boss text.
- F-015 AC-05.
- A boss completion or discard does not change the completed, sold or failed counts. Boss paper is not tutorial paper (A3-6).
- The N-1 fix and its regression test.

## Findings
None.

Unity verification still needed: `unity-compile` must be checked by the `unity` CI workflow (QA).
