# QA ORIGAMI-054: v3 T12 Runtime boss night staging

## QA r4 (CI): COMPLETED

- CI run 46405288765 (head `c7a6e80`, push to `claude/serene-fermat-4bwjlo`) concluded **success**. It contains every ORIGAMI-054 commit, including the fix `c057872` (`git merge-base --is-ancestor` is true for 8f53903, a87bb70, 56878ee, 4fc0321, 5fa4d38 and c057872). The job list includes `unity (Origami)`. Details are in `Reports/build/ORIGAMI-054.md`.

| Verification item | Result | Evidence |
|---|---|---|
| unity-compile | **pass** | Both editor runs compiled. There is no `error CS` in editmode.log or playmode.log. |
| unity-editmode | **pass** | 1278 total: 1278 passed, 0 failed, 0 inconclusive. `RenderSetupTests` passed 7/7, so BUG-ORIGAMI-054-1 is fixed in Unity. |
| unity-playmode | **pass** | 453 total: 450 passed, 0 failed, 3 inconclusive. The 3 inconclusive tests are exactly the allowed ones (listed below). |
| unity-build | **pass** | `Origami-windows-build` id 15372221981, 45474117 B. |

- The 3 allowed inconclusive tests all report "OnGUI was not called in this environment (batch mode without repaint)":
  - `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`
  - `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`
  - `BossHudInsetTests.OnGui_DrawsTheInsetInPhase1`
- The HUD inset AC is covered by tests that passed:
  - `BossHudInsetTests.Phase1_InsetShowsTheCurrentDemand_FollowsIt_HiddenUnderCards_AndInPhase2`
  - `NotShownOutsideTheBossNight`
  - `Layout_CoversNeitherThePaperNorTheSideButtons_AtTheReferenceAndSmallerScreens`
  - `RasterPlate_EdgeCases`
- `BossQaTests.A3_18_EscPausesTheBossNight_ContinueResumesTheSameNight` (the QA test) passed.
- The `screenshots (Origami)` job **succeeded**. The player tour ran on D3D11 WARP and `shots.json` reports status ok and exitCode 0. `metrics.json` shows no warnings for the player shots `boss_window` and `boss_dragon`.

### Player shot tour: boss shots

- **Both boss shots are in the player tour.**
  - `boss_window`: "=> day 13 mode Boss … boss Demands hp 12 lamps 3 sheets 9", display 0.
  - `boss_dragon`: "=> day 13 mode Boss … boss Dragon hp 0 lamps 3 sheets 5", display 4.
- `player/boss_window.png` is phase 1. The window shows the paper-plane demand silhouette as a pale outline on the dark pane, and the shutter's paper patches are visible.
  - **The HUD inset is visible:** a framed bottom-right panel (about x 808-1007, y 538-703 at 1024x720) shows the same outline.
  - The inset does not cover the paper or side buttons.
  - The toast reads "종이비행기 ★3 (일치도 100%)" and the sheet counter reads 9.
- `player/boss_dragon.png` is phase 2. It shows the open window, the moon, the paper dragon body as a white ribbon with blue folds, and the stars.
  - **No HUD inset is shown,** which matches the AC (hidden in phase 2).
  - The toast reads "매미 ★3 (일치도 100%)" and the sheet counter reads 5.
- The editor `_rt` shots have mean-luminance warnings (for example "mean 0.036 outside 0.06-0.35"). That check is report-only and the warnings are known for editor RT shots. The player shots carry no warnings.

### Decision

- Every acceptance criterion passes, and every verification item (core-tests, review, unity-compile, unity-editmode, unity-playmode, unity-build) passes. No open bugs: BUG-ORIGAMI-054-1 is closed.
- The open review warnings (W-2, W-3, W-5 to W-8) do not block. Status: **COMPLETED**.

---

## QA r3 (fix check, local): AWAITING_UNITY

