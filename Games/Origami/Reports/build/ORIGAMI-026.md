# Build / CI verification ORIGAMI-026

- Run: https://github.com/Junho5408/second_game/actions/runs/46240206344 (workflow `unity`, push, branch `claude/serene-fermat-4bwjlo`)
- Head commit: c343c2f2df870c4e1eeca7bc26a352bace765d49 (contains impl f49f1db and fix 1 28a4c58: `git merge-base --is-ancestor` ✓).
  No change under `Games/Origami/Unity` between c343c2f and the QA HEAD f5d1fd9.
- Jobs: `detect` success, **`unity (Origami)` success** (job 141275082656), `screenshots (Origami)` success (job 141276955837),
  `skipped` skipped (normal: licence present).

| Item | Result | Evidence |
|---|---|---|
| unity-compile | **pass** | job log: 0 lines with `error CS`; tests ran |
| unity-editmode | **pass** | `editmode-results.xml`: total 798, passed 798, failed 0 |
| unity-playmode | **pass** | `playmode-results.xml`: total 305, passed 302, failed 0, inconclusive 3 (`AudioSetTests.LoopsAreSeamless` — clip data unavailable with CompressedInMemory; `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` / `OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` — OnGUI not called in batch mode; none touches this task). `RoomArtTests` 57/57, `DeskCornerArtTests` 35/35, `WorkshopArtTests` 8/8, `WorkshopNightTests` 11/11. Spectacles: native size (0.1578, 0.0463, 0.1490), min (−0.0789, **0.0000**, −0.1481) |
| Import | clean | all 49 added/modified art files appear as `Start importing …` in the job log; the only warning naming them is the pre-existing `libxml2.so.16` notice; no `Failed to import` |
| unity-build (not required) | success | `Build Finished, Result: Success.`; artifact **`Origami-windows-build`** |
| Player shot tour (report-only) | success | `Origami-screenshots`; walk/door/counter/bed shots are below the 0.06 brightness band because placement/lights arrive in 028 (see review re-check) |

Artifacts: `Origami-test-results`, `Origami-windows-build`, `Origami-editor-shots`, `Origami-screenshots`.
No environment or code failure.
