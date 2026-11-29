# Origami art-direction plan: "the night lamp-lit workshop" (ForgeTax reference)

Inputs: the style, render, assets and design reports in `scratchpad/artdir/{style,render,assets,design}.md`, and the reference screenshots `scratchpad/ref/t_ss1-4.jpg`.
Repo facts I re-checked:
- `Games/Origami/Docs/DECISIONS.md:48`: on 2026-11-29 the user chose **first person** and a **night lamp-lit workshop** ("밤의 등불 공방"), with the game rules unchanged.
- `Tasks/ORIGAMI-020.json` exists. It is BACKLOG, owned by architect: "아트 적용 후 기술 문서 정리".
- `.github/workflows/unity.yml`:
  - the Windows build runs on `ubuntu-latest` through `game-ci/unity-builder@v4`, `StudioBuild.Build`;
  - the build artifact is `<G>-windows-build`;
  - changing the workflow re-verifies **every** game (lines 64-66).
- `Editor/StudioBuild.cs` saves an empty generated scene `Assets/Game/Scenes/Generated/Bootstrap.unity`.

---

## 1. Executive summary for the user (Korean, 10 lines)

1. 허접해 보이는 가장 큰 이유는 모델보다 **조명**입니다. 지금은 대낮처럼 밝고 그림자가 약한데, ForgeTax는 거의 깜깜한 방에 따뜻한 불빛 몇 개만 있어요.
2. 그래서 방을 **밤의 공방**으로 바꿉니다. 책상 램프, 벽난로, 계산대 등불, 침대 옆 촛불, 창문으로 들어오는 푸른 달빛이 전부입니다.
3. 화면 전체에 **빛 번짐, 가장자리 어둡게, 영화 같은 색감**을 넣는 효과를 추가합니다. 먼저 작은 시험으로 안전한지 확인합니다.
4. 이미 고르신 대로 **1인칭**으로 바꿉니다. 캐릭터가 화면에 나오지 않으니 "캐릭터가 허접하다"는 문제가 사라집니다.
5. 단색 장난감 같은 가구(Kenney)는 모두 빼고, **나뭇결·벽돌·회벽 질감이 있는 무료(CC0) 가구**로 바꿉니다. 출처는 Poly Haven입니다.
6. 화면을 덮는 글상자 대신 **벽 달력(지난 날에 X 표시), 책상 위 종이 더미, 가격표, 칠판**처럼 방 안의 물건이 정보를 보여 줍니다. 화면에는 왼쪽 아래 동전과 금액만 남습니다.
7. 접기 규칙, 판매, 7일, 엔딩 같은 **게임 규칙은 그대로**이고, 기존 규칙 테스트 735개도 그대로 통과해야 합니다.
8. 앞으로 테스트가 돌 때마다 **게임 화면 사진을 자동으로 찍어** GitHub Actions에 올립니다. 게임을 실행하지 않아도 분위기를 확인하실 수 있어요.
9. 질감 파일 때문에 그림 용량 한도를 30MB에서 **50MB로** 올립니다. 파일 하나는 3MB를 넘지 않게 합니다.
10. 정해 주실 것은 두 가지입니다. 접을 때 손을 보여 줄지(추천: 처음엔 손 없음), 질감을 얼마나 사실적으로 할지(추천: 낡은 사실 질감을 약간 거칠게)입니다. 중간에 사진으로 한 번 확인받겠습니다.

---

## 2. Decisions

### D1. Camera: first person (no player model)
- **Why:**
  - The user asked for the ForgeTax feel and has already chosen first person (DECISIONS:48).
  - The complaint names "the character" specifically. First person removes the on-screen character instead of trying to polish it.
  - ForgeTax shows no body or hands: the held item floats in front of the camera (t_ss1-4).
  - Third person (option 2 in design.md) would keep the dollhouse 47° view and repeat ORIGAMI-019's problems: floating feet when seated and foot sliding.
- **Values:**
  - eye height 1.55 m; **vertical FOV 70**;
  - pitch clamp ±80°;
  - no head bob and no camera lag (against motion sickness);
  - a 2 px off-white centre dot (`#E9E7E1`, alpha 0.8);
  - the object under the cursor is highlighted with a warm rim/tint.
- **Movement:** WASD relative to the view yaw. The Runtime rotates the input vector before calling `RoomMotion.Step` (C-180), so there is **no Core diff**.
- **Cursor:** locked only while walking with no overlay open. A single pure rule function `CursorPolicy.Locked(mode, overlayOpen)` decides it and has a table test.
- **Sitting:** a 0.6 s eased blend into the existing `FoldTable.GetSeatedCameraPose` (pitch 58°, 0.44 m). The seated pose and the folding interaction (F-005) do not change.
- **Removed:** `CharacterView`/`CharacterClips` are deleted.

