# Review SPIRITDEPTHS-069: region tilesets (moss, kiln), water sheets, region illustrations, traps

**RESULT: APPROVED_WITH_WARNINGS** (re-review, round 2)

- Base `56894c1`. Round 2 reviewed the fix commits `0ed8d93` (content) and `80857c7` (task file) on top of `05412e8`. Branch `worktree-agent-a2b55f0bcfeec4de9`.
- `check_scope.py SpiritDepths SPIRITDEPTHS-069` → OK.
- `verify_core.sh SpiritDepths` → PASS (3592/3592).
- `check_meta.py Games/SpiritDepths/Unity` → OK.
- The fix round changed only `Art/Resources/Art/tiles.json` (34 sprites: the 4 moss eaves, moss shore_1..15 and kiln shore_1..15), `Art/README.md` (3 lines) and the task file.
- PlayMode was not run here because there is no Unity. The PlayMode verdicts below come from reading the code.

## Round 1 items: status

| id | Round 1 | Round 2 status | Evidence (probe over all 156 sprites, script not committed) |
|---|---|---|---|
| R-1 (high) | Moss eaves had transparent pixels in rows 0-1 (single 9, left 8, right 7, mid 6) | **Resolved** | All 8 eaves (moss and kiln) have 0 `.` pixels in all 6 rows. Moss row 0 draws tufts f/g/p over an n/o/q backing, row 1 is the bright q rim, and the end pixels are filled. The left end is still at column 0 and the right end at column 15 (`Autotile.EavePiece`). The kiln eaves are unchanged. README lines 79 and 94-95 are updated. |
| R-2 (high) | P46_AC04 / `LeafArt` hard-codes the old z/c/Q palette | **Outside 069's scope and still open in the repository.** Routed to SPIRITDEPTHS-081 (ASSIGNED). | `BoardLayerTests.cs:1074` still asserts #D8453A/#6FB0E0/#9A5AC8. The tiles.json palette is byte-identical to round 1 (z=#3E8A3E, c=#57695A, Q=#7A4A34), which is correct: content must not be coupled to a test. There is nothing left to do inside 069. Carried forward as W-4. |
| W-1 (medium) | No test for P-43 AC-04 or region-set completeness | Routed to SPIRITDEPTHS-079 (BACKLOG). Its AC also includes "no eave has a transparent pixel in rows 0-2", which guards R-1. | Until 079 lands, a regression of R-1 would not fail any test (I confirmed no dotnet test depends on it). |
| W-2 (low) | Shore foam did not match P-44 (broken or spilled foam, `&` gaps in kiln) | **Resolved** | For every mask 1..15 in both regions, each masked side has one unbroken 1 ap foam line, moss `D` (#CFEAF2) and kiln `(` (#F2C890), at ap 2 / 13 behind 2 ap of land, apart from the corners shared with a perpendicular rim. No foam reaches row 3 or column 3/12. Edge orientation (N=1, E=2, S=4, W=8) is unchanged. README line 84 is updated. |
| W-3 (info) | Outdated doc comment on `P40_AC02_NoBakedGridWithTheShippedTiles` | Outside scope, unchanged. Remains info. | |

## Regression checks (round 2)

| Check | Result |
|---|---|
| Sprite ids, count (156), sizes and frame counts | Unchanged from round 1. |
| Row widths, unknown palette keys | 0 problems. |
| Palette | Byte-identical to round 1. |
| Baked edge (exact `Autotile.HasBakedEdge` rule, both edges, every frame) | Only `illust_moss` / `illust_kiln` match, as in round 1. That is the vignette on a card picture, not a board tile, so P-40 does not apply. |
| Untouched sprites | Every sprite other than the 34 listed above is identical to round 1. The round 1 verdicts (base pieces opaque, mask orientation, wall-deco indices, P-35/P-44/P-45 colours, water tiling, originality) still hold. |

## Checker finding: verdict

| id | Verdict |
|---|---|
| X-1 (low) | **Agree.** I reproduced every point: palette unchanged, 081 ASSIGNED with the R-2 rewrite as its first AC, 079 BACKLOG with the eave-opacity guard, and R-1/W-2 resolved. Carried as W-4. |

## Warnings (non-blocking for review; W-4 blocks settling the Unity items)

- **W-4 (Orchestrator):** `Tests/PlayMode/Board/BoardLayerTests.cs:1074,1121-1129` (`P46_AC04_GrassVariantsAndTheirLeaves` / `LeafArt`). **Problem:** the test still expects the pre-069 root palette colours. **Impact:** `unity-playmode` for 069 will fail on P46_AC04 until SPIRITDEPTHS-081 is merged. **Fix:** merge 081 into the same branch before triggering or settling the `unity (SpiritDepths)` run for 069. Do not record a P46_AC04 failure as a 069 content bug.
- **W-1 (Orchestrator, SPIRITDEPTHS-079):** nothing checks region-set completeness (P-43 AC-04) or eave opacity yet. Merge 079 to put R-1 under a regression test.
- **W-3 (info):** the `P40_AC02_NoBakedGridWithTheShippedTiles` doc comment is still out of date (outside scope).

## PlayMode tests that use the real region pieces (judged by reading)

Unchanged from round 1. Every shipped-art test passes, **except P46_AC04, which fails until 081 lands (W-4)**. The new opaque moss eaves do not affect `P43_AC02`, because that test runs on clip-less art. The shore redraw does not affect any assertion, because no test reads shore pixels. Screenshot eye checks (P-43 AC-05, P-45 AC-02, P-37 AC-03) come from the Unity CI screenshots artifact.

## History

- **Round 1 (`05412e8`): CHANGES_REQUESTED.** R-1: the moss eaves were transparent in rows 0-1, so creature feet showed through (P-43 AC-02). R-2: P46_AC04 hard-codes the old palette (test-owned follow-up). W-1: no region-set completeness test. W-2: shore foam deviated from P-44. W-3: stale doc comment. Every other check passed: ids and sizes, base opacity, mask orientation, baked edges, colours, water tiling, P-45 distinctness and originality.
- **Round 2 (this report): APPROVED_WITH_WARNINGS.** R-1 and W-2 are fixed in content. R-2 and W-1 are routed to 081 and 079.

## 계약 갱신 필요
None. This is a content-only change: there are no new public APIs or ids beyond DS-31/DS-33.
