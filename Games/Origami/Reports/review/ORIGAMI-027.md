# Review ORIGAMI-027: first person movement, look and interaction (character removed)

- Reviewer: code-reviewer
- Date: 2026-11-29
- Branch: worktree-agent-ae9160e0baa4feb2f. Base ba2d25c, implementation e39255c, status 1ffaff1
- **Result: APPROVED_WITH_WARNINGS**

This is a static review. Unity CI (compile, EditMode, PlayMode, build, screenshot tour) runs only after the Orchestrator merges, and QA judges it.

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-027` | OK |
| `bash studio/scripts/verify_core.sh Origami` | PASS (735/735) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `git diff --stat ba2d25c e39255c -- Games/Origami/Unity/Assets/Game/Core` | empty (Core unchanged) |
| grep for `CharacterView`, `CharacterClips`, `UpdateCutaway`, `DoorCutaway`, `.Character`, `WalkOffset`, `LookOffset`, `FollowSharpness`, `SitTransition` in `Assets/` | only comments and the README deletion note remain |
| `.meta` of the new `CursorPolicy.cs` / `WorkshopCursorTests.cs` | new GUIDs (git shows them as renames, but the GUIDs differ from the deleted files) |

## Checklist

1. **Spec / acceptance criteria.** Criteria 1 to 5 are met in code and tests. Criterion 6 (Unity CI) is pending.
   - C-193 public members: `InputFrame.Look/Unfocused`, `InputReader.LookSensitivity = 2`, `CursorPolicy.Locked/Apply`, `PitchLimit 80`, `AimDistance 3`, `CharacterPitch`, `CursorLocked`, `CrosshairVisible`, `CrosshairOnTarget`, `SetCharacterPose`, `CameraRig` constants (1.55 / 60 / 50 / 0.6 / 0.1 / 0.01), `Blending`, `CentreRay`, `WorkshopView.TryGetTargetBounds/SetHighlight/Highlighted` are present. `UpdateCutaway` and the third-person offsets are removed. `WorldProps` and `Sound` belong to later tasks (029 and 031 in the 2026-11-29 numbering).
   - `ProcessFrame` order matches C-193 steps 0, 1, 2, 3, 4, 5, 6, 7 and 9. `CursorLocked` is computed after `ProcessKeys` and `SyncMode`, so lock and unlock happen in the same frame (review 023 W-3). `Apply` runs only when the value changes, at the end of the frame.
   - Look is applied only while locked and not blending. Yaw wraps to [0, 360) and handles NaN. Pitch is clamped to ±80.
   - Move is view-relative: forward = (sin ψ, cos ψ) and right = (cos ψ, −sin ψ), passed to an unchanged `RoomMotion.Step`.
   - Camera: walking pose is (x, 1.55, z) exactly. `Quaternion.Euler(−pitch, yaw, 0)` is correct for Unity's left-handed frame: +x Euler pitches down, so −pitch looks up; yaw 90 rotates +z onto +x (east).
   - Sit/stand blend: smoothstep 3u² − 2u³, position Lerp, rotation Slerp, FOV Lerp. The seated target is re-read every frame. Near clip is 0.01 from the start of any blend until the stand blend ends. New day / new run and `DebugApplyState` snap without a blend.
   - CursorPolicy truth table: all 30 cells are asserted, plus undefined enum values (→ false).
   - Focus: `Unfocused` zeroes move and look, unlocks in the same frame, and still processes keys (tested while paused).
   - Centre dot: 4 or 8 × H/1080 px, `#E9E7E1` at 0.8 opacity or `#F9CA20`. It is drawn in screen pixels with `GUI.matrix` reset, and the texture is destroyed in `OnDestroy`.
   - Target boxes come from Core numbers. The table box includes the chair. The test checks min and max against the CONTENT numbers.
   - The F-003 AC-05 test points are 1.1 and 1.3 m west of the chair point (DECISIONS 2026-11-29). The 1.1 m test runs at all four yaws.
   - The character model is no longer loaded (no `Character` child; the AC-01 test asserts the child list and that there are 0 `SkinnedMeshRenderer`s).
   - ShotTour: standing shots place the body under the eye (`BodyPose` is the inverse of `EyePose`, and a test checks it against `LookRotation`). The fold view uses FOV 50. A `walk_start` row was added; `RenderSetupTests` and `EditorShotTourTests` stay valid because they count `ShotPoses.All`.
