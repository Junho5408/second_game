# QA — ORIGAMI-023: first-person/night contracts, ArtImportRules v3, template materials, test moves

- QA: qa-engineer · 2026-11-29 · branch `claude/serene-fermat-4bwjlo`
- Implementation `0ae5a0f` (+ `3644873` status, `469e779` DECISIONS rows). Review: APPROVED_WITH_WARNINGS (`Reports/review/ORIGAMI-023.md`).
- CI: `unity` run 46229468211, head `469e779` (contains `0ae5a0f`; `git merge-base --is-ancestor` true). Details in `Reports/build/ORIGAMI-023.md`.
- Commits after `469e779` (`cbb315b`, `8b80dd4`) touch only DECISIONS.md, the review report and task JSON files, so nothing Unity-relevant changed after CI.

## Result: **PASS**

All 10 acceptance criteria pass. All verification items pass (review, unity-compile, unity-editmode, unity-playmode).
I found no bugs. The review warnings W-1..W-4, N-1 and N-2 are documentation gaps that later tasks will close. The Orchestrator already moved them to 024/025/026a. They are not QA failures.

## Local regression

| Command | Result |
|---|---|
| `python3 -m pytest studio/tests -q` | 62 passed |
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==`, 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git ls-files -z Games/Origami/Unity/Assets/Game/Art \| grep -zv '\.meta$\|\.md$' \| xargs -0 du -cb` | 2,191,540 total (matches CREDITS / §14.8) |

## Acceptance criteria

