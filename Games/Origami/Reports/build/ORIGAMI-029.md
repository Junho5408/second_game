# Build / CI verification ORIGAMI-029

- Run: https://github.com/Junho5408/second_game/actions/runs/46251786865 (workflow `unity`, run #57, event push, conclusion **success**)
- Head commit: 6d4b3f9671fa319e8014777436bb6b5fa035e3f9 on `claude/serene-fermat-4bwjlo`. It contains every ORIGAMI-029
  implementation commit (afbf134, e4611a1, 6d4b3f9).
  - The later commits c818bad and 89dbde1 change only `Reports/review/ORIGAMI-029.md` and `Tasks/ORIGAMI-029/034/035.json`.
    No Unity file changed, so this run still covers the current code.

| Job | Conclusion |
|---|---|
| detect | success |
| `unity (Origami)` (job 141313972825) | success |
| skipped | skipped (normal: the license exists) |
| `screenshots (Origami)` (job 141316040761, windows-latest) | success |

## Results

| Item | Result | Evidence |
|---|---|---|
| unity-compile | pass | The tests ran, and `editmode.log` has no `error CS` |
| unity-editmode | pass | `editmode-results.xml`: 798 total, 798 passed, 0 failed |
| unity-playmode | pass | `playmode-results.xml`: 365 total, 363 passed, 0 failed, 2 inconclusive (known) |
| unity-build | pass | The "Windows build" step succeeded. The artifact is uploaded as **`Origami-windows-build`** |
| player shot tour | pass | Tour status `ok`, exit code 0, on Direct3D11 / Microsoft Basic Render Driver, Linear, HDR, PPv2. 12 shots including the new `calendar`. `player.log` has 0 exceptions |
| strict shot check (QA rerun, player shots without `_rt`) | pass | `check_shots.py --strict` exit 0, all shots `ok`. door mean 0.064, calendar 0.085, counter 0.126, seated paper 0.759 |

The two inconclusive tests are `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` and
`OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`. Both report "OnGUI was not called" in batch mode. They are known and were
also inconclusive in earlier runs.

There are no failures, so there are no code or environment failure excerpts.

Artifacts: `Origami-windows-build`, `Origami-test-results`, `Origami-editor-shots` and `Origami-screenshots`.
