# Art/Tools~: offline asset-build tools (ORIGAMI-024, room set ORIGAMI-026)

Unity ignores folders ending in `~`, so nothing here is imported, built, or needs a `.meta`. These scripts download
Poly Haven sources, edit binary FBX files and run the one shared grade pass (ARCHITECTURE §14.8). They rebuild every
file of the night workshop (`Art/ASSETS.md`: desk-corner slice ORIGAMI-024 and rest of the room ORIGAMI-026). Use them for any
re-bake, so all art gets the same grade. Owner: content-designer. Requirements: Python 3.10+, Pillow, numpy. Network only for `fetch_ph.py`.

**Safety.** Downloads are untrusted data: put each into a new, empty scratch folder outside the repository. Never run
anything from a download folder. Run the scripts by path with `python3 -I` (isolated mode, so no module is picked up from
the current or data folder). Licence evidence (`api.polyhaven.com/info/<id>` JSON) stays in scratch and is never committed.

## Scripts

| Script | What it does |
|---|---|
| `fetch_ph.py API_DIR OUT_DIR id...` | For each Poly Haven id, reads `API_DIR/files_<id>.json` (saved from `https://api.polyhaven.com/files/<id>`) and downloads the 1k FBX (`files.fbx["1k"].fbx`, models only) plus the top-level 1k **JPG** maps into `OUT_DIR/<id>/`. Skips nor_dx/arm/AO/displacement/bump/spec. Never uses the FBX `include` maps (EXR). Sends a generic User-Agent (Poly Haven returns 403 without one) |
| `fbxbin.py` | Minimal binary FBX (7.x) reader/writer, a library. Arrays are kept with their original compression; null records and footer padding are reproduced. Unedited Poly Haven files round-trip **byte-identically** (`roundtrip.py`, checked on 15 files) |
| `fbxedit.py IN OUT SPEC.json` | Edits one FBX. Spec keys: `rename` {old material: new} (**every** material must be renamed: `<Kind>_<Thing>`, so `ArtImportRules` classifies it), `color` {new material: [r,g,b]} sets `DiffuseColor`, `drop` [model names] removes models with their geometry (and materials used only by them), `strip_textures` removes all Texture/Video objects (broken `Y:\Poly Haven\…` paths, EXR refs), `set` {model: {"Lcl Translation": [x,y,z], …}} (cm, parent Y-up space), `offset` {model: [dx,dy,dz]} adds to every vertex of the model's geometry (geometry units: Poly Haven metres, Z-up; use it for single-node FBX files). Removes dangling connections and updates the Definitions counts |
| `grade.py` | Library: `grade()` = the shared colour grade, `resize_normal()` (Lanczos + renormalise), `tile2x2()`, `metal_gloss()` (RGB = metal, A = 255 − rough) |
| `build_set.py PH_DIR ACG_DIR OUT_DIR` | Rebuilds the whole ORIGAMI-024 slice into `OUT_DIR/<Set>/Resources/<Set>/…` (same layout as `Art/`). `PH_DIR` = the `fetch_ph.py` output, `ACG_DIR` = folder with `Paper003_1K-JPG_Color.jpg` and `Paper003_1K-JPG_NormalGL.jpg` |
| `build_room.py PH_DIR ACG_DIR OGA_DIR OUT_DIR` | Rebuilds the ORIGAMI-026 rest-of-room set (47 files) the same way: `model()` for the Poly Haven models (adds a `lift()` helper that raises every model node of a multi-node FBX so the base rests on y = 0, and re-orients the pocket watch; a **single-node** FBX is lifted with the `fbxedit.py` `offset` key instead, because Unity makes a single node the prefab root and its translation is lost on placement, review 026 F-1), `texture()`/`surface()` for textures of code-built parts (optional crop and n × n tiling before the 512/256 resize), and `scissors()`, which rewrites the OpenGameArt OBJ (laid flat, scaled to 0.18 m, material `Iron_Scissors`) and its MTL. `ACG_DIR` = folder with `Carpet015_1K-JPG_{Color,NormalGL}.jpg`, `OGA_DIR` = folder with `scissors.obj` and `scissors.png` |
| `fbxinfo.py F.fbx` / `fbxdump.py F.fbx` | Print materials (colour, texture links), models (transforms), geometry (verts, tris, bounds), GlobalSettings (axes, unit) / the raw object list and connections |
| `preview.py F.fbx ALBEDO OUT.png` | Software preview (front / side / three-quarter, flat-shaded, albedo sampled per triangle) and real-size bounds in cm. Slow above about 10k tris |
| `roundtrip.py TMP.fbx F.fbx...` | Read + write each file unchanged and report `identical` / `DIFF`. Run it after any change to `fbxbin.py` |

## Shared grade (ARCHITECTURE §14.8, DECISIONS 2026-11-29)

Applied to **colour maps only**, in this order (`grade.py`):

1. saturation −15 %: `c = L + (c − L) × 0.85`, L = 0.299 R + 0.587 G + 0.114 B;
2. value ×0.85 (`VALUE`);
3. value noise: `c × (1 + 0.03 × n)`. n is tileable noise in [−1, 1]: 0.65 × (6 × 6 cells) + 0.35 × (24 × 24 cells),
   bicubic-upsampled from a 3 × 3 wrap, `numpy.random.default_rng(24)` (`SEED` = 24). It is the same pattern for every
   texture of the same size;
4. clip to [0, 1] and save as JPEG q90 (PNG only for maps with alpha).

