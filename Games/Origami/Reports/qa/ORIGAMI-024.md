# QA: ORIGAMI-024 (desk-corner slice art set, CC0, night workshop)

- QA: qa-engineer, 2026-11-29
- Branch `claude/serene-fermat-4bwjlo`; implementation `4dc2551`, fix pass `0c2ef91`; review `Reports/review/ORIGAMI-024.md` (APPROVED_WITH_WARNINGS, re-review APPROVED)
- CI evidence: run 46232730167 (head `cb9ce43`, contains `0c2ef91`) — see `Reports/build/ORIGAMI-024.md`
- **Result: PASS**

## Commands run

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (735/735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| `du -b` / `os.path.getsize` on every `Art/` file vs CREDITS "bytes" column | all 28 ORIGAMI-024 rows match exactly |
| `git show --stat 4dc2551 0c2ef91` | each asset added once; only `PaperFibre_Albedo.jpg` changed again (11,511 → 13,522 B), the re-bake required by AC6 and documented in CREDITS |
| `api.polyhaven.com/info/{vintage_oil_lamp,red_brick_03}` (generic UA) | authors Monsta3D / Rob Tuytel (= CREDITS P6 / P1), oil lamp polycount 7208 |
| `polyhaven.com/license`, `docs.ambientcg.com/license/` | both state CC0 ("CC0 means absolute freedom" / "CC0 1.0 Universal License") |
| Pillow mean per albedo + Read tool on RedBrick/Desk/PaperFibre albedos | images sane (tileable brick, wood UV atlas, near-white fibre detail); PaperFibre mean 0.970 grey |
| CI XML (`tr/*-results.xml`) parsed | EditMode 798/798; PlayMode 182 passed + 1 inconclusive / 183; ArtSet 35/35 |

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Slice set: brick+plaster wall, dark wood floor, desk, chair, lamp, paper fibre, 2–3 simple small props | PASS | `Surfaces/RedBrick`, `Surfaces/OldPlaster`, `Surfaces/DarkPlanks`, `Paper/PaperFibre`, `Props/Desk` (wooden_table_02, substitution justified in ASSETS), `Props/Stool` (chinese_stool), `Props/OilLamp` (vintage_oil_lamp), `PropsSmall/{Notepads,BrassJug,Pencils}`; tri counts 36–7,200 |
| 2 | Poly Haven 1k JPG only, no EXR, graded in scratch, committed once, 023 naming/size rules | PASS | No `.exr`/`.hdr` under `Art/`. Colour/normal maps are `.jpg`; the two `_MetalGloss` are `.png`, which ARCHITECTURE §14 (line 342) requires for alpha-packed maps. Sizes: 512² Surfaces/Paper/Props, 256² PropsSmall. Largest asset OilLamp 664,196 B ≤ 3 MB. Committed once (except the required paper re-bake) |
| 3 | CREDITS author/source/licence URL; ASSETS keys, real size, placement | PASS | CREDITS P1–P9 + A3 rows with author, page, licence URL, download route, date; per-file rows with bytes (all match disk) and change notes. ASSETS rows give key, source, tris, native bounds, materials, maps, placement |
| 4 | ArtSet tests load all keys, renderer, size range; check_meta OK; Unity CI compile/EditMode/PlayMode | PASS | `Tests/PlayMode/ArtSet/DeskCornerArtTests.cs` 35/35 in CI; check_meta OK; no `error CS` in any log; EditMode 798/798; PlayMode 182 + 1 inconclusive (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, "OnGUI was not called … batch mode", pre-existing environmental, also in earlier runs) |
| 5 | No 'C-195' in ASSETS; kind-prefixed material names; own normal map per model | PASS | `grep -c C-195 ASSETS.md` = 0; materials `Wood_/Brass_/Paper_/Glass_`; CI tests check own-model map binding |
| 6 | Tools in `Art/Tools~/` + README; PaperFibre mean 0.95–1.0; plaster/Notepads wording fixed | PASS | 9 scripts + README tracked; no `Tools~.meta` (folder ends in `~`, Unity skips it; check_meta OK, no Tools~ mention in CI import logs); PaperFibre mean 0.970; ASSETS plaster row says hue-only `_Color ≈ (1.00, 0.86, 0.64)`, Notepads "long side along z" |

## Bugs

None found.

## Observations (not defects)

- `Art/Tools~/__pycache__/` exists in the working tree but is git-ignored (`.gitignore:17`), so it is not committed.
- Review notes N-2/N-3/N-4 (style mismatches such as the redder desk and modern pens) remain for later tasks; not QA failures.

## Tests added

None (the task's ArtSet tests cover the criteria; no gap found that a new test would close without a scene).

## Untested areas

- The slice is not placed in a scene yet (026a), so no visual check in-engine under lamp lighting; CI screenshots do not show the new art.
- Windows player run of the new assets is only covered by the build succeeding, not by a scene using them.
