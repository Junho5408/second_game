# Review — ORIGAMI-046 (v3 Core: workshop rules switch + v2 Core removal + v2 test migration)

- Reviewer: code-reviewer · Round 1 · Branch `claude/serene-fermat-4bwjlo`
- Base commit: `28f7540` · Reviewed commits: `5b5f6b0`, `2c4985b`, `29019a9`, `f5719a3`
- **Result: APPROVED_WITH_WARNINGS**

## Verification run by the reviewer

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-046` | `OK` |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` (new .meta GUIDs are fresh; the renamed-looking metas, e.g. EndingCatalog.cs.meta → RunData.cs.meta, have new GUIDs) |
| `bash studio/scripts/verify_core.sh Origami` | PASS: 949/949 passed, 0 failed |
| `dotnet build --no-incremental` of `Core.Tests` | 0 warnings, 0 errors, so **0 × CS0618 in GT/**. No `#pragma warning`/`NoWarn` anywhere in GT/ or the csproj files |
| Runtime shim coverage | grep of every removed or changed Core public member in `G/Scripts` and `G/Tests/PlayMode` (details below) |

## Checklist

1. **Spec / AC.** C-350 command surface and rejection orders match the table for every T5 command. This includes Interact (day-13 table/bed WrongMode before UnknownTarget, door → UnknownTarget), OpenBook (UnknownBook → NotAvailable), BuyBook (UnknownBook → AlreadyOwned → NotEnoughMoney) and RestoreChapter (no RunEnded check, WrongMode → NoRetry). The night settlement follows the C-350 "정산" steps 1-4: snapshot only on non-bankrupt mornings 4/7/10/13 after the morning beat, and no DayMorning beat on day 13. C-351 snapshot fields, C-360 RunSetup (validation + D-360 records/story log), C-370 texts, C-371 overlays/keys (Story/Letters, door → OpenLetters, Result Enter = Restore when CanRestore) and C-380 (`Nearest(pos, day)`, door point (−3.0, −2.2)) all hold. Every FEATURE AC listed in the task has a named test with exact values: F-001 AC-01..15, F-003 AC-01..04·08, F-004 AC-01..06, F-007 AC-03..07, F-008 AC-01..03·05 (pre-boss part), F-010 AC-01..06, F-011 AC-01..04·06·07, F-012 AC-03..08 (NoRetry part left to T6, as specified), F-013 AC-01·02 and F-015 AC-02..04. I checked the values against FEATURE_SPECS for F-001 AC-08..12, F-010 AC-03/06, F-012 AC-03..07 and F-015 AC-02..04.
2. **R-023 / A3-4.** `RunData` holds exactly the D-320 fields, and `Clone()` deep-copies the arrays and list (counts are immutable and shared). `RestoreChapter` clones the stored snapshot, so the snapshot never aliases the live run. `R023RestoreTests` covers both required cases: night-6 QuotaFailed → day-4 replay, and night-9 → day-7 (not day 4). It also checks continuation after a restore (S6 fires again), scene reset, and the comparator's own completeness and sensitivity. `GameScenarios.AssertSameState` compares every public `GameSnapshot` property by reflection, recursing into nested Core objects and lists, plus `PageOf(b)` for every book. Only `RetryCount` is excluded. The same comparator is used by F-012 AC-03/04/05 and F-001 AC-14.
3. **Architecture.** No `UnityEngine` in Core. Room keeps a local `BossDay = 13` instead of referencing Economy (§15.2). Run, Endings and Story are untouched except the StoryCatalog XML comment (W-1 of ORIGAMI-045, done).
4. **§15.6 shims.** Every listed shim exists and is `[Obsolete("v3 shim — T11에서 삭제: …")]`: BookLayout (whole class), `BookPages.Get(int, IEnumerable<string>)`, `CoverInfo.PagePrice/Owned/Buyable`, `ContentsEntry.PagePrice/Owned`, `OrigamiGame`/`ScreenFlow` `OpenBook()` and `BuyPage(m)`, `GameSnapshot.PopularModelId`, `RuleConstants.TotalDays`, and `Pricing.SalePrice(string, Grade, int)`. I grepped `G/Scripts` and `G/Tests/PlayMode` for every removed or changed public member. Removed and unused by the Runtime: ModelCatalog PopularByDay/PopularModelId, ModelDefinition PagePrice/InitiallyOwned, the Catalog Ending* types, Economy.EndingRules, the v2 ending constants, `SettlementResult.NextPopularModelId` and `RejectReason.UnknownModel`. Kept or shimmed: `Interaction.Nearest(Vec2)`, `GameTexts.InteractPrompt(string)` and `ModelCatalog.ReferenceState/StateBeforeStep`. No Runtime or PlayMode code constructs a Core type whose internal constructor changed. Nothing in the Runtime would fail to compile against the new Core. No warnings-as-errors settings exist.
5. **§15.9 migration.** The 5 deleted files (`Catalog/BookLayoutTests`, `Book/BookPagesTests`, `Economy/EndingRulesTests`, `Qa/WorkshopEconomyRunQaTests`, `Qa/WorkshopFuzzQaTests`) are exactly the rows marked **삭제**. In the files that were kept, 57 method names disappeared. I checked each against the new method list: they are renamed v3 rewrites (e.g. `R019_EveryCommandButNewRunIsRejectedAfterTheEnd` → `…AndRestoreIsRejectedAfterTheEnd`, `F001_AC08_Determinism` → `F001_AC14_Determinism`) or v2-only rules (7-day run, popular model, E-01..E-05, 30-cell price table). Folding, Recognition (except the allowed RecognizerTests order fix), Tutorial, F005/F006, V2SpecBook and ContractDocs tests are unchanged. No assertion was weakened: the only new `Less`/`Greater` calls are catalogue-order checks (rule 3 forbids asserting the total) and one extra check in a new scenario (W-4).
6. **Null and invalid states.** RunSetup validates every argument. `PageOf(null or unknown)` throws ArgumentException. Shims tolerate an unknown model by forwarding to the UnknownBook path. Rejections keep the same snapshot reference and return empty Beats (the `Rejected` helper checks this in every scenario).
7. **Performance.** Building a snapshot copies small arrays and lists; nothing new on hot paths. Recognition stays lazy.
8. **Tests.** Sufficient: 949 tests, including new F001V3QuotaTests, R023RestoreTests, F015StoryGameTests, RunSetupTests, CrossModuleTests (BookIds ↔ Run/Endings strings), V3ShimTests (shims reached through reflection, so 0 × CS0618) and StoryFlowTests.

## Findings

**W-1 (Medium, contract deviation): `RunEndReason.Completed` was not deleted**
- Where: `G/Core/Economy/RunEndReason.cs:13`.
- Problem: §15.5 and C-330 mark `Completed` as "[T5 삭제]". It is kept, with no `[Obsolete]`, because `GT/Endings/EndingRulesTests` (T4 scope, outside this task) still names it.
- Impact: a dead enum value stays in the public surface, and the contract and code disagree. No behaviour impact, because no rule produces it.
- Fix: the Orchestrator should assign deleting the value together with that test line, in a task whose scope covers both `GT/Endings/EndingRulesTests.cs` and `RunEndReason.cs` (e.g. widen T6 or add a small fix task), and record the deferral in DECISIONS.

**W-2 (Low, process): no durable mapping from deleted tests to their replacements**
- Where: §15.9 rule 2. Commit `29019a9` only lists the deleted files.
- Problem: §15.9 requires one line per deleted test, "지운 시험 → 대체 시험", in the completion report. That report is conversational and is not in the repo or the task notes.
- Impact: later audits (T14) cannot trace the replacements.
- Fix: before COMPLETED, the Orchestrator should confirm the developer's completion report contains the full per-method table and copy it into `Docs/PROGRESS.md` or the task notes. My own check (point 5 above) found no silent deletion.

**W-3 (Low, doc): C-340 still states the old LastPageTitle numbers**
- Where: `Docs/tech/INTERFACE_CONTRACTS.md` C-340.
- Problem: it says `LastPageTitle` is 8 characters and the text total is 535. The code comment is now fixed to 9 / 536. Docs were outside this task's scope, as the developer noted.
- Fix: architect or Orchestrator doc touch-up.

**W-4 (Low, test strength): one inexact assertion, and two snapshot fields not yet exercised**
- Where: `GT/Game/R023RestoreTests.cs`, `ToDay4`.
- Problem: `Assert.Greater(s.TotalPaperCost, 0)` is not exact. Separately, `TotalOilCost` and `LampOil` cannot be touched before T6, so the "every snapshot field" scenario covers only the pre-boss fields. Restore correctness is still fully checked by `AssertSameState`.
- Fix (optional): assert the exact paper cost. T6 should extend the restore = replay scenario to lamp oil (F-016 AC-10, BAD-2 → day-13 morning without oil).

**N-1 (Info for QA / T10): expected PlayMode differences**
- `ScreenFlow` now opens with the S1 Story overlay.
- `Interaction.Nearest(Vec2)` now also returns `door` (as C-380 specifies). The v2 `OrigamiApp`/`OrigamiGui` will route that to a Letters overlay it does not draw.
- Per §15.10 these are expected PlayMode differences, not a gate. unity-compile and unity-editmode must still be green; I see no compile risk.

## Status
APPROVED_WITH_WARNINGS → task set to QA (`review=pass`).
