# Review ORIGAMI-042 — v3 tech docs (round 2)

- Reviewer: code-reviewer · Branch: claude/serene-fermat-4bwjlo · Base: 8f087e6 · Reviewed: 6fc7615, c832adf (fix pass 1)
- **Result: APPROVED_WITH_WARNINGS**

## Gates
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-042` | OK |
| `verify_core.sh Origami` | PASS, 735/735 (docs-only change) |
| `check_meta.py Games/Origami/Unity` | OK |

## Round 1 items
| Item | Status | Evidence (c832adf) |
|---|---|---|
| F-1 T11 scope missing `Pricing.cs` | Fixed | §15.8 T11 scope now includes `G/Core/Economy/Pricing.cs`. Every §15.6 shim file is in T11's scope: OrigamiGame, GameSnapshot, ScreenFlow, BookLayout, BookPages, CoverInfo, ContentsEntry, RuleConstants, Pricing |
| F-2 F-009 / F-003 AC-09 had no owner | Fixed | T9 AC now lists F-009 AC-01, AC-02 (< 0.81), AC-03 and AC-07. T11 owns the door and the day-13 prompts of F-003 AC-09. T12 owns day-13 table E → boss |
| W-1 CatalogSurfaceTests chain | Fixed | §15.9 chain is now T3 → T5 → T11 |
| W-2 T5 cannot fix T3 defects | Mostly fixed | T5 may now fix defects in BookIds, BookDefinition, BookCatalog and Books/Book1.cs (no public-surface change). See N-2 |
| W-3 F-016 AC-01 cat example owner | Fixed | Named in T9 AC and in the C-355 note |
| W-4 MarginBeatId wording | Fixed | C-320 says literal "S4"/"S10" and "StoryBeatIds 쓰지 말 것" |
| W-5 similarity bound | Fixed in §15.8 | T7 and T9 use < 0.81. D-312 still says < 0.80 (N-1) |
| N-1..N-4 | Fixed | RecognizerTests now "7종". D-360 comment added. C-321 BookId note added. §15.6 OpenBook() is marked optional, with no Runtime consumer |

## Acceptance criteria (re-checked at c832adf)
| AC | Verdict | Evidence |
|---|---|---|
| 1 Module map, dependency direction, v2 migration list | Pass | §15.1–§15.5. Run/Endings/Story do not depend on Catalog. Acyclic |
| 2 Contracts and rejection orders = GAME_RULES, with R-/F- citations | Pass | C-350 compared row by row with R-003, R-006, R-009, R-010, R-014, R-019, R-023, R-025 and R-026 (details below). C-331 `Settle` matches R-016 steps 1–4 and R-022 (Q paid when money = Q, failed stays on the same day, day 12 → 13 with no bankruptcy check). C-355 `BossRules` matches R-025: Hp clamped at 0, the last hit with 0 sheets gives Dragon + S10 + Lost, dragon ★1 → TooWeak, the defeat check runs after every non-winning turn. Values match: quotas 30/100/260/610, boss 12/3/9(+2), saturation 100/60/30, lamp oil 100 |
| 3 Data structures incl. exact snapshot contents | Pass (with W-1) | See "Snapshot vs R-023 / F-015" below |
| 4 Exact scopes T3..T13, T3∥T4 disjoint, order, test migration | Pass | See "Scopes" and "Test migration" below |
| 5 CODING_CONVENTION only where v3 needs it | Pass | One namespace line plus the "v3 추가 규칙" section. Language and API rules unchanged |

### Rejection orders checked (C-350 vs GAME_RULES)
- `Interact`: WrongMode (≠ Walking, or day 13 with table/bed) → UnknownTarget (door/null/"") → SheetOnTable (bed). Matches R-003 and R-019.
- `OpenBook`: WrongMode → UnknownBook (not B1..B6/BOSS, "" included, null = current book) → NotAvailable (BOSS outside phase 2). Matches R-010.
- `BuyBook`: WrongMode (book not visible, or Boss) → UnknownBook (BOSS, null, "") → AlreadyOwned (B1) → NotEnoughMoney. Allowed on day 13. Matches R-014.
- `TakeSheet`: SheetOnTable → NoSheetsLeft (per mode) → NotEnoughMoney (Seated only). Matches R-006.
- `Finish`/`Discard`: Seated or Boss → NoSheet → NoFolds. Matches R-009.
- `RestoreChapter`: no RunEnded check, WrongMode → NoRetry (BossWon). Matches R-023.
- `BuyLampOil`: WrongMode (≠ Counter, or day ≠ 13) → AlreadyOwned → NotEnoughMoney. Matches R-026.
- `StartBoss`: WrongMode (≠ Walking, day ≠ 13, or already started). Matches R-025.
- `TurnPage` on an unowned book always gives 0. Matches R-010.

### Snapshot vs R-023 / F-015
- D-320 `RunData` covers every R-023 item: day, money, sheets left, owned books, current book, page per book, free sheet, tutorial finished, all R-020 records except retry count (boss records are always empty at snapshot time), story log and lamp oil. It also adds `HasSat`, which restore == replay needs.
- Scene state (mode, book open, sheet, display, boss, ending) has a fixed value at every snapshot point and is reset to that value. Retry count, the last snapshot and its chapter stay outside the snapshot.
- Snapshot points (C-350 step 3 + `IsSnapshotMorning` {1, 4, 7, 10, 13}) come after the morning story, are skipped on a bankrupt morning, and the 13 snapshot is taken before oil.
- F-015 AC-04 holds because the story log is in `RunData` and restore fires no beats. F-012 AC-03..AC-07 are expressible.

### Scopes
- T3 = Catalog/{BookIds, BookDefinition, BookCatalog, BookPageKind, ModelIds, ModelDefinition}.cs, Catalog/Books/, Book/ and 5 named GT files.
- T4 = Economy/{RuleConstants, Pricing, RunEndReason}.cs, Run/, Endings/, Story/ and the GT Economy surface, SaturationPricing, Run, Endings and Story tests.
- No path in one scope is a prefix of a path in the other, so the two are disjoint.
- Additive-only is safe for existing tests. The only reflective tests over the touched types are `CatalogSurfaceTests` (BookPageKind enum, Catalog namespace list), `BookSurfaceTests` and `EconomySurfaceTests` (RunEndReason enum, RuleConstants, Economy namespace list). All are inside the owning scope. No other `typeof(ModelIds|RuleConstants|BookPage|ModelDefinition|Pricing)` or Enum.GetValues over those types exists in GT. `SalesCounts` (a new public Economy type) is T5, not T4, so the Economy NamespaceHasOnly list does not break during T4.
- Other parallel sets are disjoint: T6∥T7∥T8∥T10, and T13 against T10/T11.

### Test migration
I listed all 65 files under `Tests/EditMode/Core` myself. Every one has a row in §15.9:
- Folding: 11 files.
- Recognition: 4.
- Catalog: 4.
- Book: 2.
- Economy: 4.
- Game: 11.
- Qa: 15.
- Room: 3.
- Screens: 4.
- Texts: 3.
- Tutorial: 3.
- GameInfoTests: 1.

"Keep" files that touch the catalog were checked:
- `Qa/FoldingSpecQaTests` passes `V2SpecBook.Ids` as candidates (exact match, no tie).
- `Tutorial/PlaneGuideTests` uses `Find(plane)`.
- `Qa/ContractDocsV2QaTests` uses `new OrigamiGame()` + Sit/Take.

All of them are under T5's scope (GT/Qa/, GT/Tutorial/) if something breaks. Every deletion names a replacement or "규칙 삭제".

### Implementability
- The names referenced in the current code exist: `RunEndReason {None, Completed, Bankrupt}`, `Pricing.SalePrice(int, Grade, bool)` / `(string, Grade, int)`, `InteractTargets.IsValid/All`, the `BookPageKind` 5 values, `SurfaceAssert.NamespaceHasOnly/EnumIs`, and the Book/Catalog/Economy files.
- Round-1 checks of the Runtime shim consumers still hold.

## Findings

### W-1 (Medium, fix before T5 is dispatched): D-320 restore test scenario contradicts R-023
- Location: DATA_STRUCTURE.md D-320, last bullet ("…4일 아침까지 진행 → 9일 밤 실패 → `RestoreChapter` 값 = 같은 명령 열을 새 게임에 4일 아침까지 다시 적용한 값").
- Problem: The run passes the 7일 morning, where a new chapter-3 snapshot replaces the 4일 one (R-023, C-350 step 3). A 9일 night failure therefore restores to 7일 morning, not 4일 (R-023: "9일 밤 할당량 실패 → 7일 아침").
- Impact: This is the A3-4 "restore = replay" test that T5's AC points to. Written as stated, it fails against a correct implementation, or it pushes the implementer to restore the wrong snapshot. Expect at least one wasted fix or escalation cycle. GAME_RULES is declared canonical (§15 header), so a wrong implementation is unlikely, which is why this is not blocking.
- Fix: Use "4일 아침까지 → 6일 밤 QuotaFailed → `RestoreChapter` = 4일 아침까지 다시 적용한 값" (same shape as F-012 AC-04), or "7일 아침까지 → 9일 밤 실패 → 7일 아침까지 다시 적용". The Orchestrator can do this with a one-line architect fix or by writing the corrected scenario into T5's task acceptance text (the task file is Orchestrator-owned).

### N-1 (nit): D-312 test item 5 still says "< 0.80"
- Location: DATA_STRUCTURE.md D-312, the "시험" bullet, item 5.
- Problem: It says "< 0.80". §15.8 T7/T9 now say < 0.81 (F-009 AC-02).
- Fix: Use the same bound as §15.8.

### N-2 (nit): T5's "T3 defect" allowance omits some T3 files
- Location: §15.8 T5 scope.
- Problem: The allowance lists Book1.cs but not `Books/Book3.cs`, `Books/Book6.cs` (dog/tulip/cicada from T3), `Books/BookAuthoring.cs`, `ModelIds.cs` or `BookPageKind.cs`.
- Impact: Low. T7 and T9 own Book3/Book6 later, and the BookAuthoring API is frozen by D-312.
- Fix: State "other T3 defects go back to T3", or extend the list.

## Checklist
1. Spec/AC: All five ACs met. W-1 is a wrong example sentence, not a missing contract.
2. Conventions: Core stays engine-free (C# 9, netstandard2.1). The dependency rules are documented and checkable by `using` lists.
3. Boundaries: Acyclic. Catalog and Run/Endings/Story are decoupled, which is what lets T3 and T4 run in parallel.
4. Invalid states: Argument exceptions are specified for every pure function. A rejection keeps the same snapshot reference and has empty Beats.
5. Performance: Snapshot by state copy (about 20 fields). About 25 × 8 recognitions per Finish, with a QA measurement planned.
6. Abstractions: The shims are temporary, use one `[Obsolete]` format, and have a deletion owner (T11) whose scope covers every shim file.
7. Breakage risk: Additive-only T3/T4 plus surface-test ownership keeps merges green. The §15.10 CI expectations are explicit.
8. Tests: The migration covers all 65 files, there is no silent deletion, and the replacements are named. W-1 should be corrected in the restore test.