### D2. Render pipeline and post-processing: Built-in RP + Post Processing Stack v2 (`com.unity.postprocessing` 3.5.4), gated by a spike
- **Conflict resolved:**
  - The style report preferred a hand-written effect shader.
  - The design report assumed "no post package, use glow cards".
  - The render report recommended PPv2.
  - **Decision: PPv2**, for three reasons:
    1. Bloom, a filmic tone curve and a strong vignette are measured, defining traits of the reference. For example, the fire core rolls off to `#FDDD8E` instead of clipping, and the ss4 corner/centre brightness ratio is 9/44.
    2. PPv2 runs on the Built-in RP and can be built entirely from code (`QuickVolume`, `CreateInstance<Bloom>()`).
    3. It keeps the Standard materials, `ArtImportRules`, `Materials.cs`, the 16-variant stripping and every existing test.
  - **URP 17.3.0 is rejected:**
    - every material would render magenta;
    - the import rules and tests would need rewriting;
    - pipeline assets would have to be built at build time;
    - cold CI cost is +5-15 min.
  - **The hand-written shader is the fallback** if the spike (ORIGAMI-022) fails twice. It would be one `OnRenderImage` pass in `Resources/`: downsampled bloom, ACES approximation, vignette.
  - Glow cards (unlit HDR quads) are used **in addition** to bloom, as the light sources bloom picks up.
- **Volume starting values** (render.md):
  - ACES tonemapping, post-exposure +0.3, temperature +10, saturation −10;
  - Bloom intensity 2 (threshold 1.0, soft knee 0.5);
  - Vignette 0.40 (warm black `#090604`, smoothness 0.4);
  - **Scalable AO** 1.0 (radius 0.25). Not MSVO, which needs compute and is riskier on the WARP renderer;
  - SMAA.
  - No film grain, no depth of field (the reference has neither).
- **Project-level settings, all in architect Editor code:**
  - Linear colour space through an `[InitializeOnLoad]` editor class that sets `PlayerSettings.colorSpace`. The current value is unverified because `ProjectSettings/` has only `ProjectVersion.txt`, so the spike logs it first.
  - `cam.allowHDR = true`.
  - `StudioBuild` creates a Main Camera in the Bootstrap scene with a `PostProcessLayer`, initialised with the package's `PostProcessResources` (the main player-build risk). `CameraRig` already prefers `Camera.main`.
- **Fog: overrides ARCHITECTURE §14.5 ("no fog").**
  - `StudioBuild` enables `ExponentialSquared` fog on the generated scene before `SaveScene`, so the fog shader variants survive stripping.
  - Runtime then sets density about 0.035, colour `#0E0906`.
  - Proven in the spike screenshots; if fog variants still strip, fog is dropped (it is optional).

### D3. Lighting plan (developer, ORIGAMI-026)

