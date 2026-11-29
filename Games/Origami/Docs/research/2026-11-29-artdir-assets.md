# Origami: CC0 PBR asset survey for a ForgeTax-like workshop

Scratch research only. No repository files were changed. Test downloads are in
`/tmp/claude-0/-home-user-second-game/636884ad-8c21-5cae-9861-9592d708d5ff/scratchpad/artdir/dl/` (untrusted, never executed).

## 0. What the reference does (from t_ss1 and t_ss3)

- The look is dark ambient light with a few warm or green-tinted local lights, plus contrast, vignette and bloom on the highlights.
  The models are simple, chunky shapes with clean, mildly worn PBR textures: dark planks, dark brick, matte plaster, brass trim.
  Much of the mood comes from lighting and post-processing, not from the models.
- It is first-person and shows no hands or body. The held item (a sword in ss3) floats in front of the camera, and a small HUD counter sits in a corner.
- So the asset work splits in two: (a) textured, low-poly PBR furniture and props plus tiling wall and floor materials (this
  document), and (b) lighting: point lights with shadows, very low ambient, fog and post-processing. Point (b) is not about assets, but the
  look will not land without it. Post-processing in the built-in pipeline needs `com.unity.postprocessing` (PPv2), which would be
  an architect package decision. A cheaper fallback is a code-only vignette/colour overlay.

## 1. Sources: licence, route and proven downloads

