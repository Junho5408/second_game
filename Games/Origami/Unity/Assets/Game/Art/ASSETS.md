# Origami: workshop asset table (ORIGAMI-018, night-workshop slice ORIGAMI-024)

Read this when you place imported art in the workshop. Sources and licences: `Art/CREDITS.md`.
Pipeline rules: ARCHITECTURE §14, contract C-196. Room numbers: DATA_STRUCTURE D-130 / `Core/Room/RoomLayout.cs`,
lights/surfaces/desk items: CONTENT_SPECS §6.4–6.7.

The first section is the **night lamp-lit workshop** desk-corner slice (ORIGAMI-024, for the 026a test scene and the user
screenshot check, DECISIONS 2026-11-29). Everything below "Legacy sets" is the ORIGAMI-018 Kenney/Quaternius kit, kept until
ORIGAMI-028 deletes it.

## Night workshop: desk-corner slice (ORIGAMI-024)

**Style.** Poly Haven / ambientCG CC0 PBR sources, picked for a simple, chunky silhouette (low tri counts, no ornate scans),
all at one texel density (about 230–256 px/m on surfaces, 256–512 px textures on props) and run through **one shared grade
pass** before commit (Pillow, fixed seed 24, tools and rebuild steps in `Art/Tools~/README.md`): value ×0.85, saturation −15 %, tileable value noise ±3 % (two octaves,
6 and 24 cells per texture). Normal maps are not graded; they were resized with Lanczos and renormalised. Normal maps are
OpenGL (+Y, Poly Haven `nor_gl`, ambientCG `NormalGL`). **One exception, the hero paper** (DECISIONS 2026-11-29,
review W-3): `PaperFibre_Albedo` skips the ×0.85 and is rescaled to a mean of 0.97, so it is a detail map that does not
darken the sheet colours (saturation −15 % and the noise still apply). No EXR, no roughness/AO/height files; roughness was used only to bake
`_MetalGloss` (R = G = B = metallic, A = 1 − roughness) for the two brass props.

**How the maps bind (ArtImportRules, C-196).** Each model has one or two embedded materials named `<Kind>_<Thing>`
(`Wood_`, `Brass_`, `Paper_`, `Glass_`), so the classifier picks smoothness/metallic by name (wood 0.2/0, paper 0.1/0,
brass 0.55/0.8, glass 0.9/0 + Standard Fade). The maps are named after the **model file** (`<Model>_Albedo.jpg`,
`<Model>_NormalGL.jpg`, `<Model>_MetalGloss.png`) and are found through the model-name fallback, so every opaque material
gets its own model's albedo + normal and `_NORMALMAP` (brass also `_METALLICGLOSSMAP`). Opaque materials carry FBX colour white (1, 1, 1),
so `_Color` does not darken the graded albedo a second time. The glass chimney has no maps (glass
never falls back): it keeps its FBX colour, warm clear (0.93, 0.86, 0.72), at alpha 0.3. Surface and paper textures have no
model: build their materials with `Materials.FromTemplate` (`Normal` for walls/floor, `Paper` for the sheet) and set
`_MainTex` + `_BumpMap` from the keys below.

**Units and pivots.** All six FBX files are Poly Haven Blender exports: Y-up, `UnitScaleFactor` 1 (cm) with the mesh in metres
under a ×100 node scale, so with `useFileScale` they import at **real size in metres**, pivot at the bottom centre (min y = 0).
The sizes below are the expected `Renderer.bounds` at scale 1 (checked by `Tests/PlayMode/ArtSet`, ±15 %). Still place them
with `ModelFit` (ARCHITECTURE §14.7). "Long × short" is the horizontal footprint; the long side lies along x for every
model except `PropsSmall/Notepads`, whose A4 pad is portrait: 0.210 (x) × 0.290 (z), long side along z.

### Models

