# Build verification ORIGAMI-022

| Item | Value |
|---|---|
| Workflow / run | `unity` run 46225492573 (push, conclusion success) — https://github.com/Junho5408/second_game/actions/runs/46225492573 |
| Branch / commit | `claude/serene-fermat-4bwjlo` @ `4930581f4fec2430f90071be7dce50a1845aab30` (contains impl `4756e2e` and status `83369c6`; `4930581` only adds a `.gitignore` line) |
| Jobs | `detect` ✓ (`shot_games=["Origami"]`) · `unity (Origami)` 141229517578 ✓ 8m19s · `screenshots (Origami)` 141233720373 ✓ 42s (windows-latest) · `unity (Fold3DSpike)` ✓ · `unity (Sandbox)` ✓ · `skipped` skipped (license present) |
| Compile | OK — 0 `error CS`, 0 `warning CS` in the job log |
| Packages | `com.unity.postprocessing@3.5.4` resolved (PackageCache `@141166b789e3`) |
| EditMode | 742 / 742 passed (735 existing + 7 `Origami.Tests.EditMode.Render`) |
| PlayMode | 148 total: 147 passed, 0 failed, 1 inconclusive (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, pre-existing headless OnGUI) — new `EditorShotTourTests.Tour_SavesEveryPose_WithoutMagenta_AndWithAVisibleVignette` passed |
| Windows build | `[StudioBuild] colorSpace before=Gamma after=Linear (changed=True)`; `[StudioBuild] result=Succeeded errors=0 size=94759568 buildSeconds=38 colorSpace=Linear`; `Build Finished, Result: Success.` |
| Player shot tour (WARP) | `exit=0 seconds=18 pngs=16 d3d11=True warp=True`; player.log `Forcing GfxDevice: Direct3D 11`, `Renderer: Microsoft Basic Render Driver (ID=0x8c)`; `[ShotTour] done status=ok exitCode=0 shots=8 seconds=14.1` |

## Artifacts

| Name | id | Size (zip) |
|---|---|---|
| `Origami-windows-build` | 15296003467 | 36,001,191 B |
| `Origami-test-results` | 15295209065 | 110,351 B |
| `Origami-editor-shots` (Linux PlayMode, llvmpipe, RT) | 15295732741 | 5,718,847 B |
| `Origami-screenshots` (player/ 16 PNG + editor/ 8 PNG, shots.json, player.log, metrics.json, contact_sheet.png) | 15296480920 | 17,978,177 B |

All expire 2027-02-27. Sandbox/Fold3DSpike produced no screenshot artifacts and no screenshots job (no ShotTour).

## CI time (vs ORIGAMI-019 run 46096898759, `unity (Origami)`)

| Step | Before | Now | Δ |
|---|---|---|---|
| Unity tests | 4m12s | 4m52s | +40 s |
| Windows build | 2m25s | 3m03s | +38 s (cold Library cache after manifest change) |
| Whole `unity (Origami)` job | 6m49s | 8m19s | +1m30s |
| `screenshots (Origami)` job (new) | — | 42 s | +42 s |
| **Total** | | | **≈ +2m12s** (target ≤ +5 min ✓) |

Failure excerpts: none.

Result: unity-compile = pass, unity-editmode = pass, unity-playmode = pass, unity-build = pass.
