# QA — ORIGAMI-022 render spike (PPv2 · colour space · HDR build camera · ShotTour · CI screenshots)

- QA: qa-engineer · 2026-11-29 · branch `claude/serene-fermat-4bwjlo`
- Impl `4756e2e` (+ `83369c6` status). CI run **46225492573** (head `4930581`, contains `4756e2e`; verified via GitHub API: run + all jobs `success`, artifacts listed). Build report: `Reports/build/ORIGAMI-022.md`.
- Review: APPROVED_WITH_WARNINGS (W-1..W-8 are follow-ups; W-5/W-8/W-1·2 already recorded in DECISIONS rows 56–58).

## Result: **PASS** — all 8 criteria met, no Critical/High/Medium bugs.

## Local regression

| Command | Result |
|---|---|
| `python3 -m pytest studio/tests -q` | 62 passed |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `python3 studio/scripts/check_shots.py <art>/player <art>/editor --summary --json --contact-sheet` | exit 0 (report-only), 24 images, magenta 0.0 % everywhere, vignette visible: yes (3 pairs), brightness warnings only |
| `python3 studio/scripts/check_shots.py --strict <art>/player` | exit 1 (strict mode correctly fails on brightness — reserved for 026) |
| `python3 studio/scripts/check_shots.py --games-with-tour '["Origami","Sandbox","Fold3DSpike"]'` | `["Origami"]` |

## Acceptance criteria