| Key | Source (Poly Haven) | Tris | Native size W(x) × H(y) × D(z) m | Materials (kind) | Maps (same folder) | Fit and placement (CONTENT §6.1/6.4/6.7) |
|---|---|---|---|---|---|---|
| `Props/Desk` | `wooden_table_02` | 196 | 1.134 × 0.800 × 0.706 | `Wood_Desk` (wood) | `Desk_Albedo`, `Desk_NormalGL` (512) | the fold table: `Box(1.4, 0.75, 0.9)` → scale (1.235, 0.938, 1.275), within the ±40 % rule, bottom centre **(2.5, 0, 1.6)**, yaw 0. Top surface = bounds top = **0.75**. Chunky plain four-legged table (chosen over the suggested `WoodenTable_01`: that one is 1.80 × 0.55 m, a low bench, and would need a −33 %/+36 % non-uniform stretch) |
| `Props/Stool` | `chinese_stool` | 1,090 | 0.599 × 0.631 × 0.506 | `Wood_Stool` (wood) | `Stool_Albedo`, `Stool_NormalGL` (512) | the chair: `Height(0.46)` (scale 0.729 → 0.44 × 0.46 × 0.37), bottom centre **(2.5, 0, 0.8)**, yaw 0. Dark lacquered stool, seat = top at 0.46 (Core seat 0.45). No backrest, so it never blocks the seated view |
| `Props/OilLamp` | `vintage_oil_lamp` | 7,200 (flame quad removed) | 0.220 × 0.802 × 0.220 | `Brass_OilLamp` (metal: brass base/collar + painted glass font, per-texel metal map), `Glass_OilLampChimney` (glass, Fade) | `OilLamp_Albedo`, `OilLamp_NormalGL`, `OilLamp_MetalGloss` (512) | the desk lamp (back-left corner): `Height(0.45)` (scale 0.561 → 0.12 × 0.45 × 0.12), bottom centre **(1.95, 0.75, 1.95)**, yaw 0. Chimney top at y **1.20** = the §6.4 spot-light position; the burner/wick sits at native 0.47–0.53 m → y ≈ **1.03–1.05** after the fit (put the flame glow card there). The source's flame plane was removed (glow = unlit card, §6.4) |
| `PropsSmall/Notepads` | `office_notepads` (3 of 10 parts) | 36 | 0.210 × 0.032 × 0.290 | `Paper_Notepads` (paper) | `Notepads_Albedo`, `Notepads_NormalGL` (256) | desk clutter, back-right: `Scale(1)`, bottom centre **(2.98, 0.75, 1.88)**, yaw 0 (stays clear of the info paper stack at x 2.62–2.82, z 1.5–1.7). A4 pad with a note pad and a yellow sticky block on top |
| `PropsSmall/BrassJug` | `brass_vase_04` | 2,760 | 0.082 × 0.170 × 0.061 | `Brass_Jug` (metal) | `BrassJug_Albedo`, `BrassJug_NormalGL`, `BrassJug_MetalGloss` (256) | brush/pencil jar next to the lamp: `Scale(1)`, bottom centre **(2.17, 0.75, 1.95)**, yaw 0 or 180 (handle side). Catches the lamp light (brass `#EFDDA1` highlight) |
| `PropsSmall/Pencils` | `stationery_supplies` (pencil cup removed) | 3,644 | 0.283 × 0.014 × 0.157 | `Wood_Pencils` (wood) | `Pencils_Albedo`, `Pencils_NormalGL` (256) | 4 pencils, 3 pens and an eraser lying flat, back centre: `Scale(1)`, bottom centre **(2.55, 0.75, 1.96)**, yaw 0. Must stay at z ≥ 1.88 so it does not touch the sheet or the info items |

The two **desk info items** of CONTENT §6.7 stay code-built (they show data): the remaining-paper stack at x = 2.5 **+ 0.22**
(2.72, 0.76, 1.6) and the closed book at x = 2.5 **− 0.22** (2.28, 0.765, 1.6), both on the `Props/Desk` top (0.75). Use the
`PaperFibre` maps for the stack sheets. Poly Haven has no simple single book (`book_encyclopedia_set_01` is 67k tris and
rejected, critique C1), so the book is a code-built box: red cloth `#661710` + brass corners. The suggested
`measuring_tape_01` and `magnifying_glass_01` were checked and rejected: both are modern black/yellow plastic, off-palette.
A brass magnifier and scissors (§6.7 "back edge of the desk") are left for 024b.

