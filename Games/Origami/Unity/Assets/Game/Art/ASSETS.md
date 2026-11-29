# Origami: workshop asset table (ORIGAMI-018, night workshop ORIGAMI-024 desk corner + ORIGAMI-026 rest of the room)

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
| `Surfaces/OldPlaster_Albedo`, `Surfaces/OldPlaster_NormalGL` | Poly Haven `painted_plaster_wall` (**ORIGAMI-026**, replaces `plastered_wall_02`, whose vertical board seams made the wall read as drywall, review 025 W-2) | 512² | **2.0 × 2.0 m** (256 px/m) | upper wall y 1.0–2.5: u = length / 2.0, v = height / 2.0 (**was 2.23**: update the metres-per-tile of the plaster boxes). Seamless hand-troweled plaster with soft mottling, no straight lines (seam measure in CREDITS) | `#908B88`, neutral grey (was `#9D968C`, 7 % darker). Keep the texture neutral and give the hue with `_Color` ≈ **(1.00, 0.86, 0.64)** (DECISIONS 2026-11-29, review 024 W-2); if the wall now reads too dark, raise it to about (1.00, 0.92, 0.69) rather than brightening the lights. Do **not** set `_Color` to `#C19E6F` itself: that multiplies the albedo and darkens the wall by about 40 %. The §6.5 colour is the lit target, reached through the lamp light |
| `Surfaces/DarkPlanks_Albedo`, `Surfaces/DarkPlanks_NormalGL` | Poly Haven `dark_wooden_planks` | 512² | **2.0 × 2.0 m** (256 px/m) | floor (8 × 6 m → tiling (4, 3)); also usable for the wall moulding / beams until a trim texture exists. Planks run along u (image horizontal), so map u to x (east–west) | `#453E36` |
| `Paper/PaperFibre_Albedo`, `Paper/PaperFibre_NormalGL` | ambientCG `Paper003` | 512² | no physical size in the source; suggest **one repeat per sheet** (~0.2 m) | the hero folding paper and the desk paper stack: albedo multiplies the existing front/back colours (vertex colour or `_Color`), normal adds the fibre | `#F7F7F7` (mean 0.97, grey-scale detail map: grade exception, no ×0.85; the sheet colours carry the hue and stay almost unchanged, e.g. `#E9E2D0` → about `#E2DBCA`) |

All 22 textures and 6 models are listed in `Tests/PlayMode/ArtSet/DeskCornerArtTests.cs` (the re-sourced `OldPlaster` pair is also in `RoomArtTests.cs`). Budget (ARCHITECTURE §14.8): the slice
adds **1,687,367 B** (28 files; the largest is `OilLamp_MetalGloss.png`, 334,942 B). Per asset: Desk 113,931 B, Stool
141,424 B, OilLamp 664,196 B, Notepads 35,346 B, BrassJug 176,589 B, Pencils 184,199 B, RedBrick 165,828 B, OldPlaster
83,732 B (73,603 B after the ORIGAMI-026 re-source), DarkPlanks 89,898 B, PaperFibre 32,224 B: all far under the 3 MB per-asset cap.

## Night workshop: rest of the room (ORIGAMI-026)

Same pipeline, grade, size classes and binding rules as the desk-corner slice above (`Art/Tools~/build_room.py`, README
"Rebuilding the room set"). Every role of CONTENT §6.1–6.7 that is not on the desk now has art. Where Poly Haven / ambientCG /
OpenGameArt has **no simple CC0 model**, the role is **code-built** and this task ships only its textures (marked "code-built"
below). Rejected sources (critique C1 / ARCHITECTURE §14.8): `GothicBed_01` (ornate, 18.7k tris), `old_bed_frame` (50k tris),
`book_encyclopedia_set_01` (67k tris), `large_castle_door` (2 × 3 m castle door), `Lantern_01` (34k tris),
`wooden_candlestick` (213k tris, 5.9 MB FBX: over the 3 MB cap), `brass_candleholders` (42k tris, ornate candelabra),
`lantern_chandelier_01` (ornate), `ClassicConsole_01` / `GothicCommode_01` (carved), `magnifying_glass_01` and
`measuring_tape_01` (modern plastic, 024), `standing_chalkboard_01` as a model (an A-frame street sign; §6.7 wants a wall board,
so only its slate texture is used), `fabric_pattern_05` (a light check linen, not the dark red-brown rug of §6.5) and
`quatrefoil_jacquard_fabric` (flat crimson once tiled down).

