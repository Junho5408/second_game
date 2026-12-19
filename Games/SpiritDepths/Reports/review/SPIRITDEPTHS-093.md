# Review SPIRITDEPTHS-093 — P-54 hover outline centred on the lifted picture

**Result: CHANGES_REQUESTED**

Base `c74d317`, commits `022b206`, `7ee62c0`. Reviewer: code-reviewer.

## Checks run
- `check_scope.py SpiritDepths SPIRITDEPTHS-093` → OK
- `verify_core.sh SpiritDepths` → PASS (3616/3616)
- `check_meta.py Games/SpiritDepths/Unity` → OK
- Unity PlayMode is not runnable here. The findings below come from reading the code and checking the clock arithmetic.

## Findings

### F-1 (blocking): the outline lift uses a different clock from the drawn picture, so the stormjelly case fails deterministically
- **Where:** `Scripts/UI/Hud/HudLayer.Dynamic.cs:582-583` (`centre.y += _s.Board.LiftOf(c.Id) / BoardView.CellPixels`). Related code: `BoardView.cs:349-382` (`Tick`), `BoardView.Ambience.cs:175` (`LiftOf`) and `192-203` (`PictureLift`), `BoardView.Terrain.cs:712` (`_boardClock += dt`).
- **Problem:** in `BoardView.Tick`, `ApplyTransform(a)` places the picture with `PictureLift(a)` at the **old** `_boardClock`. `TickTerrainFx` advances `_boardClock` only after that. The HUD refresh runs later in the same frame and calls `LiftOf`, which recomputes `PictureLift` at the **new** clock. For a floating species the bob term is `Mathf.Round(Pulse)`. On every frame where that term flips, the outline is 1 ap (2 px at scale 2) away from the drawn picture and from the P-57 marker (which uses the cached `a.LiftNow`).
- **Why the test must fail:** the test requires both lifts 5 and 6 to be seen inside the loop. So the outline lift changes between some loop frames f-1 and f. On frame f the picture is drawn with the clock that ended frame f-1, which gives the frame f-1 outline lift, not the frame f lift. `CreaturePosition` (the transform) is then 2 px from the outline centre, which breaks the 1 px tolerance at "centred on the drawn picture (y)". The test cannot pass both its seen-both-lifts assert and its drawn-position assert. The independent checker's simulation shows the same (mismatch frames {10,22}, {8,20} or {4,16,28}, depending on the start clock).
- **Also:** `LiftOf` has a side effect. `PictureLift` writes `a.LiftNow`, so a hovered card overwrites `LiftNow` with the new-clock value. Until the next `ApplyTransform`, `TopOf`, ghost `Start` and the halos are 1 ap off on flip frames. A HUD read should not change board state.
- **Impact:** `HudHoverOutlineTests("stormjelly")` fails in Unity CI (`unity-playmode`). On screen the ring is 1 ap off the picture on bob-flip frames. AC-1 ("the same lift the picture and the P-57 marker use") is not met. The commit's mutation-table row "none (fix) → stormjelly pass" is wrong.
- **Fix:** build the outline centre from the lift that was actually drawn this frame, the same way `TargetMarkerCenter` does (`(Vector2)a.Pos + new Vector2(0f, a.LiftNow)`). Add a read-only BoardView accessor that has no side effect, for example `DrawnLiftOf(id)` returning `a.LiftNow` or a `PictureCenter(id)`. Alternatively, make `LiftOf` return the cached `LiftNow` instead of recomputing. Either way BoardView.* has to change, and that is outside the 093 `file_scope`. The Orchestrator must extend the scope to `Scripts/Gameplay/BoardView*.cs`, plus `Docs/tech/INTERFACE_CONTRACTS.md` (via an architect line) if a new public member is added. Correct the mutation table after the fix.

### F-2 (warning): offsets the outline does not follow are untested and unrecorded
- **Where:** `HudLayer.Dynamic.cs:581-584`. The outline is `Pos + lift`. It does not include the code hop (`HopHeight`), lunge, bump, effect/dodge offset, morph or jitter offsets that `ApplyTransform` adds to the picture.
- **Impact:** during a step's playback the ring can sit up to the hop or bump distance away from the picture. P-54 only says "그 동료 그림에 테두리". This matches the P-57 marker convention (`Pos + LiftNow`), so it is consistent rather than a defect, but nothing records it.
- **Fix:** record it in `Docs/DECISIONS.md` (Orchestrator), or have game-designer rule on whether the outline follows those offsets. If it should stay `Pos + lift`, say so in the test summary or commit.

## Checked and OK
- No per-frame allocation is added (Vector2 struct; `LiftOf` = `TryGetValue` + cached `Floats`).
- The clodpup case and `HudZoomTransitionTests.Item5` use the P-49 literal 3 ap lift and fail against the old `SpriteCenter` centre (6 px / 8.25 px). The clodpup lift has no bob, so F-1 does not affect them.
- The test sets `Ui.ScreenSize`, uses only W-03 asserts and ends with the fingerprint check. The `.meta` file is present.
- Core is unaffected and the Runtime/Core boundaries are respected.