| # | Criterion | Evidence | Verdict |
|---|---|---|---|
| 1 | PPv2 3.5.4 pinned, asmdef refs, new Editor-only Render asmdef, shared EditMode asmdef untouched, ProjectVersion unchanged | `manifest.json` `"com.unity.postprocessing": "3.5.4"`; CI log `com.unity.postprocessing@3.5.4 (…PackageCache/com.unity.postprocessing@141166b789e3)`; `git diff --stat b5001fe 4756e2e`: Runtime/Editor/PlayMode asmdefs changed, new `Tests/EditMode/Render/Origami.Tests.EditMode.Render.asmdef`; `Origami.Tests.EditMode.asmdef` and `ProjectVersion.txt` not touched (`m_EditorVersion: 6000.3.29f1`, last change `d31fef8`) | PASS |
| 2 | Default colour space logged first; Gamma → Linear in `StudioBuild.Build` (no InitializeOnLoad); HDR; no fog; Deferred vs Forward tried and recorded | `[RenderSetupTests] PlayerSettings.colorSpace=Gamma QualitySettings.activeColorSpace=Gamma … unity=6000.3.29f1`; `[StudioBuild] colorSpace before=Gamma after=Linear (changed=True)`; player `colorSpace=Linear`; `InitializeOnLoad` appears only in a doc comment saying it is not used; `hdr=True … fog=False`; `desk_deferred`/`seated_deferred` `actual=DeferredShading`, metrics equal to Forward within 0.01–0.02; recorded in DECISIONS row 55 (Forward kept) | PASS |
| 3 | Build-scene Main Camera with PostProcessLayer + SMAA + resources; runtime reuses Camera.main | `[StudioBuild] scene camera: tag=MainCamera hdr=True msaa=False path=Forward ppLayer=True aa=SubpixelMorphologicalAntialiasing volumeLayer=1 resources=…PostProcessResources.asset uber=Hidden/PostProcessing/Uber fog=False`; player `[ShotTour] camera name=Main Camera … ppLayer=True addedInEditor=False resources=PostProcessResources uberSupported=True bloomShaderSupported=True` (`EnsureLayer` reuses the existing component; only adds one under `UNITY_EDITOR`) | PASS |
| 4 | ShotTour: own arg only, ShotPoses data (door·desk·seated·counter·bed), rig off, OrigamiApp debug hooks, rendered-frame waits, 180 s limit | Code read: `AutoStart` returns unless `ParseArgument` finds `-origami-shots <value>` (value starting with `-` or missing → null; EditMode test `ShotTourArgument_IsOnlyOurOwnFlagWithAValue` passed); `CameraRigSuspended=true`; `DebugApplyState(seated, sheet, day)`; waits `FirstPoseFrames=10`/`PoseFrames=5` via `yield return null`; `Watchdog` → `ExitCode.Timeout=3` after `TimeLimitSeconds=180`; `Guard` → `Error=2`; no camera → `NoCamera=4`; `shots.json` written in `Finish` on every path; `Application.Quit(code)` only in player mode. Player log: `poses=8 limit=180s`, seated `sit=ok take=ok => … Seated sheet True`, bed `… sleep=ok close:Settlement => day 2`, `done status=ok exitCode=0 shots=8 seconds=14.1` | PASS |
| 5 | Linux PlayMode device checked → RT shots artifact; Windows player under WARP (D3D11 + Basic Render Driver); `<G>-screenshots`; games without ShotTour skipped | `[EditorShotTourTests] graphics device=OpenGLCore name="llvmpipe …"` → artifact `Origami-editor-shots` (8 `_rt.png` + shots.json); screenshots job `exit=0 seconds=18 pngs=16 d3d11=True warp=True`, player.log `Forcing GfxDevice: Direct3D 11`, `Renderer: Microsoft Basic Render Driver (ID=0x8c)`; artifact `Origami-screenshots`; `detect` `shot_games=["Origami"]`, no screenshots job for Sandbox/Fold3DSpike | PASS |
| 6 | check_shots.py (+pytest) thresholds report-only; QuickVolume Bloom+Vignette visible, no magenta | Constants `MAGENTA_MAX=0.05`, `MEAN 0.06–0.35`, `VIGNETTE_MAX=0.8`, `PAPER_MIN=0.30`; report-only exit 0 with warnings, `--strict` exit 1; 9 pytest cases in the 62. Visual check (Read): `player/desk.png` shows HDR probe bloom halo and darker corners; `player/desk_nopost.png` same view, no halo, brighter corners; `player/seated.png` sheet + UI, no artefacts; `editor/door_rt.png` full room, no magenta/black. Metrics desk vs nopost vignette 0.24/0.56 (screen), 0.24/0.60 (player RT), 0.24/0.54 (editor) | PASS |
| 7 | EditMode config tests; pixel tests Ignore on Null device; CI time ≤ +5 min; decisions/alternatives reported | 7 `RenderSetupTests` passed (colour space, build camera, resources, poses, argument, stripping, grey-card vignette ratio 0.001 vs 1.000); `GraphicsDeviceType.Null` → Ignore in `RenderSetupTests.cs:134` and `EditorShotTourTests.cs:39`; CI time ≈ +2m12s vs run 46096898759 (see build report); DECISIONS row 55 records the outcome | PASS |
| 8 | Unity compile, EditMode, PlayMode, Windows build pass + screenshot artifacts | 0 `error CS`; EditMode 742/742; PlayMode 147 passed + 1 pre-existing inconclusive, 0 failed; `Build Finished, Result: Success.`; artifacts `Origami-windows-build`, `Origami-editor-shots`, `Origami-screenshots` | PASS |

## Bugs

None at Critical/High/Medium. Observations (not filed as bugs; already covered by review warnings / DECISIONS):

- Brightness means 0.42–0.62 exceed the 0.06–0.35 target on most shots — expected for this task (report-only; look work is 026).
- `-screen-width 1280` produced a 1024×720 window on the runner (review W-6); RT shots are 1280×720.
- RT shots are 8-bit, so bloom is missing from `_rt.png` (review W-1, DECISIONS row 58 → 025).
- The 180 s watchdog is a coroutine, so a single hung frame would not trigger it; the workflow's 300 s `WaitForExit` + Kill is the backstop (verified in `unity.yml`). Not observed.

## Tests added

None — the task already ships config, argument, pose, stripping and pixel tests plus 9 pytest cases; all ran in CI/locally.

## Untested areas

- Timeout (`exitCode=3`), Error (`2`) and NoCamera (`4`) paths were only reviewed in code, never triggered in CI.
- Behaviour on a real GPU (only WARP and llvmpipe exercised).
- The `GraphicsDeviceType.Null` Ignore branch (CI device was OpenGLCore, so it did not run).