### Surfaces and paper (textures, `Resources.Load<Texture2D>`)

| Keys | Source | Size | Covers (one texture repeat) | Use (CONTENT §6.2/6.5) | Graded mean colour |
|---|---|---|---|---|---|
| `Surfaces/RedBrick_Albedo`, `Surfaces/RedBrick_NormalGL` | Poly Haven `red_brick_03` (1 m tile) | 512² | **2.0 × 2.0 m** (2 × 2 copies of the 1 m source, then 1024 → 512: 256 px/m) | lower wall band y 0–1.0 on all four walls. World-scaled UVs: u = wall length / 2.0, v = height / 2.0 (the 1 m band uses v 0–0.5). Brick courses are horizontal in the image | `#584741` (darken further with `_Color` if needed) |
| `Surfaces/OldPlaster_Albedo`, `Surfaces/OldPlaster_NormalGL` | Poly Haven `plastered_wall_02` | 512² | **2.23 × 2.23 m** (230 px/m) | upper wall y 1.0–2.5: u = length / 2.23, v = height / 2.23. Faint vertical board seams in the source | `#9D968C`, neutral grey-beige. Keep the texture neutral and give the hue with `_Color` ≈ **(1.00, 0.86, 0.64)** (DECISIONS 2026-11-29, review W-2). Do **not** set `_Color` to `#C19E6F` itself: that multiplies the albedo and darkens the wall by about 40 %. The §6.5 colour is the lit target, reached through the lamp light |
| `Surfaces/DarkPlanks_Albedo`, `Surfaces/DarkPlanks_NormalGL` | Poly Haven `dark_wooden_planks` | 512² | **2.0 × 2.0 m** (256 px/m) | floor (8 × 6 m → tiling (4, 3)); also usable for the wall moulding / beams until a trim texture exists. Planks run along u (image horizontal), so map u to x (east–west) | `#453E36` |
| `Paper/PaperFibre_Albedo`, `Paper/PaperFibre_NormalGL` | ambientCG `Paper003` | 512² | no physical size in the source; suggest **one repeat per sheet** (~0.2 m) | the hero folding paper and the desk paper stack: albedo multiplies the existing front/back colours (vertex colour or `_Color`), normal adds the fibre | `#F7F7F7` (mean 0.97, grey-scale detail map: grade exception, no ×0.85; the sheet colours carry the hue and stay almost unchanged, e.g. `#E9E2D0` → about `#E2DBCA`) |

All 22 textures and 6 models are listed in `Tests/PlayMode/ArtSet/DeskCornerArtTests.cs`. Budget (ARCHITECTURE §14.8): the slice
adds **1,687,367 B** (28 files; the largest is `OilLamp_MetalGloss.png`, 334,942 B). Per asset: Desk 113,931 B, Stool
141,424 B, OilLamp 664,196 B, Notepads 35,346 B, BrassJug 176,589 B, Pencils 184,199 B, RedBrick 165,828 B, OldPlaster
83,732 B, DarkPlanks 89,898 B, PaperFibre 32,224 B: all far under the 3 MB per-asset cap.

---

# Legacy sets (ORIGAMI-018 Kenney / Quaternius, removed in ORIGAMI-028)

**Style.** Kenney furniture and Quaternius characters are both flat-colour, cozy low-poly. Neither uses textures; each
material has one diffuse colour (Kenney `wood` = (0.83, 0.65, 0.42)). The two ambientCG surfaces are optional, low-contrast
512 px textures for the code-built floor and walls. If they clash with the flat models in playtest, drop them and use flat colours.

## Sets and Resource keys

