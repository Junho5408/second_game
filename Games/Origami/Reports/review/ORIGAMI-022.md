# Review — ORIGAMI-022 render spike (PPv2 3.5.4, colour space, HDR build camera, ShotTour, CI screenshots)

- Reviewer: code-reviewer · 2026-11-29
- Base `b5001fe` → impl `4756e2e` (+ `83369c6` status, `4930581` orchestrator .gitignore `Games/*/Unity/CIShots/`)
- CI: `unity` run **46225492573** (push, head `4930581`, contains `4756e2e`) — **success**; jobs `unity (Fold3DSpike)` 5m39s ✓,
  `unity (Origami)` 8m19s ✓, `unity (Sandbox)` 5m01s ✓, `screenshots (Origami)` 42s ✓.

## Result: **APPROVED_WITH_WARNINGS**

All 8 acceptance criteria are met with CI evidence. No blocking defects. Warnings below are for follow-up tasks (023/025/026) or the Orchestrator.

## Local verification

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-022` | OK |
| `python3 -m pytest studio/tests -q` | 62 passed (incl. 9 `test_check_shots.py`, Pillow present) |
| `bash studio/scripts/verify_core.sh Origami` | PASS — 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `check_shots.py --games-with-tour '["Origami","Sandbox","Fold3DSpike"]'` | `["Origami"]` |

## CI evidence per criterion (run 46225492573)

| # | Criterion | Evidence | Verdict |
|---|---|---|---|
| 1 | PPv2 3.5.4 pinned, asmdef refs, new Editor-only Render asmdef, shared EditMode asmdef untouched, ProjectVersion untouched | log: `com.unity.postprocessing@3.5.4 (location: …/PackageCache/com.unity.postprocessing@141166b789e3)`; diff: Runtime/Editor/PlayMode asmdefs + `Unity.Postprocessing.Runtime`; `Origami.Tests.EditMode.asmdef` and `ProjectVersion.txt` not in diff. Test assemblies `Origami.Tests.EditMode.Render.dll`, `Origami.Tests.PlayMode.Render.dll` compiled and ran | ✓ |
| 2 | Colour space default logged first; Linear only in `StudioBuild.Build`; HDR; no fog; Deferred vs Forward tried | `[RenderSetupTests] PlayerSettings.colorSpace=Gamma QualitySettings.activeColorSpace=Gamma graphics=OpenGLCore` (6000.3 default without ProjectSettings.asset = **Gamma**); `[StudioBuild] colorSpace before=Gamma after=Linear (changed=True)`; player `[ShotTour] env … colorSpace=Linear`; no InitializeOnLoad. Scene camera `hdr=True … fog=False`. Deferred: `desk_deferred`/`seated_deferred` `actual=DeferredShading`; WARP mean frame ms desk 255.6 (Fwd) vs 183.0 (Def), seated 292.3 vs 271.8; images visually identical, metrics equal within 0.01 | ✓ |
| 3 | StudioBuild Main Camera with PostProcessLayer + SMAA + resources; runtime reuses `Camera.main` | `[StudioBuild] scene camera: tag=MainCamera hdr=True msaa=False path=Forward ppLayer=True aa=SubpixelMorphologicalAntialiasing volumeLayer=1 resources=Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset uber=Hidden/PostProcessing/Uber fog=False`; player `[ShotTour] camera name=Main Camera … ppLayer=True addedInEditor=False resources=PostProcessResources uberSupported=True bloomShaderSupported=True … volumeLayer=0` | ✓ |
| 4 | ShotTour: own arg only, ShotPoses data (door·desk·seated·counter·bed), rig suspended, OrigamiApp debug hooks, rendered-frame waits, 180 s limit | `[ShotTour] start … poses=8 limit=180s`; per-shot `frames=10` then `5`; states: `seated` `sit=ok take=ok => day 1 mode Seated sheet True overlay None`, `bed` `… bed=ok sleep=ok close:Settlement => day 2 …`, `desk_nopost` `newRun => day 1 …`; `done status=ok exitCode=0 shots=8 seconds=14.1`; `ParseArgument` tested (7 cases) | ✓ |
| 5 | Linux PlayMode device checked → RT shots as artifact; Windows player under WARP with D3D11 + Basic Render Driver; `<G>-screenshots`; games without ShotTour skipped | `[EditorShotTourTests] graphics device=OpenGLCore name="llvmpipe (LLVM 20.1.2, 256 bits)" version="OpenGL 4.5 (Core Profile) Mesa 25.2.8…"`; artifact `Origami-editor-shots` (8 `_rt.png` + shots.json). Windows: `exit=0 seconds=18 pngs=16 d3d11=True warp=True`, `Forcing GfxDevice: Direct3D 11`, `Renderer: Microsoft Basic Render Driver (ID=0x8c)`; artifact `Origami-screenshots` (29 files). detect: `shot_games=["Origami"]`; Sandbox/Fold3DSpike have no editor-shots/screenshots artifacts and no Windows job | ✓ |
| 6 | check_shots.py (+pytest) report-only thresholds; QuickVolume Bloom+Vignette visible, no magenta | check_shots table in step summary; magenta 0.0 % on all 24 images; pairs `desk/desk_nopost` vignette 0.24/0.56 (screen), 0.24/0.60 (RT), editor 0.24/0.54 → "vignette visible: yes"; bloom halo visible around the probe in `player/desk.png`. Brightness warnings (means 0.42–0.62 > 0.35) are report-only as required | ✓ |
| 7 | EditMode config tests; pixel tests Ignore on Null device; CI time measured (≤ +5 min); decisions/alternatives reported | 7 Render EditMode tests passed (colour space, resources, build camera, poses, arg, stripping, grey-card vignette: ratio 0.001 with PPv2 vs 1.000 without). Null-device `Assert.Ignore` present in both pixel tests. Timing vs run 46096898759: tests 4m52s (was 4m12s, **+40 s**), build 3m03s (was 2m25s, **+38 s**; cold Library cache because manifest changed), screenshots job 42s on windows-latest (2x billing) → **≈ +2 min** total | ✓ |
| 8 | Unity compile, EditMode, PlayMode, Windows build pass + screenshot artifacts | EditMode **742/742** (735 existing + 7 new); PlayMode **148**: 147 passed + 1 inconclusive (`OnGui_DrawsTheBookWithBookPanelDraw` — "OnGUI was not called in this environment", pre-existing batch-mode behaviour) + new `Tour_SavesEveryPose…` passed (6.2 s); `[StudioBuild] result=Succeeded errors=0 size=94759568 buildSeconds=38 colorSpace=Linear`; `[PPv2Strip] Hidden/PostProcessing/Uber … 1728 -> 576 variants`; Fold3DSpike and Sandbox green | ✓ |

## Screenshots (what they show)

- **player/desk.png** (1024×720, real screen incl. IMGUI HUD in Korean: day 1/7, 20 coins, prompt "WASD/방향키로 걸어 작업 테이블로 가세요"):
  the wooden worktable from standing eye height, panelled wall, bookshelf left, potted plant right; the HDR bloom probe glows
  with a clear halo; corners visibly darker (vignette). Warm, flat, bright low-poly look — not yet the night mood (expected; 026).
- **player/desk_nopost.png**: same view, no halo, brighter corners → proves PPv2 changes the image.
- **player/door.png**: wide room view with the third-person Crafter character in the foreground (removed by 025/028), rug,
  table, window, navy sky above the wall tops (no ceiling yet).
- **player/seated.png**: fold view — white sheet with dashed centre crease on an orange, very bright table top filling the frame,
  tutorial text and the fold buttons (완성/버리기/되돌리기/…/가이드 끄기) on the right; lamp bloom in the top-right corner.
- **player/bed.png**: bed, nightstand lamp, window, day-2 HUD (date hook works). **counter.png**: counter from behind, dark sky.
- **editor/*_rt.png** (llvmpipe, **Gamma**): same compositions, noticeably more washed-out/yellow; `editor/seated_rt.png` shows a
  large blurred shadow of the hidden character's head (hair curl) on the table in the lower-left.
- No magenta anywhere; no black frames.

## Findings (warnings, non-blocking)

1. **RenderTexture shots are LDR, so bloom is not captured** — `Scripts/Systems/ShotTour.cs` `CaptureRenderTexture`
   (`RenderTexture.GetTemporary(…, RenderTextureFormat.ARGB32, …)`).
   Problem: rendering into an 8-bit target disables the camera's HDR buffer; `player/desk_rt.png` shows the probe as a flat white
   box with no halo while `player/desk.png` has the glow. Impact: the Linux PlayMode "fast probe" (the only shots that exist when
   the Windows job is skipped) cannot judge bloom/tone — the main 026 look parameters. Fix (026 or a small follow-up): render into
   `RenderTextureFormat.DefaultHDR`/`ARGBHalf` and `Graphics.Blit` to an sRGB ARGB32 RT before `ReadPixels`, then add a bloom
   check (probe-halo luminance ring) to check_shots/EditorShotTourTests.
2. **Editor shots are Gamma, player is Linear** (by design, critique A3). Impact: `Origami-editor-shots` and the `shots\editor`
   rows of check_shots will read 0.05–0.15 brighter and more yellow than the player; thresholds from 026 must not be applied to them
   blindly. Fix: label the editor section "Gamma — not for look judgement" in check_shots output, or gate strict checks to
   `shots\player` only when 026 turns on `--strict`.
3. **Dependency direction** — `Scripts/Systems/ShotTour.cs` uses `Origami.Runtime.Gameplay.OrigamiApp`, `CameraRig`, `FoldTable`,
   while ARCHITECTURE §(layers) and line 66 define `Gameplay ─▶ Systems`. Same assembly, so it compiles and there is no cycle of use,
   and the class comment documents the exception. Impact: Systems is no longer a leaf; later tasks may copy the pattern. Fix: in
   023 (architect) either move ShotTour/ShotPoses to `Scripts/Gameplay/Debug/` (or a `Scripts/Debug/` layer above Gameplay) or
   record the exception in ARCHITECTURE.
4. **Test placement** — the PlayMode assembly `Origami.Tests.PlayMode.Render` lives in `Tests/EditMode/Render/PlayModeShots/`
   (forced by file_scope). Works (ran in the PlayMode pass), but a PlayMode asmdef under `EditMode/` is misleading. Fix: next
   task with `Tests/PlayMode/` in scope moves the folder (keep the .meta files to preserve GUIDs).
5. **`-origami-shots` ships in release** (critique B4). The ShotTour doc says "accepted and recorded in DECISIONS by the
   Orchestrator", but `Docs/DECISIONS.md` has no such row yet. Fix (Orchestrator): add the DECISIONS row (debug arg in release:
   only writes PNG/JSON to a caller-given folder, quits; alternative `Debug.isDebugBuild` gate rejected because CI tests the
   release build).
6. **Window size** — requested `-screen-width 1280` but the runner desktop gives `screen=1024x720`; screen PNGs are 1024×720 while
   RT PNGs are 1280×720, so screen vs RT images have different aspect/FOV crops. Impact: minor (check_shots compares only same-name
   pairs). Fix: accept and document, or add `-popupwindow` / set resolution in ShotTour via `Screen.SetResolution(1280,720,false)`
   and wait a frame.
7. **Seated-view character shadow** (observation for 025): in `editor/seated_rt.png` the cut-away character still casts a large
   head shadow over the paper. Not this task's code (ORIGAMI-019 cut-away), disappears with first person (025/028).
8. **Critique A11 (particlesystem module)** was not decided here although the manifest was touched. Not in 022's criteria;
   Orchestrator should record the decision (add module in an architect task, or "flames/dust = unlit cards") before 026.

## Checklist

1. Spec/acceptance: all 8 met (table above).
2. Conventions: no Core change; PPv2 only in Runtime/Editor/test asmdefs; colour space set only in `StudioBuild.Build`; `.meta` files generated (check_meta OK).
3. Boundaries: see finding 3 (documented exception).
4. Null/invalid states: ShotTour guards every step (`Guard`), `NoCamera`, `Timeout` (coroutine watchdog + workflow 300 s kill), report written in `Finish` even on error; `DebugApplyState` never throws and records rejected commands; `LoadPostProcessResources` logs an error on null.
5. Performance/memory: ShotTour only exists with the argument; Cleanup destroys volume/profile/effects/probe/material/mesh/textures; `CameraRigSuspended` adds one bool check per frame. Stripping cuts PPv2 uber variants by 2/3.
6. No unnecessary abstraction; the metric definitions are duplicated between EditorShotTourTests and check_shots.py deliberately (documented).
7. Regression risk: `ProcessFrame` behaviour unchanged when `CameraRigSuspended == false`; all 735 EditMode + 146 PlayMode existing tests pass; Fold3DSpike/Sandbox jobs green and get no screenshot job.
8. Tests: config tests, argument parsing, pose table, stripping, grey-card pixel test, full editor tour; check_shots has 9 pytest cases. `DebugApplyState` is covered only through the tour (adequate for a debug hook).

## Artifacts (local copies)

`/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/ci6/` — `logs/{detect,origami,fold3d,sandbox,screenshots}.log`,
`art/Origami-test-results/`, `art/Origami-editor-shots/`, `art/Origami-screenshots/` (contact_sheet.png, metrics.json, player.log, player/, editor/).
