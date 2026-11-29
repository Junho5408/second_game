# QA ORIGAMI-031: wiring the SoundBoard (C-197, F-014)

**Result: PASS → COMPLETED**

- Branch `claude/serene-fermat-4bwjlo`. Impl commits `f36fcc5` + fix `911b0bb` (base `1db86fb`). CI head `4f0abb7`.
- Review: APPROVED_WITH_WARNINGS (fix pass 1). W-2..W-4 are follow-ups and do not block (see below).
- Tests added by QA: none. The existing `SoundBoardTests` (22) already cover every checkable F-014 value; QA re-derived each expected value from the spec, not from the code.

## Task acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | C-197 SoundBoard: requests from observed Core state changes, every request logged, sound only for accepted commands (R-019), fold sound at the end of the FoldTable animation, a step every 0.7 m, loops (room, fire) with 3D attenuation | PASS | `SoundBoard.cs` (`StepDistance = 0.7f`, `Observe`/`Tick` driven from step 8 of `OrigamiApp.ProcessFrame`, `Rebaseline` on debug jumps), tests listed below, all passed in CI |
| 2 | F-014 AC-01..05 tests (request log + AudioSource settings, CI without an audio device) | PASS | `SoundBoardTests` 22/22 passed; AC-05 is covered by `AudioSetTests` 32/32 passed |
| 3 | Unity CI compile, EditMode, PlayMode, build pass | PASS | run 46255570051, job `unity (Origami)` success; see `Reports/build/ORIGAMI-031.md` |

## F-014 acceptance criteria (checked against the spec and CONTENT §6.9)

| AC | Spec value | Test (CI result) | Result |
|---|---|---|---|
| AC-01 | room + fire loops play within 1 s of a new run, both loop; fire is 3D and louder at 1 m than at 6 m | `F014_AC01_RoomAndFireLoopWithinOneSecond_FireIs3DAndLouderAt1mThan6m` (Passed). After `Idle(1f)`: both sources exist, `loop`, clips load; room 2D, vol 0.20; fire `spatialBlend` 1, Linear, min 1 / max 8, vol 0.70, at `NightLights.FirePosition`; attenuation 1.0 at 1 m > 0.2857 at 6 m. In the code `Play()` is called in `Bind` (app `Awake`, lines 326/338), so the loops start at frame 0, which is within 1 s | PASS (`isPlaying` is asserted only outside batch mode, see Untested) |
| AC-01 (listener) | exactly one AudioListener | `F014_AC01_ListenerIsExactlyOneOnTheRigCamera` (Passed); player `player.log`: 0 "audio listener" lines | PASS |
| AC-02 | W for 1.0 s (3.0 m) gives 4 ± 1 steps; 0 when pushing the west wall (position within ±0.01) | `F014_AC02_W1SecondFromTheStart_4StepsPlusMinus1` (Passed): range 3..5, and exactly 4 (3.0/0.7 = 4.29), only steps in the log. `F014_AC02_PushingTheWestWall_NoStep` (Passed): moved < 0.01, 0 steps. Also: sit/stand teleport is no step (`F014_SittingDown_TeleportIsNoStep`); variants 1..4 in turn | PASS |
| AC-03 | Sit, TakeSheet, Fold((−1,1),(−1,−1)), Finish (crumpled) give chair, take, fold, crumple once each; then Undo without a sheet is rejected (NoSheet) with 0 sounds | `F014_AC03_SitTakeFoldFinishCrumpled_EachOnce_ThenRejectedUndoIsSilent` (Passed): each count 1, total 4, no chime; the fold is 0 while `Table.IsAnimating` and 1 after; rejected Undo adds 0. `F014_FoldTimingFollowsTheAnimationEnd` (Passed): requested at the end of the animation (19..22 frames), nothing at release | PASS |
| AC-04 | F-011 AC-01 night settlement: 5 coins (0.12 s apart); empty display (F-011 AC-05): 0 coins; BuyPage accepted = 1 coin, rejected (NotEnoughMoney) = 0 | `F014_AC04_F011AC01Settlement_5Coins120msApart_AndSleep` (Passed): money 12, display 5, 5 coins at 0.12 s spacing, variants 1,2,3,1,2, plus 1 sleep; the empty night gives 0 coins and 1 sleep. `F014_AC04_BuyPageAccepted1Coin_RejectedNone` (Passed) | PASS |
| AC-05 | files ≤ 3 MB, CC0 sources listed | `AudioSetTests` 32/32 (Passed), including `LoopsAreSeamless` (task ORIGAMI-030, re-run here) | PASS |
| AC-06 | user playtest | not testable by QA | UNTESTED (user) |

