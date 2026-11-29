# Build / CI verification ORIGAMI-034

Two `unity` runs cover ORIGAMI-034. The merge commit is 679afe3, which contains every 034 commit up to cb9eb62 and the fix pass.

## Run A: 46255147533 (head 679afe3, push)

- URL: https://github.com/Junho5408/second_game/actions/runs/46255147533
- Conclusion: **failure**. The cause is not ORIGAMI-034 (see below).

| Job | Conclusion |
|---|---|
| detect | success |
| `unity (Origami)` (job 141322219741) | failure |
| skipped | skipped (normal: the license exists) |
| `screenshots (Origami)` (job 141323624248) | failure: `Artifact not found for name: Origami-windows-build` (the build step never ran) |

Test results (`Origami-test-results`):
- **EditMode:** 798/798 passed.
- **PlayMode:** 396 total, 392 passed, **2 failed**, 2 inconclusive.
- **Compile:** `editmode.log` and `playmode.log` have 0 `error CS`.

The 2 failures are not in ORIGAMI-034's area:
- `Audio.SoundBoardTests.F014_BookshelfOpenTurnClose`
- `Audio.SoundBoardTests.F014_SittingDown_TeleportIsNoStep`

Both are ORIGAMI-031 test-setup bugs, confirmed by the Orchestrator and fixed in 911b0bb. ORIGAMI-034's own tests in this run:
- `GuiLayoutTests`: 10/10 passed.
- WorldTests (`WorkshopGuiSkinTests` 7, `WorldAvoidanceTests` 6, `WorldPropsTests` 14): all passed.
- Workshop: 85 passed, plus the 2 known inconclusive tests.

## Run B: 46255570051 (head 4f0abb7, push), the run that settles the task

- URL: https://github.com/Junho5408/second_game/actions/runs/46255570051 (run #60)
- Conclusion: **success**.
- Head 4f0abb7 contains 679afe3 (`git merge-base --is-ancestor 679afe3 4f0abb7` is true). 679afe3..4f0abb7 adds only:
  - the ORIGAMI-031 fix (911b0bb);
  - ORIGAMI-035 design docs;
  - review, QA and task files.

  None of these change ORIGAMI-034's files.

| Job | Conclusion |
|---|---|
| detect | success |
| `unity (Origami)` (job 141323775804) | success |
| skipped | skipped (normal) |
| Origami Unity Test Results | neutral |
| `screenshots (Origami)` (job 141325796865, windows) | success |

| Item | Result | Evidence |
|---|---|---|
| unity-compile | pass | 0 `error CS` in `editmode.log`, `playmode.log` and `COMBINE_RESULTS.log`. The tests ran |
| unity-editmode | pass | `editmode-results.xml`: 798 total, 798 passed, 0 failed |
| unity-playmode | pass | `playmode-results.xml`: 397 total, 395 passed, 0 failed, 2 inconclusive (known, listed below) |
| GuiLayoutTests | pass | 10/10. `F010_AC06_PopularPiece_TagNumberIsRed_WithThePopularPrice` passed. Both F014 tests now pass |
| unity-build | pass | The Windows build step succeeded. Artifact **`Origami-windows-build`** (45.9 MB) |
| player shot tour | pass | `shots.json`: status `ok`, exitCode 0, Direct3D11 / Microsoft Basic Render Driver, Linear, HDR, PPv2, 1024×720, 12 shots. `player.log` has 0 exceptions |
| strict shot check (QA rerun, player shots without `_rt`) | pass | `check_shots.py --strict`: exit 0, all 12 shots `ok` |

The known inconclusive tests both report "OnGUI was not called" in batchmode. Both were also inconclusive in earlier runs:
- `Workshop.WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`
- `Workshop.WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`

Artifacts: `Origami-windows-build`, `Origami-test-results`, `Origami-screenshots` and `Origami-editor-shots`.
