# QA — ORIGAMI-046 (v3 Core: workshop rules switch + v2 Core removal + v2 test migration)

- QA: qa-engineer · Branch `claude/serene-fermat-4bwjlo` · Reviewed head `745a1ed` (implementation `5b5f6b0`, `2c4985b`, `29019a9`, `f5719a3`)
- Review: APPROVED_WITH_WARNINGS (`Reports/review/ORIGAMI-046.md`)
- **Result: PASS. Status → COMPLETED.** Core passed in the first QA pass (→ AWAITING_UNITY). The Unity CI run 46365407776 (head 9586cb6) then gave `unity-compile` = pass and `unity-editmode` = pass, 1029/1029 (see "Unity CI verification" below and `Reports/build/ORIGAMI-046.md`).

## Verification run by QA

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` (before QA tests) | PASS 949/949 |
| `bash studio/scripts/verify_core.sh Origami` (with QA tests) | PASS 966/966, 0 failed |
| `dotnet build Core.Tests --no-incremental` | 0 warnings, 0 errors (so 0 × CS0618 in GT/) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-046 --role qa` | OK |

## Tests added

`Unity/Assets/Game/Tests/EditMode/Core/Qa/WorkshopV3ReplayQaTests.cs` (+ `.meta`), 17 tests. They are black-box replays that go through the
earlier QA driver `WsDriver`. plane, house and dog are folded from the QA transcription `V2SpecBook`. envelope and hat are folded from
`ModelCatalog` steps, because they are new in v3. QA recomputed every expected number by hand from GAME_RULES R-015, R-016, R-017,
R-022 and R-023 and the CONTENT §1 base prices. No number was copied from the developer's tests. Restore = replay is checked with the
reflection comparator `GameScenarios.AssertSameState`, which excludes only `RetryCount`. QA also checks key fields with literal values.

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | C-350/351/360/370/371/380 surfaces and FEATURE [Core] ACs | PASS (sample) | QA replayed 21 [Core] AC scripts independently, listed below. All pass. Review checked the surfaces and rejection orders. The other ACs listed in the criterion have named developer tests and all 949 pass. |
| 2 | Restore = replay (R-023, D-320): day-6 fail → day 4, day-9 fail → day 7 | PASS | Developer `R023RestoreTests` passes. QA added independent command-only scenarios: `Qa_F012_AC04_F015_AC04_…` (night 6 QuotaFailed → day 4 = replay of F-001 AC-08, then three days of F-015 AC-04 on both timelines stay identical, S5 fires, day 7 money 17, quotas 2 / 130) and `Qa_R023_Day9Fail_RestoresDay7_NotDay4` (night 9 17 < 260 → day 7 = replay, S6 removed from the log, then S6 fires again on the new day 8) |
| 3 | Deleted tests listed with replacements (§15.9) | PARTIAL (process, not a code defect) | Commit `29019a9` lists the 5 deleted files. The per-method "지운 시험 → 대체 시험" table is not in the repo (review W-2). The Orchestrator must take it from the developer's completion report into PROGRESS before COMPLETED. The reviewer checked the 57 removed method names and found no silent deletion. **Update (second pass):** resolved by Orchestrator commit b40eb12. The map is in `Docs/research/2026-11-30-ORIGAMI-046-deleted-tests.md`, and PROGRESS links to it. |
| 4 | check_scope OK, verify_core PASS, check_meta OK | PASS | table above |
| 5 | `StoryCatalog.LastPageTitle` comment 9 / 536 | PASS | review point 3. The contract doc C-340 still says 8 / 535 (review W-3, doc only). |

### Replayed AC scripts (QA test → recomputed values)

- F-001 AC-05 + F-012 AC-08: money 10 → 0, NoSheetsLeft, NotEnoughMoney with 1 sheet left, Bankrupt on day 3, failures 11, paper 20, BAD-1. Restore gives the NewRun state.
- F-001 AC-06: the morning with money 2 is not bankrupt. Night 3 fails the quota, shortfall 28.
- F-001 AC-08: sales 13+7+3·4 = 32 → 42. Night 3 Paid (3, 30) → day 4, money 12, beats [S3], log [S1, S2, S3], RetryChapter 2.
- F-001 AC-09 + F-012 AC-05: house 18 on the free sheet, Waste×4 → 12 → 30. The quota is paid exactly, then Bankrupt on day 4. RetryChapter 1, and restore gives the NewRun state.
- F-001 AC-10: 10 → 28, QuotaFailed on day 3, money 28 is not taken.
- F-001 AC-11: Day(12, 610) → day 13, money 0, sheets 0, Walking, [S8], RetryChapter 5. Day(12, 609) → QuotaFailed on day 12. Restore gives the Day(12, 609) setup state.
- F-001 AC-12: Day(4, 5) → day 5, money 5, no quota check. Day(5, 1) → Bankrupt on day 6.
- F-003 AC-08: on day 13, table and bed are WrongMode, shelf and counter work, door is UnknownTarget when walking and WrongMode in the counter view.
- F-008 AC-02 / AC-03: the rejection order WrongMode (walking, seated with the book closed) → UnknownBook (B7, "", null, BOSS) → AlreadyOwned (B1, B2) → NotEnoughMoney works. Buying B2 at 42 leaves 12 (book cost 30). Money equal to the price is accepted.
- F-010 AC-03: a half fold gives crumpled paper. The nearest model is house at 0.728 ± 0.01, failures 1.
- F-010 AC-06 / F-011 AC-03: the tags are [12, 10, 2] and k is 1, 2, 3, total 24 → 40. The reversed order gives 18+7+2 = 27 → 43.
- F-011 AC-02: 13+18+7+10+5+3 = 56 → 66, plane and house sales 3 each. F-011 AC-04: day 2 (popular B2) gives 12+9 = 21 → 59.
- F-012 AC-04 / F-015 AC-04: see criterion 2. Each day's lines are [9, 12, 7, 7, 7, 5] = 47.
- F-012 AC-06 / AC-07: RestoreChapter is WrongMode in progress and right after a restore. Two retries give RetryCount 2, and NewRun resets it to 0.
- F-015 AC-03: Day(7, 50) → [S6]. Day(9, 300) → [S7], day 10, 40, RetryChapter 4. Day(9, 260) → [S7], then Bankrupt on day 10 with S7 kept in the log.
- Extra R-023 cases:
  - Night 9 with an exact payment → Bankrupt on the day-10 morning → restore goes to day 7 (no snapshot on a bankrupt morning) and S7 leaves the log.
  - NewRun after reaching day 4 drops the chapter-2 snapshot. A night-3 failure then restores chapter 1.

