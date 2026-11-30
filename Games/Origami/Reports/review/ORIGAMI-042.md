# Review ORIGAMI-042 — v3 tech docs (round 1)

- Reviewer: code-reviewer · Branch: claude/serene-fermat-4bwjlo · Base: 8f087e6 · Reviewed: 6fc7615, 782c7ca
- **Result: CHANGES_REQUESTED**

## Gates
| Command | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-042` | OK (only `Docs/tech/*.md` + task file) |
| `verify_core.sh Origami` | PASS, 735/735 (docs-only change, as expected) |
| `check_meta.py Games/Origami/Unity` | OK |

## Acceptance criteria
| AC | Verdict | Evidence |
|---|---|---|
| 1 ARCHITECTURE v3 module map, dependency direction, v2 migration list | Pass | §15.1 map (Catalog/BookCatalog, Economy, Run, Endings, Story, Boss, Game, Book, Texts, Screens, Room), §15.2 acyclic graph (Run/Endings/Story do not reference Catalog, so T3 and T4 can run in parallel), §15.5 v2 → v3 table (every deletion has a replacement), §15.6 shims |
| 2 INTERFACE_CONTRACTS commands and rejection orders match GAME_RULES, cite R-/F- | Pass | C-350 table compared row by row with R-003/R-006/R-007/R-009/R-010/R-014/R-019/R-023/R-025/R-026: Interact (WrongMode incl. day-13 table/bed → UnknownTarget incl. door → SheetOnTable), OpenBook (→ UnknownBook → NotAvailable), BuyBook (WrongMode incl. Boss → UnknownBook incl. BOSS/null/"" → AlreadyOwned → NotEnoughMoney), TakeSheet (boss sheets, no money check in Boss), Finish/Discard, RestoreChapter (no RunEnded, WrongMode → NoRetry), BuyLampOil, StartBoss all match. Values match: quotas 30/100/260/610, book prices 0/30/60/100/200/200, boss 12 HP / 3 lamps / 9 (+2) sheets, saturation 100/60/30, popular-book table, endings, epilogue ≥ 300. Settlement order matches R-016 steps 1–4 (incl. no bankruptcy check after night 12, S3 then Bankrupt on 3rd night with 30). BossRules.Finish matches R-025 (TooWeak, clamped HP, 0 sheets on last hit → S10 + BossLost). Story text length re-measured from GAME_RULES: S1 80 + S3 20 + S4 45 + S5 26 + S7 21 + S8 42 + S9 72 + S10 23 + S11 10 = 339 |
| 3 DATA_STRUCTURE (books/models, run state, snapshot contents, StoryBeat, BossState, endings, 25-sequence encoding) | Pass | D-310..D-370. D-320 `RunData` = every R-023 item (day, money, sheets left, owned books, current book + per-book page, free-sheet/tutorial flags, all R-020 records except retry count, story log, lamp oil) + `HasSat`. HasSat is correctly added because R-001/R-023 require restore == replay. Boss/display/sheet/ending are scene state and always empty or null at snapshot time, so restoring them as "empty" is exact. Retry count and the last snapshot stay outside. D-312 encodes the sequences in per-book files with `BookAuthoring` primitives and explicit literal/formula/`repr` rules |
| 4 Implementation plan: exact file_scope T3..T13, T3∥T4 disjoint, order, test migration | **Partial** | T3 and T4 scopes are disjoint (checked path by path). Surface tests that the additive-only changes touch (`CatalogSurfaceTests`, `BookSurfaceTests`, `EconomySurfaceTests` for RunEndReason/RuleConstants/Pricing) are in the right scope. No other test reflects over those types or enum values (grepped `EnumIs`, `NamespaceHasOnly`, `Enum.GetValues`). All 65 files under `Tests/EditMode/Core` (listed myself) have an owner row in §15.9, and every deletion names its replacement. Problems: see F-1 and F-2 |
| 5 CODING_CONVENTION only where v3 needs it; Core stays netstandard2.1/C# 9, no UnityEngine | Pass | One namespace line plus the "v3 추가 규칙" section. The language and API rules are unchanged |

Implementability: every v2 name referenced exists in the current code (`BookLayout.*`, `BookPages.Get(int, IEnumerable<string>)`, `CoverInfo.PagePrice/Owned/Buyable`, `ContentsEntry.PagePrice/Owned`, `Pricing.SalePrice(int,Grade,bool)` / `(string,Grade,int)`, `RuleConstants.*`, `RunEndReason`, `RejectReason.UnknownModel` = 12, `Overlay`, `ScreenFlow.ToggleBook/AcknowledgeSettlement`, `Interaction.Nearest`, `RoomLayout.InteractPoint`, internal `ModelDefinition` and `RecognitionResult` constructors, `WorldPalette`, `NightLights`, `WorkshopRig`, `FakeBookHost`). The §15.6 shim consumers match a grep of `Scripts/` and `Tests/PlayMode/` (one nit, N-4). `Core.Build`/`Core.Tests` compile `Core/**/*.cs` by glob, so the new folders are picked up automatically.

## Findings

### F-1 (Medium, must fix): T11 scope cannot meet its own AC
- Location: ARCHITECTURE §15.8, row T11 (file_scope column), together with §15.5 row `Economy/Pricing.SalePrice(modelId, grade, day)` and §15.6 row `Pricing.SalePrice(string, Grade, int)`.
- Problem: T11's AC says "§15.6 shim 전부 삭제 (`grep -rn Obsolete G/Core` 0)". The `[Obsolete] Pricing.SalePrice(string, Grade, int)` shim lives in `G/Core/Economy/Pricing.cs`, and that file is not in T11's scope. T11 lists `RuleConstants.cs` but not `Pricing.cs`.
- Impact: The Orchestrator copies scopes verbatim. T11 will then either fail `check_scope` or leave the shim in place, which fails its AC.
- Fix: add `G/Core/Economy/Pricing.cs` to T11's file_scope. Also check every other §15.6 shim's file against T11's scope: all the others are covered.

### F-2 (Medium, must fix): v3 Core ACs of F-009 have no owning task
- Location: ARCHITECTURE §15.8 AC column (no F-009 reference anywhere in §15).
- Problem: F-009 v3 has Core ACs that depend on the 25-model catalogue: AC-01 (the v3 J table in CONTENT §4), AC-03 (all 25 states translated/rotated/mirrored = 1.0), and AC-07 (dragon as candidate vs not). None of T3..T13 lists them. T9 only covers AC-02 in substance ("25×25 일치도"). Also, F-003 AC-09 [Unity] (door "E: 편지 보기", day-13 table "E: 마지막 밤", no bed prompt) is not assigned to T11 or T12.
- Impact: Implementers write tests from the task AC ("작업 파일에 그대로"). These ACs would not be tested until T14 QA finds the gap, and that costs a fix cycle.
- Fix: add F-009 AC-01·AC-03·AC-07 to T9's AC (T9 already owns `CatalogCompleteTests`; AC-07 could also go to T6). Add F-003 AC-09 to T11 (door) and T12 (day-13 table → boss), or to whichever split you prefer.

### W-1 (Low): CatalogSurfaceTests owner chain includes T6, but T6 scope lacks it
- Location: §15.9 row `Catalog/CatalogSurfaceTests` "T3 → T5 → T6 → T11" vs §15.8 T6 scope.
- Impact: If T6 ever needs it, that is a scope violation. If T6 does not (BossBook is internal), the chain is wrong.
- Fix: drop T6 from the chain, or add the file to T6's scope.

### W-2 (Low): T5 can fix T4 defects but not T3 defects
- Location: §15.8 T5 scope. It allows `Run/`/`Endings/`/`Story/` for "T4 결함 수정만" but excludes `Catalog/BookCatalog.cs`, `BookDefinition.cs`, `BookIds.cs`, `Catalog/Books/`.
- Impact: A T3 defect found during the T5 switch-over needs a separate fix task.
- Fix: add the same "결함 수정만 — 공개 표면 변경 금지" allowance for the T3 Catalog files, or state explicitly that T3 defects go back to T3.

### W-3 (Low): F-016 AC-01's `cat` example has no named owner
- Location: C-355 note ("이 줄은 T9의 `CatalogCompleteTests` 또는 T7 뒤 시험에서 단언").
- Impact: T9's AC summary in §15.8 does not mention it, so it can be dropped.
- Fix: put "F-016 AC-01 요구 목록 cat/dog 예" into T9's AC text.

### W-4 (Low): MarginBeatId wording invites a T3 → T4 compile dependency
- Location: C-320 `BookDefinition.MarginBeatId` comment "(StoryBeatIds 값, …)".
- Impact: If T3 writes `StoryBeatIds.S4`, it references a T4 type, breaking the parallel build and the §15.2 rule that Catalog does not depend on Story.
- Fix: say "literal \"S4\"/\"S10\" (Catalog does not reference Story; T5 cross-test checks equality)", as is already done for `StoryBeat.TriggerBookId`.

### W-5 (Low): T7/T9 similarity bound stricter than F-009 AC-02
- Location: §15.8 T7 ("< 0.80") and T9 ("최대 < 0.80") vs F-009 AC-02 ("300쌍 모두 0.81 미만 — 문턱 0.80 + 계산 허용 오차").
- Impact: Exact C# values may differ from the grid by up to 0.01. A strict < 0.80 can fail where the spec allows it (CONTENT §4.1 max ≈ 0.772, so the risk is low).
- Fix: use "< 0.81 (F-009 AC-02)".

### N-1..N-4 (nits)
- N-1 §15.9 `Recognition/RecognizerTests`: "T5 시점 8종" should be 7 (B1 × 4 + dog + tulip + cicada; dragon arrives in T6).
- N-2 D-360 `Day(2, 0, {B1})` → total paper cost 20 cannot be reached on day 1 (6 sheets, first free, so at most 10). The invariant still holds and it is only a test start state, but a comment would avoid confusion.
- N-3 C-321: the v2 `Get(int, …)` sets `BookPage.BookId = B1` from T3 onward, while it still returns the 44-page v2 book until T5. Harmless, but worth one sentence.
- N-4 §15.6: the `OrigamiGame.OpenBook()` row lists `Scripts/Gameplay` as a consumer. Grep finds no Runtime call (only `ScreenFlow.ToggleBook` internally), so the shim is optional.

## Checklist
1. Spec/AC: AC 1, 2, 3, 5 met. AC 4 partially met (F-1, F-2).
2. Conventions: Core stays engine-free. New namespaces and the dependency direction are documented.
3. Module boundaries: acyclic. Run/Endings/Story are decoupled from Catalog so T3 and T4 can run in parallel.
4. Invalid states: argument-exception rules given for every new pure function, and reject = same snapshot reference.
5. Performance: 25 × 8 recognitions per Finish, and a state copy (not replay) for snapshots. Reasonable.
6. Abstractions: the shims are explicit, temporary, and have a planned deletion (T11).
7. Breakage risk: A3-2 additive-only rule plus the surface-test ownership keeps T3/T4 merges green. The §15.10 CI expectations are realistic.
8. Tests: the migration plan forbids silent deletion and names replacements. The gaps are F-2 and W-3.

## Required for re-review
F-1 and F-2. The W items are recommended.
