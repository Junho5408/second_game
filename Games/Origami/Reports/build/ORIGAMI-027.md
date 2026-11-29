# Build verification ORIGAMI-027

## Judged run

- Run: https://github.com/Junho5408/second_game/actions/runs/46240206344 (unity #48, push)
- Head commit: c343c2f2df870c4e1eeca7bc26a352bace765d49 (`orchestrator: ORIGAMI-026 to REVIEW (fix 1)`). It contains the 027 merge 338465d (`git merge-base --is-ancestor` OK).
- Conclusion: **success**

| Job | Result |
|---|---|
| detect | success |
| unity (Origami) (id 141275082656) | success |
| skipped | skipped (Unity secrets are present, so this is not an environment problem) |
| screenshots (Origami) (id 141276955837) | success |

## unity (Origami)

- Compile: 0 `error CS`.
- EditMode: 798 total, 798 passed, 0 failed.
- PlayMode: 305 total, 302 passed, 0 failed, 3 inconclusive, 0 skipped.
  - 027 fixtures: WorkshopMovementTests 22/22, WorkshopCursorTests 4/4, WorkshopModeTests 18/18, WorkshopArtTests 8/8, WorkshopNightTests 11/11, WorkshopScreensTests 9/9, WorkshopSmokeTests 2 passed and 2 inconclusive, RenderSetupTests 7/7, EditorShotTourTests 1/1, and the QA Workshop suites (AcSpec 14, EconomyRun 12, Fuzz 13, RejectionOrder 18, Tutorial 11), all passed.
  - Inconclusive: `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` and `...OnGui_DrawsTheBookWithBookPanelDraw` ("OnGUI was not called in this environment (batch mode without repaint)"), and `AudioSetTests.LoopsAreSeamless` (ORIGAMI-030).
- Windows build: "Build Finished, Result: Success." / "Build succeeded".
- Artifacts: `Origami-windows-build` (45.9 MB), `Origami-test-results`, `Origami-editor-shots`, `Origami-screenshots`.

## screenshots (Origami)

- Player tour (D3D11 / WARP): `status=ok exitCode=0 shots=9`. The shots are door, desk, seated, counter, bed, desk_nopost, desk_deferred, seated_deferred and walk_start. The `walk_start` state was "stand=ok => day 1 mode Walking".
- `check_shots` (report only): every shot is `ok` except `walk_start` / `walk_start_rt`, which get "mean 0.050/0.051 outside 0.06-0.35" (editor rt 0.026). The first-person start view is dark. This is a lighting/mood matter (028/029), not a 027 code failure.
- In the player shots the walking centre dot is drawn (the `walk_start` centre pixel is ≈ #E9E7E1 at 0.8; the `_rt` copy, which has no OnGUI, lacks it), and the gold dot shows in `desk` (centre pixel (249, 202, 32) = #F9CA20).

## Earlier run (context)

- https://github.com/Junho5408/second_game/actions/runs/46239601161 (head 6c50b1e, contains 338465d): `unity (Origami)` failed only on `RoomArtTests.Model_Loads_WithRenderers_AndNativeSize(PropsSmall/Spectacles)` ("bottom should rest on y = 0", ORIGAMI-026). Because of that failure, the build and the screenshots did not run. All 027 fixtures had the same pass counts as above, with 0 `error CS`. This was a code failure in 026, not in 027, and c343c2f fixed it.
