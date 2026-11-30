# Build / CI verification ORIGAMI-054

## Run 46405288765 (head c7a6e80): the final run, success

- URL: https://github.com/Junho5408/second_game/actions/runs/46405288765
- Event and branch: push to `claude/serene-fermat-4bwjlo`.
- Head commit: `c7a6e80a62473dc0aaccae17619fa3c331521ad4`.
- Conclusion: **success**.
- Coverage: the head contains every ORIGAMI-054 commit (8f53903, a87bb70, 56878ee, 4fc0321, 5fa4d38) and the fix `c057872`. The job list contains `unity (Origami)`.

| Job | Id | Conclusion |
|---|---|---|
| detect | 141801932764 | success |
| unity (Origami) | 141802011631 | success. Every step succeeded, including "Unity tests (EditMode + PlayMode)" and "Windows build". |
| skipped | 141802015049 | skipped. This is expected because secrets are present. |
| Origami Unity Test Results | 141808196399 | neutral |
| screenshots (Origami) | 141809663017 | success. "Player shot tour (D3D11 / WARP)" and "Check shots (report-only)" both succeeded. |

### Artifacts

| Name | Id | Size (B) |
|---|---|---|
| `Origami-windows-build` | **15372221981** | 45474117 |
| `Origami-test-results` | 15372931346 | 161550 |
| `Origami-screenshots` | 15372107380 | 43421082 |
| `Origami-editor-shots` | 15373810465 | 12630814 |

### Results (parsed from editmode-results.xml and playmode-results.xml)

| Suite | Result | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---|---|---|
| EditMode | Passed | 1278 | 1278 | 0 | 0 | 0 |
| PlayMode | Passed | 453 | 450 | 0 | 3 | 0 |

- **Compile:** there is no `error CS` in editmode.log or playmode.log.
- `RenderSetupTests` passed 7/7, so BUG-ORIGAMI-054-1 is fixed.
- **Inconclusive (allowed):** `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` and `BossHudInsetTests.OnGui_DrawsTheInsetInPhase1`. All three give the reason "OnGUI was not called in this environment (batch mode without repaint)".
- **Player tour:** `shots.json` reports status ok, exitCode 0, Direct3D11 "Microsoft Basic Render Driver", 1024x720, 32.3 s. It has 14 shots, including `boss_window` (day 13, Boss, Demands) and `boss_dragon` (day 13, Boss, Dragon, display 4). `metrics.json` has no warnings for the player boss shots.

| Item | Result |
|---|---|
| unity-compile | pass |
| unity-editmode | pass |
| unity-playmode | pass |
| unity-build | pass |

---

## Run 46401768770 (head 406d6c6), the run that covers ORIGAMI-054

- URL: https://github.com/Junho5408/second_game/actions/runs/46401768770
- Event and branch: push to `claude/serene-fermat-4bwjlo`.
- Head commit: `406d6c60c991f725552f00308445a5aab06a374b`. This is the Orchestrator's merge of ORIGAMI-054.
- Conclusion: **failure**.
- Coverage: `git merge-base --is-ancestor <c> 406d6c6` is true for every ORIGAMI-054 commit:
  - `8f53903`, `a87bb70`, `56878ee` and `4fc0321` (implementation);
  - `5fa4d38` (QA r1, including `BossQaTests`).
- The job list contains `unity (Origami)`.

| Job | Id | Conclusion | Failing step |
|---|---|---|---|
| detect | 141789758840 | success | |
| unity (Origami) | 141789819147 | **failure** | 4 "Unity tests (EditMode + PlayMode)". Step 7 "Windows build" was **skipped** as a result. |
| skipped | 141789821732 | skipped | Secrets are present, so this is expected. |
| Origami Unity Test Results | 141795175730 | neutral | |
| screenshots (Origami) | 141795223009 | failure | 3 download-artifact failed with "Artifact not found for name: Origami-windows-build". This is a follow-on failure. Step 7 `check_shots.py` then crashed with `FileNotFoundError: shots\metrics.json` because the folder was missing (report-only). |

