# Review SPIRITDEPTHS-069: region tilesets (moss, kiln), water sheets, region illustrations, traps

**RESULT: CHANGES_REQUESTED**

- Base `56894c1`. Reviewed commits: `701c84a` (content) and `84492f1` (task file). Branch `worktree-agent-a2b55f0bcfeec4de9`.
- `check_scope.py SpiritDepths SPIRITDEPTHS-069` → OK. Changed files: `Art/Resources/Art/tiles.json`, `Art/README.md`, and the task file.
- `verify_core.sh SpiritDepths` → PASS (3592/3592).
- `check_meta.py Games/SpiritDepths/Unity` → OK.
- PlayMode was not run here (no Unity). The PlayMode verdicts below come from reading the code.

## What I checked (probe over all 156 sprites, script in the session scratchpad, not committed)

| Check | Result |
|---|---|
| ids, sizes and frame counts vs DS-31 / DS-33 / §11.2 069 rows / SpriteKeys | OK. Each region has the 13 DS-31 tiles, floor_0..2, floor_deco_0..3, spring_stone, face 5, top 17 (0..15 + 0_alt), eave 4 (16×6), door 6 + lintel (16×4), wall_deco 2, grass_tall_1, grass_short_1, grass_front_0/1 (16×8, 2 frames), shore_0..15, water_<palette> (32×32) and illust_<region> (192×108). There are also 4 traps. No duplicate ids and no unknown palette keys; every row has the right width. Region ids `moss`/`kiln` match floors.json, so TransitionDirector's `"illust_" + _region` finds the pictures. |
| Base pieces opaque (`TerrainPixels` turns alpha 0 into black) | OK. Every face, top, door, lintel, floor, grass, stairs, spring and spring_stone piece and every legacy tile has 0 transparent pixels. |
| Shore / top mask orientation (N=1, E=2, S=4, W=8) | OK. For every shore mask, land is on exactly the masked sides. The top rims sit on the masked sides; the only differences on other edges are the corner pixels of the adjacent rims. |
| Eave left/right ends | OK. `eave_left` has its end at column 0 and `eave_right` at column 15, as `Autotile.EavePiece` expects. **Opacity is not OK; see R-1.** |
| P-40 baked edge (exact `Autotile.HasBakedEdge` rule, both edges, every frame, every sprite) | OK for all tiles and pieces, including the ones `WithoutBakedEdges` does not strip. Only `illust_moss`/`illust_kiln` trigger the rule. That is their dark vignette edge on a card illustration, not a board tile, so P-40 does not apply. |
| Wall decoration index meaning | OK. moss `wall_deco_1` = dripping root with a C/D drop (`MossDripDecoration` = 1). kiln `wall_deco_0` = glowing vent with X/W slats (`KilnVentDecoration` = 0). |
| Colours | OK. P-35 traps: spike #E8604A (+ #E8E0D0 spikes), bog #8A6A3A (+ #6A4A2A bubbles), alarm #F2D74A and warp #B08AF0 are each the dominant non-outline colour. P-44 water: moss #2E7A9A/#5FB0CC/#CFEAF2 and kiln #5A4A30/#8A6A3A/#E89A4A. P-45 moss glow dot #8FF0D8 (key `l`) is used. Outline `k` = #1B1426. |
| Water sheet tiling | OK. Both sheets wrap with no more change across the seam than between neighbouring inner columns and rows (moss: 5 vs about 6 column changes, 8 vs about 8 row changes; kiln: 6 vs about 5, 3 vs about 5). |
| P-45 moss vs kiln | OK. Every element of the P-45 table is drawn in its own shape (README table), and the MediaValidator isomorphism check (Core, passing) covers every pair. |
| Trap redraw in scope | Yes. §11.2 has a 069 row: "함정 tile_trap_* (공용 …; 색 말 P-35로 다시 그림)". |
| Originality | No sign of copied art. The pictures were made by an uncommitted deterministic script into this game's own palette, as the README and DS-33 "큰 그림 쓰는 법" describe. |

## Pre-review findings: my verdicts

| id | Verdict | Note |
|---|---|---|
| contract-1 / correctness-1 | **Agree, high. These are the same defect, merged into R-1.** | I reproduced the transparency: eave_single 9 px, left 8, right 7, mid 6, all in rows 0–1. |
| tests-unity-1 | **Agree, high. Merged into R-2.** | Old z/c/Q = #D8453A/#6FB0E0/#9A5AC8; HEAD = #3E8A3E/#57695A/#7A4A34. `ShippedArt.ClipLess` drops the region set first and then applies the edit, so the injected sprites use the new root palette. |
| contract-2 | Agree, medium. This is outside 069's scope, so it becomes W-1. | |
| contract-3 | Agree, low. Listed as W-2. | |

## Required changes

### R-1 (high, content-designer): the moss eaves have holes that show the creature's feet
- **Where:** `tiles.json`, `tile_moss_eave_single` / `_left` / `_right` / `_mid`, rows 0–1. Row 0 is `..fpg.ffp..gfp..` (`.ffpg.ffp..gfp..` for mid and right). Row 1 of single, left and right has transparent end pixels (`.qqq…q.`).
- **Problem:** P-43 says an eave is the cell's bottom 6 ap, drawn in the top colour on the front cover, and that it hides picture rows 0–2 of a standing 16 ap creature. AC-02 says every opaque pixel in creature rows 0–2 comes out in the eave colour. `BoardView.FrontPixels` copies the eave unchanged into the bottom 6 rows of the front layer (Layers.cs:651-652), and pixels are stored top row first. So eave row 0 sits at 5–6 ap, which with the P-49 3 ap lift is creature picture row 2. The transparent pixels there let the creature's feet show through. Example: sparknut row 2 `...kOoooooooook.` is opaque at columns 5, 9, 10 and 14, which are holes in eave_mid. The kiln eaves have no transparent pixels and are correct.
- **Impact:** In every moss room (floors 1–5), a creature standing above a south wall shows foot pixels through the eave, which breaks a P-43 rule. No test catches it, because `P43_AC02_TheEaveHidesTheFeet` runs on clip-less art (premise "the eave fallback").
- **Fix:** Make all 6 rows of the four moss eaves fully opaque. Rows 0–2 are the minimum. Keep the bumpy moss lip by drawing the tufts (f/g/p) over an opaque top-colour backing (n/o/q) instead of `.`, and fill the end pixels in row 1. Update README line 94 ("처마 끝" is listed as a transparent overlay). Re-run the probe check: no `.` in any `tile_<palette>_eave_*`.

