# Review ORIGAMI-054 — v3 T12 보스 밤 연출 (round 1)

- Reviewer: code-reviewer
- Branch: worktree-wf_08a13790-30a-1, base 6d1ddfe, reviewed commits 8f53903 and a87bb70 (`ORIGAMI-054:`)
- **Result: CHANGES_REQUESTED.** The only blocking item is a file scope problem (see B-1). All other code is acceptable; the warnings below do not block.

## Verification run by the reviewer

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-054` | `OK` |
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (Core.Tests 1165/1165) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| Unity-side compile against the CI player DLLs (ci12 `Origami_Data/Managed`). Scratch copy of `c052m/build.sh` re-pointed at this worktree, plus the `c054/rd` Render project: `scratchpad/r054/build.sh` | core 0 errors, rt 0 errors, pm 0 errors, rd 0 errors |
| Glob sanity for the compile | The globs point at `…/wf_08a13790-30a-1/Games/Origami/Unity/Assets/Game/{Core,Scripts,Tests/PlayMode,Tests/PlayMode/Render}/**`. The output DLLs contain `BossView` and `SitsAtTable` (Runtime), `BossNightTests`, `BossViewTests` and `BossScript` (PlayMode), and `EditorShotTourTests` (Render), so none of the globs was empty. |

Unity EditMode, PlayMode and build checks were not run here. CI must run them (unity-* items).

## Blocking

### B-1 `GameInfo.Version` is still "2.0.0" (acceptance criterion 1). The fix needs a file outside file_scope.
- Where: `Core/GameInfo.cs:6` is `Version = "2.0.0"`. ARCHITECTURE §10 / §15.8 row T12 and the task AC require "3.0.0".
- Cause: `Tests/EditMode/Core/Room/RoomLayoutTests.cs:184` (`GameInfo_IsVersion2`) asserts `"2.0.0"`, and that file is not in this task's `file_scope`. If the value changes, verify_core goes red. The developer recorded this correctly in the task notes and did not touch the file.
- Impact: one acceptance criterion is not met, and the build ships with the version string 2.0.0.
- Fix (Orchestrator, then developer):
  1. Add `Games/Origami/Unity/Assets/Game/Tests/EditMode/Core/Room/RoomLayoutTests.cs` to the scope, or move that assertion into `GameInfoTests.cs`, which is in scope.
  2. Set `GameInfo.Version = "3.0.0"`.
  3. Update `RoomLayoutTests.GameInfo_IsVersion2` (rename it or move it to GameInfoTests), `GameInfoTests` (ARCHITECTURE §15.9: "3.0.0"), and `Tests/PlayMode/Workshop/WorkshopSmokeTests.cs:38` (in scope, still asserts "2.0.0").
- → scope_blocker: this is the only blocking issue.

## Checklist

1. **Spec / AC.** These match the spec:
   - C-399: `BossView` API (`Bind`, `Tick`, `ShadowModelId`, `ScrapCount`, `LampsLit`, `UsesFallbackBody`); plate (−1.8, 1.5, 3.08) 1.1×0.9, unlit `#090604` with rim `#8FA8D8`, outline from `ReferenceState` scaled with no rotation; 12 scraps (5/3/3/1), 0.5 s fall by ★; strung dragon body from `PaperMeshBuilder` meshes plus the cut-order-3 fallback at 1.5×; dawn `#F3E6C8` at α 0.6 plus a floor pool.
   - `NightLights.SetLampLevel`: multiplies only, never adds or removes lights (6 lights, 2 shadowed, checked in tests). Lamps go out in order fireplace → lantern → candle with a 1 s fade.
   - `ShotPoses` has `boss_window` and `boss_dragon`.
   - C-393: Boss mode = seated fold view through `SitsAtTable`: same blend, table pointer, `FoldHostAdapter`, cursor free, no stand-up.
   - C-394: boss HUD shows a paper icon and the boss sheets left in the money place.
   - C-395: the paper stack shows 0..11 boss sheets.
   - C-397: `hit` and `lamp_out` (3D at the lamp, Linear 1–8 m), volumes 0.60 / 0.70.
   - F-003 AC-09: the "E: 마지막 밤" prompt, and E → Boss.
   - F-015 AC-07: the shutter is closed on days 1–12 and open on day 13.
   - EditorShotTour asserts for counter and boss.
   - 052 leftovers: ShimAssert deleted, BookPage comment cleaned, Audio README updated.
   - The exception is `GameInfo.Version` (B-1).
2. **Architecture.** Core is untouched apart from a comment. `BossView` depends only on `ScreenFlow` and `NightLights` (no Gameplay). It has no `Update` and is ticked from `WorkshopView.Tick`. Namespaces are correct.
3. **Boundaries.** Respected. `NightLights` changed from a static class to a sealed class; existing static members still compile (Runtime and PlayMode build with 0 errors).
4. **Null and invalid states.** Handled: a null flow, lights or snapshot; NaN, negative or infinite dt; lamp index validation; NaN level → 0; an empty state → scale 0; a strung-body exception falls back to the outline plate.
5. **Performance and memory.** Meshes, materials and textures are tracked by `RoomKit` and destroyed in `OnDestroy`. The body is rebuilt only when the demand key changes. The per-frame work is small. The day-13 debug path replays 12 scripted days (Core only), which is acceptable for CI shots.
6. **Duplication.** `DebugBossState` and `DebugFoldAndFinish` duplicate the fold-by-steps loop of `DebugFillDisplay` (W-4). This is minor.
7. **Regression risk.** Low. Every `== WorkshopMode.Seated` check that had to include Boss now goes through `SitsAtTable`. `SoundBoard` gives Boss its own branch for sheet removal. The counter shot is unchanged.
8. **Tests.**
   - `BossNightTests` (integrated app) and `BossViewTests` (view level) cover F-016 AC-11, F-014 AC-04b (2 hits / 3 `lamp_out`, each on its lamp source), BAD-2 → retry with lamps reset, GOOD dawn and the body facing the door, the boss HUD, the cut-order-3 fallback, `SetLampLevel` clamping and validation, and the shutter on each day.
   - `SoundBoardTests` covers 17 ids.
   - The tests are meaningful and not weakened.
   - CI has not executed them yet.

## Warnings (non-blocking; for the Orchestrator / follow-up)

- **W-1 Design: the demand shadow is off-screen in the default boss camera.** `Scripts/Gameplay/README.md` "알려진 한계" says the window is outside the default fold view (C-393 mandates the seated fold view), so the player must orbit with right-drag to see the silhouette. The silhouette is the only way the player learns the demand (R-025). F-016 AC-11 says "창에 그림자 판이 보이고", and the tests check only that the plate is active, not that it is in the viewport. Impact: the boss may be unreadable in play. Recommendation: the Orchestrator asks game-designer/architect to choose one of: a boss camera yaw or pitch offset, a copy of the silhouette near the table, or accepting the orbit. Record the choice in DECISIONS.
- **W-2 Spec ambiguity in phase 2.** CONTENT §6.10 says the plate shows the "용 윤곽" in phase 2. F-016 AC-11 says "2단계에서 그림자가 사라지고". The implementation hides the plate in phase 2 and reports `ShadowModelId = dragon` (C-399) while the body is shown. This is a reasonable reading. Recommendation: record it in DECISIONS, or have game-designer align CONTENT §6.10.
- **W-3 `SoundBoard.BossRemovedSound` (`Scripts/Audio/SoundBoard.cs`) classifies the removed sheet by the Korean text prefix "구겨진 종이"** (`CrumpledLinePrefix`, a copy of `GameTexts.RecognitionLine`). If the text is edited, a crumpled sheet would chime. Recommendation: in a later Core task, expose the boss turn kind or the recognition result in the flow or snapshot (for example `BossTurnKind`). Until then, keep the prefix tied to `GameTexts` with a test, or a shared constant in Core.
- **W-4 `Scripts/Gameplay/OrigamiApp.cs` `DebugFoldAndFinish` duplicates the step loop of `DebugFillDisplay`.** `DebugFillDisplay` could call `DebugFoldAndFinish`. This is cosmetic. The same file has a stray blank line between `private void RefreshWorkshop()` and `{`.
- **W-5 Visual, unverified.** Plate 1.1×0.9 vs window hole 1.2×1.0 leaves a 5 cm gap where the dragon body (z 3.4) shows around the phase-1 plate. The open shutter leaves (z 3.1–3.7 at x −2.4 / −1.2) cross the body's depth. Check the `boss_window` and `boss_dragon` CI shots.

## Status

The task was still IN_PROGRESS: the developer stopped at the scope blocker and did not set REVIEW. The reviewer moved it IN_PROGRESS → REVIEW → FIX_REQUIRED with `review=fail` so the normal fix loop and retry count apply.
