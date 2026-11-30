# QA ORIGAMI-042 — v3 tech docs (book catalogue, quotas, snapshots, story, boss, endings)

- QA: qa-engineer · Branch: claude/serene-fermat-4bwjlo · Base 8f087e6 · Checked at HEAD 6519251 (docs c832adf)
- Inputs: AGENTS.md, Tasks/ORIGAMI-042.json, Reports/review/ORIGAMI-042.md (round 2 APPROVED_WITH_WARNINGS), GAME_RULES v3, FEATURE_SPECS v3, Docs/tech/*.md
- **Result: PASS (one Medium doc defect, BUG-042-1, to fix before T5 is dispatched)** → status COMPLETED

## Gates (run by QA)
| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | PASS, 735/735, 0 failed (docs-only change) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-042` | OK |
| `git diff --stat 8f087e6 HEAD` | only `Docs/tech/*.md`, the review report and the task file changed |

## Acceptance criteria
| AC | Verdict | Evidence |
|---|---|---|
| 1 ARCHITECTURE v3 module map, dependency direction, v2 migration list | Pass | §15.1 lists Catalog/BookCatalog, Economy (saturation and popular book), Run (quota, NightRules), Endings, Story, Boss and Game (`RunData` snapshot, `RestoreChapter`). §15.2 graph is acyclic, and Run/Endings/Story do not reference Catalog. §15.5 gives a replacement for every v2 item |
| 2 Contracts and rejection orders match GAME_RULES, with R-/F- ids cited | Pass | 14 rules and 10 F- ACs traced below. Every C-3xx heading cites its R-/F- ids |
| 3 Data structures (books/models, run state, exact snapshot, story, boss, endings, 25 sequences) | Pass, with BUG-042-1 | D-310..D-370. Snapshot fields match the R-023 list. D-312 encodes the 25 sequences (per-book files, `BookAuthoring`, literal and expression rules, cup `repr` literals). The D-320 restore-test sentence is wrong (BUG-042-1) |
| 4 Exact scopes T3..T13, no overlap for parallel pairs, order, test migration | Pass | See "Scopes" and "Test migration" |
| 5 CODING_CONVENTION changed only where v3 needs it; Core stays netstandard2.1 / C# 9 / no UnityEngine | Pass | The diff changes one namespace line and adds the "v3 추가 규칙" section. The language and API line (C# 9, netstandard2.1, no `UnityEngine`) is unchanged |

## Rules and ACs traced against the contracts (independent of the review)
| Rule / AC | Contract / data | Result |
|---|---|---|
| R-003 (13일 table/bed → WrongMode; bookshelf and counter allowed) | C-350 `Interact`: WrongMode(≠ Walking, or 13일 ∧ t ∈ {table, bed}) | Exact |
| R-006 TakeSheet order, boss sheet free | C-350 `TakeSheet` (NotEnoughMoney only when Seated, paid sheet and money < 2) | Exact |
| R-010 OpenBook order, unowned book TurnPage → 0, BOSS hidden after the boss | C-350 `OpenBook`, `TurnPage` ("읽을 수 있는 책" includes boss in progress) | Exact |
| R-014 BuyBook order, allowed on day 13 | C-350 `BuyBook`, `BookIds.IsShelfBook` | Exact |
| R-015 price formula, popular table, 13일 none | C-331 `NightRules.Price`, D-314, `PopularBookId(13)` = null. Example plane ★3 on day 1: floor(6·150·150/10000) = 13 → 7 → 3 | Exact |
| R-016 settlement steps 1–4 | C-331 `Settle` + C-350 "정산" 1–4. No bankruptcy check after day 12. On a bankrupt morning there is no morning beat and no snapshot (else branch only) | Exact |
| R-017 bankruptcy | `Settle` step 4: m < PaperCost; NextDay = day + 1 | Exact |
| R-018 ending priority and epilogue | C-335 `EndingRules.Evaluate`, D-335 | Exact |
| R-019 general rejection, door → UnknownTarget | C-350 header + `InteractTargets.Door` not in `All` | Exact |
| R-020 money invariant | C-350 invariants, D-320, D-360 x-formula | Exact |
| R-022 quota | `QuotaOn` / `NextQuota` / D-315; Failed keeps money (MoneyAfter = m) | Exact |
| R-023 snapshot contents, points, RestoreChapter order | D-320 tables, C-331 `IsSnapshotMorning`, C-350 `RestoreChapter` (no RunEnded check, WrongMode → NoRetry) | Exact, except the D-320 test sentence (BUG-042-1) |
| R-024 beats once, table order, S4 on first visibility, restore fires none | C-340 `Fire`, D-340, C-350 Interact(bookshelf)/OpenBook | Exact |
| R-025 boss start, demands, phases, defeat check | C-355 `BossRules`. The defeat check runs after every non-winning turn, so the last hit with 0 sheets gives Dragon + S10 + Lost | Exact |
| R-026 lamp oil | C-350 `BuyLampOil`: WrongMode(≠ Counter ∨ Day ≠ 13) → AlreadyOwned → NotEnoughMoney | Exact |
| F-001 AC-08, AC-09, AC-11 | Traced: AC-09 gives Paid + Bankrupt on day 4 with Beats [S3] and the last snapshot still chapter 1. AC-11 gives day 13, Beats [S8] and the 13 snapshot | Expressible |
| F-012 AC-04, AC-06 | Restore and replay comparison by reflection; a second `RestoreChapter` is rejected with WrongMode | Expressible |
| F-016 AC-01, AC-04, AC-08, AC-10 | AC-04 walked step by step through `BossRules.Finish` (Miss, Hit 9, Hit ★2 → 7, Miss, dragon in phase 1 → crumpled → Lost, 3 lamps lost). AC-10: the Eve snapshot is taken before oil, so the restore has no oil | Expressible |

## Scopes (T3..T13)
- All existing paths in the scopes resolve. Checked on disk: `Scripts/Gameplay/{BookHostAdapter,OrigamiApp,WorkshopView}.cs`, `Scripts/UI/OrigamiGui.cs`, `Scripts/Systems/{NightLights,ShotPoses}.cs`, `Scripts/Audio/SoundBoard.cs`, `Tests/PlayMode/{Book,World,Workshop,Audio,AudioSet}/`, `Tests/PlayMode/Render/EditorShotTourTests.cs`, `Core/GameInfo.cs`, and every shim file in T11 (OrigamiGame, GameSnapshot, ScreenFlow, BookLayout, BookPages, CoverInfo, ContentsEntry, RuleConstants, Pricing).
- Planned (new) paths: `Core/{Run,Endings,Story,Boss}/`, `Core/Catalog/Books/*`, `GT/{Run,Endings,Story,Boss}/`, `Tests/PlayMode/Boss/`, `Scripts/Boss/`.
- T3 and T4 are disjoint: T3 owns only Catalog/Book files and GT/Catalog and GT/Book tests; T4 owns only Economy, Run, Endings and Story. Neither scope contains a prefix of the other.
- Additive-only is safe. `RunEndReason` gains values 3–5. The only existing test over undefined values, `EndingRulesTests` `(RunEndReason)7`, still throws. `Enum.GetValues` over `RejectReason` (in `GameTextsTests` and `TextsV2SpecQaTests`) is not touched until T5.
- The other parallel sets do not overlap: T6 ∥ T7 ∥ T8 ∥ T10, and T13 ∥ T10/T11.

## Test migration
- I listed all 65 `.cs` files under `Tests/EditMode/Core` and matched each one to a row in §15.9. Counts: Folding 11, Recognition 4, Catalog 4, Book 2, Economy 4, Game 11, Qa 15, Room 3, Screens 4, Texts 3, Tutorial 3, GameInfoTests 1. None is missing.
- Each of the 5 deletions (BookLayoutTests, BookPagesTests, EndingRulesTests, WorkshopEconomyRunQaTests, WorkshopFuzzQaTests) names a replacement test or a "규칙 삭제" entry plus a T14 follow-up.

## Bugs
### BUG-042-1 (Medium) — D-320 restore-test scenario contradicts R-023
- Feature: DATA_STRUCTURE D-320, last bullet (the A3-4 "restore = replay" test that T5's AC points to).
- Precondition: T5 implements `R023_RestoreEqualsReplay` exactly as written.
- Steps: play to the 4일 morning → keep playing to a 9일 night quota failure → `RestoreChapter` → compare with a replay to the 4일 morning.
- Expected (R-023 and C-350 step 3): the 7일 morning snapshot has replaced the 4일 one, so the restore lands on 7일 morning ("9일 밤 할당량 실패 → 7일 아침").
- Actual (doc text): "4일 아침까지 진행 → 9일 밤 실패 → `RestoreChapter` 값 = … 4일 아침까지 다시 적용한 값".
- Evidence: `grep -n "9일 밤 실패" Games/Origami/Docs/tech/DATA_STRUCTURE.md`, compared with GAME_RULES R-023 "기대 동작".
- Reproducibility: always (document text). This is the reviewer's W-1, still unfixed at HEAD.
- Fix: "6일 밤 QuotaFailed → 4일 아침" (same shape as F-012 AC-04), or "7일 아침까지 → 9일 밤 실패 → 7일 아침". Either a one-line architect fix or a correction in T5's acceptance text.

### BUG-042-2 (Low) — who creates the empty Book2/4/5 and BossBook files is implicit
- Problem: T6 owns `Books/BossBook.cs` but not `BookCatalog.cs`, and T7/T8 own only `Book2..5.cs`. That works only if T3 creates every book file (Book1..Book6 and BossBook, empty where there are no models) and wires them into `BookCatalog`. C-320 says "B2·B4·B5·BOSS = 빈 목록" at T3, but the T3 AC does not say these files must exist.
- Impact: if T3 defines the BOSS/B2 data inline in `BookCatalog.cs`, T6/T7/T8 would need a file outside their scope.
- Fix: add "T3 creates Book1..Book6.cs and BossBook.cs and `BookCatalog` reads them" to T3's task acceptance text.

### BUG-042-3 (Low) — §15.6 shim consumer column is incomplete
- Missing consumers: PlayMode `Audio/SoundBoardTests.cs` (`Flow.BuyPage`, lines 345, 348, 411) and `Book/DiagramRasterTests.cs` (`BookLayout.PageCount` line 208, `BookPages.Get(page, owned)` lines 52, 150, 160).
- Impact: none on compile, because the shims exist anyway. T10 must also migrate these files to reach "Runtime shim references 0". Both files are inside T10's scope (PlayMode/Audio, PlayMode/Book).

### Nits carried from the review (not re-raised as bugs)
- D-312 ⑤ "< 0.80" vs §15.8 "< 0.81". GAME_RULES D15 says < 0.80 as the content threshold, and F-009 AC-02 allows a test tolerance up to < 0.81. Use one bound.
- T5's allowance to fix T3 defects lists Book1.cs but not Book3/Book6/BookAuthoring/ModelIds/BookPageKind.

## Tests added
- None. This is a docs-only task with no executable behaviour. The ACs were checked by tracing documents and by file-system and grep checks.

## Untested areas
- Implementability is checked on paper only. The real checks are T3..T13 core-tests and Unity CI (§15.10).
- Content numbers (CONTENT §2 lines, §4.1 similarities) were not re-derived. They are owned by ORIGAMI-040 and `balance_check.py`.
- The Runtime contracts C-392..C-399 were only skimmed for consistency of scope and ownership.
