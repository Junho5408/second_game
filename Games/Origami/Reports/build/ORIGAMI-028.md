# Build / CI verification — ORIGAMI-028

- Run: https://github.com/Junho5408/second_game/actions/runs/46247282877 (workflow `unity`, push, branch `claude/serene-fermat-4bwjlo`)
- Head commit: `f7a49dc1641ddce93812b85a72da91b0297fefd2`. It contains the last implementation commit, `dad34f6`. Between it and the local HEAD (`f28d9a2`) only the review report and the task file changed.

| Job | Result |
|---|---|
| detect | success |
| `unity (Origami)`: tests + Windows build | **success** |
| `screenshots (Origami)`: player shot tour (D3D11/WARP) + check shots | **success** |
| skipped (no-license fallback) | skipped (expected: the license is present) |

## Results

- **Compile:** OK. There are no `error CS` lines in editmode.log or playmode.log, and the tests ran.
- **EditMode:** 798 total, 798 passed, 0 failed.
- **PlayMode:** 338 total, 335 passed, 0 failed, 3 inconclusive. These are the known ones:
  - `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`
  - `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`
  - `AudioSetTests.LoopsAreSeamless`
- **Windows build:** success. Artifact **`Origami-windows-build`** (about 106 MB, contains `Origami.exe`).
- **Player shot tour:** `shots.json` reports status ok and exitCode 0. Device: Direct3D11 on Microsoft Basic Render Driver, Linear colour space, HDR, post-processing on, 1024×720.
- **Strict shot check (QA re-run locally on the 11 non-`_rt` player PNGs):** exit 0. The lowest values are door at 0.064 and desk and walk_start at 0.083. seated is 0.232, with paper at 0.772.

## Failures

None. The only error line in `player.log` is the D3D11 video-decoder device fallback on the WARP runner, which is environmental.

Artifacts were downloaded to the session scratchpad `ci16/`: Origami-test-results, Origami-screenshots, Origami-editor-shots, Origami-windows-build.

Verdict: unity-compile, unity-editmode, unity-playmode and unity-build all **pass**.
