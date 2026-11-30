# Review — ORIGAMI-043 (round 1)

- Commits: `2201471` (docs fix), `b4b3dc1` (set REVIEW). Base `62123144`.
- Changed: `Games/Origami/Docs/tech/ARCHITECTURE.md` (+5/-5), `Games/Origami/Docs/tech/DATA_STRUCTURE.md` (+3/-3).
- **Result: APPROVED_WITH_WARNINGS**

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-043` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |

## Acceptance criteria
| AC | Verdict | Evidence |
|---|---|---|
| BUG-042-1 D-320 restore scenario | Pass | The D-320 last bullet now says: reach the 4일 morning, then 6일 night QuotaFailed with no sales (same shape as F-012 AC-04), restore = replay to the 4일 morning. It also adds an overwrite check: pay the 6일 quota, reach the 7일 morning, fail on the 9일 night, restore = replay to the 7일 morning. Both match GAME_RULES R-023 (snapshots on the 4/7/10일 mornings, the last snapshot wins, example "9일 밤 할당량 실패 → 7일 아침"). |
| BUG-042-2 T3 creates every book file | Pass | The §15.8 T3 AC now says T3 creates `Book1.cs`..`Book6.cs`, `BossBook.cs` and `BookAuthoring.cs`. Books with no models are empty lists. `BookCatalog` only reads these files, and T6/T7/T8/T9 do not touch `BookCatalog.cs`. This is consistent with the T6..T9 scopes, which list only their own book files. D-312 says the same. |
| BUG-042-3 shim consumers | Pass | The §15.6 `BookLayout` row adds PlayMode `Book/DiagramRasterTests` (`PageCount`). The `BookPages.Get` row adds `DiagramRasterTests`. The `BuyPage` row adds PlayMode `Audio/SoundBoardTests` (`Flow.BuyPage`). Checked by grep (SoundBoardTests:345/348/411, DiagramRasterTests:52/150/160/208). |
| N-1 D-312 bound | Pass | D-312 test item 5 now says "< 0.81" (F-009 AC-02 test tolerance, same as §15.8 T7/T9). It notes that the content target < 0.80 belongs to D15 and `balance_check.py`. This is consistent with FEATURE_SPECS F-009 AC-02. |
| N-2 T5 T3-defect allowance | Pass | T5 scope now covers `BookIds`, `BookDefinition`, `BookCatalog`, `BookPageKind`, `ModelIds` and the whole `Books/` folder (`ModelDefinition` and `Core/Book/` were already in scope). The constraint is kept: no public-surface or `BookAuthoring` API change and no new models. |

Add-only rule A3-2: not applicable (docs only). No code or test files were changed.

## Findings
### W-1 (Low): §15.6 consumer column still misses two PlayMode uses of `BookLayout`
- Location: `Games/Origami/Docs/tech/ARCHITECTURE.md` §15.6, `BookLayout` row, "소비자" column.
- Problem: grep finds two more consumers of the `BookLayout` shim that are not listed:
  - `Unity/Assets/Game/Tests/PlayMode/Book/BookPanelTests.cs:289` uses `BookLayout.PageCount`.
  - `Unity/Assets/Game/Tests/PlayMode/Book/FakeBookHost.cs:24` uses `BookLayout.ClampToSpread`. FakeBookHost is listed only in the `BuyPage` row.
- Impact: low. Compile is not affected because the shims exist. Both files are inside T10's `PlayMode/Book/` scope. Still, T10 or T11 could miss them when driving shim references to 0.
- Fix: add PlayMode `Book/BookPanelTests` (`PageCount`) and `FakeBookHost` (`ClampToSpread`) to the `BookLayout` row. This can be done in a later architect touch-up or in T10's AC. It does not block T3, T4 or T5.

### Note: D-320 scenario precondition
- The new scenario relies on money at the 4일 morning being < 100 after "buy 2 books", so that a no-sales 6일 night fails. This holds in the F-012 AC-04 run (money 12). When T5 builds the test, it should assert the QuotaFailed reason before restoring. No doc change needed.

## Checklist
1. Spec/AC: all 5 ACs met. 2. Conventions: docs only, owned by the architect. 3. Boundaries: in scope. 4–5. Not applicable.
6. No duplication. The book-file rule now appears in both D-312 and §15.8 T3, and the two cross-reference each other. 7. Nothing broken: verify_core 735/735. 8. Docs-only task, no tests expected.