Front = the side a user faces. Unity imports FBX with x negated, so "+z" below is Unity +z. Sizes are the expected
`Renderer.bounds` at scale 1 (checked by `Tests/PlayMode/ArtSet/RoomArtTests.cs`, ±15 %). Placement follows the §6.1 new-prop
rule (inside/over a furniture box, on a wall ≤ 0.15 m deep, or above 2.0 m); positions are suggestions for 028 (room task),
± 0.3 m allowed by §6.1.

### Models (room furniture and props)

| Key | Source | Tris | Native size W(x) × H(y) × D(z) m | Materials (kind) | Maps | Fit and placement |
|---|---|---|---|---|---|---|
| `Props/Bed` | Poly Haven `vintage_day_bed` | 2,715 | 1.973 × 1.127 × 0.855 | `Fabric_DayBed` (fabric 0.05: frame, mattress, quilt and pillows in one atlas) | `Bed_Albedo`, `Bed_NormalGL` (512) | the `bed` (−3.0, 2.0), 1.0 × 2.0 × 0.5: plain wooden day bed with a low backrest, mattress, patchwork quilt and two pillows. Backrest at native **−z**, open side at +z. **Yaw 90°** (backrest → −x, against the west wall; long side along z), `Scale(1)` (a `Box` to 0.5 m high would squash the backrest beyond ±40 %, and the box is only collision), bottom centre **(−3.07, 0, 2.0)**: x −3.50 … −2.64, z 1.01 … 2.99. Mattress top ≈ **0.53**, backrest top 1.13. Look: light blue-white check quilt with pink roses, white bedding, green-painted frame: the brightest and coolest furniture map (L 0.45, p95 0.71). **Apply `_Color` ≈ (0.62, 0.55, 0.48)** (L ≈ 0.25 with a warm shift, review 026 W-1) so it does not read as a pale cool block in the bed/door walk shots |
| `Props/Bookshelf` | Poly Haven `wooden_bookshelf_worn` | 10,106 | 1.374 × 2.063 × 0.581 | `Wood_Bookshelf` (wood) | `Bookshelf_Albedo`, `Bookshelf_NormalGL` (512) | the `bookshelf` (0, 2.75), 1.6 × 0.4 × 2.0: `Box(1.6, 2.0, 0.4)` → scale (1.164, 0.969, 0.688), within ±40 %. Worn grey-brown open shelf, **open front and back** (no back panel: the brick/plaster wall shows through), yaw 0. Shelf tops native 0.11 / 0.39 / 0.67 / 0.96 / 1.28 / 1.66 / 2.06 → after the fit **0.107 / 0.378 / 0.649 / 0.930 / 1.240 / 1.608 / 2.000**; inner depth ≈ 0.34 m. Fill with code-built books (below). Look: cool grey, sun-bleached wood (mean `#695B54`, sat 0.21) next to the warm desk/counter/crate: **apply `_Color` ≈ (0.75, 0.62, 0.50)** (≈ `#4F3829`, warm dark brown, L ≈ 0.25, review 026 W-2) |
| `Props/Counter` | Poly Haven `vintage_wooden_drawer_01` (6 drawers pushed shut) | 5,184 | 1.715 × 1.091 × 0.915 | `Wood_Counter` (wood) | `Counter_Albedo`, `Counter_NormalGL` (512) | the `counter` (2.5, −2.3), 2.0 × 0.6 × 1.0: `Box(2.0, 1.0, 0.6)` → scale (1.166, 0.917, 0.656), within ±40 %; top = **1.00** = `CounterTop` (display slots x 1.7 … 3.3 on top). Plain chunky chest of 2 × 3 drawers with small brass label pulls; drawer fronts at native **+z** = toward the room and the counter point (2.5, −1.5), yaw 0. The source had three drawers pulled out (2.8–9.5 cm); they are closed |
| `Props/Lantern` | Poly Haven `wooden_lantern_01` | 8,321 | 0.221 × 0.530 × 0.235 | `Iron_Lantern` (metal kind + per-texel metal map: wooden frame stays non-metal, tin cap/handle metal), `Glass_LanternPane` (glass, Fade, warm clear (0.93, 0.86, 0.72)) | `Lantern_Albedo`, `Lantern_NormalGL`, `Lantern_MetalGloss` (512) | the counter lantern (§6.4 point light (3.3, 2.0, −2.3)): `Scale(1)`, bottom centre **(3.3, 1.82, −2.3)** so the light sits inside the glass ≈ 0.18 m above the base; wire handle top at 2.35, hang it from the ceiling (2.5) with a code-built rod/chain. Wooden frame, four glass panes, tin cap. Put the glow card at y ≈ 2.0. Above the counter box, so never in the walking area |
| `Props/Crate` | Poly Haven `wooden_crate_01` | 6,576 | 0.825 × 0.350 × 0.409 | `Wood_Crate` (wood) | `Crate_Albedo`, `Crate_NormalGL` (512) | paper-stock crates: (1) the unreachable SE corner behind the counter, **yaw 90°**, `Scale(1)`, bottom centre (3.78, 0, −2.55) (x 3.58 … 3.99, z −2.96 … −2.14; the counter box ends at x 3.5); (2) on top of the bookshelf, `Scale(0.8)`, bottom centre (0.25, 2.0, 2.75), yaw 0 (above 2.0 m). Rope handles on the short ends, lid with a latch |
| `PropsSmall/PocketWatch` | Poly Haven `vintage_pocket_watch` | 16,098 | 0.061 × 0.014 × 0.080 | `Brass_PocketWatch` (metal), `Glass_WatchCrystal` (glass, Fade), `Iron_WatchHands` (metal, FBX colour dark (0.06, 0.05, 0.04)) | `PocketWatch_Albedo`, `PocketWatch_NormalGL`, `PocketWatch_MetalGloss` (256) | period desk prop, **lies face up** (re-oriented, see CREDITS), bow at native −z: `Scale(1)`, bottom centre **(2.40, 0.75, 1.95)**, yaw 180 (bow toward the wall). Over the 10k guideline only because of the engraved case; 16k tris for one small prop is acceptable for a single room |
| `PropsSmall/Spectacles` | Poly Haven `round_spectacles` | 11,810 | 0.158 × 0.046 × 0.149 | `Iron_Spectacles` (metal), `Glass_SpectacleLens` (glass, Fade, warm clear) | `Spectacles_Albedo`, `Spectacles_NormalGL`, `Spectacles_MetalGloss` (256) | the "magnifier" role (round wire reading glasses, period; a CC0 brass magnifier does not exist). Rims stand on the desk, temples open toward native −z: `Scale(1)`, bottom centre **(3.02, 0.75, 1.97)**, yaw 180 (temples toward the wall, lenses facing the chair). z 1.90 … 2.05 |
| `PropsSmall/Scissors` | OpenGameArt "11 Common Household Items" `scissors.obj` (**OBJ** + `Scissors.mtl`) | 318 faces | 0.074 × 0.005 × 0.180 | `Iron_Scissors` (metal, flat 0.8 / 0.55, no metal map) | `Scissors_Albedo` (256, steel blades + black handles; **no normal map**) | open tailor's scissors lying flat, blades toward native −z: `Scale(1)`, bottom centre **(2.78, 0.75, 1.95)**, **yaw 90°** (long side along x: x 2.69 … 2.87, z 1.91 … 1.99). Re-scaled to a real 0.18 m length and laid flat in the OBJ (CREDITS) |