Other spec rules:

| Rule | Evidence | Result |
|---|---|---|
| Rejected commands, a cancelled drag and blocked moves make no sound (R-019) | `F014_RejectedCommands_NoRequest` (TakeSheet/Finish/Undo/StandUp/BuyPage/invalid Fold/Bed all rejected → 0 requests), `F014_CancelledDrag_NoSound`, AC-02 wall test (all Passed) | PASS |
| Pause overlay ×0.3, restored on close | `F014_PauseMenu_ScalesAllVolumesBy0Point3` (Passed): room 0.06, fire 0.21, one-shot source 0.3; ConfirmNewRun too; back to 1 / 0.20 on close | PASS |
| Flip/Undo/Discard/piece chime, crease after its animation, book open/turn/close | `F014_FlipUndoDiscardAndAPiece`, `F014_CreaseGuideStep_CreaseSoundAfterItsAnimation`, `F014_BookshelfOpenTurnClose` (Passed) | PASS |
| New run and debug jumps are silent; same inputs give the same log | `F014_NewRunAndDebugState_OnlyTakeBaseValues`, `F014_SameInputs_SameRequestLog` (Passed) | PASS |
| Per-id table vs CONTENT §6.9 | `SoundIds.Rows`: all 15 ids, variant counts (step 4, chair 2, take 1, fold 3, crease 2, flip 1, unfold 2, crumple 2, chime 1, book 2, page 2, coin 3, sleep 1) and volumes (0.20 … 0.40) match §6.9; `SoundIds_TableAndKeys` (Passed) loads every clip | PASS |
| Per-id file levels vs `Audio/CREDITS.md` | `FileLevelDb`: step −22, crumple −22, chime −22, coin −23.5, others −20; loops at the reference. QA checked these against the CREDITS "Max100" column of all 31 files: they match. `PlayVolume` = Volume × 10^((−20 − level)/20), capped at 1 (step 0.441, coin 0.898) | PASS |
| Request log bounded (review W-1) | `RequestLog_KeepsTheLastMaxRequests_AndCountsAll` (Passed), `MaxRequests` 4096 | PASS |

## Regression and boundaries

| Check | Result |
|---|---|
| Core unchanged | `git diff --stat 1db86fb HEAD -- Games/Origami/Unity/Assets/Game/Core/` is empty |
| `bash studio/scripts/verify_core.sh Origami` | PASS, dotnet 735/735 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| `check_scope.py Origami ORIGAMI-031` | OK |
| EditMode (CI) | 798/798 passed |
| PlayMode (CI) | 397 total: 395 passed, 0 failed, 2 inconclusive. The inconclusives are only the known `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` and `OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` (batch mode, no repaint) |
| Compile | 0 `error CS` in editmode.log and playmode.log |
| Build + player shots | Windows build success; `screenshots (Origami)` success; `check_shots.py --strict` on the 12 player shots all ok, 0.0 % magenta |
| Player listener | `player.log` has 0 audio-listener warnings, so the player has exactly one listener. The only error line is the usual WARP video-decoder line (`0x887a0004`) |

## Bugs

None found.

## Untested areas / follow-ups (not blocking)

- **Audible playback.** CI has no audio device. `isPlaying` is asserted only when not in batch mode, so CI proves only the source settings and the request log, not that a sound is heard. This is the documented verification method (C-197, F-014 note).
- **AC-06** (not loud or grating, fits the mood) needs a user playtest.
- **Focus loss** ("sound keeps playing when the window loses focus") depends on `runInBackground`, which is untested (review W-4). Leave it to the playtest or to an architect task.
- **W-2.** C-197/C-191 differ from the code (`loopParent`, `IsAnimating` instead of `AnimationEndSerial`, extra API, the 12 s / 24 s loop-length slip). The architect should fold these into the next doc pass.
- **W-3.** PlayMode has test-only "2 audio listeners" warnings, because the auto app and the rig each have a camera. They are harmless and are not present in the player.
