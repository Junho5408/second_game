# Build / CI verification ORIGAMI-046

## Run 46365407776 (head 9586cb6)

- URL: https://github.com/Junho5408/second_game/actions/runs/46365407776
- Head 9586cb6 contains every ORIGAMI-046 commit. `git merge-base --is-ancestor 29019a9 9586cb6` is true. 9586cb6 is the Core QA commit and sits after f5719a3, which moved the task to REVIEW.
- The job list includes `unity (Origami)` (job 141669898120). Its conclusion is **failure**. The step "Unity tests (EditMode + PlayMode)" failed, so the Windows build step was skipped.
- `screenshots (Origami)` also failed, because the `Origami-windows-build` artifact was never produced. This follows from the skipped build. It is not a separate defect.
- Artifacts: `Origami-test-results` (id 15352790996) and `Origami-editor-shots` (id 15352381850). There is **no** `Origami-windows-build`, which is expected because the build was skipped. `unity-build` is not a verification item of this task.

## Environment

This is not an environment failure:
- Licensing succeeded ("Successfully returned ULF license").
- Both test modes ran to completion and wrote their XML results.

## Results (from `Origami-test-results`)

| Item | Result | Evidence |
|---|---|---|
| unity-compile | **pass** | 0 `error CS` in `editmode.log`, `playmode.log` and `COMBINE_RESULTS.log`. Both test assemblies loaded and ran. |
| unity-editmode | **pass** | `editmode-results.xml`: total 1029, passed 1029, failed 0, skipped 0 (72.7 s). Log line: "✅ editmode-results.xml - 1029/1029 - Passed". |
| unity-playmode (not a gate, §15.10) | red | `playmode-results.xml`: total 397, passed 255, **failed 142**. |
| unity-build | not run | Skipped because the test step failed. Not a verification item of this task. |

## PlayMode failures: classification (§15.10 "T5 to before T10: may be red")

Every failure is in Runtime (`Scripts/`) or PlayMode-test code that still uses v2 Runtime or §15.6 shims. No failure comes from Core logic outside the shims. T10 owns all the affected paths (`G/Scripts/World/`, `G/Scripts/Book/`, `G/Tests/PlayMode/{Book,World,Workshop,Audio}`). T12 owns `Render/EditorShotTourTests`.

| Count | Root cause | Path | Tests |
|---|---|---|---|
| 107 | `IndexOutOfRangeException` in `PaperStackView.Build()` at `Scripts/World/PaperStackView.cs:140` (from `Awake`, :130). `SheetYaw` has 5 literals (line 26), but `_sheets` has `RuleConstants.DailySheets` = 6 elements (v3, line 31). This is the "6 sheets" Runtime path. The fix is T10's ("6 sheets"). | v2 Runtime / World | Audio.SoundBoardTests 22, Workshop.WorkshopMovementTests 22, WorkshopModeTests 18, WorldPropsTests 14, WorldAvoidanceTests 6, WorkshopRoomTests 5, WorkshopScreensTests 9, WorkshopNightTests 5, WorkshopArtTests 4, WorkshopSmokeTests 2 |
| 17 | `NullReferenceException` at `PaperStackView.cs:95` (`Show`). `_sheets[5]` is null because the `Build()` above was aborted. This is the same root cause. | v2 Runtime / World | WorkshopRoomTests 5, WorkshopGuiSkinTests 5, WorkshopCursorTests 3, WorkshopArtTests 2, WorkshopNightTests 1, WorkshopSmokeTests 1 |
| 1 | `WorkshopSmokeTests.RuntimeHook_CreatesOneAppWithGui_AndKeepsTheBootstrapCamera` at `WorkshopSmokeTests.cs:156`, "Expected: True". This happens during App construction with the same PaperStackView failure. | v2 Runtime | 1 |
| 12 | `BookPanelTests` (`BookPanelTests.cs:65/97/108/116/151/174/185/218/258/273/323/352`) expect v2 page prices, v2 44-page layout and v2 texts. They go through the §15.6 shims `BookLayout`, `BookPages.Get(int, …)`, `CoverInfo.PagePrice/Owned` and `BuyPage`, which now mean "B1 only, book price". | §15.6 shim | 12 |
| 4 | `DiagramRasterTests`: "page 21 must be a step page" ×3 (`DiagramRasterTests.cs:53`), and `ArgumentOutOfRangeException` from `BookPages.Get(bookId, page, …)` at `Core/Book/BookPages.cs:29`, called through the shim `BookPages.Get(int, …)` at :87. The test asks for v2 page numbers beyond B1's 27 pages. The shim documents B1-only behaviour (§15.6). | §15.6 shim | 4 |
| 1 | `Render.EditorShotTourTests.Tour_SavesEveryPose_…` at `EditorShotTourTests.cs:81`, "counter: DebugApplyState put 3 pieces on the display" (v2 counter shot pose) | v2 Runtime | 1 |

The per-test list is in `playmode-results.xml` and in the job-log summary (lines "- <file>:<line> - <test>").

## Verdict

- `unity-compile` = pass.
- `unity-editmode` = pass.
- PlayMode red is the expected §15.10 T5-to-T10 state. It is not a gate for ORIGAMI-046 and is recorded here for T10.
