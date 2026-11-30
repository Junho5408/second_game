# Build / CI verification ORIGAMI-047 and ORIGAMI-051

## Run 46376441262 (head 3608387)

- URL: https://github.com/Junho5408/second_game/actions/runs/46376441262 (branch `claude/serene-fermat-4bwjlo`, head `3608387a32a749f35dcf3161dfc991d020eb73ee`)
- Coverage: `git merge-base --is-ancestor` is true for the last ORIGAMI-047 implementer commit (`15bc658`, task to REVIEW) and the last ORIGAMI-051 implementer commit (`632192d`). Head 3608387 therefore contains all 047 and 051 work, plus the 048 merge.
- The job list includes `unity (Origami)`: job 141705021471, https://github.com/Junho5408/second_game/actions/runs/46376441262/job/141705021471. Its conclusion is **failure**. Step 4 "Unity tests (EditMode + PlayMode)" failed. Step 7 "Windows build" was **skipped**.
- `screenshots (Origami)` (job 141708254544) failed with `Unable to download artifact(s): Artifact not found for name: Origami-windows-build`. This happened because the build was skipped. It is not a separate defect.
- Artifacts: `Origami-test-results` (id 15357385734, 154501 B) and `Origami-editor-shots` (id 15357310759). There is **no** `Origami-windows-build`. `unity-build` is not a verification item of 047 or 051.

## Environment

This is not an environment failure:
- Licensing worked: `[Licensing::Module] Successfully activated the entitlement license` (job log line 323).
- Both test modes ran to completion and wrote their XML results.
- The `Access token is unavailable` line appears only in the COMBINE_RESULTS step, and that step is harmless.

## Results (parsed from `Origami-test-results`: editmode-results.xml, playmode-results.xml, logs)

| Item | Result | Evidence |
|---|---|---|
| unity-compile | **pass** | 0 `error CS` in the job log, `editmode.log`, `playmode.log` and `COMBINE_RESULTS.log`. All 5 test assemblies loaded and ran. 0 `warning CS0618` in the logs. |
| unity-editmode | **pass** | Total 1200, passed 1200, failed 0 (183.4 s). By assembly: `Origami.Tests.EditMode` 1137/1137 (the Core tests, which equal `verify_core` 1137 at this head), `EditMode.ArtImport` 56/56, `EditMode.Render` 7/7. Log line: "✅ editmode-results.xml - 1200/1200 - Passed". |
| unity-playmode | **fail** | Total 415: passed 411, **failed 2**, inconclusive 2. By assembly: `Origami.Tests.PlayMode` 414 tests (410 passed, 2 failed, 2 inconclusive) and `PlayMode.Render` 1/1. Log line: "❌️ playmode-results.xml - 411/415, failed: 2". |
| unity-build | not run | Skipped because the test step failed. Not a verification item of these tasks. |

The ORIGAMI-046 red has been fixed. Run 46365407776 had 142 of 397 PlayMode tests failing; this run has 2 of 415. `Render/EditorShotTourTests.Tour_SavesEveryPose_WithoutMagenta_AndWithAVisibleVignette` **passed**, so the expected T12 exception did not occur.

## PlayMode non-passing tests

| # | Test | Result | Message | File:line | Owner (file_scope) | Cause |
|---|---|---|---|---|---|---|
| 1 | `Origami.Tests.PlayMode.Workshop.WorkshopArtTests.Window_EveningBandFades_WithTheSheetsUsedToday` | **Failed** | `one of five sheets used → 0.8  Expected: 0.80000001192092896d +/- 1E-04  But was: 0.83333331346511841d` | `Tests/PlayMode/Workshop/WorkshopArtTests.cs:174` | ORIGAMI-051 (`G/Tests/PlayMode/Workshop/`) | **Test not migrated.** The test still uses the v2 literal of 5 sheets. Production `WorkshopView.cs:449` computes `1 − used / RuleConstants.DailySheets` = 1 − 1/6 = 0.8333. That matches CONTENT §6.6 / §617 ("오늘 사용한 종이 수(0~6)"). §15.9 rule 3 requires the 5 → `DailySheets` replacement. In 046 this test was hidden by the PaperStackView crash. The line has not changed since ORIGAMI-028. Not caused by 047, and not a shim path. |
| 2 | `Origami.Tests.PlayMode.WorldTests.WorldPropsTests.F013_AC03_Calendar_EveryDay1To13_FromRunSetup_XFrameAndPaidCount` | **Failed** | `day 3: amount of night 3 open  Expected: 0  But was: 600` | `Tests/PlayMode/World/WorldPropsTests.cs:265` | ORIGAMI-051 (`G/Tests/PlayMode/World/`, `G/Scripts/World/CalendarView.cs`). Both the test and the layout are new in `78a237d` (051). | **New 051 test vs new 051 layout.** The red pixels come from today's frame, which overlaps the measured amount area. Today's red frame is `Frame(r.xMin+1, r.yMin+1, …, TodayFrame = 9)` (`CalendarView.cs:194`), so it covers x and y up to cell edge + 10 px. The test's `PaidArea` = `AmountRect` (inset 6 px) moved up by 4 px, so it starts at x = xMin+6 and y = yMin+8 (`WorldPropsTests.cs:97-101`) and lies inside the frame band. Elimination shows the frame is the only red source: on day 3 `PaidQuotaCount` = 0, because the previous assert at :249 passed, so no strike is drawn. Cell 3 has no past-day X on day 3. Days 1 and 2 passed the same check for cell 3. The day-4 test (`:235`) passes because today (4) is not a quota cell. The same failure will happen on days 6, 9 and 12. The amount glyphs are centred and not covered. Fix either the test region (inset `PaidArea` by `TodayFrame` + 1 from the cell edges) or `AmountRect` (inset > `TodayFrame` + 1). Not caused by 047, and not a shim path. |
| 3 | `Origami.Tests.PlayMode.Workshop.WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` | Inconclusive | `OnGUI was not called in this environment (batch mode without repaint)` | — | — | Known exception (§15.10, since ORIGAMI-026) |
| 4 | `Origami.Tests.PlayMode.Workshop.WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` | Inconclusive | same | — | — | Known exception |

No failure comes from 047 boss changes. Both failures are in PlayMode Workshop and World tests in 051's scope, and they exercise Runtime code that does not call Boss APIs. EditMode, which includes all 047 Core tests, is 1200/1200.

## Verdict

- **ORIGAMI-047** (`unity-compile`): pass. EditMode is also green → **COMPLETED**.
- **ORIGAMI-051**: `unity-compile` pass, `unity-editmode` pass, `unity-playmode` **fail**. Two failures are outside the allowed exceptions → **FIX_REQUIRED** (BUG-051-1, BUG-051-2 in `Reports/qa/ORIGAMI-051.md`).
- Documentation note for the Orchestrator/architect: `Docs/tech/ARCHITECTURE.md:212` still says the evening band opacity is "1 − 오늘 쓴 종이/5". It should be `/DailySheets` (6) to match CONTENT §6.6 and the code.