2. **Architecture / conventions.** Core is unchanged. Physics is not used (`Bounds.IntersectRay` plus `Contains` covers a ray that starts inside the box). Only `InputReader` reads the legacy Input Manager. `ProcessFrame` remains the single entry point.
3. **Module boundaries.** Gameplay → Core / Folding / Book and UI → Gameplay, as before. There are no new assembly dependencies.
4. **Null / invalid states.** Null and unknown targets → false. NaN or infinite move, look and dt → 0. If the camera is missing, the ray falls back to the rig pose. If the "Mouse X"/"Mouse Y" axes are missing, `ArgumentException` is caught once and look becomes 0 with a warning. `ProjectSettings/` holds only `ProjectVersion.txt`, so Unity generates the default InputManager, which includes Mouse X/Y, and legacy input already works in CI for the keys.
5. **Performance.** No per-frame allocations except one boxed enumerator in `TryGetTargetBounds` (N-1). The dot texture is created once.
6. **Abstractions / duplication.** Minimal. `CursorPolicy` is the pure function the contract asks for.
7. **Regressions.**
   - Existing Workshop tests were updated to view-relative `Hold`, and the stand-up blend is awaited where it matters.
   - The unchanged `WorkshopScreensTests` and `WorkshopNightTests` do not depend on camera timing or world-relative `Hold`. Keys still work during the stand blend, so `StandUp` → `Place` → `E` sequences still work.
   - `AssetPipelineTests` and `WorkshopAssetsTests` load `Characters/Crafter` via `Resources` / string keys. The asset is still present (its deletion is 028/032), so they still pass.
   - `ArtKeys` clip constants are still defined, so nothing dangles.
8. **Tests.**
   - Deterministic: dt 0.02, a 16:9 test camera, and no `InputReader` (the batch-mode `isFocused` problem is avoided).
   - Blend timing is counted in frames with margin (31 frames, or a guarded loop with a ≤ 0.7 s bound), so float accumulation at 0.6 s cannot flake.
   - The tests assert meaningful values (AC numbers and tolerances from FEATURE_SPECS) and cover F-002 AC-01..09, F-003 AC-05..07 and F-013 AC-04 (renamed from AC-03).

### Cursor side effects in tests (asked by the Orchestrator)

- Each `WorkshopRig` app calls `CursorPolicy.Apply(true)` in its first walking `ProcessFrame`.
- Setting `Cursor.lockState` / `Cursor.visible` in a batch-mode editor has no window to act on and does not throw or log, so CI tests are not affected.
- `OnDestroy` unlocks only if that app had locked the cursor.
- Synchronous `[Test]`s get no `Update`, so the real `InputReader` never runs there.
- In the one `[UnityTest]` (`OnGui_DrawsTheCentreDot…`), the test app's own `Update` reads real input during `yield` frames. In batch mode that input is empty or unfocused, which at most unlocks the cursor. The assertions do not depend on it (`CrosshairVisible` ignores focus). See W-3 for the remaining cache desync.

## Findings

### W-1 (Low): look hint string lives in `OrigamiGui`, not in `WorkshopTexts`
- Location: `Scripts/UI/OrigamiGui.cs`, `LookHint` const.
- Problem: C-194 says "마우스: 둘러보기" is a Runtime text in `Scripts/UI/WorkshopTexts.cs`. That file is outside this task's scope, so the developer put the string here and said so in the notes.
- Impact: a small contract deviation, and display strings are now in two places.
- Fix: move it to `WorkshopTexts` in the next task that owns `Scripts/UI/` (029 world UI or 033 docs/cleanup), and keep the test reading the constant.

