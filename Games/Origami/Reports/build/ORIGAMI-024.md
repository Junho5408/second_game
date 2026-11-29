# Build / CI verification: ORIGAMI-024

- Run: https://github.com/Junho5408/second_game/actions/runs/46232730167 (workflow `unity`, run #42, event push)
- Head commit: `cb9ce43` on `claude/serene-fermat-4bwjlo`; contains implementation `4dc2551` and fix pass `0c2ef91` (`git merge-base --is-ancestor` OK)
- Conclusion: **success**

| Job | Conclusion |
|---|---|
| detect | success |
| unity (Origami) (job 141251931653) | success — tests step 06:16:35–06:22:09, Windows build 06:22:12–06:24:50 |
| screenshots (Origami) | success |
| skipped | skipped (no-licence fallback, not used because the licence exists) |

## Results

| Item | Result |
|---|---|
| unity-compile | pass — 0 `error CS` in run.log, editmode.log, playmode.log |
| unity-editmode | pass — 798 total, 798 passed, 0 failed |
| unity-playmode | pass — 183 total, 182 passed, 0 failed, 1 inconclusive (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, OnGUI not called in batch mode; environmental, pre-existing) |
| ArtSet (`DeskCornerArtTests`) | 35/35 passed |
| Windows build | `Build Finished, Result: Success`; `[StudioBuild] result=Succeeded errors=0 size=99765104` |
| Artifact | `Origami-windows-build` |

No failures; nothing to separate into code vs environment.