| Set (folder `Art/<Set>/Resources/<Set>/`) | Source | Keys |
|---|---|---|
| `Workshop` | Kenney Furniture Kit (CC0) | `Workshop/Table`, `Workshop/Chair`, `Workshop/Bookshelf`, `Workshop/Books`, `Workshop/DisplayShelf`, `Workshop/Bed`, `Workshop/Nightstand`, `Workshop/TrashCan`, `Workshop/Door`, `Workshop/Window`, `Workshop/LampTable`, `Workshop/LampFloor`, `Workshop/Rug`, `Workshop/PottedPlant`, `Workshop/PlantSmall`, `Workshop/Box`, `Workshop/Paneling`, `Workshop/CoatRack` (18 models, `Resources.Load<GameObject>`) |
| `Characters` | Quaternius Ultimate Animated Character Pack (CC0) | `Characters/Crafter` (skinned + Legacy clips, `Resources.Load<GameObject>`) |
| `Surfaces` | ambientCG (CC0) | `Surfaces/WoodFloor`, `Surfaces/PlasterWall` (512×512 JPG, `Resources.Load<Texture2D>`) |

## How to read the numbers

- **Native size** is W × H × D in Unity axes (x × y × z) after import. Kenney FBX files are Y-up with `UnitScaleFactor` 100,
  so 1 file unit = 1 Unity unit (`useFileScale`, `globalScale` 1). The kit is built at about **0.2 m per unit**
  (a wall is 12.9 units ≈ 2.5 m and a door 10.1 units ≈ 2 m), so a plain scale of 0.2 keeps the kit's own proportions.
- **Pivot.** Every Kenney model has its origin far from the mesh. Asset Forge exports each part with a large
  `Lcl Translation` (for example, the table mesh sits around x ≈ 2.6, z ≈ −46.7). The "bottom centre" column is approximate:
  it was read from the ASCII FBX, with x negated for Unity's left-handed import. **Always fit with `Renderer.bounds`**
  (ARCHITECTURE §14.7): wrap the instance in an empty parent, compute the combined bounds at scale 1, apply the scale, then
  move the bottom centre of the bounds onto the target point. All models stand on y = 0 (min y = 0), except `Books`,
  `PlantSmall` and `Window`, which have min y > 0 (the bounds fit takes care of it).
- **Fit.** There are three modes:
  - `Box(sx, sy, sz)`: per-axis scale so the model fills the Core box exactly. Use it where a height matters (table top 0.75
    under the paper, counter top 1.0 under the display slots).
  - `Uniform(s)`: one scale. The resulting size is listed.
  - `Height(h)`: uniform, so the bounds height equals h.
- **Front.** Front is the side a user faces. Kenney `chair` and `bookcase*` have their back at native +z.
  **Rot** is the extra yaw (degrees about +y) to apply after fitting.

## Furniture: one row per Core `RoomLayout.Furniture` entry