### W-2 (Medium, user-visible, owned by 028): the first-person eye sees over the 0.5 m south wall and there is no ceiling
- Location: `WorkshopView` (`SouthWallHeight = 0.5`, no ceiling), the class comment is updated.
- Problem: at eye height 1.55 m the player can see the background colour above the south wall and can look up into the void (pitch up to +80°). The `walk_start` shot (east, horizontal FOV about 91°) may show the low south wall at its right edge.
- Impact: until ORIGAMI-028 lands, the first-person screenshots and any playtest show an open room. The "closed room" mood (CONTENT §6.2) is not met yet.
- Fix: ORIGAMI-028 builds the full-height south wall and the ceiling. Do not ask the user to judge the mood on this build, and QA should not count the gap as a 027 failure.

### W-3 (Low): the lock is applied only on change, so an outside unlock is not re-applied
- Location: `OrigamiApp.ApplyCursor` / `OnDestroy`.
- Problem: `_appliedLock` caches the last applied value per app.
  - In tests, a destroyed test app's `OnDestroy` unlocks the global cursor, but the runtime `Instance` still caches `true` and will not lock again.
  - In the editor, Unity itself releases the lock on Esc or when you click away. Our pause handles Esc, but if Unity releases the lock without our state changing (for example an editor-only shortcut), the cursor stays free until the next mode or focus change.
- Impact: editor and test only. In the Windows player, focus loss goes through `Unfocused`, so the lock is re-applied on return.
- Fix (optional): in `ApplyCursor`, also re-apply when `Cursor.lockState` no longer matches the cached value (`locked != (Cursor.lockState == CursorLockMode.Locked)`). It is cheap and keeps the batch-mode behaviour. Check it in the AC-10 playtest.

### W-4 (Low, CI evidence): the OnGUI dot test may report Inconclusive, and the no-body check depends on the models
- Location: `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`; `WorkshopMovementTests.F002_AC01_…` (`SkinnedMeshRenderer` count 0 under the app).
- Problem: in batch mode without repaint, the OnGUI test ends Inconclusive by design. The AC-01 renderer check also counts Kenney room models; they are static meshes today, but a future skinned prop would break it.
- Impact: QA must not treat Inconclusive as evidence that the dot is drawn. F-003 AC-05 is then proven by the state tests (`CrosshairShown`, `CrosshairGold`, `CrosshairRect`, colours) and by the player screenshots (`walk_*` / `door` / `desk` shots should show the dot).
- Fix: QA records which of the two the CI log shows. If a skinned decoration is ever added, narrow the check to the app's direct children other than `Workshop`.

### W-5 (Low, playtest): possible mouse jump on the frame the cursor locks
- Location: `InputReader.Read`. Look is read when `app.CursorLocked` is true, and the lock was applied at the end of the previous frame.
- Problem: with the legacy Input Manager, some platforms report one large `Mouse X/Y` delta when the cursor warps to the centre on lock (after closing pause, standing up, or regaining focus).
- Impact: a possible view snap of a few degrees. It cannot be checked in CI.
- Fix: check it in the F-002 AC-10 playtest. If it shows up, skip look for one frame after a false → true lock change (in `InputReader`; no contract change).

### N-1 (Note): one boxed enumerator per frame
- `TryGetTargetBounds` uses `foreach` over `IReadOnlyList<FurnitureSpec>`, which boxes the enumerator once per frame while a candidate exists. Negligible; an indexed `for` would remove it.

### N-2 (Note): seated yaw is set to north
- `SyncMode` sets yaw 0 when sitting. The contract does not specify it, but it is harmless (the stand-up sets 180) and it makes `CharacterYaw` meaningful while seated.

### N-3 (Note): stale tech docs
- `INTERFACE_CONTRACTS.md:1314` and `ARCHITECTURE.md:111` say "025 removes CharacterView" (the old numbering). The architect or 033 should update them to 027.

## Verdict

**APPROVED_WITH_WARNINGS.** There are no blocking or correctness defects. W-2 belongs to 028. W-1 and W-3 are small follow-ups. W-4 and W-5 are for QA and the playtest. Status → QA.
