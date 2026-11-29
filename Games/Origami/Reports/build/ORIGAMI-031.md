# Build verification ORIGAMI-031

- Run: https://github.com/Junho5408/second_game/actions/runs/46255570051 (run 60, push, conclusion **success**)
- Head commit: `4f0abb7` on `claude/serene-fermat-4bwjlo`. It contains impl `f36fcc5` and fix `911b0bb` (`git merge-base --is-ancestor 911b0bb 4f0abb7` is true).
- Jobs:
  - `detect`: success.
  - `unity (Origami)` (job 141323775804): success. The steps "Unity tests (EditMode + PlayMode)" and "Windows build" both succeeded.
  - `screenshots (Origami)` (job 141325796865): success, D3D11/WARP player shot tour.
  - `skipped`: skipped as expected, because the license is present.

| Item | Result |
|---|---|
| unity-compile | pass: 0 `error CS` in editmode.log and playmode.log |
| unity-editmode | pass: 798 / 798 passed, 0 failed |
| unity-playmode | pass: 397 total, 395 passed, 0 failed, 2 inconclusive (known `WorkshopSmokeTests.OnGui_*`, batch mode has no repaint). `SoundBoardTests` 22/22. `AudioSetTests` 32/32, including `LoopsAreSeamless` |
| unity-build | pass: the Windows build step succeeded and artifact `Origami-windows-build` was uploaded and consumed by the screenshots job |
| Player shots | `check_shots.py --strict` on 12 player shots: all ok, 0.0 % magenta, vignette visible (desk 0.20 vs nopost 0.62) |
| player.log | 0 audio-listener warnings. Only error: the WARP video-decoder line `0x887a0004` (environment, known) |

Failure excerpts: none.