- Normal maps: never graded; Lanczos resize, then each texel renormalised; JPEG q90; OpenGL (+Y) sources only.
- `_MetalGloss`: not graded; packed from the Poly Haven `metal` + `rough` JPGs; PNG.
- **Exception, hero paper** (`Paper/PaperFibre_Albedo`, review ORIGAMI-024 W-3): `grade(img, value=1.0, target_mean=0.97)`,
  so steps 1 and 3 run, there is no ×0.85, and the result is rescaled to a mean of 0.97 (a detail map).

Sizes: Surfaces 512 (one repeat ≈ 2 m, so 230–256 px/m; the 1 m brick is tiled 2 × 2 first), Paper 512, Props 512,
PropsSmall 256 (ARCHITECTURE §14.2 size classes).

## Rebuilding the slice

```
W=<new empty scratch folder>; T=Games/Origami/Unity/Assets/Game/Art/Tools~
mkdir -p $W/api $W/ph $W/acg $W/out
for id in red_brick_03 painted_plaster_wall dark_wooden_planks wooden_table_02 chinese_stool vintage_oil_lamp \
          office_notepads brass_vase_04 stationery_supplies; do
  curl -s -A "Mozilla/5.0 asset-fetch" -o $W/api/files_$id.json https://api.polyhaven.com/files/$id
  curl -s -A "Mozilla/5.0 asset-fetch" -o $W/api/info_$id.json  https://api.polyhaven.com/info/$id   # licence evidence (scratch only)
done
python3 -I $T/fetch_ph.py $W/api $W/ph red_brick_03 painted_plaster_wall dark_wooden_planks wooden_table_02 chinese_stool \
        vintage_oil_lamp office_notepads brass_vase_04 stationery_supplies
curl -s -L -A "Mozilla/5.0 asset-fetch" -o $W/acg/Paper003.zip "https://ambientcg.com/get?file=Paper003_1K-JPG.zip"
python3 -I -c "import zipfile,sys; z=zipfile.ZipFile(sys.argv[1]); [z.extract(n, sys.argv[2]) for n in z.namelist() if n.endswith(('_Color.jpg','_NormalGL.jpg')) and '/' not in n]" $W/acg/Paper003.zip $W/acg
python3 -I $T/build_set.py $W/ph $W/acg $W/out
```

From the same sources the output is deterministic. All 28 committed files were rebuilt from this folder and compared with `cmp`:
they are identical (fix pass, 2026-11-29; re-checked in ORIGAMI-026: the 26 unchanged files are still identical, and `OldPlaster` now comes from
`painted_plaster_wall` instead of `plastered_wall_02`, whose vertical board seams showed on the wall, review 025 W-2). Per-asset recipes are the `surface()` / `model()` calls at the end of
`build_set.py`. What each FBX edit does (renames, removed parts, the flat-laid pencils, white `DiffuseColor`) is also
listed per file in `Art/CREDITS.md`.

To add an asset: add a `model()`/`surface()` call. Name the materials `<Kind>_<Thing>` (Wood_, Brass_, Paper_,
Glass_, Brick_, Plaster_, Fabric_…; see the ArtImportRules word list), choose the set by size class, and run `preview.py`
on the output. Then copy only the new files into `Art/`, run `gen_meta.py`, and commit each binary **once** (re-encoded
binaries stay in git history twice).

## Rebuilding the room set (ORIGAMI-026)

```
W=<new empty scratch folder>; T=Games/Origami/Unity/Assets/Game/Art/Tools~
mkdir -p $W/api $W/ph $W/acg $W/oga $W/out
IDS="vintage_day_bed wooden_bookshelf_worn vintage_wooden_drawer_01 wooden_lantern_01 wooden_crate_01 vintage_pocket_watch
     round_spectacles standing_chalkboard_01 wood_table_001 rough_pine_door slate_floor_03 dark_brick_wall bark_brown_02
     rust_coarse_01 book_pattern"
for id in $IDS; do
  curl -s -A "Mozilla/5.0 asset-fetch" -o $W/api/files_$id.json https://api.polyhaven.com/files/$id
  curl -s -A "Mozilla/5.0 asset-fetch" -o $W/api/info_$id.json  https://api.polyhaven.com/info/$id   # licence evidence (scratch only)
done
python3 -I $T/fetch_ph.py $W/api $W/ph $IDS
curl -s -L -A "Mozilla/5.0 asset-fetch" -o $W/acg/Carpet015.zip "https://ambientcg.com/get?file=Carpet015_1K-JPG.zip"
python3 -I -c "import zipfile,sys; z=zipfile.ZipFile(sys.argv[1]); [z.extract(n, sys.argv[2]) for n in z.namelist() if n.endswith(('_Color.jpg','_NormalGL.jpg')) and '/' not in n]" $W/acg/Carpet015.zip $W/acg
curl -s -L -A "Mozilla/5.0 asset-fetch" -o $W/oga/items.zip "https://opengameart.org/sites/default/files/individual%20items.zip"
curl -s -L -A "Mozilla/5.0 asset-fetch" -o $W/oga/tex.zip   "https://opengameart.org/sites/default/files/textures_4.zip"
python3 -I -c "import zipfile,sys; [zipfile.ZipFile(z).extract(n, sys.argv[3]) for z, n in ((sys.argv[1], 'scissors.obj'), (sys.argv[2], 'scissors.png'))]" $W/oga/items.zip $W/oga/tex.zip $W/oga
python3 -I $T/build_room.py $W/ph $W/acg $W/oga $W/out
```

`fetch_ph.py` also downloads maps the build does not use (rough maps of non-metal models, opacity/alpha/mask maps); they stay in scratch.
Checks used in ORIGAMI-026 (scratch scripts, not committed): `preview.py` on every edited FBX (bounds and orientation), a seam
measure on the plaster (column/row mean minus a 9-px moving average, and the left/right wrap difference; numbers in CREDITS), and
the per-asset byte sums in `Art/ASSETS.md`.

