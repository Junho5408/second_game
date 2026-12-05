# Review: SPIRITDEPTHS-024 — World.PathBuffer reusable BFS buffer

- Base commit: 93df9cae531b902dac32bf520a213495b22a5c17
- Reviewed commits: fa45e12, 38f6188
- Result: **APPROVED_WITH_WARNINGS**

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-024` | OK |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 1200/1200 |

## Acceptance criteria
1. **Approach and PlaceArrivals reuse World.PathBuffer; reallocated on size change:** met.
   - `World.PathBuffer` (World.cs) is created lazily and reallocated when width or height changes. It keeps the same instance on a same-size floor and throws `InvalidOperationException` when there is no floor.
   - `MovementRules.Approach` passes the buffer to `StepPlanner.Next`. `PlaceArrivals` uses `ComputeWalk` on the buffer.
   - Tested by `PathBuffer_MatchesGridSize_AndIsReusedOnSameSizeFloors`, `PathBuffer_ReallocatedWhenGridSizeChanges` (width change and height-only change), `Approach_UsesTheWorldBuffer_SameInstanceAcrossCalls` and `PlaceArrivals_UsesTheWorldBuffer`.
2. **Behaviour and fingerprint unchanged:** met.
   - `Run()` resets the whole distance array on every call, so nothing carries over between calls.
   - `ComputeWalk(g, arrival, null)` gives the same result as the old `Compute(arrival, p => Tiles.Passable(g[p]))`. Its `StepFilter` with `blocked == null` returns `Tiles.Passable(grid[p])`, the goal is always the start, and with no stop cell the whole grid is searched.
   - `_pathBuffer` is a private field. It is not written by `WorldJson`, and `Fingerprint_UnaffectedByBufferUse` checks this.
   - All 1200 existing and new Core tests pass. `Approach_ResultsIdenticalToAFreshDistanceField_AcrossSizeChanges` compares Approach against a freshly allocated field for more than 1000 mover/goal pairs, including out-of-bounds goals and floor-size changes.

## Checklist
- Architecture and conventions: Core has no UnityEngine. The buffer is an instance field on `World`, not static, as CODING_CONVENTION §static and ARCHITECTURE §11 require. The member is `internal`, so no public signature changes.
- Re-entrancy: the XML docs say the buffer is not re-entrant. The current policies (ForWild, ForPartyMember, ForTravel) do not use a DistanceField. `World.Emit` only appends to a list, so `Place` inside the PlaceArrivals loop cannot overwrite the buffer.
- Performance: the developer reports allocation per 10k Approach calls dropping from 251 MB to 0.39 MB. The remaining allocation is the small `StepFilter` object made on each call, which is acceptable.
- Tests: they cover the acceptance criteria and their edge cases (no floor, same size, width change, height-only change, fingerprint).
- `FloorTransition.cs` is in scope but did not need changes. That is fine.

## Findings

### W-1 (warning): INTERFACE_CONTRACTS still calls the BFS buffer "unresolved"
- **Where:** `Games/SpiritDepths/Docs/tech/INTERFACE_CONTRACTS.md` line 1316 (IC-09b note "BFS 버퍼(리뷰 006 contract-09, 미해결)"). IC-07 also does not list `internal DistanceField World.PathBuffer`.
- **Problem:** the contract still says Approach allocates a new DistanceField on every call and that `PathBuffer` is a future addition. The code now has it. Docs/tech belongs to the architect and is outside this task's scope, so the developer could not update it.
- **Impact:** low. A later task that reads the contracts would get the wrong idea, or might allocate its own field instead of using the world buffer. Behaviour is not affected.
- **Fix:** the Orchestrator should open a small architect doc task, or fold this into the next contract sync. It should:
  - add `internal DistanceField PathBuffer { get; }` to IC-07, with lazy creation, reallocation on size change, the rule that it is not re-entrant, and that it is not saved;
  - mark the IC-09b note as resolved by SPIRITDEPTHS-024;
  - close the matching deviation entry in DECISIONS.

### W-2 (note): the consistency test does not check placement order
- **Where:** `PathBufferTests.Approach_ResultsIdenticalToAFreshDistanceField_AcrossSizeChanges`.
- **Problem:** this test checks that Approach gives the same result as a fresh field. It is not what would catch a change in PlaceArrivals order. That job falls to the existing PlaceArrivals tests and the comparison in `Fingerprint_UnaffectedByBufferUse`.
- **Impact:** none at present.
- **Fix:** none needed.

## Status
APPROVED_WITH_WARNINGS → COMPLETED (verification items are `core-tests` and `review` only, with no `qa` or `unity-*`).