| Core id (centre, W×D×H m) | Key | Native W×H×D (units) | ≈ bottom centre (pivot offset) | Fit | Result W×H×D (m) | Rot | Notes |
|---|---|---|---|---|---|---|---|
| `table` (2.5, 1.6), 1.4×0.9×0.75 | `Workshop/Table` | 8.415 × 3.267 × 4.474 | (2.61, 0, −46.66) | `Box(0.1664, 0.2296, 0.2012)` | 1.40 × 0.75 × 0.90 | 0 | Top board native y 2.78 to 3.27, so the top is at 0.750 m (`FoldTable` root y 0.75). Uniform 0.166 would make it 0.54 m high, so do not use uniform here. Material: `wood` |
| `chair` (2.5, 0.8), 0.5×0.5×0.45 | `Workshop/Chair` | 2.000 × 4.600 × 2.000 | (−26.80, 0, −39.80) | `Box(0.25, 0.20, 0.25)` | 0.50 × 0.92 × 0.50 | **180** | Kenney `chairCushion`. Backrest at native +z. The seated character faces +z (table), so rotate 180°. Cushion top native 2.4, so the seat is at 0.48 m (Core display height 0.45). Materials: `wood`, `carpet` (orange cushion) |
| `bookshelf` (0, 2.75), 1.6×0.4×2.0 | `Workshop/Bookshelf` | 8.000 × 7.900 × 2.500 | (−50.63, 0, 6.90) | `Box(0.20, 0.2532, 0.16)` | 1.60 × 2.00 × 0.40 | 0 | Kenney `bookcaseClosedWide`: back panel at native +z (against the north wall), open front faces −z (into the room). 3 bays. Shelf top surfaces at native y 0.7 / 3.1 / 5.5 / 7.9, which fit to 0.18 / 0.78 / 1.39 / 2.00 m. Inner depth ≈ 0.34 m. Fill the shelves with `Workshop/Books` (below) |
| `counter` (2.5, −2.3), 2.0×0.6×1.0 | `Workshop/DisplayShelf` **× 2** | 4.000 × 4.000 × 2.500 | (−70.63, 0, −0.20) | each `Box(0.25, 0.25, 0.24)` | each 1.00 × 1.00 × 0.60 | 0 | Two open low shelves side by side, centres **(2.0, −2.3)** and **(3.0, −2.3)**, together 2.0 × 0.6. Top surface native y 4.0, so it fits to **1.00 m** = `CounterTop`. The display slots (x 1.7 to 3.3, z −2.3) sit on top. Open on both sides (no back), so the shop view from the south camera shows the shelf boards. Material: `wood` |
| `bed` (−3.0, 2.0), 1.0×2.0×0.5 | `Workshop/Bed` | 5.710 × 3.750 × 11.250 | (12.22, 0, −9.72) | `Uniform(0.1751)` | 1.00 × 0.66 × 1.97 | 0 | Kenney `bedSingle`. Headboard and pillow at native +z, so the head is at the north wall. Mattress/cover top native 2.6, which is 0.455 m. Parts: `bedSingle`, `cover 1`, `pillow 1`. Materials: `wood`, `carpet` (orange cover), `carpetWhite`, `metal` |
| `trash` (3.6, 0.6), 0.4×0.4×0.5 | `Workshop/TrashCan` | 2.077 × 4.279 × 2.341 | (−26.76, 0, −18.48) | `Box(0.1926, 0.1168, 0.1709)` | 0.40 × 0.50 × 0.40 | 0 | Squat wastebasket, so the paper balls keep their current heights. For a taller bin use `Uniform(0.1709)` (0.36 × 0.73 × 0.40). Materials: `metal`, `metalDark` |
| `window` (−1.8, 3.0), 1.2×1.0 (centre y 1.5 in `WorkshopView`) | `Workshop/Window` **× 2** | 3.746 × 6.641 × 0.246 | (−46.18, 3.93, 40.40) | each `Uniform(0.1506)` | each 0.56 × 1.00 × 0.04 | 0 | A double casement: two frames, centres x **−2.082** and **−1.518**, bottom y **1.0**, z = 3.0 − 0.03 (in front of the north wall). Together 1.13 × 1.0. Extracted from Kenney `wallWindow` (only the window part, see CREDITS). Sub-materials `glass` (0.70, 0.83, 0.77; FBX opacity 0.5) and `wood`. To keep the day-to-sunset sky, tint the **`glass`** slot with `MaterialPropertyBlock` `_Color` = `WorkshopView.WindowColor` (`renderer.SetPropertyBlock(mpb, glassIndex)`), or keep the unlit sky quad behind and hide the glass slot. Check the glass transparency in CI/playtest |
| `door` (−3.0, −3.0), 1.0×2.1 | `Workshop/Door` | 4.860 × 10.095 × 1.134 | (−18.08, 0, −5.38) | `Uniform(0.2058)` | 1.00 × 2.08 × 0.23 | 0 | Kenney `doorway`: frame + closed door (parts `doorway`, `door 3`). Centre the depth on the wall plane z = −3.0. The south wall is only 0.5 m high (camera side), so a full 2.08 m door stands above it. Options: keep it as a free-standing door (reads well), or use the model only when the camera does not look through it. Developer's call. Materials: `wood`, `metal` (handle) |

