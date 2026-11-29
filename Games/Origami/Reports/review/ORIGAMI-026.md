# Review ORIGAMI-026: rest-of-room CC0 art set (night workshop) + seamless OldPlaster

- Reviewer: code-reviewer
- Date: 2026-11-29
- Base: ba2d25c → impl f49f1db (branch claude/serene-fermat-4bwjlo; CI head d4769cd contains f49f1db)
- **Result: CHANGES_REQUESTED**. The art set is well sourced and fully reproducible, and it matches the approved desk-corner look,
  with two props that need tint guidance (W-1, W-2). The block is criterion 4: **1 of the 57 new PlayMode cases fails in CI**
  (`RoomArtTests.Model_Loads_WithRenderers_AndNativeSize(PropsSmall/Spectacles)`: the bottom sits at y = −0.0231, not 0). Because
  the tests failed, the Windows build and the player shot tour were skipped. The fix (F-1) is small and in scope.

## Verification evidence

| Check | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-026` | `OK` |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735 dotnet; no Core change) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| CI `unity` run **46239396601** (push, head d4769cd ⊇ f49f1db), job `unity (Origami)` | **failure** (tests step) |
| Compile (CI) | OK. EditMode ran 798 tests; no `error CS` in the job log |
| EditMode (CI) | **798/798 passed** |
| PlayMode (CI) | 254 total: **252 passed, 1 failed, 1 inconclusive** (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, the known batch-mode OnGUI case) |
| `RoomArtTests` (new, 57 cases) | 56 passed, **1 failed**: `Model_Loads_WithRenderers_AndNativeSize(PropsSmall/Spectacles)`: "bottom should rest on y = 0. Expected < 0.01, but was 0.0231". Output: native size (0.1578, 0.0463, 0.1490), min (−0.0789, **−0.0231**, −0.1481) |
| `DeskCornerArtTests` / `WorkshopArtTests` / `WorkshopNightTests` | 35/35, 13/13, 11/11 passed (the re-sourced OldPlaster keeps its keys and `.meta`s; `WorkshopNightTests` surface binding is green) |
| Import of the 47 new files (job log) | All imported (FBXImporter for 7 FBX + `Scissors.obj`, DefaultImporter for `Scissors.mtl`, TextureImporter for the maps). No import warning or error names a new file. The only warnings are pre-existing: the `libxml2.so.16` notice and the generated `MatTemplates` cleanup notice |
| Windows build / `screenshots (Origami)` | **skipped / failed downstream** (no build artifact because the tests failed). Editor RT shots were produced, but this task places nothing (placement is 028), so they show no new art |
| Material binding (CI test output) | e.g. `Iron_Spectacles`: Standard, queue 2000, `Spectacles_Albedo`/`_NormalGL`/`_MetalGloss`, `[_METALLICGLOSSMAP _NORMALMAP]`; `Iron_WatchHands` colour (0.06, 0.05, 0.04); glass materials Fade (queue ≥ 3000, `_ALPHABLEND_ON`, smoothness 0.9, no albedo) |

Artifacts and the job log are in the review scratch (`scratchpad/ci11/`).

### Reviewer re-checks (local)

- **Licences and authors (spot-check, live API today)**: `api.polyhaven.com/info` for `vintage_day_bed` (Aron Łyczek, 2,715 polys,
  1.973 × 0.855 × 1.127 m), `wooden_bookshelf_worn` (Ulan Cabanilla, 10,106), `vintage_wooden_drawer_01` (James Ray Cock, 5,184),
  `wooden_lantern_01` (James Ray Cock, 8,321), `round_spectacles` (Sean Buckley, 11,810), `vintage_pocket_watch` (Tal Swicegood),
  and `painted_plaster_wall` (Amal Kumar, 2 × 2 m). All match CREDITS P10–P18, and Poly Haven is CC0 site-wide. ambientCG
  `full_json?id=Carpet015`: "Carpet 015", 40 × 40 cm (matches the 0.40 m repeat); ambientCG is CC0 site-wide. OpenGameArt
  "11 Common Household Items": "License(s): CC0", author Drummyfish; both zip links (`individual%20items.zip`, `textures_4.zip`) are
  on the page, and `scissors.obj` is 54,008 B as in CREDITS.
- **Reproducibility**: I downloaded `rough_pine_door`, `painted_plaster_wall` and the two OGA zips into an empty scratch folder and
  ran the `texture`/`surface`/`scissors` functions of `Tools~/build_room.py` (the plaster through the same recipe as
  `build_set.surface`). **All 7 rebuilt files are byte-identical** to the committed ones: `PineDoor_Albedo/_NormalGL`,
  `OldPlaster_Albedo/_NormalGL`, `Scissors.obj`, `Scissors.mtl`, `Scissors_Albedo`. The README steps are complete (PH, ambientCG
  and OGA fetches, `python3 -I`, scratch only).
- **Plaster seams (re-measured, `|column mean − 9-px moving average|`, 512² grey)**: old albedo 0.0189 → new **0.0037**, old
  normal 0.0996 → new **0.0015**; row direction ≤ 0.0035. The numbers in CREDITS reproduce. Visually, a 2 × 2 tiling of the new map
  shows no straight lines. A few small dark blots repeat every 2 m, but they are faint. **Review 025 W-2 is resolved.**
- **Budget**: the 47 new files are 4,210,899 B (checked with Python); the plaster pair is 73,603 B. The largest file is
  `PocketWatch.fbx` at 503,388 B, and the largest asset is Lantern at 681 KB, both far under 3 MB. The Art working tree is 8,079,677 B
  (≤ 50 MB). Everything was added in one commit, so history grows by ≈ 4.28 MB (the night-workshop total so far is ≈ 6.0 MB, ≤ 30 MB).
  Colour and normal maps are JPG. The PNGs are only the three `_MetalGloss` maps, which need alpha (allowed by ARCHITECTURE §14.1).
  There is no EXR or HDR (critique D2).
- **Tri counts** (`Tools~/fbxinfo.py`): PocketWatch has 16,098 tris (case 15,872 + hands/details; the Poly Haven API lists 4,200
  "polycount" for the source, but the 1k FBX has this many), Spectacles 11,810, Bookshelf 10,106, and everything else ≤ 8.3k.
  ARCHITECTURE §14.8 says "≈ 10k 이하 권장" (recommended), not a hard cap. These are a 6 cm and a 16 cm desk prop, and the whole set
  adds ≈ 61k tris to a single room. **Acceptable.** The silhouette is what matters for C1, and both are simple round shapes.

## Criteria

1. **Roles: met.** All roles are covered, either by a model or by a texture for a code-built part:
   - Models: bed (`vintage_day_bed`, plain day bed: a simple silhouette, 2.7k tris), bookshelf, counter (drawers pushed shut),
     lantern (glass `Glass_LanternPane` Fade, tested), and crate.
   - Period props: pocket watch, spectacles (stand in for the magnifier) and scissors (OBJ).
   - Textures for code-built parts: fireplace materials (HearthStone, FireboxBrick, LogBark, WroughtIron; the surround reuses
     RedBrick), rug (RugWeave), chalkboard slate, book cloth and pages, door (PineDoor), and frames, beams and moulding (DarkWood).
   - Candle holder and candle are code-built and reuse the BrassJug maps.

   Rejected alternatives are reasoned in ASSETS: `GothicBed_01`, `wooden_candlestick` (213k tris, 5.9 MB), `brass_candleholders`
   (ornate), `standing_chalkboard_01` as a model (an A-frame, so only its slate is used), the `fabric_pattern_05` light check, and
   others. All sources are graded with the shared grade, and texel density is 170–256 px/m except the rug (W-3).
2. **Plaster seam: met** (see the re-measure above). Same keys, same `.meta` GUIDs, `build_set.py` updated.
3. **Tools / budget / docs: met.**
   - `Tools~/build_room.py` and the README are in place, and the rebuild is byte-identical.
   - Every file is ≤ 3 MB, the working tree is ≤ 50 MB, and maps are JPG (PNG only for alpha maps, as before).
   - CREDITS has a source row per asset, a per-file row with the edits, and sizes.
   - ASSETS has keys, native sizes, materials, maps, fit, placement suggestions inside the §6.1 rule, and UV guidance.
   - The paper-clip number from review 024 N-4 (3.30 %) is now recorded.
4. **Tests + Unity CI: NOT met.** `RoomArtTests` is thorough: load, native size ±15 % with the bottom on y = 0, material kinds and
   names, bound maps and keywords that follow the maps, glass Fade, deliberate dark colour, and size classes with Repeat and mips.
   It also follows the DeskCornerArtTests pattern. But one case fails in CI (F-1), and the build was skipped as a result.

## Look assessment (albedo maps against the approved desk-corner slice)

I opened the albedos of the bed, rug, lantern, bookshelf, counter, plaster, hearth, door, crate, wrought iron, firebox brick, book
cloth and pages, chalkboard, dark wood, log bark, watch, spectacles and scissors. I compared them with the slice maps (Desk, Stool,
OilLamp, RedBrick, DarkPlanks). Measured mean colour, luma L and mean HSV saturation:

| map | mean | L | sat | verdict |
|---|---|---|---|---|
| Counter / Crate / Lantern | #553F28 / #5B3E2A / #5A4736 | 0.27 / 0.27 / 0.30 | 0.58 / 0.54 / 0.39 | fit (warm worn wood, like Desk #6F442A) |
| HearthStone / FireboxBrick / LogBark | #4F3E2E / #453C32 / #4F4938 | 0.26 / 0.24 / 0.29 | 0.42 / 0.27 / 0.32 | fit (dark, plain) |
| PineDoor / DarkWood | #3D2010 / #31160B | 0.15 / 0.12 | 0.74 / 0.76 | fit the palette (#57351C / #2E170A); dark but saturated (N-1) |
| OldPlaster | #908B88 | 0.55 | 0.06 | fit: neutral, tinted by `_Color` as decided |
| RugWeave | #7F503F | 0.36 | 0.51 | rust-orange as shipped; the documented `_Color` (0.55, 0.38, 0.34) gives ≈ #46201A = §6.5 dark red-brown. **Guidance is enough** |
| Book cloth red / green / pages | #391A18 / #393517 / #4E463C | 0.14 / 0.20 / 0.28 | | fit |
| **Bed** | #7E6E5C | **0.45** (p95 0.71) | 0.31 | **outlier**: W-1 |
| **Bookshelf** | #695B54 | 0.37 | 0.21 | **outlier** (cool grey): W-2 |

Silhouettes are simple everywhere: a plain day bed, a flat-panel open shelf, a 2 × 3 drawer chest, a box lantern and a plain crate.
None is ornate, so the C1 rule is respected.

## Findings

### F-1 (Medium, blocks criterion 4): Spectacles bottom is at y = −0.0231, the 2.31 cm lift does not survive import
- **Where**: `Art/PropsSmall/Resources/PropsSmall/Spectacles.fbx`, made by `Tools~/build_room.py`
  (`"set": lift('round_spectacles', 2.31)`). The same claim appears in CREDITS (Spectacles.fbx row: "raised 2.31 cm so the rims rest
  on y = 0") and in ASSETS.
- **Problem**: `round_spectacles` has a **single** model node. Unity makes a single root node the prefab root, so the 2.31 cm goes
  into the root `Transform` position instead of the mesh. `RoomArtTests.Spawn` (like any spawner) sets
  `transform.position = Vector3.zero`, which discards it. Bounds min.y = −0.0231 (CI). The lantern, crate and watch have 3–4 model
  nodes, so Unity adds a wrapper root and their lifts survive (they pass). The lift was made correctly in the FBX
  (`Lcl Translation [0, 2.31, 0]`, `fbxinfo.py`); it is simply on the wrong node for Unity.
- **Impact**: CI PlayMode fails (criterion 4), so no Windows build and no player shots. At runtime `ModelFit.Place` aligns by bounds
  bottom, so the game would look right. But the asset breaks the documented "native bottom on y = 0" contract, and CREDITS/ASSETS
  claim something that is not true in Unity.
- **Fix** (pick one; (a) preferred):
  - (a) Bake the lift into the geometry instead of the node. Add 0.0231 m to the geometry **z** of `Vertices` (the node has
    `Lcl Rotation` −90° about x, so geometry z maps to Unity y; geometry is in metres with `Lcl Scaling` 100). Then drop the
    `Lcl Translation`. This needs a small `fbxedit.py` "offset" spec key (decompress the array, add, recompress; `fbxbin` already
    keeps arrays). Rebuild, and keep the byte-identical rebuild path in `build_room.py`.
  - (b) If editing vertices is too costly, add a pivot-free path. Option: document in ASSETS/CREDITS that single-root FBX lifts do
    not survive Unity import, remove the false "raised 2.31 cm" claim, and give the case an explicit expected bottom
    (`BottomY = -0.0231f`, with a comment pointing at this finding). This is a corrected expectation, not a weaker test. But (a) keeps
    every room model under one rule.
  - Either way, re-run CI. All 57 `RoomArtTests` must pass and the build must run.
  - While there, check that no other single-node FBX relies on a node lift. Bed, Bookshelf and Counter are not lifted.
    PocketWatch's re-orientation is on 4 nodes, so it is fine.

## Warnings (not blocking)

- **W-1 (look): the bed is the brightest and coolest furniture map.**
  - Where: `Props/Bed_Albedo.jpg`.
  - Problem: the quilt is a light blue and white check with pink roses, the mattress and pillows are near white, and the frame is
    olive-green painted wood. L 0.45, p95 0.71, against 0.27–0.30 for the other furniture.
  - ASSETS describes the quilt as "the most saturated colours" and suggests `_Color` ≈ (0.85, 0.8, 0.8). That is too mild: it leaves
    L ≈ 0.36 and keeps the light cool look.
  - The bed is lit only by the candle, so it will not compete with the paper in the seated view. But in the bed or door walk shots
    it will read as a pale, cool block.
  - Fix (ASSETS text, or 028 when placing it): recommend `_Color` ≈ **(0.62, 0.55, 0.48)**, which gives L ≈ 0.25 with a warm shift.
    Correct the description to "light blue-white check quilt, white bedding, green-painted frame".
- **W-2 (look): the bookshelf is cool grey, sun-bleached wood with no tint guidance.**
  - Where: `Props/Bookshelf_Albedo.jpg`, ASSETS Bookshelf row.
  - Problem: mean #695B54, saturation 0.21. It is 2 m tall on the north wall, so it is prominent in the walk view, and it would sit
    next to warm walnut-like desk, counter and crate.
  - Fix: add a recommendation, `_Color` ≈ **(0.75, 0.62, 0.50)** (gives ≈ #4F3829, warm dark brown, L ≈ 0.25), for 028 to apply.
- **W-3 (consistency): rug texel density is 1280 px/m**, against the one-density rule (128–256 px/m, A2-22, criterion 1 "한 텍셀 밀도").
  - The reason is documented and sensible: a 0.40 m real weave blurs when tiled down.
  - Fix: the Orchestrator records the exception in DECISIONS, like the paper exception. A game-designer doc pass should also update
    CONTENT §6.5. It still names `plastered_wall_02` for the plaster and `fabric_pattern_05` for the rug, both now replaced, with
    reasons, in ASSETS and CREDITS.
- **W-4 (follow-up, already in task notes)**: `ArtKeys.OldPlasterTile` 2.23 → 2.0 (`Scripts/Systems/ArtKeys.cs:55`, out of scope).
  Until it changes, the plaster renders at about 230 px/m with an 11 % larger repeat, which is harmless. Do it in 028.
- **W-5 (tri budget, informational)**: PocketWatch 16.1k and Spectacles 11.8k are over the ≈10k recommendation. They are accepted
  above. If the room's total tri count becomes an issue on WARP, the watch is the first candidate to replace with a code-built disc.

## Notes

- **N-1**: DarkWood (sat 0.76) and PineDoor (0.74) are dark and on-palette. But the same kind of red-brown wood went red-orange
  under the lamp plus temperature in 025 (F-2). When 028 places the ceiling, beams and door, compare the walk shots and use a
  `_Color` such as (0.85, 0.80, 0.78) if they glow orange.
- **N-2**: the `Chalkboard` maps are almost flat (4 KB / 1.8 KB). That is fine, because the chalk drawing is an unlit overlay.
- **N-3**: code quality of `build_room.py` is good. The OBJ transform is a proper rotation (det +1, winding kept). It uses
  `python3 -I` and scratch-only data, with no network access in the build.
- Not re-reviewed: unchanged ORIGAMI-024 assets.

## Status

CHANGES_REQUESTED → `FIX_REQUIRED` (`review=fail`). Fix F-1, update the CREDITS and ASSETS wording, and add W-1/W-2 guidance to
ASSETS (cheap, same files). Then push, and send the task back to review with the new CI run.

## Re-review (fix pass 1)

- Date: 2026-11-29. Fix commit **28a4c58** (CI head c343c2f contains 28a4c58; ORIGAMI-027 and ORIGAMI-030 are merged on the branch too)
- **Result: APPROVED_WITH_WARNINGS**. F-1 is fixed, W-1 and W-2 are addressed, and every criterion is now met.
  W-4 and W-5 stay open as follow-ups. W-3 is recorded in DECISIONS 2026-11-29 (rug exception, CONTENT §6.5 rename at the next doc pass).

### Fix check

- **Changed files**: `Spectacles.fbx` is the **only** binary that changed (354,924 → 350,892 B). The other changes are `Tools~/fbxedit.py`,
  `Tools~/build_room.py`, `Tools~/README.md`, `ASSETS.md` and `CREDITS.md`. No test or `.meta` changed.
- **`fbxedit.py` `offset`**:
  - It applies only when the spec has the `offset` key, so it has no effect on the ORIGAMI-024 builds.
  - It finds the model's Geometry through connections and adds `[dx, dy, dz]` to every vertex of the `Vertices` double array. The array
    is stored back as a plain tuple, so it is re-compressed on write.
  - It fails loudly when the model or geometry is missing. Normals and UVs are unaffected, which is correct for a translation.
- **Result** (`fbxinfo.py`): geometry z goes from −0.0231 … 0.0231 to **0 … 0.046**. `Lcl Translation` is gone, and rotation and
  scale are unchanged.
- **Reproducible**: I rebuilt the source `round_spectacles_1k.fbx` with the `build_room.py` spec (rename, colour, strip, `offset`
  [0, 0, 0.0231]). The result is **byte-identical** to the committed `Spectacles.fbx`.
- **Docs**:
  - CREDITS: the Spectacles row now says "baked into the vertices" and explains why. Sizes and history were re-measured
    (47 files 4,206,867 B; history +4,635,394 B, plan total 6.3 MB ≤ 30 MB; working tree 8,075,645 B ≤ 50 MB).
  - ASSETS: same corrections.
  - README: documents the `offset` key and the single-node rule.
- **W-1**: the Bed row now gives the real look (light blue-white quilt, white bedding, green frame) and `_Color` (0.62, 0.55, 0.48).
  **W-2**: the Bookshelf row now has `_Color` (0.75, 0.62, 0.50). Both match the review values.

### Verification

| Check | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-026` | `OK` |
| `verify_core.sh Origami` | PASS |
| `check_meta.py Games/Origami/Unity` | `OK` |
| CI `unity` run **46240206344** (push, head c343c2f) | **success**: `unity (Origami)` + `screenshots (Origami)` |
| EditMode | **798/798 passed** |
| PlayMode | 305 total: **302 passed, 0 failed, 3 inconclusive** |
| `RoomArtTests` | **57/57 passed**. Spectacles: native size (0.1578, 0.0463, 0.1490), **min.y 0.0000** |
| `DeskCornerArtTests` / `WorkshopNightTests` / `WorkshopArtTests` | 35/35, 11/11, 8/8 passed |
| Inconclusive (not ORIGAMI-026) | `AudioSetTests.LoopsAreSeamless` (ORIGAMI-030 sound set), `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` (ORIGAMI-027 first person, batch-mode OnGUI) and the known `OnGui_DrawsTheBookWithBookPanelDraw`. None touches this task's files |
| Windows build | `Build Finished, Result: Success.` |
| Player shot tour | status ok, exit 0, D3D11/WARP, Linear, HDR, post on. Magenta 0.0 % in every shot |

Player shots (report-only `check_shots`):

| Shot | Mean | Paper | Warnings |
|---|---|---|---|
| desk | 0.082 | | none |
| seated | 0.232 | 0.774 | none |
| walk_start | 0.050 | | below the 0.06 band |
| door | 0.041 | | below the 0.06 band |
| counter | 0.059 | | below the 0.06 band |
| bed | 0.022 | | below the 0.06 band |

The dark walk, door, counter and bed shots come from the room scene as it is now: the fireplace, lights and placement arrive in 028.
This task places no art, so they are not ORIGAMI-026 regressions. In walk_start and door the re-sourced plaster wall reads as smooth
troweled plaster, **with no vertical board lines** (review 025 W-2 is confirmed in render).

### Remaining (non-blocking)

- W-4 `ArtKeys.OldPlasterTile` 2.23 → 2.0 (028).
- W-5 PocketWatch at 16k tris.
- N-1: watch DarkWood and PineDoor for an orange cast when 028 places them.
- 028 should apply the documented `_Color` values (bed, bookshelf, rug, firebox, iron, chalkboard).