- Branch `claude/serene-fermat-4bwjlo`. Fix commit `c057872`, which changes only `Tests/EditMode/Render/RenderSetupTests.cs`. Review r3 is APPROVED_WITH_WARNINGS (`e2e768b`).
- **BUG-ORIGAMI-054-1 is fixed (local evidence).** The fix changes line 96 in three ways:
  - `Assert.That(p.Day, Is.InRange(1, RuleConstants.BossDay), p.Name)` replaces the literal `Is.InRange(1, 7)`.
  - `p.Day == BossDay` now requires the row name to start with `boss_`.
  - A `boss_*` row now requires `Day == BossDay`.
- The bound comes from Core. `RuleConstants.BossDay = 13` (`Core/Economy/RuleConstants.cs:22`), and the asmdef `Origami.Tests.EditMode.Render` already references `Origami.Core`, so no asmdef change was needed.
- The only rows on day 13 are `ShotPoses` `boss_window` and `boss_dragon` (`ShotPoses.cs:114-115`). Every other row is on day 1, 2 or 4.

| Command / check | Result |
|---|---|
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==`. Core.Tests 1215/1215. |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |
| Core and Runtime compiled from the **main tree** against the CI player DLLs (`scratchpad/r054fix`) | 0 errors, 0 warnings |
| The test body was extracted (`diff -w` against the committed method: identical) and run with NUnit against those DLLs | 1/1 passed |
| Negative control: the same harness with the old bound `Is.InRange(1, 7)` | Fails with `boss_window Expected: in range (1,7) But was: 13`, the exact CI failure |

- **Not verified here.** The Render EditMode assembly needs `UnityEditor`, so it cannot be compiled outside Unity. The full Unity EditMode and PlayMode suites and the Windows build (which CI skipped in r2) still have to re-run.
- unity-editmode, unity-playmode and unity-build are pending. They need a `unity` run with a `unity (Origami)` job whose head contains `c057872` or later. unity-compile also has to pass again in that run.
- No new bugs were found. The open review warnings (W-2, W-3, W-5 to W-8) are unchanged and none of them blocks.

---

## QA r2 (CI): FIX_REQUIRED

- CI run 46401768770 (head `406d6c6`) contains every ORIGAMI-054 commit and the `unity (Origami)` job. It **failed**. Details are in `Reports/build/ORIGAMI-054.md`.
- Earlier run 46400046182 (head `79f66ce`) is **not** the same failure and does not contain ORIGAMI-054. All of its tests passed (EditMode 1277/1277, PlayMode 434 passed + 2 inconclusive). Its COMBINE_RESULTS editor step then died with an environment error: "Internal build system error … Cannot access a closed pipe … Unexpected exit code 1", with no `error CS`.

### CI results by verification item

| Item | Result | Evidence |
|---|---|---|
| unity-compile | **pass** | No `error CS` in any log. Every assembly loaded and the tests ran. |
| unity-editmode | **fail** | 1278 total, 1277 passed, 1 failed (BUG-ORIGAMI-054-1). |
| unity-playmode | **pass** | 453 total, 450 passed, 0 failed. The 3 inconclusive results are allowed: 2 `WorkshopSmokeTests.OnGui_*` and `BossHudInsetTests.OnGui_DrawsTheInsetInPhase1`. |
| unity-build | **not run** | The "Windows build" step was skipped because the test step failed. There is no `Origami-windows-build` artifact, and the screenshots job failed as a consequence. |

New or changed ORIGAMI-054 tests that pass in Unity:
- BossNightTests 4/4
- BossViewTests 7/7
- BossHudInsetTests 4 passed + 1 inconclusive
- BossQaTests (QA, A3-18) 1/1
- EditorShotTourTests 1/1: the AC 3 counter pose and the boss rows pass
- AudioSetTests 35/35
- SoundBoardTests 27/27
- WorkshopSmokeTests 2 passed + 2 inconclusive

### Effect on the acceptance criteria

- **AC 1 is FAIL in CI.** The C-399 `ShotPoses` rows break an existing EditMode test (see below).
- **AC 2, AC 4 and AC 5 are PASS.**
- **AC 3 is PASS.** `EditorShotTourTests` passed in Unity.

### BUG-ORIGAMI-054-1: `RenderSetupTests.ShotPoses_CoverTheFiveViews_WithValidRows` fails on the day-13 boss poses

- **Feature:** ShotPoses (C-399 `boss_window` / `boss_dragon`). Unity EditMode, Render assembly.
- **Severity:** High. It blocks the unity-editmode item, and through it the Windows build and the shot tour in CI.
- **Preconditions:** commit `406d6c6` or any commit containing `8f53903`.
- **Steps:** run the `unity` workflow with game=Origami, or run the Unity EditMode tests on `Origami.Tests.EditMode.Render`.
- **Expected:** every ShotPoses row is valid. A v3 run has 13 days and day 13 is the boss night (C-399).
- **Actual:**
  ```
  Origami.Tests.Render.RenderSetupTests.ShotPoses_CoverTheFiveViews_WithValidRows
    boss_window
    Expected: in range (1,7)
    But was:  13
    at Assets/Game/Tests/EditMode/Render/RenderSetupTests.cs:96
  ```
- **Evidence:** run 46401768770, `Origami-test-results/editmode-results.xml`. The same test passed at `79f66ce`, before the boss poses existed.
- **Reproducibility:** deterministic (100%).
- **Cause:**
  - The test bound `Is.InRange(1, 7)` dates from v1/v2 (ORIGAMI-022/023).
  - `ShotPoses.cs:114-115` (ORIGAMI-054) uses `BossDay = 13`. The data follows the spec, so the test is stale.
- **Owner:** developer. The file `Tests/EditMode/Render/RenderSetupTests.cs` is outside the ORIGAMI-054 `file_scope`, so the Orchestrator must add it to the scope (or create a small fix task).
- **Suggested fix:** change line 96 to `Assert.That(p.Day, Is.InRange(1, 13), p.Name)`. Better, take the bound from Core (the last day / boss day constant used by `GameRules` or `ShotPoses`) instead of a literal. Optionally also assert that only `boss_*` rows use day 13.
- QA did not change the test, because the fix needs a decision on the bound and the file belongs to the implementation scope.

### Visual check (review W-5) from `Origami-editor-shots`

These are render-texture shots taken in the Linux editor (llvmpipe).
- **boss_window_rt.png:**
  - The dark plate fills the window with no light leak or gap between the plate and the window hole at the frame edges.
  - The first demand outline (plane) is drawn in the rim colour, upright and fitted to the plate.
  - The 12 paper scraps sit around the frame.
  - The outline appears broken where it crosses the window transom and the centre mullion. The near-vertical right edge loses about 40 px along the mullion. This is the glazing bars occluding a plate that sits behind them, so the shape stays readable. Low, cosmetic. It is not filed as a bug. Pulling the plate in front of the muntins, or thickening the outline, would make it clearer.
  - Only the candle lamp is in frame, so the other 2 lamps cannot be judged visually. The state string says lamps 3.
- **boss_dragon_rt.png:**
  - The plate is gone (phase 2, consistent with W-2).
  - The window is open and the left leaf has swung open. The leaf's glazing bars draw **in front of** the dragon body ribbon, so the order is correct and nothing clips through.
  - The ribbon body and the paper segments with the head (right) are visible against the moonlit sky.
- **Inset:** this cannot be judged from these shots. Render-texture shots do not include the IMGUI HUD, and `OnGui_DrawsTheInsetInPhase1` is inconclusive in batch mode. The inset's pixel content and visibility rules are covered by the 4 passing `BossHudInsetTests`.
- **W-5 verdict:** no visual defect found in what the shots show. The inset is still visually unverified.

---

## QA r1 (local)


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