## Props (decoration; not in Core and not blocking)

Core collision only knows the D-130 boxes, so the character can walk through these. The suggested spots are corners and
places the character cannot or will not reach: the expanded obstacle boxes are +0.3 m and the walls clamp the centre to
±3.7 / ±2.7. The SE corner behind the counter, (3.75, −2.75), is **unreachable**. The others overlap only the
character's 0.3 m radius at most.

| Key | Use | Native W×H×D | Fit | Result (m) | Suggested placement (x, y, z), rot |
|---|---|---|---|---|---|
| `Workshop/Books` | books on bookshelf shelves | 1.504 × 1.039 × 0.945 (min y 6.1) | `Uniform(0.20)` | 0.30 × 0.21 × 0.19 | 2 or 3 per shelf on the `Bookshelf` at y 0.18 / 0.78 / 1.39, z ≈ 2.70, x ∈ [−0.65, 0.65]. Vary rot 0/180 and x. Replaces the coloured book boxes |
| `Workshop/Nightstand` | bedside table | 2.660 × 2.632 × 2.173 | `Uniform(0.175)` | 0.47 × 0.46 × 0.38 | (−2.2, 0, 2.78), rot 0 (drawer front at −z) |
| `Workshop/LampTable` | table lamp (warm light) | 1.520 × 3.143 × 1.756 | `Uniform(0.12)` | 0.18 × 0.38 × 0.21 | on the nightstand: (−2.2, 0.46, 2.78). Material `lamp` (1, 0.91, 0.59). An optional warm point light is the developer's call |
| `Workshop/LampFloor` | floor lamp | 1.200 × 8.600 × 1.200 | `Height(1.6)` = 0.186 | 0.22 × 1.60 × 0.22 | (0.95, 0, 2.85), east of the bookshelf |
| `Workshop/Rug` | rug in the walking area | 15.700 × 0.100 × 9.200 | `Uniform(0.15)` | 2.36 × 0.015 × 1.38 | (0.0, 0, 0.3), rot 0. Flat, so walkable. Materials `carpet`, `carpetDarker` (orange) |
| `Workshop/PottedPlant` | plant | 2.121 × 6.540 × 2.415 | `Height(1.1)` = 0.168 | 0.36 × 1.10 × 0.41 | NE corner (3.72, 0, 2.72) |
| `Workshop/PlantSmall` | small pot | 0.947 × 1.400 × 0.947 (min y 3.47) | `Uniform(0.20)` | 0.19 × 0.28 × 0.19 | on top of the bookshelf (0.55, 2.0, 2.75) |
| `Workshop/Box` | paper stock box | 2.125 × 2.810 × 2.125 | `Uniform(0.15)` | 0.32 × 0.42 × 0.32 | SE corner (3.75, 0, −2.75), unreachable |
| `Workshop/CoatRack` | coat rack | 2.728 × 7.700 × 2.728 | `Height(1.7)` = 0.221 | 0.60 × 1.70 × 0.60 | west wall (−3.7, 0, −1.2) |
| `Workshop/Paneling` | wooden wainscot (optional) | 5.000 × 5.948 × 0.300 | `Box(0.20, 0.15, 0.20)` | 1.00 × 0.89 × 0.06 | tile along the N/E/W walls every 1.0 m, z/x = wall − 0.03, faces the room (rotate 90/−90 on the E/W walls). Skip where furniture covers the wall |

Paper stacks: Kenney has no paper model. Use code-built thin boxes with `_PipelineSample/PaperSwatch`, or the existing
`Materials.Lit` paper colours, on the table or counter shelves.

## Room shell (code-built planes + optional textures)