| Light | Type | Colour | Intensity | Shadows | Notes |
|---|---|---|---|---|---|
| Moon through window | Directional | `#8FA8D8` | 0.2 | soft | The only cool accent. The window is a real hole in a now **closed** room (full south wall + ceiling), so the moon makes a shaft, not general fill |
| Desk lamp (fold table) | Spot, 70° | `#FFB36B` | 2.8 | soft (shadowed local #1) | Keeps the paper readable; glowing shade card |
| Fireplace (the "forge" of our room) | Point | `#FF8A3D` | 2.5, flicker ±15 % at 0.5-2 Hz from a seeded noise | soft (shadowed local #2) | Code-built brick box + emissive flame cards; the main bloom source |
| Counter lantern | Point | `#FFC27A` | 1.4 | none | `lantern_chandelier_01` model + glass glow |
| Bed candle | Point | `#FFA552` | 0.8, small flicker | none | Code-built candle + flame card |
| Display-shelf accent | Spot, narrow | `#6FB7C8` (teal) | 0.8 | none | Echoes the teal display cases in ForgeTax |

- **Ambient:** flat `#0A0806` (about 0.04), replacing today's Trilight 0.62/0.55/0.34 (`WorkshopView.cs:70-75`).
- **Light limits:**
  - `QualitySettings.pixelLightCount = 6`, set at runtime;
  - **at most 2 shadowed local lights**, because each shadowed point light renders a cubemap (6 passes) every frame;
  - shadow strength 0.9 (was 0.6).
- **Reflections:** one realtime box-projected reflection probe (`ViaScripting`), rendered once after the room is built, so brass and glass catch the warm lights.
- **Contact darkness:** PPv2 AO, plus code-generated soft blob-shadow quads under the bed, counter, shelves and stool.

### D4. Materials and textures
- **Conflict resolved:**
  - The style report proposed a UV-free triplanar "grain" shader; the assets and design reports proposed real CC0 PBR textures.
  - **Decision: real textures on the Standard shader, and no custom shader.**
  - Why: Poly Haven models ship with proper UVs and maps; the code-built pieces (door, window frame, fireplace, paper rolls, candle) are cubes and cylinders from `MeshFactory`, which already have UVs; a custom shader would add a stripping and compile risk we can't see without the Editor.
- **Look, a slightly chunky worn texture to match ForgeTax's low-res, visibly pixelled stone/brick:**
  - surfaces (walls, floor) at **1K** with tiling chosen so the texel density is about 256 px/m (coarse);
  - props over 30 cm at 1K, props under 30 cm at **512 px**;
  - `ArtImportRules` sets `maxTextureSize`; bilinear filtering;
  - point filtering is **not** adopted, because it shimmers in motion without TAA.
- **Smoothness is fixed per material type** (Standard wants smoothness in alpha, and Poly Haven ships roughness):
  - wood 0.2, plaster/brick 0.05, paper 0.1, brass 0.55 with metallic 0.8, glass 0.9;
  - real smoothness maps (roughness inverted into alpha with Pillow) only for 2-3 metal props.
- **Import rules (architect, ORIGAMI-023):**
  - normal-map suffix `_nor_gl` is accepted, or files are renamed to `<Name>_NormalGL.jpg`;
  - Poly Haven FBX broken texture paths: the textures are bound explicitly by name convention `<Name>_Albedo.jpg` / `<Name>_NormalGL.jpg`;
  - a per-material map for multi-material models (lantern glass, oil-lamp flame);
  - keep fitting by bounds (`ModelFit`), although the FBX `UnitScaleFactor` is 1.0.
- **Emissive:** unlit HDR quads (`Sprites/Default`, colour ×2-6) picked up by bloom. **Not** Standard `_EMISSION` on runtime materials, which gets stripped.
- **Palette (measured from the reference, style.md):**
  - blacks `#090604`;
  - wood `#2E170A` / `#57351C`;
  - plaster `#C19E6F`, kept dark by the lighting, not by the albedo;
  - fire `#F57637` → `#FDDD8E`;
  - brass `#EFDDA1`;
  - one teal accent `#144A58`;
  - ink red `#661710`;
  - UI off-white `#E9E7E1` and gold `#F9CA20`.
  - The folding paper stays the cleanest, brightest surface in the room: it is the subject.

### D5. Asset list (CC0 only; every route was tested by the asset or design researcher)
- **Rule: one style.** No flat Kenney piece stays in view: they are swapped in 026 and deleted in 028. The Crafter character is deleted.
- **Sources:**
  - Poly Haven via `api.polyhaven.com/files/<id>`, downloading from `dl.polyhaven.org`. A User-Agent header is required (403 without one). The licence is https://polyhaven.com/license.
  - Code-built pieces use ambientCG textures (`ambientcg.com/get?file=<Id>_1K-JPG.zip`, licence at https://docs.ambientcg.com/license/).

| Role | Pick (source) | Measured / est. size | Note |
|---|---|---|---|
| Walls | `red_brick_03` (PH tex) lower band + `plastered_wall_02` (PH tex) upper | 1.65 + 1.40 MB | torn-plaster look of t_ss1 |
| Floor | `dark_wooden_planks` (PH tex) | 1.36 MB | |
| Ceiling beams | `wood_table_001` (PH tex) on code-built beams | 0.27 MB | ceiling is new (closed room) |
| Workbench / fold table | `WoodenTable_01` (PH, 952 tris) | 0.36 MB | 1.80×0.55×0.66 m; fit to RoomLayout |
| Chair | `painted_wooden_chair_01` (PH) | 0.35 MB | seat height re-aligned to sit pose |
| Bookshelf | `wooden_bookshelf_worn` (PH, 10k tris) | 2.11 MB | `Shelf_01` 0.41 MB if over the cap |
| Counter | `vintage_wooden_drawer_01` (PH, 1.09 m) | 1.39 MB | |
| Bed | `GothicBed_01` (PH) | 1.23 MB | |
| Nightstand | `ClassicNightstand_01` (PH) | 0.36 MB | holds the candle |
| Counter lantern | `lantern_chandelier_01` (PH) | 1.15 MB | multi-material (glass) |
| Desk lamp | `vintage_oil_lamp` (PH) | 1.29 MB (assets) / 2.9 MB (design, with all maps) | take the 1K albedo + normal only |
| Books (desk, shelf) | `book_encyclopedia_set_01` (PH, 67k tris) | 1.98 MB | 512 px textures; not `decorative_book_set_01` (28 MB) |
| Paper stack (in-world paper count) | `office_notepads` (PH) + `postcard_set_01` | 0.91 + 0.43 MB | |
| Tools (desk clutter) | `magnifying_glass_01`, `measuring_tape_01` (PH); `scissors.obj` (OpenGameArt "11 Common Household Items", CC0, zip 222,870 B) | 0.33 + 0.32 + ~0.06 MB | |
| Crate clutter | `wooden_crate_01` (PH) | 1.50 MB | |
| Popular-model board | `standing_chalkboard_01` (PH) | 1.43 MB | in-world "popular model" |
| Rug | `fabric_pattern_05` (PH tex) on a quad | 1.70 MB | |
| Code-built (no good CC0 model) | door, window frame, fireplace, candles, paper rolls, cutting mat, paper cranes on strings, wall calendar | ambientCG `Paper003` + reuse of the textures above, ~1.5 MB | `large_castle_door` is 2×3 m; `wooden_candlestick` is 8-9.5 MB; `Lantern_01` is 14.2 MB, all rejected |

- **Total:**
  - about **22-24 MB** of new art (assets.md estimate, plus the paper texture);
  - the existing `Art/` is 2.4 MB, and the Kenney/Crafter part of it is deleted in 028;
  - CREDITS.md lists every author from `api.polyhaven.com/info/<id>`.

### D6. UI direction
- **The world becomes the HUD** (t_ss1-4 have only a coin count bottom-left):
  - **Wall calendar:** 7 paper days; past days get red X marks (`#661710`), today is circled, and special days get icons. It is a code-drawn `Texture2D` on a paper quad.
  - **Paper stack on the desk:** the height reflects the paper count. A small digit tag shows the exact number.
  - **Price tags** at the display slots and the **chalkboard** at the counter show the popular model's diagram glyph from `DiagramRaster`.
  - **The book** lies on the desk; interacting opens the existing `BookPanel`.
- **World text is digits and icons only.** Korean text stays in IMGUI panels (they already have `KoreanFont`). This avoids a 3D-font and CJK-glyph problem in the code-first pipeline.
- **On-screen walking HUD:** coin icon + money, bottom-left, gold `#F9CA20` on a soft dark shadow, plus the centre dot. Everything else from F-013 AC-03 moves into the world.
- **IMGUI stays** (no UI Toolkit migration in this plan). One code-built `GUISkin`:
  - dark walnut panel `#2E170A` at 92 % alpha with a 1 px brass border `#EFDDA1`;
  - off-white text `#E9E7E1`, gold headings;
  - paper-coloured (`#E9E2D0`) panels for the book and dialogue.
  - IMGUI draws after PPv2, so it is not bloomed or graded. That is intended.

### D7. Budget change
- The art budget goes from **30 MB to 50 MB** in the repo (plain git, no LFS).
- **Hard cap of 3 MB per asset**, including all its maps.
- Textures at most 1K; 512 px for props under 30 cm.
- Only albedo + GL normal maps are committed, except smoothness for the ≤3 metal props.
- **Justification:**
  - The recommended set measures about 22-24 MB on top of the 2.4 MB already there, which leaves no headroom at 30 MB.
  - Kenney/Crafter are deleted at the end, but ORIGAMI-024 and 025 need both sets in the repo simultaneously.
- **Build size:** the Windows build will grow by an estimated 35-45 MB (unmeasured). ORIGAMI-024 must report the measured artifact size before and after.

---

## 3. Open questions for the user (max 2; each has a default we proceed with if unanswered)

1. **Hands while folding?** ForgeTax shows no hands.
   - **Default: no hands.** The paper floats in front of the camera at the desk, as in the reference. This also avoids another "crude body part".
   - Alternative: stylised mitten hands, code-built, shown only in the fold view, pinching the grabbed corner. They would be added after the screenshot review as a separate task. The OGA "Low Poly Arms (Rigged)" FBX, 46,844 B, is a candidate but unvalidated.
2. **How realistic should the textures be?**
   - **Default: worn, realistic wood, brick and plaster (Poly Haven) at a coarse texel density.** This is closest to ForgeTax's chunky textured look.
   - Alternative: hand-painted or pixel-art textures. There is no ready CC0 set that covers our furniture, so this would mean more code-made textures and more time.
   - The user sees the default on the first screenshot artifact (after ORIGAMI-022) and again after ORIGAMI-026, before the UI pass.

(First person is not an open question: it is already the user's recorded choice, DECISIONS:48.)

---

## 4. Task DAG (ORIGAMI-021 onward)

- **Paths:** all are under `Games/Origami/` unless they start with `.github/`. `U/` = `Games/Origami/Unity/Assets/Game/`.
- **ORIGAMI-020** (BACKLOG, architect, "아트 적용 후 기술 문서 정리") is **folded into ORIGAMI-023** and set CANCELLED with a note pointing there.

```
021 (design spec) ─┐
                   ├─> 023 (contracts, import rules, budget) ─┬─> 024 (CC0 assets) ──────┐
022 (render spike  ┘                                          └─> 025 (first-person) ────┴─> 026 (night lighting, room, materials)
     + CI screenshots)                                                                         │
                                                                [user reviews screenshots] ────┘
                                                                         └─> 027 (in-world UI + HUD + skin) ─> 028 (Kenney/Crafter cleanup)
```

**Parallelism:**
- 021 ∥ 022: disjoint scopes; the spike changes no gameplay.
- 024 ∥ 025: `Art/` versus Gameplay/UI files.
- Everything else is serial, because 025, 026 and 027 all touch `WorkshopView.cs`, `OrigamiGui.cs` or tests.

### ORIGAMI-021: First-person night-workshop spec (game-designer)
- **Scope:** `Games/Origami/Docs/design/`
- **Depends on:** none
- **Verify:** review
- **Acceptance:**
  - GAME_DESIGN "시점과 공간" is rewritten to first person, with no player model, and the night lamp-lit workshop is defined.
  - F-002 is rewritten:
    - movement relative to the view, mouse-look;
    - pitch ±80°, eye 1.55 m, FOV 70;
    - the cursor-lock rule table (mode × overlay → locked);
    - no head bob;
    - AC-02/03/04/04b are re-expressed and AC-06 is replaced.
  - F-003 AC-05 gets the centre dot and the highlighted target; F-003 AC-06 (stand-up position) is unchanged.
  - New ACs:
    - F-007 AC-06: the desk book opens BookPanel;
    - F-010 AC-06: price tags;
    - F-011 AC-07: the chalkboard;
    - F-013 AC-03: the walking HUD is coin + money only, and day, paper and popular model are shown in the world.
  - CONTENT_SPECS §6 has:
    - a closed room (full south wall, ceiling, window hole);
    - the light list D3 with colours and intensities;
    - the surface list D5;
    - a fireplace;
    - a wall calendar with 7 days, X marks and today circled;
    - world text limited to digits and icons.
  - Every AC tagged [Core] is **byte-identical** to before; the reviewer checks this with `git diff`.

### ORIGAMI-022: Render spike — PPv2, Linear, HDR, build camera, fog, CI screenshot job (architect)
- **Scope:**
  - `Unity/Packages/manifest.json` (+ `packages-lock.json`)
  - `U/Editor/StudioBuild.cs`
  - `U/Editor/RenderSettingsBootstrap.cs` (new, `[InitializeOnLoad]`: Linear colour space)
  - `U/Scripts/Systems/ShotTour.cs` (new)
  - `U/Tests/EditMode/Render/` (new)
  - `.github/workflows/unity.yml`
  - `studio/scripts/check_shots.py` (new)

  The Orchestrator explicitly assigns the shared workflow file and the studio script to this task.
- **Depends on:** none
- **Verify:** review, unity-compile, unity-editmode, unity-playmode, unity-build
- **Acceptance:**
  1. `com.unity.postprocessing` is pinned to **3.5.4**, and `ProjectVersion.txt` is untouched.
  2. The CI log prints `PlayerSettings.colorSpace` before and after the change, and after it is `Linear`.
  3. `StudioBuild` writes a Main Camera with `PostProcessLayer` and SMAA, initialised with `PostProcessResources` loaded through `AssetDatabase`. It enables ExponentialSquared fog on the generated scene before `SaveScene`. `allowHDR = true`.
  4. `ShotTour`:
     - is activated only by the player argument `-origami-shots <dir>`. This is our own argument; Unity has no built-in `-capture-shots`;
     - sets the camera to fixed world poses directly, bypassing `CameraRig`, so it survives the switch to first person. The poses are: door view, desk view, seated fold view from `FoldTable.GetSeatedCameraPose`, counter and bed;
     - waits 10 frames per pose;
     - saves 1280×720 PNGs with `ScreenCapture.CaptureScreenshot`;
     - writes `shots.json`, then calls `Application.Quit(0)`. If it fails or times out after 60 s it quits with a non-zero code.
  5. A new `screenshots` job in `unity.yml`:
     - needs the `unity` job and runs on `windows-latest`, with `timeout-minutes: 15` and no Unity licence;
     - downloads `<G>-windows-build`;
     - runs `<G>.exe -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile shots.log -origami-shots shots` (D3D11 falls back to WARP software rendering);
     - uploads `<G>-screenshots` (PNGs + log);
     - writes a metrics table to `$GITHUB_STEP_SUMMARY`. The images are in the artifact, because summaries cannot embed artifact images.
     - Games without `ShotTour` are skipped.
  6. `check_shots.py` (Pillow) fails the job if any shot:
     - is more than 5 % magenta (R>200, G<60, B>200);
     - has a mean luminance outside **0.06-0.35** (ForgeTax measures 20-51/255, i.e. 0.08-0.20);
     - has a vignette ratio (mean of the 10 % corner patches / mean of the central 20 %) **> 0.8**;
     - or, for the seated shot only, has a mean luminance in the central 30 % (the paper) below 0.30.
     
     This spike runs with the current bright room, so the luminance and readability thresholds are **report-only** (warn) here. 026 makes them blocking.
  7. A minimal QuickVolume with Bloom + Vignette is enabled by `ShotTour` only, for the spike. The artifact shows visible vignette and bloom on the window glass, and no magenta.
  8. EditMode config tests:
     - Linear colour space;
     - the build scene's camera has a `PostProcessLayer` with resources;
     - fog enabled in the generated scene.

     Any pixel test is `[Ignore]`d when `SystemInfo.graphicsDeviceType == Null`.
  9. DECISIONS records:
     - the PPv2 choice and why URP was rejected;
     - the Built-in RP phase-out as a long-term risk;
     - the fallback order if this fails twice: (a) the Linux standalone build + `xvfb-run` + Mesa llvmpipe `-force-glcore` for screenshots; (b) a hand-written `OnRenderImage` post shader instead of PPv2.
  10. The cold-cache CI time increase is measured and reported. The target is ≤ +5 min, including the screenshots job.

### ORIGAMI-023: Contracts, architecture, import rules, budget; absorbs ORIGAMI-020 (architect)
- **Scope:** `Games/Origami/Docs/tech/`, `U/Editor/ArtImportRules.cs`, `U/Tests/EditMode/ArtImport/` (new)
- **Depends on:** 021, 022
- **Verify:** review, unity-compile, unity-editmode, unity-playmode
- **Acceptance:**
  - Contracts:
    - **C-193:** `InputFrame.Look`, `CharacterPitch`, `CameraRig.EyeHeight=1.55`, `FOV=70`, `CursorPolicy.Locked(mode, overlayOpen)` with its full truth table, CharacterView removed, `ShotTour` poses as a contract;
    - **C-191:** `FoldTable.PaperToWorld`;
    - **C-194:** HUD = coin + money only;
    - **C-195:** world-prop views (calendar, paper stack, price tags, board, desk book), driven only by existing Core read APIs, with no Core diff.
  - The C-180 and C-192 APIs are unchanged.
  - ARCHITECTURE §14 is updated:
    - the 50 MB budget and 3 MB per-asset cap;
    - texture size rules (1K max, 512 for props under 30 cm);
    - per-type smoothness table D4;
    - emissive = unlit HDR quads;
    - lighting limits (≤ 2 shadowed local lights, `pixelLightCount` 6);
    - §14.5 fog rule replaced by the 022 result;
    - post-processing volume ownership: built at runtime in `Systems/`;
    - plus the ORIGAMI-020 doc clean-up items.
  - `ArtImportRules`:
    - normal maps detected for `_NormalGL`, `_nor_gl`, `_Normal`, `_nrm`;
    - explicit albedo/normal binding by `<Name>_Albedo.jpg` / `<Name>_NormalGL.jpg`;
    - per-material map support for multi-material FBX;
    - `maxTextureSize` from a size-class rule;
    - smoothness/metallic per material type.
  - EditMode tests cover each rule with tiny generated sample textures.
  - Existing AssetPipeline tests still pass.

### ORIGAMI-024: CC0 night-workshop asset set (content-designer)
- **Scope:** `U/Art/` (incl. `ASSETS.md`, `CREDITS.md`)
- **Depends on:** 023
- **Verify:** review, unity-compile, unity-editmode, unity-playmode, unity-build
- **Acceptance:**
  - Every D5 pick is fetched from the tested routes, with a generic User-Agent for Poly Haven. Downloads are kept in an empty scratch directory first.
  - Assets are renamed to the 023 convention.
  - Textures are re-encoded with Pillow to the 023 size classes.
  - `gen_meta.py` has been run, and `check_meta.py` → OK.
  - Each asset is ≤ 3 MB, and `du -sh Art/` ≤ 50 MB. The numbers are listed in ASSETS.md.
  - CREDITS.md lists the author, source URL and licence URL per asset, from `api.polyhaven.com/info/<id>` and the OGA item page.
  - The Resources keys are listed in ASSETS.md with real-size bounds.
  - Kenney and Crafter are **not deleted yet**.
  - The measured Windows build artifact size is reported before and after.

### ORIGAMI-025: First-person movement, view and interaction (developer)
- **Scope:**
  - `U/Scripts/Gameplay/{InputReader,InputFrame,OrigamiApp,CameraRig,CharacterView,CharacterClips,WorkshopView}.cs`
  - new `U/Scripts/Gameplay/CursorPolicy.cs`
  - `U/Scripts/UI/OrigamiGui.cs`
  - `U/Tests/PlayMode/Workshop/`
  - `U/Tests/PlayMode/AssetPipeline/`

  In `WorkshopView` only the character spawn and the camera hook change.
- **Depends on:** 023
- **Verify:** review, core-tests, unity-compile, unity-editmode, unity-playmode, unity-build
- **Acceptance:**
  - All F-002/F-003 ACs from 021 are implemented: view-relative WASD, mouse-look with pitch clamp, eye 1.55 m, FOV 70, no bob, centre dot, highlighted target.
  - `CursorPolicy` has a table test covering every mode × overlay pair.
  - The sit blend is 0.6 s into the unchanged seated pose; stand-up returns to the same spot as before.
  - `CharacterView`/`CharacterClips` are deleted.
  - The Workshop PlayMode tests are rewritten against the camera instead of the character. They do not depend on frame timing.
  - `verify_core.sh Origami` passes with **no diff under `U/Core/`**; this is checked by `git diff --stat`.
  - The `ShotTour` poses still produce shots.

### ORIGAMI-026: Night lighting, closed room, materials, post volume (developer)
- **Scope:**
  - `U/Scripts/Gameplay/WorkshopView.cs`, `U/Scripts/Gameplay/CameraRig.cs`
  - `U/Scripts/Systems/`, which includes `ShotTour.cs`, `Materials.cs`, `ArtKeys.cs`, and the new `NightLights.cs` and `PostVolume.cs`
  - `U/Tests/PlayMode/Workshop/`, `U/Tests/PlayMode/AssetPipeline/`
- **Depends on:** 024, 025
- **Verify:** review, core-tests, unity-compile, unity-editmode, unity-playmode, unity-build, plus the screenshots job
- **Acceptance:**
  - Lighting D3 exactly: ambient ≈ 0.04, moon 0.2, desk-lamp spot, fireplace flicker from a seeded function, lantern, candle, teal accent.
  - ≤ 2 shadowed local lights and `pixelLightCount` 6.
  - A reflection probe rendered once; blob-shadow quads.
  - The room is closed (south wall, ceiling, window hole), and the door and window are code-built.
  - Every room prop uses the 024 models. No Kenney model is loaded; this is asserted by a PlayMode test over loaded Resources keys.
  - The fallback to code meshes still works.
  - `PostVolume` is built at runtime with the D2 values (ACES, Bloom, Vignette, Scalable AO, SMAA) and fog density 0.035. `ShotTour`'s temporary volume from 022 is removed.
  - Config PlayMode tests:
    - light count, types and shadow count;
    - ambient below 0.08;
    - the volume has the 4 effects;
    - HDR on;
    - no Kenney key loaded.
  - The **screenshots job passes with the blocking thresholds**: luminance 0.06-0.35, vignette ratio ≤ 0.8, seated paper region ≥ 0.30, magenta < 5 %.
  - **Checkpoint:** the Orchestrator posts the screenshot artifact to the user and asks the two open questions before 027 starts.

### ORIGAMI-027: In-world UI, coin HUD, IMGUI skin (developer)
- **Scope:**
  - new `U/Scripts/World/` (CalendarView, PaperStackView, PriceTagView, BoardView, DeskBookView; new folder, compiled by the existing `Scripts/Origami.Runtime.asmdef`)
  - `U/Scripts/Folding/FoldTable.cs` (adds `PaperToWorld` only)
  - `U/Scripts/UI/`
  - `U/Scripts/Book/BookPanel.cs` (skin only)
  - `U/Scripts/Gameplay/WorkshopView.cs` (prop hooks)
  - `U/Tests/PlayMode/`
- **Depends on:** 026 and the user's screenshot review
- **Verify:** review, core-tests, unity-compile, unity-editmode, unity-playmode, unity-build, screenshots
- **Acceptance:**
  - The calendar shows days 1-7: past days get an X, today is circled, special-day icons. It is driven by the Core day, with a test per day 1..7.
  - The paper-stack height is monotonic in the paper count, with an exact digit tag.
  - Price tags and the board show the current popular model glyph.
  - The desk book opens BookPanel.
  - The walking HUD shows only coin + money, bottom-left, in gold `#F9CA20`.
  - The code-built `GUISkin` follows D6, and all Korean text keeps `KoreanFont`.
  - The existing Book, Fold and Screens PlayMode tests pass.
  - `ShotTour` gets a "calendar wall" pose, and the screenshots job passes.
  - If the user chose hands in Q1, they are a separate task after this one.

### ORIGAMI-028: Remove Kenney models and Crafter (content-designer)
- **Scope:** `U/Art/` (Kenney, `Characters/Crafter`, ASSETS.md, CREDITS.md)
- **Depends on:** 027
- **Verify:** review, unity-editmode, unity-playmode, unity-build, screenshots
- **Acceptance:**
  - Deletion is explicitly authorised by this task.
  - No remaining Resources key references a deleted file; 026's test plus `grep` over `ArtKeys.cs` show this.
  - `check_meta.py` → OK, and `du -sh Art/` is reported.
  - CREDITS.md has the removed entries dropped.
  - The screenshots are unchanged against 027, with mean luminance within ±0.01 per shot.

**Every task:** the three `check_scope.py` runs → OK before COMPLETED. Unity items are judged only from a `unity` run containing `unity (Origami)` (and now `screenshots (Origami)`) on the task's head commit.

---

## 5. Risks and mitigations

| # | Risk | Likelihood / impact | Mitigation |
|---|---|---|---|
| R1 | PPv2 renders nothing or errors in the player, because `PostProcessResources` is not included when the camera is code-built | M / H | 022 builds the camera into the Bootstrap scene in `StudioBuild` with `layer.Init(resources)`, and the screenshots prove it. After 2 failures, fall back to a hand-written `OnRenderImage` shader in `Resources/` (D2) |
| R2 | The `windows-latest` runner cannot render a D3D11 player (no desktop session, or WARP refused), so there are no screenshots | M / M | The player falls back to WARP by default without a GPU. If the log shows a device failure: (a) add a `StandaloneLinux64` build target and run it under `xvfb-run` with Mesa llvmpipe `-force-glcore`, which needs no licence; (b) last resort, the user takes manual screenshots from the downloaded build. A 60 s self-timeout in `ShotTour` and `timeout-minutes: 15` stop hangs |
| R3 | Switching to Linear shifts every existing colour (paper colours, diagram glyphs, UI) | H / M | Linear is done in 022, before relighting, so 026 tunes once. Paper and IMGUI colours get a visual check in the seated shot. IMGUI is unaffected by post-processing. Paper readability is a blocking metric |
| R4 | The room ends up too dark: the paper or diagrams can't be read and folding suffers | M / H | The desk lamp is a shadowed spot aimed at the paper. The paper stays the brightest surface, with a blocking seated-shot paper luminance ≥ 0.30. The user reviews at the 026 checkpoint |
| R5 | Mouse-look versus IMGUI: the cursor is stuck locked in menus, or is unlocked while walking | M / H | A single `CursorPolicy` pure function with a full table test, and every overlay/mode change goes through it (025) |
| R6 | Motion sickness, or a jarring sit swoop from 1.55 m to 0.44 m | M / M | FOV 70, no bob or lag, a pitch clamp, and a 0.6 s eased blend. Recorded as tunable constants |
| R7 | Light or AO cost on low-end PCs (point-shadow cubemaps, SAO) | M / M | ≤ 2 shadowed local lights, the rest unshadowed, `pixelLightCount` 6, Scalable AO rather than MSVO. The volume can disable AO through a quality flag |
| R8 | Fog variants still get stripped, so fog is invisible or goes pink | L / L | The generated build scene has fog on (022); config test. Fog is optional: drop it if it fails |
| R9 | Poly Haven FBX import quirks (broken texture paths, multi-material, scale) | H / M | 023 adds explicit name-based binding and per-material maps; `ModelFit` keeps fitting by bounds; the 024 PlayMode load test covers every key |
| R10 | Repo or build growth (50 MB art, build +35-45 MB estimated) | M / L | 3 MB per-asset cap, 512 px small props, albedo + normal only; the measured sizes are reported in 024 and 028 |
| R11 | Mixed styles during the transition (Kenney next to Poly Haven) | M / M | 026 swaps all room props at once; a test asserts no Kenney key is loaded; 028 deletes them |
| R12 | A workflow edit re-runs Unity for every game (`unity.yml:64-66`), which costs CI time and licence activations | H / L | Workflow changes are batched into 022 only. The screenshots job skips games without `ShotTour` |
| R13 | Core regression from the first-person changes | L / H | [Core] ACs are frozen (021); 025 and 026 must show no `Core/` diff; `verify_core.sh` and the 735 EditMode tests run on every task |
| R14 | Built-in RP phase-out in a later Unity 6.x | L now / H later | The version is pinned to 6000.3.29f1; recorded in DECISIONS; URP migration stays a separate future project |
| R15 | The look still misses what the user wants after all this | M / H | Two review points with real screenshots (after 022 and after 026) before the UI and clean-up work; the thresholds are taken from measured ForgeTax values |
