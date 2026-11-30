# QA ORIGAMI-054: v3 T12 Runtime boss night staging

**Result (QA r1, local): AWAITING_UNITY.** Every cloud check passes. No bugs were found. The unity-compile, unity-editmode, unity-playmode and unity-build items are pending. They need a `unity` run whose job list includes `unity (Origami)` and whose head commit contains this QA commit, because this commit adds `BossQaTests.cs`.

- Branch: `worktree-wf_08a13790-30a-1` (base `6d1ddfe`)
- Reviewed implementation: `8f53903` and `56878ee`. Review r2 is APPROVED_WITH_WARNINGS (`20a6a67`).

## Commands run

| Command / check | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==`. Core.Tests 1166/1166, 0 failed. |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` (before and after the QA test was added) |
| `scratchpad/r054/build.sh`: Core, Runtime, PlayMode and Render compiled against the CI player DLLs | core 0 errors, rt 0 errors, pm 0 errors, rd 0 errors |
| pm rebuilt after the QA test was added | 0 errors. `Origami.Tests.PlayMode.dll` contains `BossQaTests`. |
| Do the build inputs come from this worktree? | Every scratch csproj references only `wf_08a13790-30a-1` paths. The DLLs were rebuilt at 10:34 in this run. |
| Do the output DLLs contain the changed types? | `Origami.Runtime.dll` contains `BossView`, `RasterPlate`, `BossInsetRect`, `BossInsetModelId`, `SetLampLevel`, `ShutterOpen` and `LampOut`. `Origami.Tests.PlayMode.dll` contains `BossNightTests`, `BossViewTests` and `BossHudInsetTests`. `Origami.Core.dll` contains the UTF-16 string "3.0.0". `Origami.Tests.PlayMode.Render.dll` contains "boss Dragon hp 0". |
| `grep -rn ShimAssert Games/Origami/Unity` | 0 hits |
| `check_scope.py Origami ORIGAMI-054 --role qa` | OK (see the completion report) |

Unity EditMode, PlayMode, the Windows build and the shots were **not** run here. They are judged in CI only.

## Acceptance criteria

1. **C-399, C-393, C-394, C-397, F-016 AC-11, F-003 AC-09, F-014 AC-04b, F-015 AC-07, Version, lights, dragon body**: PASS in code and tests. Unity runtime is pending CI.
   - **C-399.**
     - Plate centre (−1.8, 1.5, 3.08), size 1.1×0.9, `#090604` / rim `#8FA8D8`, dawn `#F3E6C8` (`BossView.cs:46-73`).
     - Reference outline: no rotation and no mirror, fitted to the plate (`BossViewTests.AssertShadowIs`, which compares every vertex).
     - 12 scraps, top 5 and bottom 1; ★ scraps fall for 0.5 s.
     - `ShadowModelId` is null in phase 2 when the boss is won.
     - `SetLampLevel` clamps, handles NaN and throws on a bad index.
     - `ShotPoses` has `boss_window` and `boss_dragon` (`BossViewTests`, `BossNightTests.C198_*`).
   - **C-393 (boss camera and input).** All of these are in `BossNightTests.F016_AC11_*`:
     - fold view within 0.68 s;
     - cursor free;
     - Q does nothing;
     - folding works through the table.
   - **C-394 (boss HUD).** Paper icon plus the boss sheet count in the money place ("9" → "8" → "5"), no stand-up button.
     - The demand inset shows in phase 1 only. It is hidden under S9 and S10, in phase 2, while walking and while seated (`BossHudInsetTests`).
   - **C-397.** `hit` plays once per hit. `lamp_out` is 3D at each lamp (Linear, 1–8 m).
   - **F-016 AC-11.** Covered in `BossNightTests` and `BossViewTests`:
     - 3 lamps and 12 scraps at the start, and the shadow equals the current demand;
     - scraps drop by ★ with one hit sound;
     - each miss puts out one lamp in order (fireplace, lantern, candle) with a 1 s fade and one lamp_out sound;
     - in phase 2 the shadow goes and BOSS appears on the spine row.
   - **F-003 AC-09.** On day 13 at the table, "E: 마지막 밤" shows, and E switches to boss mode (S9) (`BossNightTests.StartBoss`).
   - **F-014 AC-04b.** The F-016 AC-04 list gives hit 2 and lamp_out 3 (`F014_AC04b_*`).
   - **F-015 AC-07.** The shutter is closed on days 1–12 and open on day 13, with the leaf angles checked (`F015_AC07_*`, and also in the integrated run).
   - **`GameInfo.Version` "3.0.0".** `Core/GameInfo.cs`, `GameInfoTests.VersionIsV3`, `RoomLayoutTests.GameInfo_IsVersion3` and `WorkshopSmokeTests:38`.
   - **6 lights and 2 shadows kept.** Asserted after BAD-2 in both test classes.
   - **The dragon body can be cut (cut order 3).** `CutOrder3_FallbackBody_IsOneOutlinePlate_AndBack`.