Desk back edge (§6.7 "z ≥ 1.9: magnifier and scissors"): watch, scissors and spectacles stay at z ≥ 1.90, clear of the paper
stack (x 2.62–2.82, z 1.5–1.7), the desk book (x 2.2–2.36, z 1.5–1.7), the lamp (1.95, 1.95) and the jug (2.17, 1.95).

### Textures for code-built parts (`Resources.Load<Texture2D>`, build materials with `Materials.FromTemplate`)

| Keys | Source | Size | One repeat covers | Code-built role and use (CONTENT §6.2/6.5/6.6/6.7) | Graded mean |
|---|---|---|---|---|---|
| `Surfaces/DarkWood_Albedo`, `_NormalGL` | Poly Haven `wood_table_001` (1.5 m, tiled 2 × 2) | 512² | **3.0 × 3.0 m** (170 px/m) | the §6.5 "천장·들보" wood: ceiling, 4 beams, wall moulding (0.05 m), **door frame and window frame** (0.06 m), chalkboard frame, candle shelf, rug border. Grain runs along v (image vertical): map v along the long axis of beams and frame strips | `#31170C` (= palette `#2E170A`) |
| `Surfaces/PineDoor_Albedo`, `_NormalGL` | Poly Haven `rough_pine_door` (2 m) | 512² | the whole door leaf | the **door** (−3.0, −3.0), 1.0 × 2.1: map u 0–1 across the 1.0 m leaf and v 0–1 up the 2.1 m (the four-panel ledged pattern then reads as one door). Handle/hinges: `WroughtIron` or brass (below) | `#3D2110` |
| `Surfaces/HearthStone_Albedo`, `_NormalGL` | Poly Haven `slate_floor_03` (2 m) | 512² | 2.0 × 2.0 m | fireplace **hearth slab** (floor in front of the firebox, ≤ 0.15 m into the room) and **mantel shelf** (y 1.2), world UVs | `#503F2E` |
| `Surfaces/FireboxBrick_Albedo`, `_NormalGL` | Poly Haven `dark_brick_wall` (1.05 m, tiled 2 × 2) | 512² | 2.1 × 2.1 m | **firebox** inside (back and sides, x −4.4 … −4.0): sooty dark brick. Darken with `_Color` ≈ (0.35, 0.33, 0.30) toward `#090604` so only the fire light shows the courses. The **surround** (1.4 × 1.2) reuses `Surfaces/RedBrick` | `#453C32` |
| `Surfaces/LogBark_Albedo`, `_NormalGL` | Poly Haven `bark_brown_02` (1 m) | 512² | 1.0 × 1.0 m | the 3 **logs** (cylinders r ≈ 0.05, length ≈ 0.45): u around the circumference (u = 2πr / 1.0 ≈ 0.31), v along the log. End caps: flat `#3A2414` | `#4F4939` |
| `Surfaces/WroughtIron_Albedo`, `_NormalGL` | Poly Haven `rust_coarse_01` (2.2 m) | 512² | 2.2 × 2.2 m | fireplace **iron**: fire grate / andirons, also door hinges and handle plate. `Normal` template, `_Color` ≈ (0.45, 0.42, 0.40) for blackened iron (the source is rusty brown) | `#50321F` |
| `Surfaces/RugWeave_Albedo`, `_NormalGL` | ambientCG `Carpet015` (0.40 m woven carpet) | 512² | **0.40 × 0.40 m** (1280 px/m: a coarse weave read at the feet; tiling it down blurred it flat) | the **rug** (0, 0) 2.0 × 1.4, a thin box on the floor (y ≈ 0.005): tiling (5, 3.5). Rust woven source: `_Color` ≈ (0.55, 0.38, 0.34) gives the §6.5 dark red-brown (≈ `#46201A`) | `#80503F` |
| `Props/Chalkboard_Albedo`, `_NormalGL` | Poly Haven `standing_chalkboard_01` board map (board area only, rows 0–767 of 1024, stretched square) | 512² | the whole 0.80 × 0.55 board | the **chalkboard** (2.5, 1.65, −2.97): map 0–1 once. Slate with faint wiped chalk smudges. `_Color` ≈ (0.77, 0.90, 0.82) gives the §6.7 `#1F2421`. Frame `DarkWood`, brass corners as below. Chalk drawing = the developer's unlit overlay | `#282828` |
| `PropsSmall/BookClothRed_Albedo`, `PropsSmall/BookClothGreen_Albedo`, `PropsSmall/BookCloth_NormalGL` | Poly Haven `book_pattern` (`col2`, `col1`, `nor_gl`; 0.30 m) | 256² | 0.30 × 0.30 m | **books** (code-built boxes): covers and spines. The desk book (§6.7, 0.15 × 0.21 × 0.03, `#661710`) uses Red: u = 0.15/0.30, v = 0.21/0.30, `_Color` white (the graded cloth is darker than `#661710`; the lamp brings it up — if it still reads too dark, lift R only, up to (1.4, 1.0, 1.0)). Shelf books mix Red / Green, vary `_Color` (±15 %) per book. One normal for both | Red `#391B19`, Green `#393617` |
| `PropsSmall/BookPages_Albedo` | Poly Haven `book_pattern` (`page`) | 256² | five page blocks in the **top 73 %** of the image (v 0.27–1.0), the bottom quarter is black | **page edges** of the books: for one book map a single block (e.g. v 0.83–0.97); for a flat stack of 4–5 books map v 0.27–1.0 once. `Plain` or `Normal` (with `BookCloth_NormalGL`) template | `#4E463C` |

