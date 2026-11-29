# QA ORIGAMI-025 — desk-corner night slice (night lights, post volume, paper look)

- QA: qa-engineer, 2026-11-29
- Branch `claude/serene-fermat-4bwjlo`. Implementation 664f8bc + fix 3702d18. CI head 08cc353.
- Review: APPROVED_WITH_WARNINGS (re-review of fix pass 1, `Reports/review/ORIGAMI-025.md`).
- CI: `unity` run 46236803971, https://github.com/Junho5408/second_game/actions/runs/46236803971. All jobs succeeded: `unity (Origami)` and `screenshots (Origami)`.
- **Result: PASS → COMPLETED**

## Commands run (local)

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (735/735 dotnet) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| `python3 -m pytest studio/tests -q` | 62 passed |
| `python3 studio/scripts/check_shots.py --strict <ci10 player desk.png + seated.png>` | exit 0. Both shots `ok` |
| `python3 studio/scripts/check_shots.py --strict <ci10 all player shots>` | exit 1, **only** because of bed/counter/door (deferred, see below) |
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-025` | `OK` |
| `git diff --stat 2c8d2c5 HEAD -- Core/ Tests/EditMode/` | empty (Core and the EditMode tests are unchanged) |

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Desk corner built from the 024 assets. World-scaled UVs. Template material clones, no Shader.Find | PASS | `WorkshopView.BuildShell`: the floor uses DarkPlanks; the walls have a brick band with plaster above it and a moulding. All of them are built with `UvBoxPart(..., ArtKeys.*Tile)` (metres per tile) and use `Surface()` → `Materials.FromTemplate(MaterialTemplate.Normal)`. The paper uses `FromTemplate(Paper)`. The only `Shader.Find` calls are the existing `Lit`/`Unlit` fallback chains in `Materials.cs`; no Standard lookup was added. 0 "template not found" warnings in player.log. Tests `Walls_BrickBandUnderPlaster_FloorPlanks_WorldScaledUvs`, `MeshFactory_UvBox_*`, `FromTemplate_ClonesKeepKeywords_*` and `TemplateNames_MatchTheEditorTemplateMaterials_AndAllLoad` passed. desk.png shows the desk, lamp, jug, brick and plaster |
| 2 | Night light subset and limits | PASS | `NightLights.cs`: 6 lights = `PixelLightCount` 6. Shadowed: DeskLamp spot and LampGlow point (2, both local, ForcePixel). The moon (0.2), lantern, candle and teal light have no shadows. Ambient #0A0806 = 0.039 (< 0.08). Shadows All/High/distance 12/1 cascade; fog off. The glow cards are LampFlame and LampChimneyGlow. Test `Lights_SixRealtime_TwoShadowedLocalLampLights_WeakMoon_DarkAmbient_QualitySettings` passed |
| 3 | PostVolume (runtime): ACES, Bloom, Vignette, AO ≤ 0.5 | PASS | `PostVolume.cs`: ACES tonemapper, bloom 1.5/1.5/0.5, vignette 0.4/0.4, SAO 0.3. Tests `PostVolume_GlobalOnLayer0_AcesBloomVignette_AoAtMostHalf` and `PostVolume_DestroysItsProfile` passed. player.log has `postVolume=True volumeLayer=0`. Vignette metric with post / without post: 0.25 / 0.72 |
| 4 | Paper look (fibre, front/back colours, crease darkening, contact shadow); fold behaviour unchanged | PASS | `PaperMeshBuilder` diff only adds UVs and tangents and the edge strip that shades inwards (`CreaseShadeWidth` 0.03); the vertex and facet logic is the same. PaperMeshLookTests passed 3/3. FoldTable Drag/Host/View passed 12/11/10. `Paper_TableSheetUsesFibrePaperMaterials_FrontAndBackDiffer_ContactShadowFollowsTheSheet` passed. Core untouched, dotnet 735/735. In seated.png the fibre texture, the dashed crease guide and the soft rim/contact shadow are visible |
| 5 | Desk and seated shots pass the strict thresholds | PASS | desk: mean 0.084, vignette 0.25, magenta 0.0 %. seated: mean 0.201, vignette 0.08, paper **0.725** (≥ 0.30), magenta 0.0 %. Thresholds: magenta < 5 %, mean 0.06–0.35, vignette ≤ 0.8 |
| 6 | Existing PlayMode tests pass; CI compile/EditMode/PlayMode/build pass | PASS | EditMode 798/798. PlayMode 197 tests: 196 passed, 0 failed, 1 inconclusive (the known `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` batch-mode OnGUI case). `Build Finished, Result: Success.` The user screenshot check is the Orchestrator's step |
| 7 | HDR RT capture; 022 temp volume and bloom box removed; strict on player shots only | PASS | `ShotTour.CaptureFormat = RenderTextureFormat.DefaultHDR` (ARGB32 fallback only when unsupported). player.log has `rtFormat=DefaultHDR`. There are no `QuickVolume` or bloom-probe symbols left (grep; only a doc comment says they are gone). Test `ShotTour_CapturesIntoAnHdrTarget` passed. desk_rt mean 0.077 vs desk 0.084 (consistent) |
| 8 | C-195 → C-196; Fade alpha from the caller; template name test | PASS | grep `C-195` in Scripts/Editor finds nothing. `FromTemplate` sets `m.color = color`, alpha included. The template name test passed (PlayMode, via reflection) |
| 9 | Review 024 notes | PASS | Lamp: the renderers have `ShadowCastingMode.Off` and the spot is at y 1.22 (+2 cm); test `DeskLamp_SitsAboveTheOilLampChimney_WhichCastsNoShadow` passed. `PlasterTint` = (1.00, 0.86, 0.64). N-2: Pencils and Notepads are not placed, and the desk is tinted (0.80, 0.74, 0.70); test `DeskProps_..._NoModernClutter_DeskTinted` passed. Neither the pens nor the yellow block appear in seated.png |

## Screenshot check (CI 46236803971, player, D3D11/WARP, Linear, HDR)

| shot | mean | vignette | paper | magenta | strict |
|---|---|---|---|---|---|
| desk | 0.084 | 0.25 | - | 0.0 % | ok |
| desk_rt | 0.077 | 0.11 | - | 0.0 % | ok |
| desk_nopost | 0.169 | 0.72 | - | 0.0 % | ok |
| seated | 0.201 | 0.08 | 0.725 | 0.0 % | ok |
| seated_rt | 0.172 | 0.05 | 0.621 | 0.0 % | ok |
| counter | 0.059 | 0.17 | - | 0.0 % | mean < 0.06 (deferred) |
| door | 0.041 | 0.20 | - | 0.0 % | mean < 0.06 (deferred) |
| bed | 0.023 | 0.54 | - | 0.0 % | mean < 0.06 (deferred) |

Deferred, not counted as QA failures: counter, door and bed fail the strict mean. They are outside this desk-corner slice
("나머지 방은 아직 그대로여도 됨"). Review W-4/W-6 assigns their strict check to the full-room task (026b), which adds the fireplace
and balances the rest of the room.

Visual check (Read tool):
- desk.png: a warm, mostly dark frame. The lamp flame is a small bloomed hot spot, the brick texture is readable, and light falls
  off in a pool around the lamp. No magenta, no missing or floating props.
- seated.png: the paper is the brightest surface and is not blown out. The fibre, the crease guide and the soft edge shadow are
  visible. The desk wood is dark red-brown. The UI is readable.

## Bugs

None found that fail a criterion. Known non-blocking items from the review stay open for later tasks:
- W-1: the brass jug renders almost black (026b reflection probe).
- W-2: the plaster texture shows vertical seams; it reads as boards in desk.png (024b asset).
- W-4/W-6: the strict means of bed, door and counter (026b).
- W-5: the bare desk top (024b/027).
- W-7: desk_rt 0.077 is under the 0.08 soft target. The gate is the screen shot.

## Tests added

None. The 11 new WorkshopNightTests, the 3 PaperMeshLookTests and the adapted WorkshopArtTests already cover the criteria. All of
them passed in CI.

## Untested areas

- The subjective look on real GPUs: CI renders with WARP. The user screenshot check is still pending, as the Orchestrator's step.
- Bloom strength on hardware HDR displays.
- Performance and frame time with 6 pixel lights and 2 soft shadows (no perf measurement in CI).