| # | Criterion | Verdict | Evidence |
|---|---|---|---|
| 1 | C-193 first person, C-191 `PaperToWorld`, C-194 HUD, C-195 props on existing Core API, C-180/C-192 API unchanged | **pass** | `INTERFACE_CONTRACTS.md:1017-1143`: `InputFrame.Look`/`Unfocused`, `CameraRig.EyeHeight 1.55`, `WalkFieldOfView 60`, `CursorPolicy.Locked(mode, overlay)`, aiming with `Bounds.IntersectRay`, `CharacterView` deleted, ShotPoses = C-198. **Truth table vs F-002 AC-08** (`FEATURE_SPECS.md:62-74,85`): only Walking × None is true. The table covers the 6 modes × 5 `Overlay` values. Core `WorkshopMode` has Walking/Seated/Bookshelf/Counter/SleepConfirm/Ended. Core `Overlay` has None + the 4 overlays named in F-002 (pause, new-run confirm, settlement, result), so the 30 cells include the 12 design cells. The Stand frame locks because the function reads only mode and overlay, and gaze is ignored during the 0.6 s blend (step 3 `!CameraRig.Blending`). This matches AC-08. C-191 `PaperToWorld`/`TryGetPaperWorldBounds` at `:953-961`. C-194 coin + money at `:1156`. C-180 diff adds only notes ("API 변경 없음", `:847-849`). The C-192 diff is a single "API 변경 없음" line. The `DiagramRaster.RenderShape(PaperState, double, bool, int)` used by C-195 exists (`Scripts/Book/DiagramRaster.cs:120`) |
| 2 | ARCHITECTURE §14 update | **pass** | §14.8 texel density 128-256 px/m (`:437`), JPG only/no EXR (`:342`, A2-22), grade pass (`:438`), budget re-measured (working tree ≤ 50 MB, history ≤ 30 MB, ≤ 3 MB per asset/file, `:450-451`, A2-26), templates §14.5, glow = unlit HDR card (`:159`), lights: max 2 shadowed, both local (`:167`), `pixelLightCount 6` (`:166`), `shadowDistance 12` (`:168`), no fog (`:157`, `:413`), PPv2 volume owner `Systems/PostVolume` (`:156`), SFX folder §14.10 |
| 3 | ArtImportRules: suffixes, name binding + `_NORMALMAP`, per-material, size classes, smoothness/metallic, glass Fade | **pass** | Tests (read against the list): `NormalSuffixes_AreNormalMaps` (`_NormalGL`, `_nor_gl`, `_Normal`, `_nrm`, upper case); `Textures_GetTypeAndColourSpaceFromTheSuffix_AndSizeFromTheSet` (real 8×8 PNG imports: NormalMap + linear, MetalGloss linear, Props 512 / PropsSmall 256 / Surfaces 1024 / Paper 512); `SizeClass_FromTheArtSet`; `MultiMaterialModel_GetsOneRulePerMaterial_AndMapsBoundByName` (2-material OBJ: wood albedo + normal bound by material name, `IsKeywordEnabled("_NORMALMAP")`, wood smoothness; glass = Fade, no model-name fallback, alpha < 1); `KindRule_SetsSmoothnessAndMetallic` (7 kinds); `GlassRule_IsStandardFade_WithTranslucentColour`; `Keywords_FollowTheBoundMaps`; `FindMap_BindsByMaterialName_ThenModelName_CaseInsensitive`; `LegacySetModel_KeepsTheOrigami017Rule`. All passed in CI (56/56 in `Origami.Tests.EditMode.ArtImport.dll`) |
| 4 | Templates generated into Resources at build time; Editor-only asmdef tests; AssetPipeline tests pass | **pass** | asmdef `includePlatforms: ["Editor"]`. Before tests: `editmode.log:431 Executing IPrebuildSetup for: Origami.Tests.ArtImport.TemplateMaterialsPrebuild.` → `:455 [TemplateMaterials] 5 templates in …/MatTemplates: Plain[] Normal[_NORMALMAP] MetalGloss[…] Fade[_ALPHABLEND_ON] Paper[_NORMALMAP]`. PlayMode: `playmode.log:918` → `:969` → `:1007 Reloading assemblies for play mode.` (generated before play mode). Build: `run.log:12831 [TemplateMaterials] 5 templates …`, `:12845 [StudioBuild] template materials: 5 …`, then `:17774 Build Finished, Result: Success.` PlayMode `AssetPipelineTests` passed (PlayMode 0 failures) |
| 5 | Unity CI compile, EditMode, PlayMode | **pass** | 0 `error CS` in run/editmode/playmode logs. EditMode 798/798 (735 + 56 + 7). PlayMode 148 = 147 passed + 1 inconclusive (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, OnGUI not called in batch mode; already present in ORIGAMI-022), 0 failed |
| 6 | Prop/paper overlap rule in C-195 | **pass** | `INTERFACE_CONTRACTS.md:1195-1200`: no overlap → Home; push outwards (book −x, stack +x) to `BookMinX`/`StackMaxX`; otherwise Hidden. Grabbing the paper wins over the book click (`:1201`). DECISIONS row 52 says "흐리거나 숨는다". The contract picks hide only and gives a reason (Fade sorting, determinism, A2-28). This narrows the decision but does not contradict it |
| 7 | F-014 verification method | **pass** | C-197 (`:1226-1287`): `Requests`/`Count`/`ClearRequests`/`LoopSource`/`Attenuation`, `Played=false` without clips, `isPlaying` asserted only outside batch mode. Every F-014 one-shot event maps to an observable Core read. Discard → crumple works through `FailureCount` (GAME_RULES:139 "실패 수 +1"). Rejected commands make no request (R-019). Pause scales volume by 0.3. Sound continues after focus loss. AC-01..AC-04 test recipes given; AC-05 is a 029 file check |
| 8 | §7/§8 physics correction, ShotTour exception, old F-013 AC-03 citation | **pass** | `ARCHITECTURE.md:172-173` (module resolved as a dependency, ban kept), `:195`, A2-6 note `:260`. ShotTour exception at `:73`, `:83`, `:115`, A2-29 `:283`, and `CODING_CONVENTION.md:58` (coroutine, `unscaledDeltaTime`, Systems→Gameplay). `ARCHITECTURE.md:296` now marks the old F-013 AC-03 as "옛 번호 … AC-04". The current F-013 AC-03 (`FEATURE_SPECS.md:304`) is cited correctly by C-194/C-195. One stale "0.5초" remains (review W-1, assigned to 025) |
| 9 | Test hooks: focus loss, fold sound at animation end | **pass** | `InputFrame.Unfocused` (step 0, same-frame unlock, hook table `:1136`). `FoldTable.AnimationEndSerial/AnimationEndKind` (`:955-956`) drive `paper_fold`/`paper_crease` at animation end, so the sound comes through Runtime as QA-021 asked (`Reports/qa/ORIGAMI-021.md:39-40`) |
| 10 | ShotTour exception recorded; PlayModeShots → `Tests/PlayMode/Render/` with .meta kept | **pass** | `git show -M 0ae5a0f`: folder .meta, asmdef, asmdef.meta, cs.meta are 100 % renames, the .cs is a 90 % rename (comment + `[PrebuildSetup]`). Folder GUID `9ecb13f290134fa094852a841fd10cb7` is the same before (`ddade44:…/EditMode/Render/PlayModeShots.meta`) and after (`PlayMode/Render.meta`). `git log --follow` on `EditorShotTourTests.cs.meta` reaches back to ORIGAMI-022 `4756e2e`. CI ran `Origami.Tests.PlayMode.Render.dll` (1 test, passed) |
| — | CREDITS tidy | **pass** | `_PipelineSample/CasualMale.fbx` row removed (the file is gone: the folder now holds only Chair.fbx and PaperSwatch.png), Crafter row reworded, budget section re-measured and matches. The "with .meta/.md" figure is slightly off (review N-2, cosmetic) |

## Bugs

None.

## Tests added

None. This task is mostly contracts and docs. Its code (ArtImportRules v3, TemplateMaterials) already has 56 EditMode tests, and they cover every rule in criterion 3. I found no rule without a test.

## Untested / not verifiable here

- The contracts C-193/C-195/C-197 are only specifications. Their runtime behaviour (cursor lock, overlap sliding, sound log) is tested in 025/027/030.
- `_nrm` and upper-case normal suffixes are tested at classification level only. The real import test uses `_NormalGL` and `_nor_gl`.
- The classifier heuristics (review N-1, e.g. `RockingChair` → Stone) are not tested on real art. 024a/024b should check their import output.
- The templates are not used at runtime yet (026a), so the screenshots look the same as in 022.
