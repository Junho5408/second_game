# Review ORIGAMI-031: wiring the SoundBoard (C-197, F-014)

**Result: CHANGES_REQUESTED**

- Reviewed: impl commit `f36fcc5` (base `1db86fb`), plus orchestrator commits `ee597b3` (DECISIONS row) and `740646a` (status).
- Branch: `claude/serene-fermat-4bwjlo`.
- Files: `Scripts/Audio/{SoundIds,SoundRequest,SoundBoard}.cs` + `README.md`, the `Gameplay/OrigamiApp.cs` diff, `Tests/PlayMode/Audio/SoundBoardTests.cs`.

## Verification

| Check | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-031` | OK |
| `check_meta.py Games/Origami/Unity` | OK |
| `verify_core.sh Origami` | PASS (dotnet 735/735) |
| Unity CI run 46254732887 (push, head `ee597b3`, contains `f36fcc5`), job `unity (Origami)` | **failure** |
| compile | 0 `error CS` (editmode.log, playmode.log) |
| EditMode | 798/798 passed |
| PlayMode | 386 total: 382 passed, **2 failed**, 2 inconclusive. The inconclusives are the 2 known `WorkshopSmokeTests.OnGui_*` ones (batch mode without repaint). `AudioSetTests` 32/32 passed, so `LoopsAreSeamless` now passes (the 033 import rule works). `SoundBoardTests`: 19 passed, 2 failed |
| Windows build | **skipped** (the tests step failed) |
| `screenshots (Origami)` | failed: `Origami-windows-build` artifact not found. This follows from the skipped build and is not a separate defect |
| Editor shots | `shots.json` status ok (editor shot tour unaffected by sound) |
| Player shots (strict) | not run this time |

CI results and logs are in the orchestrator scratchpad `ci19/art/Origami-test-results/`.

## Findings

### C-1 (High): two SoundBoardTests fail in CI, so the build was not produced

- **Where:** `Tests/PlayMode/Audio/SoundBoardTests.cs`, `F014_SittingDown_TeleportIsNoStep` and `F014_BookshelfOpenTurnClose`.
- **CI messages:**
  - `F014_SittingDown_TeleportIsNoStep`: `sit and stand: chair_1@33  Expected: 2  But was: 1`
  - `F014_BookshelfOpenTurnClose`: `Expected: 1  But was: 0` (the book-open count)
- **Cause (precise):**
  - `SoundBoard.Bind` calls `Rebaseline()`, so the first `Observe` after `Bind` only takes base values. This is documented and intended.
  - Both tests do their first state change before the app has run any `ProcessFrame`:
    - `SitAndSettle` → `Sit()` presses E in frame 1. In that frame step 1 seats the player, and step 8 (the first `Observe`) records `Mode == Seated` as the base, so there is no chair sound.
    - `Flow.Interact(Bookshelf)` is called before any frame, so the first `Frame()` records `BookVisible == true` as the base, so there is no `book_1`.
  - The other tests already call `Frame()` before `ClearRequests()` (AC-03, Pause, RejectedCommands, Steps …).
  - The product is fine: in the game the first `Update` happens before any command can be issued.
- **Impact:**
  - The `unity-playmode` criterion fails.
  - The Windows build step is skipped, so `unity-build` and the strict player screenshots were not checked on this commit.
- **Fix (smallest):** add `Frame();` as the first line of both tests, before `Sound.ClearRequests()` / `_rig.SitAndSettle()` / `Flow.Interact(...)`.
- **Alternative:** have `Bind` take the base immediately (`TakeBase` when `flow != null`). That changes the documented "next Observe only takes base values" behaviour, so the test fix is preferred.
- Do not weaken the assertions.

### W-1 (Low): the request log grows for the whole play session

- **Where:** `SoundBoard._requests` (`PlayVariant`).
- **Problem:** every one-shot is appended for the whole session. The game never calls `ClearRequests`. Steps alone add about 2 per second while walking.
- **Impact:** the memory growth is small (about 32 B per entry, about 10k entries per hour of walking), but it is unbounded. `Count(id)` is a linear scan, used only by tests.
- **Recommendation:** optional. Cap the log (for example, drop the oldest beyond 4096) or note in C-197 that it is a test log. This does not block.

### W-2 (Low, docs): C-197 differs from the code

These are recorded in DECISIONS 2026-11-29 (031 structure row), and the contract sync is pending, so the architect should fold them into the next doc pass:

- `Bind(..., Transform loopParent = null)`.
- The fold or crease end is taken from `FoldTable.IsAnimating`. The contract's `AnimationEndSerial` / `AnimationEndKind` (C-191, "구현 031") is not implemented, and C-191 line 1062/1069 still says 031 implements it.
- Extra public API not in C-197: `UseListener`, `Rebaseline`, `ListenerCamera`, `ClipKey`, `FireObjectName`, `SoundIds.IsLoop`, `FileLevelDb`, `PlayVolume`, `ReferenceLevelDb`.
- Fixed book variants: open = 1, close = 2, not taken in turn.
- `PlayVolume` file-level trim.
- Unrelated doc slip: C-197 says `amb_room` 24 s / `amb_fire` 12 s, but `Audio/CREDITS.md` says 12 s / 24 s.

### W-3 (Info): AudioListener warnings in PlayMode

- `playmode.log` has 155 × "There are 2 audio listeners in the scene" and 1 × "no audio listeners".
- These are test-only. The auto-created `OrigamiApp` instance (with `Camera.main`) and a `WorkshopRig` with its own `TestCamera` each put a listener on their camera. They are warnings, not errors, and no test fails because of them.
- In the game there is exactly one camera: the build-scene camera (`StudioBuild` adds no listener) or the Bootstrap camera, which the rig acquires. `UseListener` adds one listener to it, and the test `F014_AC01_ListenerIsExactlyOneOnTheRigCamera` passes.
- Before the rig's first `Tick` the loops already play with no listener (one "no audio listeners" line). This is harmless.

### W-4 (Info, out of scope): sound with the window unfocused

- F-014 says "창 포커스를 잃어도 소리는 계속 난다". This depends on `PlayerSettings.runInBackground`.
- There is no `ProjectSettings.asset`, so Unity's default applies.
- This is not part of this task's criteria. Leave it to the F-014 AC-06 playtest, or to an architect task if it turns out to be needed.

## Checklist (code)

1. **Spec / criteria.**
   - **Accepted commands only.** One-shots come only from changes between two `Observe` calls: snapshot fields, `LastSheetChange.Serial`, the `PendingSettlement` reference. `ScreenFlow.SheetCommand` writes `LastSheetChange` only when the command is accepted. `Sleep` sets `PendingSettlement` only when accepted. A rejected `BuyPage` leaves `OwnedModelIds` unchanged. So rejected commands, a cancelled drag (no serial change) and blocked moves make no sound. This is verified by tests that pass in CI: RejectedCommands, CancelledDrag, AC-03 rejected `Undo`, AC-04 rejected `BuyPage`.
   - **New run and debug jumps.** `NewRun` emits `Reset` and triggers a rebaseline. `DebugApplyState` calls `Rebaseline`. As a safety net, a day decrease also triggers a rebaseline. A pending fold sound and scheduled coins are dropped on a new run, which is intended because a new run is silent.
   - **Finish.** Display +1 plays the chime; failure +1 plays the crumple. The display has no capacity limit (`OrigamiGame.Finish`), so every accepted `Finish` gives exactly one of the two.
   - **Fold timing.** The table starts the plan animation inside the same `host.Fold` call (`_ownPlan` → `SyncHost`), so `IsAnimating` is already true at step 8 of the release frame.
     - A new serial clears `_anim` in the table, and `Observe` flushes the armed sound first, so the order stays fold, then the next sound.
     - A fold made directly on the flow has no animation and plays at once.
     - `FinishAnimationNow` or a null host also flushes.
     - Crease and fold are told apart correctly. Flip plays on acceptance, as the table says.
     - CI confirms this: `FoldTimingFollowsTheAnimationEnd` passes (19–22 frames), as do `CreaseGuideStep` and `FlipUndoDiscardAndAPiece`.
   - **Footsteps.** `WalkedLastFrame` is the real `RoomMotion.Step` displacement, so it is 0 when blocked. Sit or stand teleports happen in `SyncMode`, not step 3, so they are never counted. The remainder resets on a mode or day change. AC-02 passes: 4 steps over 3 m, and 0 steps against the west wall.
   - **Fire loop.** 3D settings: `spatialBlend` 1, Linear, min 1, max 8, `dopplerLevel` 0, at `NightLights.FirePosition`. `Attenuation` follows the contract formula: 1 m gives 1.0, 6 m gives 0.2857. AC-01 passes.
   - **Pause.** The ×0.3 is applied to `oneShot.volume` and both loop volumes only when the master volume changes. `PlayOneShot(volumeScale)` multiplies by the source volume, so one-shots already playing are scaled too.
   - **Settlement coins.** Coins are scheduled at `_time + i·0.12` and requested in `Tick`. AC-04 passes: 5 coins about 0.12 s apart for the F-011 AC-01 night, and 0 for an empty display.
2. **Architecture.**
   - The Audio code depends only on Core read APIs and `Runtime.Folding.FoldTable`, not on Gameplay (ARCHITECTURE §2).
   - It has no `Update`. It is driven from step 8 of `ProcessFrame` in the C-193 order.
   - There is no Core change, and it does not depend on the load type (§14.10).
3. **Boundaries.** Within `file_scope`. `.meta` files are present.
4. **Null and invalid input.**
   - A null flow, table or camera is handled.
   - NaN, negative or infinite distances and dt are handled.
   - Null or empty ids and loop ids are ignored. Unknown ids are logged with variant 0 and not played.
   - A missing clip still logs the request with `Played == false`.
5. **Performance.**
   - There are no per-frame allocations. Clips are cached in a dictionary. Volumes are only set on change.
   - See W-1 for the request log.
6. **Abstractions.** Small and needed. `SoundIds` keeps the table in one place.
7. **Regressions.**
   - All other PlayMode suites pass, including the app child-list test. `SoundBoard` is a component, and `FireSound` sits under Workshop.
   - EditMode is unchanged at 798.
   - The editor shots are OK.
8. **Tests.**
   - Coverage is good: AC-01..04 plus variants, pause, debug, determinism, Play edge cases.
   - AC-05 is covered by the 030 `AudioSet` suite, now 32/32.
   - Two tests are wrong (C-1).

Other points checked:

- **Unity 6000.3 APIs** (`PlayOneShot(clip, volumeScale)`, `rolloffMode`, `GetCustomCurve`, `Resources.Load<AudioClip>`) compile and behave as expected in CI.
- **Round-robin variants.** Variants are taken in turn per id. The tests check steps 1..4 in order and coins 1, 2, 3, 1, 2, and every step clip reports `Played`.
- **`PlayVolume` formula.** `Volume × 10^((−20 − level)/20)`, capped at 1, matches the CREDITS Max100 levels: steps 0.441, crumple 0.755, chime 0.629, coin 0.898. Peaks stay below 0 dBFS (limiter −1.5 dBFS plus at most +3.5 dB trim against a table volume ≤ 0.6).
- **Cleanup.** `OnDestroy` destroys the fire object if it is not on this GameObject. Clips come from Resources and are not instantiated, so they need no release.

## Required for re-review

- Fix C-1 in the two tests.
- Push.
- A `unity` run with `unity (Origami)` must show: PlayMode 0 failed (only the 2 known OnGUI inconclusives), the Windows build OK, and the `screenshots (Origami)` strict check passing.

## Re-review (fix pass 1)

**Result: APPROVED_WITH_WARNINGS**

- Reviewed: commit `911b0bb` (status commit `4f0abb7`).
- The branch now also contains the merged ORIGAMI-034 (GUI scaling) and ORIGAMI-035 (docs).
- Nothing in this run failed, so no failure has to be attributed to 034.

### Change check
- **C-1 fixed.** `F014_SittingDown_TeleportIsNoStep` and `F014_BookshelfOpenTurnClose` now start with `Frame()`, so the first `Observe` takes the base values. No assertion was weakened.
- **W-1 fixed.** `SoundBoard.MaxRequests = 4096`:
  - `PlayVariant` drops the oldest entry before adding a new one once the log is full, so the log never holds more than 4096.
  - `TotalRequests` counts every request. `ClearRequests` resets both the log and `TotalRequests`, while variant turns, scheduled coins and the clock continue.
  - New test `RequestLog_KeepsTheLastMaxRequests_AndCountsAll`: after 4101 coin requests the first kept request is the 6th, whose variant is 3, and `5 % 3 + 1` = 3 is correct.
  - Cost: a `RemoveRange(0, 1)` shift of 4096 entries per request once the log is full. That is negligible at sound-request rates.
  - The README row has been added.
- **W-2..W-4 are unchanged.** They are for the docs and the playtest and do not block.

### Verification
| Check | Result |
|---|---|
| `check_scope.py Origami ORIGAMI-031` | OK |
| `check_meta.py Games/Origami/Unity` | OK |
| `verify_core.sh Origami` | PASS (735/735) |
| Unity CI run **46255570051** (push, head `4f0abb7`, contains `911b0bb` + the 034/035 merges) | **success** |
| compile | 0 `error CS` |
| EditMode | 798/798 passed |
| PlayMode | 397 total: 395 passed, **0 failed**, 2 inconclusive. The inconclusives are only the known `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` and `OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` |
| `SoundBoardTests` | 22/22 passed, including the 2 fixed tests and the new log-cap test |
| Windows build | success |
| `screenshots (Origami)` | success. The player shot tour ran on D3D11/WARP, Linear, and the tour status is ok |
| `check_shots.py --strict` on the 12 player screen shots (no `_rt`) | exit 0. Every shot is ok, with 0.0% magenta. The vignette is visible: desk 0.20 vs nopost 0.62 |
| `player.log` | 0 audio-listener warnings, so the player has exactly one listener. The only error line is the usual WARP video-decoder line (`0x887a0004`) |

The CI artifacts are in the orchestrator scratchpad `ci21/`. The player shots (without `_rt`) are copied to `ci21/player_screen/`, and the strict check output is `ci21/check_strict.txt`.