### R-2 (high, Orchestrator → test-owned follow-up task before Unity CI): P46_AC04 depends on the old tiles.json palette
- **Where:** `Tests/PlayMode/Board/BoardLayerTests.cs:1074` hard-codes red/blue/purple = old z/c/Q. `LeafArt` (:1121-1129) draws `Solid(..., 'z' | 'c' | 'Q')` from the shipped root palette.
- **Problem:** 069 legitimately reassigned the root palette, so the injected grass_tall_1 is now #7A4A34 instead of #9A5AC8. `Assert.AreEqual(purple, drawnBase, "...: the base drawn is grass_tall_1")` fails at the first variant-1 cell, and the leaf-colour assert would fail as well. The dotnet tests cannot see this.
- **Impact:** unity-playmode will be red for 069.
- **Fix:** This is outside 069's scope (Tests/ is not in its file_scope). Open a qa-engineer or developer task that makes `LeafArt` independent of the content palette. For example, `Solid` can define its own palette entries (inject keys into the root palette in `ShippedArt.ClipLess`'s edit, or use a separate art file in the test library), or the test can read the three colours from the parsed palette instead of hard-coding them. Keep the expected colours distinct from the shipped grass. Do **not** fix this by restoring the old z/c/Q colours in tiles.json: that would couple the content to a test.

## Warnings (non-blocking)

- **W-1 (medium, Orchestrator follow-up test task):** Nothing checks P-43 AC-04 [Core] ("(069 완료 후) 지역마다 면 5, 윗면 17, 처마 4(16×6), 문 7") or that the region sets are complete. If a whole region set is removed, every test still passes (fallbacks, AD-76 all-or-none) and the P-45/P-44 pair check in `MediaValidator.CheckRegionPairs` silently switches off. Suggested fix: `ArtDataTests.P43_AC04_TheRegionSetsAreComplete`, modelled on `P17_AC01_TheCreatureClipSetIsComplete`. It would assert `MissingInSet` is empty for each `region_*` set, plus the per-kind counts and the 16×6 eave size. The same task could add a data test that no `tile_<palette>_eave_*` has a transparent pixel in rows 0–2 (this guards R-1), or a P43_AC02 variant that runs on the shipped region pieces.
- **W-2 (low, content-designer, can be done with R-1):** The shore foam does not match P-44 ("땅 쪽 2 ap 땅 색 가장자리 + 1 ap 거품"). In moss shore_1, only 7 of 16 pixels in row 2 are foam D; the rest are f/C, and foam spills into a partial row 3. In kiln, every third pixel of the foam line is `&` (#8A6A3A) instead of `(` (#F2C890). The README documents this as intended, but the spec was not changed. Either redraw the line as an unbroken 1 ap foam line, or have the Orchestrator record the deviation in DECISIONS.md and have game-designer amend the P-44 shore sentence.
- **W-3 (info, outside 069's scope):** The `P40_AC02_NoBakedGridWithTheShippedTiles` doc comment ("the shipped DS-31 tiles bake one; the board strips it") is out of date. The shipped tiles no longer bake an edge.

## PlayMode tests that now use the real region pieces (judged by reading)

| Test | Art | Verdict |
|---|---|---|
| BoardLayerTests P39_AC01 / P39_AC02 | shipped | Pass. They count repaints and check sorting orders; the art does not affect them. |
| P40_AC02_NoBakedGridWithTheShippedTiles | shipped | Pass. It checks cells (2..8, 2..4) in the room interior through the Terrain layer, and no floor or grass piece (floor_0..2, grass_tall/_1) has a baked edge. |
| P43_AC05_P45_AC02 floor3 / floor7 | shipped | Pass. Wall pieces carry the `tile_<palette>_` prefix and faces exist. The fog checks do not depend on the art. |
| P46_AC02 save/continue | shipped | Pass. The pieces are chosen by hash, so the result is deterministic. |
| IC21l (both) | shipped | Pass. The real 32×32 water sheet is built once in `PrepareWater`, so no texture is created per frame. |
| TerrainFxTests P37_AC02 / P37_AC03 | shipped | Pass. `LeafFrame` depends only on the clock and hash, and the real `grass_front_<v>` has 2 frames. |
| BoardViewTests R004 / P12_* / P46_FloorVariants | shipped | Pass. They compare the texture with itself or count cells. |
| **P46_AC04_GrassVariantsAndTheirLeaves** | clip-less + injected | **Fails (R-2).** |
| P43_AC02, P37_AC01 and the other clip-less/Flat tests | fallbacks | Unchanged. They do not exercise R-1. |

Screenshot eye checks (P-43 AC-05, P-45 AC-02, P-37 AC-03) come from the Unity CI screenshots artifact after the fixes.

## 계약 갱신 필요
None. This is a content-only change: there are no new public APIs or ids beyond DS-31/DS-33.
