# Review: ORIGAMI-024 (desk-corner slice art set, CC0, night workshop)

- Reviewer: code-reviewer
- Date: 2026-11-29
- Branch: `claude/serene-fermat-4bwjlo`, base `0c0d051`, implementation `4dc2551` (HEAD at review `23fe011`)
- **Result: APPROVED_WITH_WARNINGS**

## Verification run

| Command / evidence | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-024` | `OK` |
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (735/735 Core tests) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| CI `unity` run **46231736247** (push, head `23fe011`, contains `4dc2551`), job `unity (Origami)` | success (7m24s): compile OK (no `error CS`), EditMode **798/798 passed**, PlayMode **182 passed + 1 inconclusive / 183** |
| PlayMode inconclusive | `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`: "OnGUI was not called in this environment (batch mode without repaint)". It was inconclusive with the same message in the previous run 46229468211, so it is environmental and not caused by this task |
| New `Tests/PlayMode/ArtSet/DeskCornerArtTests` | **35/35 passed** (6 size cases, 6 material cases, 22 texture cases, 1 list check) |
| Import log (tests job + Windows build job) | all 6 FBX and 22 textures imported once per job, no warnings or errors on them. The only FBX warning is the usual `libxml2.so.16` fallback on the first FBX import of each process (also on legacy `LampTable.fbx`, environmental). No `[ArtImportRules] … not imported yet` warnings |
| Windows build | `Build Finished, Result: Success`, `[StudioBuild] result=Succeeded errors=0 size=99765104 … colorSpace=Linear` |
| `screenshots (Origami)` job | success, player tour `status ok`, Direct3D11 / WARP. The slice is **not placed in a scene yet** (that is 026a), so these screenshots are not evidence for the new art |

Logs and results are in session scratch `ci8/` (`run.log`, `tr/*-results.xml`, `tr/*.log`, `shots/`).

CI-measured native sizes (PlayMode output) match ASSETS.md exactly: Desk 1.134 × 0.800 × 0.706, Stool 0.599 × 0.631 × 0.506,
OilLamp 0.220 × 0.802 × 0.220 (2 renderers), Notepads 0.210 × 0.032 × 0.290 (3), BrassJug 0.082 × 0.170 × 0.061, Pencils
0.283 × 0.014 × 0.157 (8). Min y = 0.000 for all. Imported materials: `Wood_Desk`/`Wood_Stool`/`Wood_Pencils` 0.20/0 `[_NORMALMAP]`,
`Paper_Notepads` 0.10/0 `[_NORMALMAP]`, `Brass_OilLamp`/`Brass_Jug` 0.55/0.80 `[_METALLICGLOSSMAP _NORMALMAP]`,
`Glass_OilLampChimney` queue 3000 `[_ALPHABLEND_ON]` 0.90. Every opaque material is bound to its own model's `<Model>_Albedo`/`_NormalGL`
through the model-name fallback. Textures: albedo DXT1, normal/metal-gloss DXT5, Repeat, full mip chains, 512 (Surfaces/Paper/Props)
and 256 (PropsSmall), all within the size class.

## Checklist

1. **Spec / acceptance criteria.** All five ACs are met.
   - AC1: brick, plaster and plank surfaces, a desk, a stool, an oil lamp, Paper003 and three small props are delivered.
   - AC2: only 1k JPG maps are used and there is no EXR. Every file was committed once, and the ×0.85 / −15 % grade was applied in scratch.
   - AC3: CREDITS and ASSETS are complete.
   - AC4: the ArtSet tests pass, check_meta is OK, and CI passes compile, EditMode and PlayMode.
   - AC5: no `C-195` is left in ASSETS.md, materials use kind prefixes, and each model has its own maps.

   Two deviations are justified in ASSETS.md and accepted:
   - `wooden_table_02` replaces `WoodenTable_01`, which is a 1.80 × 0.55 m bench and would need a −33 %/+36 % stretch.
   - `chinese_stool` is used as the chair. It has no backrest, so it never blocks the seated view.
2. **Conventions.**
   - Art folders and size classes follow ARCHITECTURE §14.2.
   - Keys follow `<Set>/<Name>`, and maps follow `<Model>_Albedo|_NormalGL|_MetalGloss`.
   - The `.meta` files are minimal GUID-only metas from `gen_meta.py`.
   - `ArtKeys.cs` was correctly left alone because the scene task owns it. The test spells out its keys instead.
   - The Git LFS file list is empty.
3. **Boundaries.** All changes are inside `Art/` and `Tests/PlayMode/ArtSet/`, plus the task file.
4. **Invalid states.**
   - The test explains a failed load: it prints the type of an untyped load when the typed load returns null.
   - It destroys spawned instances in TearDown.
   - It never modifies loaded prefabs or materials.
5. **Performance and memory.**
   - The slice adds 1,685,356 B in 28 files. I re-measured this with `os.path.getsize` and it matches ASSETS/CREDITS.
   - The largest asset is OilLamp at 664,196 B and the largest file is `OilLamp_MetalGloss.png` at 334,942 B. Both are far under the 3 MB per-asset cap.
   - Art in the working tree totals ≈ 3.9 MB.
   - Triangle counts are 36–7,200, all under the ≈ 10k guideline (critique C1).
6. **Duplication.** None.
7. **Regression risk.** Low. Only new folders were added. The legacy sets and the legacy-rule list (`LegacySets`) are untouched. The full EditMode and PlayMode suites pass.
8. **Tests.** Coverage is adequate for an asset task. The tests check load, renderer, native size ±15 %, bottom at y = 0, material names, kind values, keywords, the queue, own-model map binding, and the texture size class.

### Licence and authorship

- I checked all nine Poly Haven ids live on `api.polyhaven.com/info/<id>` today with a generic User-Agent. Every `authors` value matches CREDITS P1–P9: Rob Tuytel, Charlotte Baglioni, Amal Kumar, Serhii Khromov, Kirill Sannikov, Monsta3D, Ulan Cabanilla, Rico Cilliers and Mateusz Sadek.
- The live `polycount` values (196 / 1090 / 7208 / 666 / 2760 / 4412) match the scratch evidence and the kept-part counts in ASSETS.
- polyhaven.com/license and docs.ambientcg.com/license both state CC0 1.0.
- `ambientcg.com/api/v2/full_json?id=Paper003` resolves to "Paper 003".
- Every committed file has a CREDITS row with source file, bytes, changes and date. The FBX rows list each edit: material renames, removal of the flame, pencil cup and notepad loose parts, `DiffuseColor` set to 1, and Texture/Video nodes dropped.

### Texture processing (re-measured)

- **No EXR or HDR** anywhere under `Art/`. No roughness, AO or height files were committed.
- **Normals renormalised.** Mean |n| is 0.981–0.997 with sd ≤ 0.044. The small shortfall is JPEG quantisation. The RedBrick mean x,y of 0.467 comes from the source: `red_brick_03_nor_gl_1k.jpg` has the same 0.468.
- **Grade pass is consistent.** I compared each albedo with its Poly Haven source at the same size:
  - Value ratio (mean of max(R,G,B)) is 0.81–0.85 for all nine.
  - HSV saturation ratio is 0.87–0.91.
  - So the same ×0.85 / −15 % grade was applied everywhere (the noise and the HSV measure explain the spread).
- **MetalGloss.** R = G = B (max diff 0) and A = 1 − rough, which matches the documented packing.
- **Texel density.**
  - Surfaces are 512 px over 2.0 / 2.23 / 2.0 m, so 256 / 230 / 256 px/m.
  - Props are 512 px and small props 256 px. This matches §14.8.

### FBX edits (custom binary writer)

I checked all six edited FBX files with my own independent parser (`scratch rv24/fbxcheck.py`), not the developer's tool.

- **Structure is valid.** All files are binary FBX 7400. Every node end offset and property length matches. Arrays decompress to their declared lengths. Every polygon index is in vertex range.
- **Connections are complete.** No connection points to a missing object, and every Geometry is connected to its Model.
- **Definitions are correct.** The `Definitions` counts equal the actual object counts.
- **Footer is correct.** The file length mod 16 is 12, the same as the Blender originals, and the closing 16-byte magic is the same.
- **Spot-check of OilLamp against its source.** The source has 3 Geometry, 3 Model, 3 Material, 12 Texture and 11 Video. The edit has 2 Geometry, 2 Model, 2 Material and no Texture/Video. The flame model and its material are gone. `Glass_OilLampChimney` DiffuseColor is (0.93, 0.86, 0.72) and `Brass_OilLamp` is (1, 1, 1).
- **Spot-check of Pencils.** The pencil cup is removed. The 8 items have Lcl Translation y = 0.39–0.53 cm, consistent with lying flat on y = 0 (CI: height 0.014 m, min y 0.000).
- Unity imported all six without warnings in both the test and build processes (see above).

### Placement vs CONTENT_SPECS §6.4 / §6.7 / DECISIONS

- **Desk.** `Box(1.4, 0.75, 0.9)` at (2.5, 0, 1.6) gives scale (1.235, 0.938, 1.275). The per-axis deviation from the mean is at most −18 %, within the ±40 % rule. The top is at 0.75.
- **Lamp.**
  - Height 0.45 at (1.95, 0.75, 1.95) gives a footprint of x 1.89–2.01, z 1.89–2.01. That is the back-left corner, inside the desk.
  - The chimney top is at 0.75 + 0.45 = **1.20**, the §6.4 spot position (1.95, 1.20, 1.95).
- **Info items.** They keep x = 2.5 ± 0.22 as fixed by §6.7: the stack at 2.72 and the book at 2.28.
- **Overlap check on the props.** I checked the footprints for overlap. None overlap, and all stay inside the desk (x 1.8–3.2, z 1.15–2.05):
  - BrassJug: x 2.13–2.21, z 1.92–1.98.
  - Book: x 2.205–2.355, z 1.495–1.705.
  - Pencils: x 2.41–2.69, z 1.88–2.04.
  - Notepads: x 2.875–3.085, z 1.735–2.025, which is 0.055 m clear of the stack at x 2.62–2.82.
- **Stool.** At (2.5, 0, 0.8) with the seat at 0.46. Core uses 0.45, so the difference is visual only.

### Style coherence (albedos viewed side by side)

I viewed all albedos side by side.

- **What fits.** Brick, planks, stool, lamp and brass jug read as one warm, muted, slightly desaturated set. They suit a dark, warm, lamp-lit workshop.
- **What is off.** These are covered in N-2:
  - The desk (`#6F452B`) is lighter and redder than the palette wood `#57351C` and the stool `#332720`.
  - The Pencils set includes modern ballpoint pens with printed labels.
  - The Notepads include a bright yellow sticky block.
- **Paper and plaster.** These are neutral by design (open issues 3/4, below).

## Findings

### W-1 (Warning): the asset-build tools exist only in session scratch
- **Where.** The tools are in scratch `keep24/tools24/`: `grade.py`, `fbxbin.py`, `fbxedit.py`, `build_set.py`, `fetch_ph.py`, `fbxinfo.py`, `roundtrip.py` and `preview.py`. The repository has none of them.
- **Problem.**
  - ARCHITECTURE §14.8 requires **one** shared grade pass for all colour maps. 024b (the rest of the room) and any re-bake (W-2/W-3) must use the same grade.
  - The FBX edits cannot be redone or audited without the binary re-serialiser. These edits are renames, `DiffuseColor`, part removal and the pencil re-pose.
  - The scratch folder can be wiped at any time.
- **Impact.** 024b could drift in grade. A future fix to an FBX (for example dropping the modern pens) would need the tooling rewritten.
- **Recommendation: yes, store them in the repo** before 024b starts. This is an Orchestrator follow-up, because it is outside 024's scope.
  - Follow the parity-generator precedent (`Games/Origami/Docs/design/tools/gen_parity.py`), for example `Games/Origami/Docs/design/tools/art/`. Do **not** put them under `Unity/Assets/`, where they would need `.meta` files and become Unity assets.
  - Add a short README covering inputs, seed 24, the commands per set, and the "verified byte-identical round trip on 15 unedited Poly Haven FBX" check.
  - Make 024b depend on it.
  - The licence `/info` JSON can stay in scratch, because ARCHITECTURE §14.8 says it is not committed.

### W-2 (Warning, open issue 4): the plaster tint guidance would darken the wall by about 40 %
- **Where.** The `Surfaces/OldPlaster` row in `Art/ASSETS.md`: "tint `_Color` toward `#C19E6F`".
- **Problem.**
  - The albedo mean is a neutral `#9E978D`.
  - Taken literally, `_Color = #C19E6F` multiplies it to about `#785E3D`. That is much darker than the §6.5 colour reference `#C19E6F`, and the spec says to make it dark through lighting instead ("어둠은 조명으로").
- **Impact.** In 026a the upper wall becomes a muddy dark ochre instead of warm plaster.
- **Recommendation.**
  - Keep the texture neutral; it is reusable and costs no history.
  - Use a hue-only tint that keeps the value: `_Color ≈ (1.00, 0.86, 0.64)`. This gives about `#9E815B`, the hue of `#C19E6F` after the shared ×0.85.
  - Correct the ASSETS wording in 024b, or in 026a's content notes, to say this.

### W-3 (Warning, open issue 3): the hero paper fibre albedo has a mean of 0.75
- **Where.** `Paper/PaperFibre_Albedo.jpg`, mean `#BEBEBE`.
- **Problem.**
  - ASSETS says it multiplies the sheet colours, so the white face `#E9E2D0` becomes about `#AEA89B`.
  - CONTENT §6.5 and §6.4 require the paper to be the cleanest and brightest large surface on screen when seated.
  - Applying the shared ×0.85 to a *multiplicative detail* map is a systematic darkening of the hero. It is not a style grade, because the sheet colours already carry the look.
- **Impact.** Lamp intensity or post-processing would have to compensate for the paper alone, and that also brightens the desk around it.
- **Recommendation.**
  - Re-bake `PaperFibre_Albedo` (and the `PaperFibre` use for the stack) as a detail map with its mean near 0.95–1.0. Keep the −15 % saturation and ±3 % noise, but skip the ×0.85 value step. The cost is about 12 KB of history.
  - Record a one-line DECISIONS exception: the hero paper is exempt from value darkening because its colours come from the sheet.
  - Do this in 024b, or as a small content fix before the 026a user screenshot check.
  - A `_Color` above 1 in 026a would work, but it is a worse fix.

### N-1 (Note): ASSETS says "for every model the long side lies along x", which is wrong for Notepads
- **Where.** `Art/ASSETS.md`, "Units and pivots".
- **Problem.** CI measures Notepads at 0.210 (x) × 0.290 (z). The A4 pad is in portrait orientation along z.
- **Impact.** The placement numbers are still correct, since the footprint above was checked with z-long. Only the sentence is wrong.
- **Recommendation.** Change the sentence to "…except Notepads (long side along z)" in the next ASSETS edit.

### N-2 (Note): style outliers to re-judge at the 026a user screenshot
- **Where.** `PropsSmall/Pencils`, `PropsSmall/Notepads` and `Props/Desk`.
- **Problem.**
  - Pencils includes two modern ballpoint pens (`pen_blue`, `pen_red`, with printed labels).
  - Notepads includes a bright yellow sticky block. ASSETS's own reason for rejecting `measuring_tape_01` ("modern … plastic, off-palette") applies partly to both.
  - The desk albedo is noticeably lighter and redder than the other woods.
- **Impact.** Small and dim, so acceptable for the slice. It may read as "modern office" on close-up.
- **Recommendation.**
  - If the screenshot shows it, drop `pen_blue`/`pen_red`/`sticky_stack` using the FBX tool from W-1.
  - In 026a, darken the desk with `_Color` of about 0.8.

### N-3 (Note, for 026a): the lamp light origin coincides with the chimney rim
- **Where.** The light is at (1.95, 1.20, 1.95), exactly the lamp's bounds top.
- **Problem.** The lamp is the soft-shadow light (§6.4). Its own brass and glass renderers at the light origin can self-shadow or cause shadow acne. The flame card sits at y ≈ 1.03–1.05, below the light.
- **Impact.** This is visual only and would show up in the seated shot.
- **Recommendation.** In 026a, set `shadowCastingMode = Off` on the lamp model's renderers, or raise the light 1–2 cm. This is not a 024 change.

## Status
APPROVED_WITH_WARNINGS → task set to **QA** (`review=pass`). W-1 should be scheduled before 024b starts. W-2 and W-3 should be resolved before or at the 026a user screenshot check.

## Re-review (fix pass)

- Fix commit `0c2ef91` (HEAD `cb9ce43`); reviewed 2026-11-29.
- **Result: APPROVED** (W-1, W-2, W-3 and N-1 resolved; N-2/N-3 remain notes for 026a, plus N-4 below).

### Verification

| Command / evidence | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-024` | `OK` |
| `check_meta.py Games/Origami/Unity` | `OK` (`Tools~` needs no metas) |
| CI `unity` run **46232730167** (push, head `cb9ce43`, contains `0c2ef91`) | success. EditMode 798/798. PlayMode 182 passed + 1 inconclusive (the same environmental `OnGui_DrawsTheBookWithBookPanelDraw`). **DeskCornerArtTests 35/35**. Windows build `Result: Success`, `errors=0`. Screenshots job OK. No `error CS` |
| New paper JPG in CI | `PaperFibre_Albedo.jpg` was re-imported in the tests job and the build job with the same GUID `1cb3c983…` and no warnings. It loads as 512×512 DXT1 with Repeat and 10 mips |
| `Tools~` in CI | It is not mentioned anywhere in the run log, so Unity ignored the `~` folder. Nothing was imported or built from it |
| Independent rebuild | I ran `python3 -I Art/Tools~/build_set.py` on the scratch sources (`assets24/ph`, Paper003 Color/NormalGL) into a new empty folder. All **28/28** outputs are byte-identical (`cmp`) to the committed files, including all six edited FBX. The README's reproducibility claim holds |

### Items

- **W-1, tools in the repo: resolved.**
  - `Art/Tools~/` holds README plus nine scripts: fetch, fbxbin, fbxedit, fbxinfo, fbxdump, grade, build_set, preview and roundtrip.
  - None of them has a `.meta`. No `__pycache__` is committed (`.gitignore` has `__pycache__/`), and no licence JSON is committed.
  - The README documents the order and parameters of the grade, the seed, the safety rules (`-I`, an empty scratch folder for downloads, licence evidence kept in scratch), the rebuild commands and the steps for adding a 024b asset.
  - The folder is inside the task's `Art/` scope.
  - Placing it under `Assets/…/Tools~` instead of `Docs/` is fine, because Unity ignores `~` folders (confirmed by CI).
- **W-3, hero paper: resolved.**
  - The re-measured mean is **0.970** (old bake 0.744, source 0.875).
  - The image is still pure grey; the source is grey, so the −15 % saturation step has no effect, as expected.
  - Relative fibre contrast is kept: the luminance sd/mean is 1.66 % against 1.68 % in the old bake, so the noise and detail survive.
  - The file history has 2 commits: the first bake in `4dc2551` and this re-bake in `0c2ef91`. That is the one unavoidable extra blob of 13,522 B, and CREDITS records it.
  - CREDITS, ASSETS and the README exception agree with DECISIONS 2026-11-29 (W-3 row). The budget is updated to 1,687,367 B in 28 files.
- **W-2, plaster wording: resolved.**
  - ASSETS now says to keep the texture neutral and use `_Color` ≈ (1.00, 0.86, 0.64).
  - It explicitly warns against using `#C19E6F` as `_Color`.
  - This matches the DECISIONS W-2 row.
- **N-1: resolved.** ASSETS now says the long side lies along x except for Notepads, which is 0.210 (x) × 0.290 (z) with the long side along z. This matches CI.

### New note
- **N-4 (Note): about 6 % of paper texels are clipped.**
  - **Where:** `Paper/PaperFibre_Albedo.jpg`.
  - **Problem:** about 6.4 % of texels have luminance ≥ 0.995 after the rescale to mean 0.97. CREDITS and the README say "about 3 % … clip at 1.0".
  - **Impact:** fibre detail is slightly flattened in the brightest spots. It is invisible at desk distance, and the normal map carries the fibre anyway.
  - **Recommendation:** no change is needed. If it is re-baked for another reason, a target mean of about 0.95, which the DECISIONS range allows, would avoid the clipping. Correct the "about 3 %" figure in the next edit of the CREDITS row.

Status → **QA** (`review=pass`).