### Artifacts

| Name | Id | Size (B) |
|---|---|---|
| `Origami-test-results` | 15369943056 | 161609 |
| `Origami-editor-shots` | 15370457195 | 12630780 |
| `Origami-windows-build` | none | Not produced, because the build step was skipped. |

### Results (parsed from editmode-results.xml and playmode-results.xml)

| Suite | Result | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---|---|---|
| EditMode | **Failed** | 1278 | 1277 | **1** | 0 | 0 |
| PlayMode | Passed | 453 | 450 | 0 | 3 | 0 |

- **Compile:** both editor runs compiled every assembly. There is no `error CS` in editmode.log, playmode.log, COMBINE_RESULTS.log or the job log. The tests ran.
- **Inconclusive (allowed):**
  - `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`
  - `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`
  - `BossHudInsetTests.OnGui_DrawsTheInsetInPhase1`
- **New ORIGAMI-054 PlayMode tests, all passed:**
  - BossNightTests 4/4
  - BossViewTests 7/7
  - BossHudInsetTests 4 passed + 1 inconclusive
  - BossQaTests 1/1
  - EditorShotTourTests 1/1 (counter pose and the boss rows)
  - AudioSetTests 35/35
  - SoundBoardTests 27/27

### The failure (code)

```
Origami.Tests.Render.RenderSetupTests.ShotPoses_CoverTheFiveViews_WithValidRows
  boss_window
  Expected: in range (1,7)
  But was:  13
  at ... Assets/Game/Tests/EditMode/Render/RenderSetupTests.cs:96
```

- `RenderSetupTests.cs:96` has the assertion `Assert.That(p.Day, Is.InRange(1, 7), p.Name)`. It comes from ORIGAMI-022/023, when a run had 7 days.
- ORIGAMI-054 added `ShotPoses` rows `boss_window` and `boss_dragon` with `day: BossDay` (13) at `Scripts/Systems/ShotPoses.cs:95,114-115`. C-399 requires those rows.
- The test bound is therefore stale for v3, where a run has 13 days. The fix is in a test file outside the ORIGAMI-054 scope. See QA report BUG-ORIGAMI-054-1.

## Run 46400046182 (head 79f66ce), before the ORIGAMI-054 merge

- URL: https://github.com/Junho5408/second_game/actions/runs/46400046182
- Head commit: `79f66ce` (qa ORIGAMI-056). It does **not** contain any ORIGAMI-054 commit.
- Job: `unity (Origami)` 141783904658, which failed at step 4.
- Test results:
  - EditMode 1277/1277 passed;
  - PlayMode 436 total, 434 passed, 2 inconclusive (the known WorkshopSmokeTests), 0 failed.
- Cause: the third editor invocation (COMBINE_RESULTS) exited with code 1. Its log shows:

```
Internal build system error. Request cancelled while reading the binlog.
The backend process appears to still be running.
Caught exception:
Cannot access a closed pipe.
...
Scripts have compiler errors.
Unexpected exit code 1
```

- There was no `error CS` anywhere, and the same code compiled and ran in the EditMode and PlayMode invocations.
- **This is an environment or tool failure** (the bee_backend pipe was closed during the results-combine editor launch). It is not a code failure.
- **It is different from the failure in run 46401768770.** In 46401768770 COMBINE_RESULTS succeeded and a real test assertion failed.
- `RenderSetupTests` passed 7/7 at 79f66ce because the boss poses did not exist yet. The EditMode failure is therefore **caused by ORIGAMI-054** (the new day-13 ShotPoses) and is not pre-existing.

## Editor shots (run 46401768770, `Origami-editor-shots`)

- `shots.json`: status ok.
- `boss_window` state: "… startBoss=ok close:Story => day 13 mode Boss … boss Demands hp 12 lamps 3 sheets 9".
- `boss_dragon` state: "… boss Dragon hp 0 lamps 3 sheets 5", display 4.
- For the visual judgement (review W-5), see the QA report.
