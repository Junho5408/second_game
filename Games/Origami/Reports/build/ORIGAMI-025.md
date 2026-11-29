# Build verification ORIGAMI-025

- Run: https://github.com/Junho5408/second_game/actions/runs/46236803971 (`unity`, run #44, event push, attempt 1)
- Branch: `claude/serene-fermat-4bwjlo`. Head commit **08cc353** ("orchestrator: ORIGAMI-025 to REVIEW (fix 1)"). It contains the
  implementation 664f8bc and the fix 3702d18.
- Conclusion: **success**

| Job | Result |
|---|---|
| detect | success |
| unity (Origami): Unity tests (EditMode + PlayMode) | success |
| unity (Origami): Windows build | success: `Build Finished, Result: Success.` |
| screenshots (Origami): player shot tour (D3D11/WARP) + check shots | success (tour status ok, exit 0) |
| skipped | skipped (normal: it only runs when there is no license) |

## Test counts
- Compile: OK (tests ran and the build finished; no `error CS` in the log).
- EditMode: 798 total, 798 passed, 0 failed.
- PlayMode: 197 total, 196 passed, 0 failed, 1 inconclusive (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, the known
  batch-mode OnGUI case).

## Artifacts
- Windows build: `Origami-windows-build`
- Screenshots: player and editor shots with `metrics.json` and `contact_sheet.png` (from the screenshots job)

## Failures
None.