2. **check_scope, verify_core and check_meta**: PASS (see the table above).
3. **EditorShotTourTests counter pose for v3**: PASS in code.
   - The counter pose now asserts "=> day 1 mode Walking" and "display 3".
   - Boss rows were added: `boss_window` asserts "boss Demands hp 12 lamps 3" and `boss_dragon` asserts "boss Dragon hp 0 lamps 3".
   - Pending CI (the Render fixture runs in Unity).
4. **Leftovers from ORIGAMI-052**: PASS.
   - `ShimAssert.cs` and its `.meta` are deleted, with 0 references left.
   - The `BookPage.cs` comment no longer mentions the `Get(int, …)` shim. Only the comment changed.
   - `Scripts/Audio/README.md:11` documents the S1 `paper_unfold` on boot and on a new run.
5. **Boss HUD demand inset**: PASS in code.
   - `BossHudInsetTests` asserts:
     - the inset pixels equal `BossView.RasterPlate`, the same reference outline as the window plate;
     - the inset follows the demand;
     - it is hidden in phase 2;
     - it covers no other HUD element at 10 screen sizes.
   - `OnGui_DrawsTheInsetInPhase1` may come back Inconclusive in batch mode if OnGUI never repaints. This follows the same pattern as the 2 known `WorkshopSmokeTests.OnGui_*` results.

### DECISIONS boss rows

| Row | What it requires | How it was checked |
|---|---|---|
| A3-6 | Boss sheets are not the free tutorial sheet. | Core, covered by verify_core. |
| A3-9 | BossLost / BossWon. | Asserted in `BossNightTests`. |
| A3-11 | BOSS spine appears in phase 2. | Asserted in `BossNightTests`. |
| A3-16 | After a boss win, S11 shows, then the result. | Asserted in `F016_AC11_Phase2_*`. |
| A3-18 | The pause menu can open during the boss night. | No PlayMode test existed. **QA test added** (below). |
| A2-30 | The light count is kept (6 lights, 2 shadows). | Asserted in both test classes. |

## Tests added

`Tests/PlayMode/Boss/BossQaTests.cs` (+ `.meta`) contains `A3_18_EscPausesTheBossNight_ContinueResumesTheSameNight`. The test drives the boss night in the integrated app and checks:
- Esc with no card opens `PauseMenu`;
- the mode stays Boss and the cursor is free;
- the inset is hidden under the menu;
- after 1.2 s, HP, lamps, scraps and phase are all unchanged;
- Esc continues: overlay None, still Boss, still the fold view with no stand-up blend, the inset is back and the shadow is visible;
- a following `Ref(plane)` hits, taking HP to 9.

It compiles against the CI player DLLs. Its result is pending CI PlayMode.

## Bugs

None found.

## Untested areas / notes

- **All Unity runtime behaviour.** EditMode, PlayMode, Render shots and the Windows build are pending CI. Expect possibly 3 inconclusive results in total: the 2 known ones plus `BossHudInsetTests.OnGui_DrawsTheInsetInPhase1`.
- **Visual quality (review W-5).** Not verified: the plate/hole gap, the shutter leaves crossing the dragon body, and the inset in the shots. `boss_window` faces the window, so the inset may not be in frame.
- **F-016 AC-12.** A user playtest (whether the outline is recognisable, whether difficulty is fair, the roughly 11-minute length) is out of QA scope.
- **Open review warnings, for the Orchestrator.**
  - W-6: no DECISIONS row for the "보스 HUD 인셋" yet.
  - W-7: `ARCHITECTURE.md:268` still says 2.0.0 (assigned to ORIGAMI-056).
  - W-2: in phase 2 the plate is hidden, which differs from CONTENT §6.10.
  - W-3: `SoundBoard` classifies crumpled sheets by their Korean text prefix.
