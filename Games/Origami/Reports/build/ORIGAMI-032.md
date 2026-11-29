# Build verification ORIGAMI-032

- Run: https://github.com/Junho5408/second_game/actions/runs/46258216949 (run 61, push, conclusion **success**)
- Head commit: `21e21b1` on `claude/serene-fermat-4bwjlo`. It contains the 032 merge `38a5297`, and through it the commits `78cf801` and `fc88df6`. `git merge-base --is-ancestor 38a5297 21e21b1` is true.
- Jobs:
  - `detect`: success.
  - `unity (Origami)` (job 141331683579): success. The steps "Unity tests (EditMode + PlayMode)" and "Windows build" both succeeded.
  - `screenshots (Origami)` (job 141333816035): success. This is the player shot tour on D3D11/WARP.
  - `skipped`: skipped as expected, because the license is present.
- Artifacts: `Origami-test-results`, `Origami-editor-shots`, `Origami-windows-build` (45.4 MB), `Origami-screenshots`.

| Item | Result |
|---|---|
| unity-compile | pass: 0 `error CS` in editmode.log and playmode.log |
| unity-editmode | pass: 798 / 798 passed, 0 failed. `ArtImportRulesTests` 49/49 |
| unity-playmode | pass: 397 total, 395 passed, 0 failed, 2 inconclusive. The 2 are the known `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` and `OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` (batch mode has no repaint). `WorkshopAssetsTests` 47/47, `WorkshopRoomTests` 11/11 |
| unity-build | pass: the Windows build step succeeded, and the artifact `Origami-windows-build` was uploaded and then used by the screenshots job |
| Player shots | `check_shots.py --strict` on the 12 player shots (no `_rt` files): exit 0, all `ok`, 0.0 % magenta, vignette visible (desk 0.20 vs nopost 0.62) |
| player.log | `[ShotTour] done status=ok exitCode=0 shots=12`. No missing-resource, `Resources.Load` null or shader/magenta warnings. The only error lines come from the environment and also appear in the baseline: the WARP video decoder `0x887a0004`, the missing `XInput1_3.dll` and FMOD having no audio device |

## Screenshot comparison against the 031 baseline (run 46255570051, head 4f0abb7)

Mean brightness is the mean of the 8-bit greyscale (PIL `L`) divided by 255. "mean abs diff" is the mean per-channel RGB absolute difference divided by 255, and "max px diff" is the largest per-channel difference (0 to 255).

| shot | size | 031 mean | 032 mean | delta | mean abs diff | max px diff |
|---|---|---|---|---|---|---|
| bed | 1024x720 | 0.1002 | 0.0959 | -0.0043 | 0.00402 | 239 |
| calendar | 1024x720 | 0.0922 | 0.0922 | +0.0000 | 0.00000 | 0 |
| counter | 1024x720 | 0.1371 | 0.1371 | +0.0000 | 0.00000 | 0 |
| desk | 1024x720 | 0.0963 | 0.0963 | +0.0000 | 0.00000 | 0 |
| desk_deferred | 1024x720 | 0.0992 | 0.0992 | +0.0000 | 0.00000 | 0 |
| desk_nopost | 1024x720 | 0.1694 | 0.1694 | +0.0000 | 0.00000 | 0 |
| door | 1024x720 | 0.0726 | 0.0726 | +0.0000 | 0.00000 | 0 |
| door_inside | 1024x720 | 0.1720 | 0.1720 | +0.0000 | 0.00000 | 0 |
| fireplace | 1024x720 | 0.1784 | 0.1784 | +0.0000 | 0.00000 | 0 |
| seated | 1024x720 | 0.2520 | 0.2520 | +0.0000 | 0.00006 | 174 |
| seated_deferred | 1024x720 | 0.2567 | 0.2567 | +0.0000 | 0.00000 | 1 |
| walk_start | 1024x720 | 0.0860 | 0.0860 | +0.0000 | 0.00000 | 86 |

The worst delta is 0.0043 (bed), which is within ±0.01. Using the `check_shots.py` mean metric, bed is 0.093 → 0.088 and every other shot is identical.

All of the bed difference is inside the toast panel ("종이비행기 ★3 (일치도 100%)"). The changed pixels with a difference above 16 have the bounding box x 172–852, y 558–604, which is the toast rectangle. The toast background in the new shot is more transparent, so this is fade timing. The room, furniture and textures are pixel-identical. The small diffs in seated and walk_start are isolated pixels (antialiasing/timing noise).

Failure excerpts: none.
