# QA — ORIGAMI-043 (v3 tech docs fix)

- Branch `claude/serene-fermat-4bwjlo`. Commits checked: `2201471` (docs), `b4b3dc1`, review `d12d64c`. Base `62123144`.
- Changed: `Docs/tech/ARCHITECTURE.md`, `Docs/tech/DATA_STRUCTURE.md` (docs only). Verification items: `review` (pass).
- **Result: PASS** (COMPLETED)

## Commands
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS, 735/735 (0 failed) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff 62123144 2201471 --stat` | only the two Docs/tech files |

## Acceptance criteria
| AC | Verdict | Evidence (recomputed independently) |
|---|---|---|
| BUG-042-1 D-320 restore scenario follows R-023 | Pass | GAME_RULES R-023 snapshots at 1-day (NewRun) and 4/7/10-day mornings; last snapshot wins; example "9일 밤 할당량 실패 → 7일 아침". DATA_STRUCTURE D-320 (line 389) now: progress to the 4일 morning → (no sales) 6일 night QuotaFailed → restore = replay to the 4일 morning (last snapshot = 4일, correct). Overwrite check: pay the 6일 quota → 7일 morning → 9일 night failure → restore = 7일 morning (correct). The shape matches FEATURE_SPECS F-012 AC-04 (4일 money 12, `Night`×3, 12 < 100 → QuotaFailed). The old wrong "9일 밤 실패 → 4일" text is gone: grep of `9일 밤` in Docs/tech finds only the new line. |
| BUG-042-2 T3 creates all book files, BookCatalog only reads | Pass | ARCHITECTURE §15.8 T3 row (line 701) states T3 creates `Book1.cs`..`Book6.cs`, `BossBook.cs` and `BookAuthoring.cs`. Books with no models are empty lists. `BookCatalog` only reads them, and T6/T7/T8/T9 do not touch `BookCatalog.cs`. Cross-check: the T6 scope has only `Books/BossBook.cs`, T7 only `Book2/3.cs`, T8 only `Book4/5.cs`, T9 only `Book6.cs`. None of them has `BookCatalog.cs`. D-312 states the same rule. |
| BUG-042-3 §15.6 shim consumers | Pass | `BookLayout` row adds PlayMode `Book/DiagramRasterTests` (`PageCount`). Grep: DiagramRasterTests.cs:208 `BookLayout.PageCount`. `BookPages.Get` row adds DiagramRasterTests (grep :52/:150/:160). `BuyPage` row adds PlayMode `Audio/SoundBoardTests` (`Flow.BuyPage`) (grep :345/:348/:411). |
| N-1 D-312 threshold < 0.81 | Pass | D-312 test item 5 = "< 0.81". This matches FEATURE_SPECS F-009 AC-02 ("300쌍 모두 0.81 미만") and the §15.8 T7 and T9 rows (both "< 0.81"). The text also explains that the content target 0.80 is checked by `balance_check.py`. |
| N-2 T5 T3-defect allowance lists every T3 file | Pass | T3 scope = BookIds, BookDefinition, BookCatalog, BookPageKind, ModelIds, ModelDefinition, `Books/`, `Core/Book/`. The T5 scope now includes all of these: BookIds, BookDefinition, BookCatalog, BookPageKind, ModelIds, `Books/` (whole folder), plus ModelDefinition and `G/Core/Book/`, which were already in scope. The "no public surface / BookAuthoring API change, no new models" constraint is kept. |

## Bugs
None at Critical/High/Medium.

### BUG-043-1 (Low): §15.6 `BookLayout` consumer list is still incomplete (confirms review W-1)
- Affected: ARCHITECTURE §15.6, `BookLayout` row, consumer column.
- Preconditions: current tree at `d12d64c`.
- Steps: `grep -rn "BookLayout\." Games/Origami/Unity/Assets/Game/Tests/PlayMode`.
- Expected: every consumer is listed.
- Actual: `Book/BookPanelTests.cs:289` (`BookLayout.PageCount`) and `Book/FakeBookHost.cs:24` (`BookLayout.ClampToSpread`) are not in the `BookLayout` row. FakeBookHost appears only in the `BuyPage` row.
- Impact: none on compile (shims stay). Both files are inside T10's `PlayMode/Book/` scope. Fix in a later architect touch-up or in the T10 AC. This was outside this task's ACs: AC-3 named only SoundBoardTests and DiagramRasterTests.
- Reproducibility: always.

## Tests added
None. This task changes docs only, and there is no code behaviour to test.

## Untested areas
- The D-320 scenarios are spec text. They are executed only when T5 writes the test. T5 should assert the QuotaFailed reason before restoring (review note).