| Key | Use | Native | Tiling suggestion | Notes |
|---|---|---|---|---|
| `Surfaces/WoodFloor` | floor (8 × 6 m) | 512×512 JPG, warm light oak parquet | the source covers 1.8 × 1.8 m, so `mainTextureScale` ≈ (4.4, 3.3) on the 8 × 6 floor (UVs 0..1) | ambientCG WoodFloor051, darker than the Kenney `wood`, so the furniture stands out. Repeat wrap (pipeline) |
| `Surfaces/PlasterWall` | N/E/W/S walls | 512×512 JPG, cream plaster (warm tint baked in) | ≈ 1 tile per 2 m: north/south (4, 1.25), east/west (3, 1.25) | ambientCG Plaster001, low contrast. Further tint via `_Color` if needed |

Texture materials for code-built planes: `Materials.Lit` + `mainTexture` (ARCHITECTURE §14.5). Do not use `Shader.Find("Standard")`.

## Character: `Characters/Crafter`

| Item | Value |
|---|---|
| File | Quaternius `Casual_Male.fbx` (binary FBX, 1.6 MB): friendly casual craftsman (brown hair, blue shirt, dark trousers, belt). Byte-identical to `_PipelineSample/CasualMale`, so it already passed the 017 PlayMode pipeline test (meshes, Standard materials, Legacy clips) |
| Materials (6, flat colours) | `Belt`, `Face` (eyes, light), `Hair`, `Pants`, `Shirt`, `Skin` (near black, the pack's signature style) |
| Fit | `Height(1.6)` (`RoomLayout.CharacterHeight`) from the bind pose / Idle t = 0. `SkinnedMeshRenderer.bounds` uses the renderer's `localBounds`, so measure after `Sample()` of Idle at t = 0 (or use `sharedMesh.bounds` × renderer transform). In the pack's OBJ export the bind pose is ≈ 3.29 units tall and 1.28 wide (T/A-pose arms), so the scale should come out ≈ 0.49 if the FBX uses the same units. **Measure at runtime** |
| Front | Expected **+z** (in the OBJ export the face/eyes are at +z). If a test shows otherwise, add a 180° constant next to `ArtKeys` (ARCHITECTURE §14.7) |
| Legacy clips (short names, C-196) | `Idle`, `Walk`, `SitDown`, `StandUp`, `PickUp`, `Punch`, `Defeat`, `RecieveHit` (sic), `Shoot_OneHanded`, `Victory`, `Walk_Carry` |
| Suggested use | standing: `Idle` (loop). Moving: `Walk` (loop; adjust speed so the feet roughly match `WalkSpeed` 3.0 m/s, which is a fast walk). Sitting at the table: `SitDown` once, then hold its last frame. Standing up: `StandUp` once. Taking a book: `PickUp`. Sale / good ending: `Victory`. `Walk_Carry` while carrying a finished model to the counter (optional). Clip lengths: read `AnimationState.length` at runtime |
| Seat alignment | It is not known whether the `SitDown` end pose is a chair or a floor sit. Align the hips to the chair seat (0.48 m with the `Box` fit above) in playtest. Open issue for ORIGAMI-019 |

## Keys for tests (ORIGAMI-019 developer / QA)

All of these must load non-null from `Resources` and contain at least one `Renderer`. `Characters/Crafter` must also have an
`Animation` with `Idle`, `Walk`, `SitDown` and `StandUp`. The two textures must be `Texture2D` ≤ 1024 px:

```
Workshop/Table Workshop/Chair Workshop/Bookshelf Workshop/Books Workshop/DisplayShelf Workshop/Bed Workshop/Nightstand
Workshop/TrashCan Workshop/Door Workshop/Window Workshop/LampTable Workshop/LampFloor Workshop/Rug Workshop/PottedPlant
Workshop/PlantSmall Workshop/Box Workshop/Paneling Workshop/CoatRack
Characters/Crafter
Surfaces/WoodFloor Surfaces/PlasterWall
```

`Workshop/Window` is the only hand-edited FBX (child mesh extracted from `wallWindow`). It is the first file to check in
the CI import (one `MeshRenderer`, materials `glass` + `wood`).
