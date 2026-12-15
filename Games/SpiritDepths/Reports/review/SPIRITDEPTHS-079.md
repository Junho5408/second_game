# Review SPIRITDEPTHS-079: P-40 AC-01 baked-edge rule + P-43 AC-04 region-set completeness

**Result: APPROVED_WITH_WARNINGS**

- Base: `4c3e9d6`. Commits: `1ff6859`, `c6d688d`, `14cb6c1`, `08d363e` (plus the Orchestrator's scope commit `c4481bd`).
- Branch: `worktree-agent-a9aa21f0bf7e2c52a`.
- Changed: `Core/Media/MediaValidator.cs` (+48), `Tests/EditMode/Core/Media/MediaValidatorTests.cs` (+201/−1), `Tests/EditMode/Core/MediaData/ArtDataTests.cs` (+219), `Tests/EditMode/Core/Media/MediaSetsTests.cs` (+4/−3), and the task file.

## Verification run by the reviewer
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-079` | OK |
| `verify_core.sh SpiritDepths` | PASS, 3611/3611 |
| `check_meta.py Games/SpiritDepths/Unity` | OK |
| Mutation probe (scratch copy): remove `break;` in `CheckBakedEdges` and run `dotnet test --filter P40\|MediaSets\|P43` | 75/75 still pass, so the mutant survives (W-1) |
| `tiles.json` multi-frame tiles | Only `grass_front_0/1` (2 frames). These are not in `BakedEdgeTileNames`, so every checked shipped tile has exactly 1 frame. |

## Checklist
1. **Spec and acceptance criteria.**
   - AC-1: `CheckBakedEdges` calls `Autotile.HasBakedEdge` itself on `PixelArtLibrary.Render(s, f)`. It checks both edges and every frame, and reports one error per id (it stops at the first baked frame). Synthetic tests cover the present and absent cases. The rule is RGBA-based while P-40 AC-01 is worded "same key". The AC explicitly asks for the HasBakedEdge definition. The RGBA check is stricter: two keys with the same colour also count. Accepted.
   - AC-2: `DS31_MediaValidatorReportsNoErrors` is green. `P40_AC01_ShippedWalkableTilesHaveNoBakedEdge` checks all 52 tiles (26 × 2 regions) directly.
   - AC-3: `P43_AC04_TheRegionSetsAreComplete` checks the following:
     - `MissingInSet` is empty for `region_moss` and `region_kiln`.
     - The per-kind literals match DS-31/DS-33 (floor 3, deco 4, spring stone 1, face 5, top 17, eave 4, door 7, wall deco 2, tall grass 2, short grass 2, front leaves 2, shore 16, other DS-31 9). They sum to 74 = 13 + 61.
     - Every eave is 16×6 with opaque rows 0–2 in every frame.
     - The water sheet is 32×32 and the illustration is 192×108.
     - `P43_AC04_DroppingARegionSetFails…` shows that dropping the whole kiln set passes `Validate` but fails the completeness check.
2. **`BakedEdgeTileNames` against P-40 AC-01, DS-31/DS-33 and the DECISIONS 2026-12-15 ruling.** The 26 names are:
   - all DS-31 region tiles except `wall`: floor_0/1, door_closed/open, grass_tall/short, water, stairs_up/down, spring, spring_dry, ash;
   - the DS-33 pieces of the same kinds: floor_2, floor_deco_0..3, spring_stone, grass_tall_1, grass_short_1, and the 6 door_front/side pieces.

   No walkable kind is missing: stairs, spring, dry spring, ash, the water tile and the doors are all present. The exclusions match the ruling: wall, face, top, eave, wall_deco, door_lintel, grass_front, shore, traps, the water sheet and illust_*. The names match DS-33 exactly, and `P40_AC01_EveryListedKindIsCheckedInEveryRegion` pins the list and checks every name in both regions.
3. **Architecture.** Core has no UnityEngine dependency and introduces no new types. It reuses `Autotile.HasBakedEdge` instead of copying it.
4. **Null and invalid input.** The rule runs only when the library is non-null. A missing tile is skipped, because the required-list and set rules handle it. `HasBakedEdge` guards against null and size mismatches.
5. **Performance.** No Runtime code calls `MediaValidator.Validate`; only tests call it, so it does not run at boot. The cost is 2 regions × 26 tiles × 1–2 frames × 256 px, which is negligible.
6. **Duplication.** None of note. The test helpers (`EdgeRows`, `RegionSetProblems`, `WithoutSprites`) are local and small.
7. **Regressions.**
   - The `ArtJson` fixture in MediaValidatorTests now has '1' at the bottom-right. That fixture is used only inside MediaValidatorTests, and all sprites are generated the same way, so no existing assertion changes meaning.
   - MediaSetsTests pattern 1 changed from `x%3==0` to `x%3==1`. Pattern 1 still has 3 letters (k, 1, 2) for every DS-33 shape, because W ≥ 2 and H ≥ 2. Pattern 0 and pattern 2 have 2 letters. So pattern 1 is still never a palette swap of 0 or 2, and these assertions keep their meaning: the P-45/P-44 "distinct pieces: no error" premises and `IC20b_IsomorphicNeedsABijection` (a≠c, c≠a "3 letters onto 2"). For 16-wide kiln tiles, the right column (x = 15, 15 % 3 = 0) now alternates between 1 and 2, and the bottom row mixes k with 1 or 2. So there is no baked edge, and the fix does not hide the rule. The premise asserts (`Assert.IsEmpty(Validate(sprites))`) now also prove that the new rule passes on these fixtures. The change does not weaken the tests.
8. **Tests and spec IDs.** Test names use `P40_AC01_*` and `P43_AC04_*`. Gaps are listed under W-1 and W-2.

## Findings

### W-1 (medium): "one error per tile id" is not pinned across frames
- **Location:**
  - `Core/Media/MediaValidator.cs` `CheckBakedEdges`, the `break;` after `errors.Add` (about line 482).
  - `Tests/EditMode/Core/Media/MediaValidatorTests.cs` `P40_AC01_EveryFrameIsChecked` (about line 621).
- **Problem:** Every synthetic P-40 case has at most one baked frame. Removing the `break;` produces one error per baked frame, and the suite still passes. Reviewer mutation probe: 75/75 green.
- **Impact:** The code is correct today, and every shipped P-40 tile has 1 frame. However, a regression in the AC-1 clause "one P-40 error per tile id" would go unnoticed for future 2-frame tiles (water, doors).
- **Fix:** Add a case such as `ValidateWithTile("tile_moss_water", EdgeRows('k', null), EdgeRows(null, 'k'))`. Assert `errors.Count == 1` and that the message contains `"tile_moss_water frame 0"`.
- **Why a warning and not CHANGES_REQUESTED:** the behaviour is correct, the gap only affects regression protection, and within a single frame the "both lines" case is already pinned (`P40_AC01_ABakedBottomRowIsOneError_BothLinesAreStillOne`).

### W-2 (low): the completeness check's self-test covers only the "missing" path, and the moss-negative assertion is narrow
- **Location:** `Tests/EditMode/Core/MediaData/ArtDataTests.cs`, `P43_AC04_DroppingARegionSetFailsTheCompletenessCheck` (the `StartsWith("region_moss")` loop) and `RegionSetProblems` / `EaveProblems`.
- **Problem:**
  - Moss problems from the per-kind counts or the eaves are prefixed `"moss: "` or `"tile_moss_"`, so the "the moss set is whole" loop only rejects `"region_moss…"` messages. Impact is minimal: `WithoutSprites` removes only kiln ids, and `P43_AC04_TheRegionSetsAreComplete` already asserts an empty list for the shipped data.
  - No synthetic negative case shows that the per-kind count check, the eave 16×6 check or the eave rows 0–2 opacity check fires. I checked the alpha test `(px & 0xFF) == 0` against `Render`'s 0xRRGGBBAA format, and it is correct today.
- **Impact:** A future regression in `EaveProblems` or the count logic could pass silently.
- **Fix (optional):**
  - Broaden the loop to `p.StartsWith("region_moss") || p.StartsWith("moss:") || p.StartsWith("tile_moss_")`.
  - Add one negative case: make one kiln eave pixel in rows 0–2 transparent, or resize one eave, and assert that `RegionSetProblems` reports it.

### I-1 (info, no action)
- The shore overlays (`shore_*`) and trap tiles are drawn on walkable cells but are not checked. This follows the Orchestrator ruling (DECISIONS 2026-12-15: P-40 AC-01 lists terrain kinds, not overlays). If a playtest shows a grid line from an overlay, open a game-designer task to extend P-40.

## Pre-review findings
- **contract-1, correctness-1, tests-unity-1:** Agreed and reproduced; merged into W-1. Severity stays medium, rated as a warning (see W-1).
- **tests-unity-2:** Agreed as low; this is W-2.

## 계약 갱신 필요 (for the Orchestrator → architect, next contract sync)
- `MediaValidator.BakedEdgeTileNames` (`public static readonly IReadOnlyList<string>`, 26 names) is a new public member that is not yet in IC-20b.
- The new IC-20b rule 6 also needs to be written. Error text: `art: <id> frame <n> has a baked edge line (<right column|bottom row|right column and bottom row> in the darkest colour, P-40)`. Rule: one error per tile id, for the first baked frame, palettes in region definition order. DECISIONS 2026-12-15 already defers this to the next contract sync.

## Status
Review passed. The verification items include `unity-editmode`, so the status moves REVIEW → **AWAITING_UNITY** (`--result review=pass`).
