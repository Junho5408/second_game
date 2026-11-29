# QA ORIGAMI-026: rest-of-room CC0 art set (night workshop) + seamless OldPlaster

- QA: qa-engineer, 2026-11-29. Branch `claude/serene-fermat-4bwjlo`, HEAD f5d1fd9 (impl f49f1db, fix 1 28a4c58).
- Review: CHANGES_REQUESTED (F-1) → re-review APPROVED_WITH_WARNINGS (W-3 recorded in DECISIONS; W-4, W-5, N-1 are follow-ups for 028).
- CI: `unity` run 46240206344 (head c343c2f, contains 28a4c58; no `Games/Origami/Unity` change between c343c2f and HEAD). Details in `Reports/build/ORIGAMI-026.md`.
- **Result: PASS** (4/4 criteria). No bugs found.

## Local verification

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (735/735; no Core change) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| `du -sb Games/Origami/Unity/Assets/Game/Art` | 8,245,290 B (whole `Art/`, incl. `Tools~`, `.md`, `.meta`) |
| `du -sh --exclude=.git Games/Origami` | 24 M (whole game working tree) |
| New art files (git diff ba2d25c..HEAD, A/M, no .meta/.md/.py) | 49 files = 4,280,470 B = 47 new (4,206,867 B, matches CREDITS/ASSETS) + 2 replaced plaster maps (73,603 B). Largest file `PocketWatch.fbx` 503,388 B; largest asset Lantern 681,328 B |
| Format check (PIL, 40 images) | 37 JPG are real JPEG; only 3 PNG = `Lantern/PocketWatch/Spectacles_MetalGloss.png`, all RGBA (alpha needed, ARCHITECTURE §14.1). No EXR/HDR |
| CREDITS / ASSETS coverage (script: every new file path in CREDITS, every key stem in ASSETS) | no file missing |
| Poly Haven spot-check `api.polyhaven.com/info` (today) | `wooden_bookshelf_worn` → Ulan Cabanilla, 10,106 polys, 1.374 × 0.581 × 2.063 m (CREDITS P11, ASSETS 1.374 × 2.063 × 0.581 ✓); `painted_plaster_wall` → Amal Kumar, 2 × 2 m (P18 ✓); `rough_pine_door` → Dimitrios Savva (P20 ✓); `wooden_crate_01` → James Ray Cock (P14 ✓); `round_spectacles` → Sean Buckley (P16 ✓) |

### Plaster seam re-measure (own script, 512² grey, `|column mean − 9-px circular moving average|`)

| Map | column max | row max | wrap L↔R mean diff | adjacent-pixel mean diff |
|---|---|---|---|---|
| old `OldPlaster_Albedo` (ba2d25c) | **0.0189** | 0.0010 | 0.0287 (≈ 10× adjacent) | 0.0030 |
| new `OldPlaster_Albedo` | **0.0037** | 0.0022 | 0.0105 (≈ 1.3× adjacent) | 0.0079 |
| old `OldPlaster_NormalGL` | 0.0996 | 0.0039 | 0.0619 | 0.0199 |
| new `OldPlaster_NormalGL` | 0.0015 | 0.0035 | 0.0138 | 0.0090 |

The vertical-seam peak drops 5× (albedo) and 66× (normal); column and row stay at the same level, so no direction dominates, and the
tile wrap edge is at the level of normal pixel-to-pixel noise. Visual (Read tool): even grey troweled plaster, no vertical lines.

### Albedo sanity (Read tool)
`OldPlaster_Albedo` (neutral grey plaster, no board lines), `Counter_Albedo` (warm worn-wood drawer atlas), `RugWeave_Albedo`
(rust-red coarse weave, tinted dark by the documented `_Color`), `Bed_Albedo` (light blue-white check quilt with roses, white
bedding, green/brown frame: matches the corrected ASSETS text and the W-1 `_Color` (0.62, 0.55, 0.48) guidance). No broken UV
atlases, no alpha garbage, no watermark.

## Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Roles: bed, bookshelf, counter, counter lantern (glass Fade), candle holder + candle, fireplace materials, rug, crate, chalkboard, book, 2–3 period props, door/window-frame material; simple silhouettes, one texel density, shared grade | **PASS** | Models: Bed, Bookshelf, Counter, Lantern (`Glass_LanternPane` Fade), Crate, PocketWatch, Spectacles, Scissors (3 period props). Textures for code-built parts: HearthStone, FireboxBrick, LogBark, WroughtIron (fireplace §6.6), RugWeave (§6.5), Chalkboard slate (§6.7), BookClothRed/Green + BookPages (§6.7 book), PineDoor + DarkWood (door, window frame, beams, moulding §6.2/§6.5). Candle holder/candle and brass trim are code-built from the existing `BrassJug` maps (ASSETS "Code-built roles", rejected candlestick sources listed with reasons). Density 170–256 px/m except the rug (1280 px/m, exception recorded in DECISIONS 2026-11-29, review W-3). Same grade as 024 (CREDITS per-file rows) |
| 2 | OldPlaster vertical seam fixed (review 025 W-2) | **PASS** | Re-sourced from `painted_plaster_wall` (P18); seam metric above; same keys and `.meta` GUIDs (check_meta OK, WorkshopNightTests 11/11 and DeskCornerArtTests 35/35 in CI) |
| 3 | Tools~ pipeline + README, ≤ 3 MB per asset/file, tree ≤ 50 MB, JPG only, CREDITS/ASSETS (keys, real sizes, placement §6.1–6.7) | **PASS** | `Tools~/build_room.py`, `fbxedit.py` `offset`, README "Rebuilding the room set (ORIGAMI-026)" and the single-node rule; reviewer's byte-identical rebuild (not repeated here). Sizes/format/credits as in the table above. ASSETS has key, source, tris, native size, materials, maps and §6.1-rule placement per row |
| 4 | `Tests/PlayMode/ArtSet` tests for new keys (load, size, material names, keywords, glass Fade); Unity CI compile, EditMode, PlayMode pass | **PASS** | `RoomArtTests` (4 methods, 57 cases: `Model_Loads_WithRenderers_AndNativeSize`, `Model_Materials_NamedByKind_WithBoundMaps` (Fade = queue ≥ 3000 + `_ALPHABLEND_ON`; opaque otherwise; `_NORMALMAP` / `_METALLICGLOSSMAP` follow maps), `Texture_Loads_WithinSizeClass`, `SetLists_EightModelsAndFortyTextures`). CI 46240206344: compile OK (0 `error CS`), EditMode 798/798, PlayMode 302 passed / 0 failed / 3 inconclusive, RoomArtTests 57/57; Spectacles min.y 0.0000 (F-1 fixed) |

## Bugs
None.

## Notes / follow-ups (not defects of this task)
- Inconclusive PlayMode cases are environment-limited and outside this task: `AudioSetTests.LoopsAreSeamless` (ORIGAMI-030 clips,
  "GetData needs DecompressOnLoad"), and two `WorkshopSmokeTests.OnGui_*` (batch mode without repaint).
- Magnifier (§6.7 "돋보기") is not shipped; spectacles stand in (CC0 `magnifying_glass_01` rejected as modern plastic). The criterion
  asks for "가위·확대경 등 시대 소품 2–3", which scissors + spectacles + pocket watch satisfy.
- Review W-4 (`ArtKeys.OldPlasterTile` 2.23 → 2.0), W-5 (PocketWatch 16k tris), N-1 (DarkWood/PineDoor orange cast) and applying
  the documented `_Color` values belong to ORIGAMI-028.
- CONTENT §6.5 still names `plastered_wall_02` / `fabric_pattern_05` (doc pass, review W-3).

## Untested areas
- In-game look of the new assets: nothing is placed until ORIGAMI-028, so the player shots show only the plaster wall.
- Rebuild reproducibility was not re-run by QA (the reviewer verified byte-identical rebuilds for 7 files plus Spectacles).
- Licence pages of ambientCG `Carpet015` and OpenGameArt "11 Common Household Items" were not re-fetched by QA (reviewer checked them).