One QA expectation was wrong on the first run and was corrected after a check against the spec. `Day(7, 260)` → night 9 paid gives
`QuotasPaidTotal` 390, not 260, because D-360 / C-360 fill quotas 1-2 (130) as already paid for a day-7 setup so that the money
invariant holds. This is specified behaviour, not a bug.

## Bugs

None found. No Critical, High, Medium or Low defects.

Open items carried from the review (not QA failures):
- W-1: `RunEndReason.Completed` was not deleted (needs a scoped task).
- W-2: the per-test deletion map must be copied into PROGRESS.
- W-3: C-340 doc still says 8 / 535.
- W-4: one inexact assertion.

## Untested areas

- `unity-compile` and `unity-editmode` are now settled by CI run 46365407776 (both pass).
- PlayMode is red (142/397 failed). This matches the expected §15.10 state. It is classified below, and T10 is to bring it back to green.
- PlayMode: per §15.10, differences are expected (the S1 overlay at start, door → Letters). PlayMode is not a verification item of this task.
- Boss, lamp oil and BAD-2 restore (F-016, T6): out of scope. `TotalOilCost` and `LampOil` are not yet exercised by restore = replay.
- I sampled [Core] ACs outside the 21 above (F-004, F-007, F-013, the rest of F-010/F-011) only through the developer's tests and the review. QA did not replay them independently.

## Unity CI verification (second QA pass)

Run: https://github.com/Junho5408/second_game/actions/runs/46365407776
- Head 9586cb6 contains all ORIGAMI-046 commits (`git merge-base --is-ancestor 29019a9 9586cb6` is true).
- Job `unity (Origami)` is id 141669898120. Its conclusion is failure, at the step "Unity tests (EditMode + PlayMode)".
- The Windows build was skipped, and `screenshots (Origami)` failed because there was no build artifact.

| Item | Result | Evidence |
|---|---|---|
| Environment | OK | The license was activated ("Successfully returned ULF license") and both test modes produced XML. This is not an environment failure. |
| unity-compile | **pass** | 0 `error CS` in `editmode.log`, `playmode.log` and `COMBINE_RESULTS.log` (artifact `Origami-test-results`, id 15352790996). |
| unity-editmode | **pass** | `editmode-results.xml`: 1029 total, 1029 passed, 0 failed, 0 skipped. |
| unity-playmode | red, **not a gate** (§15.10, T5 to before T10) | 397 total, 255 passed, 142 failed |

How the 142 PlayMode failures split up:
- **124** come from a single Runtime root cause (§15.6 "6 sheets" Runtime path, owned by T10).
  - `Scripts/World/PaperStackView.cs:140` throws `IndexOutOfRangeException` in `Build()`.
  - The cause is that `SheetYaw` has 5 literals (line 26), while `_sheets` now has `RuleConstants.DailySheets` = 6 elements.
  - 107 tests fail with the `IndexOutOfRangeException` itself, in SoundBoard, WorkshopMovement, WorkshopMode, WorldProps, WorldAvoidance, WorkshopScreens, WorkshopRoom, WorkshopNight, WorkshopArt and WorkshopSmoke.
  - 17 tests fail later with a `NullReferenceException` at `PaperStackView.cs:95`, because `_sheets[5]` was never built.
- **16** are on §15.6 shim paths:
  - 12 `BookPanelTests` expect v2 page prices, layout and texts through the `BookLayout`, `BookPages.Get(int,…)`, `CoverInfo.PagePrice` and `BuyPage` shims.
  - 4 `DiagramRasterTests` request v2 page numbers beyond B1's 27 pages: "page 21 must be a step page", and `ArgumentOutOfRangeException` at `Core/Book/BookPages.cs:29` via the shim at :87. This is the documented B1-only shim behaviour.
- **1** is `WorkshopSmokeTests.RuntimeHook_…` (`WorkshopSmokeTests.cs:156`). It fails while building the App, with the same PaperStackView failure.
- **1** is `Render.EditorShotTourTests.Tour_…` (`EditorShotTourTests.cs:81`, "counter: DebugApplyState put 3 pieces on the display"). This is the v2 counter pose (T12 scope).

No PlayMode failure points to Core logic outside the shims, and none is in ORIGAMI-046's file scope (`Scripts/` and `Tests/PlayMode/` belong to T10, T11 and T12). So no bug is filed against ORIGAMI-046. T10 must fix `PaperStackView.SheetYaw` (6 entries) and migrate the Book PlayMode tests.