**Code-built roles without a texture of their own**
- **Candle holder + candle** (bed candle, §6.4 (−3.85, 0.95, 2.7) on a 0.25 × 0.12 wall shelf): no simple CC0 candlestick exists
  (rejected above). Holder = brass dish (cylinder r 0.045, h 0.012) + socket (r 0.015, h 0.03) with the `PropsSmall/BrassJug`
  maps on the `MetalGloss` template; candle = cylinder r 0.011, h 0.09, flat wax `#E9E2D0` (`Plain`, smoothness 0.3), black wick,
  unlit flame card. Shelf: `DarkWood`.
- **Brass trim** (door handle, chalkboard corners, book corners): the `PropsSmall/BrassJug` maps (mean brass) on the `MetalGloss`
  template, or flat `#EFDDA1` metal 0.8 / smoothness 0.55.
- **Window frame / door frame**: `DarkWood` (0.06 m strips, world UVs).

### Sizes (ORIGAMI-026)

Per asset (model + all maps, or one texture set): Bed 277,520 B, Bookshelf 470,300 B, Counter 312,575 B, Crate 297,319 B,
Lantern 681,328 B (largest; largest file `Lantern_MetalGloss.png` 270,804 B), PocketWatch 584,424 B, Spectacles 486,042 B,
Scissors 62,710 B, Chalkboard 5,829 B, books 39,439 B, DarkWood 49,450 B, PineDoor 82,307 B, HearthStone 100,598 B,
FireboxBrick 216,426 B, LogBark 235,179 B, WroughtIron 80,008 B, RugWeave 225,413 B; OldPlaster (re-sourced) 73,603 B. All far
under the 3 MB per-asset cap. 47 new files = **4,206,867 B**, plus the two replaced plaster maps (73,603 B, which replace
83,732 B). Git history gains **4,635,394 B**: the first commit (4,284,502 B) plus the re-baked `Spectacles.fbx` of fix pass 1
(350,892 B; the first 354,924 B version stays in history). Art in the working tree after this task: **8,075,645 B** (≈ 8.1 MB,
`.meta`/`.md`/`Tools~` excluded; 8,218,156 B for the whole `Art/` folder) — under the 50 MB limit.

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