| Source | Licence (verified) | Route through the proxy | Format we can use |
|---|---|---|---|
| Poly Haven models and textures | CC0, all assets ("Our assets are all licensed as CC0", https://polyhaven.com/license). No attribution needed. Credit the authors in CREDITS.md as a courtesy | `api.polyhaven.com/assets?t=models` (522 models), `/files/<id>`, `/info/<id>`. **A User-Agent header is required** (default urllib UA → HTTP 403; `curl -A asset-survey` works). Files come from `dl.polyhaven.org`: **works** | **FBX** (binary, FBX 7400) per resolution plus separate **JPG** maps (diff, nor_gl, rough, metal, arm, ao, plus alpha/opacity/emissive where present). gltf and blend also exist, but we don't use them |
| ambientCG | CC0 1.0 ("All ambientCG assets are provided under the Creative Commons CC0 1.0 Universal License", https://docs.ambientcg.com/license/) | `ambientcg.com/api/v2/full_json?type=Material&q=…&include=downloadData` → `https://ambientcg.com/get?file=<Id>_1K-JPG.zip`: **works** | A zip of JPGs (Color, NormalGL, Roughness, AO, Displacement, NormalDX, Metalness) plus .blend/.usdc/.mtlx. Keep only Color+NormalGL(+Roughness) |
| OpenGameArt | Per item. The pages below show CC0 | `opengameart.org/sites/default/files/…`: **works** | Mixed: OBJ, 3DS, .blend, .7z |

Proven downloads (HTTP 200, measured sizes):

| File | Size |
|---|---|
| `dl.polyhaven.org/file/ph-assets/Models/fbx/1k/WoodenTable_01/WoodenTable_01_1k.fbx` | 53,372 B ("Kaydara FBX model, version 7400") |
| `…/Models/jpg/1k/WoodenTable_01/WoodenTable_01_diff_1k.jpg` / `_nor_gl_1k.jpg` / `_roughness_1k.jpg` | 160,147 / 151,350 / 202,505 B (all 1024×1024) |
| `…/Models/fbx/1k/lantern_chandelier_01/lantern_chandelier_01_1k.fbx` + 9 JPG maps (body + glass incl. `glass_alpha`) | 274 KB + 1.5 MB |
| `dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/red_brick_03/red_brick_03_{diff,nor_gl,rough}_1k.jpg` | 694,500 / 955,430 / 286,623 B |
| `https://ambientcg.com/get?file=Planks037A_1K-JPG.zip` | 5,823,702 B. Contents: Color 1.32 MB, NormalGL 0.99 MB, Roughness 0.56 MB, AO, Displacement, NormalDX, .blend, .usdc… |
| `https://opengameart.org/sites/default/files/individual%20items.zip` ("11 Common Household Items", CC0) | 222,870 B. OBJ+MTL+3DS, includes `scissors.obj` (318 faces, MTL colour only; textures are a separate 2.7 MB `textures_4.zip`) |
| `https://opengameart.org/sites/default/files/fps%20arms.7z` ("fps arms (rigged only)", CC0) | 1,406,250 B. 7z, contents not inspectable here (no 7z tool) |

Findings that matter for the pipeline (ARCHITECTURE §14):

1. **Poly Haven FBX texture links will not resolve.** Inside the FBX, the material texture names are `WoodenTable_01_diff.png`, `…_nor_gl.png`, and
   absolute `Y:\Poly Haven\…\textures\…_1k.jpg|.exr` paths. Unity's ImportViaMaterialDescription will find at most the diffuse
   (if a same-named file sits in a `textures/` subfolder). The normal map is referenced as `.exr`. **Proposal:** rename the files on
   commit to a fixed convention (`<Name>_Albedo.jpg`, `<Name>_NormalGL.jpg`, optional `<Name>_Rough.jpg`) and bind them in
   `ArtImportRules.OnPostprocessModel`, or at runtime by Resources key. That is an architect task. Multi-material models (lantern body + glass, oil lamp
   body + glass + flame) need a per-material-name map.
2. **Normal maps.** The current rule only marks `_Normal`/`_NormalGL`/`_nrm` suffixes as NormalMap. Poly Haven's `_nor_gl_1k` does not match, so rename the files or
   extend the rule. Use the **GL** variants: Unity expects OpenGL-style +Y normals.
3. **Roughness.** The built-in Standard shader wants smoothness in the alpha channel of the Metallic (or Albedo) map, so raw `rough.jpg` is unusable as is.
   Options: (a) a fixed smoothness per material class (wood 0.2, brass 0.55, glass 0.9, paper 0.1). This is cheapest, and the current rule already
   fixes 0.15. (b) An offline pack step (Python/Pillow) to `<Name>_MetallicSmoothness.png` (RGB=metal, A=1−rough). PNG with alpha
   costs about 1–1.5 MB per 1K map, so use it only for hero props (brass lamp, counter). **Recommend (a), with (b) only for 2–3 metal props.**
   The current fixed `Smoothness = 0.15` / `_Metallic = 0` rule would flatten brass and glass, so it needs a per-material override.
4. **Scale.** The WoodenTable_01 FBX header has `UnitScaleFactor` 1.0 (FBX cm units). With `useFileScale`, the models should import at
   real-world size (`/info` gives WoodenTable_01 as 1.80 × 0.55 × 0.66 m). This is not verified in Unity, so keep the §14.7 bounds-fit.
5. **Triangle counts** (Poly Haven `polycount`) are fine for a single-room scene. Even with every candidate below, the room stays under 250k tris.
   Avoid the outliers marked skip / do not use in §2.

## 2. Candidates per role

Sizes = 1K **FBX + diffuse + nor_gl (+ alpha/opacity/emissive maps where the model needs them)** as committed JPGs, measured
from `api.polyhaven.com/files/<id>`. Roughness/metal maps excluded (see finding 3). Adding the rough map adds about 0.1–0.7 MB per model.
"Dims" are real-world cm (W×D×H) from `/info`. URL pattern for every Poly Haven model:
page `https://polyhaven.com/a/<id>`, FBX `https://dl.polyhaven.org/file/ph-assets/Models/fbx/1k/<id>/<id>_1k.fbx`,
maps `https://dl.polyhaven.org/file/ph-assets/Models/jpg/1k/<id>/<id>_<map>_1k.jpg` (take exact names from `/files/<id>`; some use
`_roughness` and some `_rough`). Licence for all Poly Haven rows: CC0.

### Room surfaces (tiling materials on code-built walls, floor and ceiling)

| Role | Candidate (★ = pick) | Source / page | Maps used, 1K JPG | Size |
|---|---|---|---|---|
| Brick wall | ★ `red_brick_03` | https://polyhaven.com/a/red_brick_03 | diff 694 KB + nor_gl 955 KB (+rough 287 KB) | 1.65 MB (1.94) |
| | `brick_wall_001` (smaller files) | https://polyhaven.com/a/brick_wall_001 | diff 574 + nor_gl 295 | 0.87 MB |
| | `brick_wall_02` | https://polyhaven.com/a/brick_wall_02 | diff 1032 + nor_gl 1121 | 2.15 MB |
| Plaster wall (upper wall / wall behind the bed) | ★ `plastered_wall_02` | https://polyhaven.com/a/plastered_wall_02 | diff 436 + nor_gl 960 | 1.40 MB |
| | `painted_plaster_wall`, `plaster_brick_01` (half-plastered brick, very "workshop") | polyhaven.com/a/… | 686+900 / 749+699 | 1.59 / 1.45 MB |
| Wooden plank floor | ★ `dark_wooden_planks` | https://polyhaven.com/a/dark_wooden_planks | diff 701 + nor_gl 658 | 1.36 MB |
| | `brown_planks_05` (cheapest) | https://polyhaven.com/a/brown_planks_05 | 298 + 467 | 0.77 MB |
| | ambientCG `Planks037A` / `WoodFloor043` | https://ambientcg.com/view?id=Planks037A | Color 1.32 MB + NormalGL 0.99 MB | 2.3 MB (zip 5.8 / 3.4 MB) |
| Ceiling beams / trim wood | ★ `wood_table_001` | https://polyhaven.com/a/wood_table_001 | 215 + 51 | 0.27 MB |
| Rug (textured quad or thin box) | ★ `fabric_pattern_05` (`col_01` + nor_gl) | https://polyhaven.com/a/fabric_pattern_05 | 797 + 903 | 1.70 MB |
| | ambientCG `Carpet016` / `Fabric081C` | https://ambientcg.com/view?id=Carpet016 | Color+NormalGL from 9.4 / 5.0 MB zip | ~2 MB |
| Paper (folding sheet detail, optional) | ambientCG `Paper003` | https://ambientcg.com/view?id=Paper003 | Color+NormalGL from 2.5 MB zip | ~1 MB |

Poly Haven has **no rug model** (tag search "rug/carpet" finds only textures).

### Furniture

| Role | Candidate (★ = pick) | Tris | Dims cm | Size (1K) | Notes |
|---|---|---|---|---|---|
| Folding workbench / desk | ★ `WoodenTable_01` | 952 | 180×55×66 | 0.36 MB | Heavy, rustic plank table. Fit height to 0.75 with `Box` |
| | `WoodenTable_03` | 2,298 | 133×56×83 | 0.75 MB (with rough) | |
| | `wooden_table_02` | 196 | 113×71×80 | 0.53 MB (with rough) | Simplest |
| Chair / stool | ★ `painted_wooden_chair_01` | 724 | 43×54×96 | 0.35 MB | |
| | `wooden_stool_01` | 10,946 | 43×44×44 | 1.03 MB (with rough) | |
| Bookshelf (the "book" spot) | ★ `wooden_bookshelf_worn` | 10,106 | 137×58×206 | 2.11 MB | Worn, warm. Matches the reference mood |
| | `Shelf_01` | 182 | 100×26×208 | 0.41 MB | Very cheap wall shelf |
| | `wooden_display_shelves_01` | 3,174 | 108×37×156 | 0.32 MB | Good for finished folds on display |
| Shop counter | ★ `vintage_wooden_drawer_01` | 5,184 | 172×101×109 | 1.39 MB | Counter height ≈ 1.09 m, close to `CounterTop` 1.0 |
| | `ClassicConsole_01` | 7,566 | 154×59×95 | 0.70 MB | |
| | `GothicCommode_01` | 3,897 | 120×58×121 | 0.61 MB (with rough) | Dark, ornate |
| Bed | ★ `GothicBed_01` | 18,741 | 149×204×153 | 1.23 MB | Dark carved wood; fits the moody tone. Add `throw_pillows_01` (1.03 MB) if needed |
| | `vintage_day_bed` | 2,715 | 197×85×113 | 1.79 MB | Lighter, cheaper geometry |
| | `old_bed_frame` | 49,990 | 90×200×120 | 3.47 MB (with rough) | Too heavy, skip |
| Nightstand | ★ `ClassicNightstand_01` | 2,002 | 57×42×70 | 0.36 MB | |
| Door | `large_castle_door` | 12,640 | 201×34×296 | 2.23 MB | Oversized castle door (2×3 m). **Recommend a code-built door** using `wood_table_001` / `dark_wooden_planks` textures instead |
| Window | none suitable (only `rollershutter_window_0x`, industrial) | | | | Code-built frame with plank texture, plus an emissive "outside light" quad. The light shaft sells the mood |

### Lighting props (pair each with a real point light)

| Role | Candidate (★ = pick) | Tris | Size (1K) | Notes |
|---|---|---|---|---|
| Ceiling lantern | ★ `lantern_chandelier_01` | 5,971 | 1.15 MB | Body + glass (alpha). Downloaded and verified |
| Desk lamp | ★ `vintage_oil_lamp` | 7,208 | 1.29 MB | Glass + flame (alpha) maps. Warm "craft" mood |
| | `desk_lamp_arm_01` | 25,710 | 3.66 MB | FBX alone is 2.3 MB. Modern look, skip |
| Hand / wall lantern | `wooden_lantern_01` | 8,321 | 2.92 MB | Nice, but heavy maps |
| | `Lantern_01` | 33,902 | 2.64 MB (all maps) | Too many tris for a small prop |
| Candles | `wooden_candlestick` | 3,328 | 8.0 MB (FBX alone 5.9 MB) | Skip. Candle = code-built cylinder + flame quad, or OpenGameArt "Medieval Candles" (CC0, but `.blend` only → not usable) |
| | `brass_candleholders` | 41,936 | 9.7 MB | Skip |

### Small props (desk and shelf dressing)

| Role | Candidate (★ = pick) | Tris | Size (1K) | Notes |
|---|---|---|---|---|
| Books | ★ `book_encyclopedia_set_01` | 67,306 | 1.98 MB | Heaviest picked mesh. Place 2–3 instances max, or use the existing Kenney books |
| | `decorative_book_set_01` | 112,560 | 28 MB (122 maps) | **Do not use** |
| | `binder_notebook` | 18,077 | 1.43 MB | |
| Paper stacks / notepads | ★ `office_notepads` | 666 | 0.91 MB | Paper stack on the desk |
| | ★ `postcard_set_01` | 2,720 | 0.43 MB | Stack of cards: "finished folds / pattern sheets" |
| Rolls of paper | none on Poly Haven | | | Code-built cylinders with ambientCG `Paper003` or coloured flat material. Cheap and matches the "paper colour" game data |
| Scissors | ★ OpenGameArt "11 Common Household Items": `scissors.obj` (CC0) | 318 faces | ~60 KB (OBJ+MTL, colour only) | https://opengameart.org/content/11-common-household-items. Realistic, a bit dated. Assign our own dark metal + red handle material |
| Small tools | ★ `magnifying_glass_01` | 7,240 | 0.33 MB | Brass. Reads well in warm light |
| | ★ `measuring_tape_01` | 2,868 | 0.32 MB | |
| | `cross_pein_hammer`, `hand_plane_no4`, `screwdriver` | 2–8k | 1.4 / 2.9 / – MB (with rough) | Workshop clutter if wanted |
| Storage / clutter | ★ `wooden_crate_01` | 6,576 | 1.50 MB | |
| | `wicker_basket_01` | 22,276 | 1.93 MB | Basket of paper scraps |
| Shop sign / price board | ★ `standing_chalkboard_01` | 2,372 | 1.43 MB | Next to the counter |
| Decoration | `ceramic_vase_01` (0.35 MB), `potted_plant_04` (2.06 MB with rough), `fancy_picture_frame_01` (0.77 MB with rough), `alarm_clock_01` (1.90 MB with rough, "day" clock) | | | |

## 3. Size estimate and budget

Recommended set (★ rows): 17 Poly Haven models + scissors OBJ + 5 surface materials.

| Part | Size at 1K JPG (albedo + normal (+ alpha)) |
|---|---|
| Furniture: WoodenTable_01, painted_wooden_chair_01, wooden_bookshelf_worn, vintage_wooden_drawer_01, GothicBed_01, ClassicNightstand_01 | 5.8 MB |
| Lights: lantern_chandelier_01, vintage_oil_lamp | 2.4 MB |
| Props: book_encyclopedia_set_01, office_notepads, postcard_set_01, magnifying_glass_01, measuring_tape_01, wooden_crate_01, standing_chalkboard_01, ceramic_vase_01, scissors | 7.3 MB |
| Surfaces: red_brick_03, plastered_wall_02, dark_wooden_planks, wood_table_001, fabric_pattern_05 | 6.4 MB |
| **Total new** | **≈ 22 MB** |
| + roughness/packed smoothness for hero props and surfaces (optional) | + 3–6 MB |
| Existing `Art/` today (`du -sh Games/Origami/Unity/Assets/Game/Art`) | 2.4 MB (Kenney/Quaternius/_PipelineSample; could be removed once replaced) |

- About 22–28 MB fits under the 30 MB cap, but only just, and the cap leaves no headroom for audio or later props.
  **Proposal: raise the art budget to 50 MB** (still plain git, no LFS; every file < 3 MB) and keep a hard **per-asset cap of 3 MB**.
  Rule: 1K for big surfaces and furniture; **512 px albedo/normal for props under 30 cm** (magnifier, tape, scissors, vase, notepads).
  Downscaling to 512 cuts those maps to about ¼, saving about 3 MB. The import rule already clamps to 1024, so build size follows texture count,
  not file size.
- Unity re-compresses textures in the build regardless of the JPG size. A 1K albedo (DXT1, with mips) is about 0.7 MB. A 1K normal map (DXT5nm/BC5) is about 1.4 MB.
  About 22 albedo+normal pairs → about 45 MB in the Windows build (estimate, not measured). Acceptable. Using 512 px for small props cuts this to about 35 MB.

## 4. "Character": first-person

- The reference shows **no body and no hands**. The held item floats in front of the camera (ss3: sword held out from the lower centre). In first person
  the player character is invisible, so the Quaternius chibi `Characters/Crafter` can be dropped from the view. **No hand
  models are needed.** The "crude character" complaint goes away once the third-person camera is replaced by a first-person one.
- What replaces the character visually: a held-item anchor (the paper sheet or a finished fold floats at the lower right of the view while walking), a small
  crosshair/dot and interaction prompts, and a slight head-bob. The folding view is already a close-up of the paper.
- If hands are wanted later:
  - OpenGameArt "fps arms (rigged only)" (CC0, https://opengameart.org/content/fps-arms-rigged-only, 1.4 MB `.7z`). Realistic skin,
    rigged, **no animations**. The archive format inside is unverified and probably `.blend`, which would need conversion. Not recommended.
  - OpenGameArt "Low Poly FPS Rifle and Hands" (https://opengameart.org/content/low-poly-fps-rifle-and-hands). Hands are tied to a rifle pose, so it doesn't fit.
  - Cheapest stylised option: code-built "mitten" hands (a capsule palm + a box thumb, matte skin or glove colour) that only appear in the fold
    view, holding the sheet edges. No asset needed and no licence issue.
- If an NPC customer at the counter is ever needed, that is a separate search. Poly Haven has only 15 "rigged" items and no humans.

## 5. Recommended next steps (for the Orchestrator to turn into tasks)

1. architect: extend §14: Poly Haven naming/binding rule (Albedo/NormalGL by name, per-material map for multi-material models),
   a per-material smoothness/metallic override instead of the global 0.15, the 512-px prop rule, and the budget raise to 50 MB. Decide on PPv2 (bloom, vignette,
   colour grading) vs code-only overlay, and on first-person camera architecture.
2. content-designer: fetch the ★ set with the URLs above (send a User-Agent header; keep only the listed maps; rename to the convention),
   run `gen_meta.py`, and write CREDITS.md (Poly Haven authors per asset, e.g. WoodenTable_01 by Ethan Place, wooden_bookshelf_worn by Ulan Cabanilla,
   lantern_chandelier_01 by Kirill Sannikov, GothicBed_01 by Kirill Sannikov; authors come from `/info/<id>`).
3. developer: lighting pass (ambient about 0.05, 3–4 warm point lights with soft shadows at the lantern, oil lamp and window; exponential fog;
   dark-warm colour palette). The reference look depends on this more than on any single model.
