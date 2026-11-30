# Build / CI verification ORIGAMI-055

## Run 46414143597 (head d468276): success

- URL: https://github.com/Junho5408/second_game/actions/runs/46414143597
- Event and branch: `workflow_dispatch` (input `game=Origami`) on `claude/serene-fermat-4bwjlo`.
- Head commit: `d4682769a57c60c8dc2943f684d2240e6786690b`. Conclusion: **success**.
- Coverage: `git merge-base --is-ancestor <c> d468276` is true for every ORIGAMI-055 commit
  (de5d55d, ef73c06, 2016798, f254537, 7ab02b4, ec66495, 5b9f77a, d468276) and every ORIGAMI-058 commit
  (aae622c, be30af8, 2b8211f). The job list contains `unity (Origami)`.

| Job | Id | Conclusion |
|---|---|---|
| detect | 141837992361 | success |
| unity (Origami) | 141838058920 | success. All steps succeeded, including "Unity tests (EditMode + PlayMode)" and "Windows build". |
| skipped | 141838061546 | skipped (expected: secrets are present) |
| Origami Unity Test Results | 141845583793 | neutral |
| screenshots (Origami) | 141847151886 | success ("Player shot tour (D3D11 / WARP)", "Check shots (report-only)") |

### Artifacts

| Name | Id | Size (B) |
|---|---|---|
| `Origami-windows-build` | **15376519103** | 45474119 |
| `Origami-test-results` | 15376553535 | 164385 |
| `Origami-screenshots` | 15376963546 | 43435318 |
| `Origami-editor-shots` | 15376284021 | 12630190 |

### Results (parsed from editmode-results.xml / playmode-results.xml)

| Suite | Result | Total | Passed | Failed | Inconclusive | Skipped | Duration (s) |
|---|---|---|---|---|---|---|---|
| EditMode | Passed | 1321 | 1321 | 0 | 0 | 0 | 460.87 |
| PlayMode | Passed | 453 | 450 | 0 | 3 | 0 | 133.18 |

- **Compile:** 0 `error CS` in editmode.log, playmode.log and the job log (also 0 `warning CS` in the job log).
- **New QA tests (all passed):** FullRunV3QaTests 6/6 (9.87 s), ShadowModelV3FuzzQaTests 3/3 (199.22 s),
  V3SpecTranscriptionQaTests 32/32 (2.20 s), QaCriticV3Tests 2/2 (3.35 s) = **43/43**, 214.65 s together.
- **EditMode vs run 46405288765** (head c7a6e80): 1278 → 1321 tests (+43, exactly the new QA tests);
  duration 297.80 s → 460.87 s (**+163.07 s, +54.8 %**). The "Unity tests (EditMode + PlayMode)" step went from
  11 m 13 s to 13 m 25 s (+2 m 12 s). The shadow-model fuzz alone takes 199 s on Unity Mono (about 23 s on dotnet,
  roughly 8.7× slower); review W-1 follow-up, see QA report §8.
- **Inconclusive (the 3 known, allowed):** `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`,
  `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`, `BossHudInsetTests.OnGui_DrawsTheInsetInPhase1`.
- **Windows build:** job log `Build Finished, Result: Success.` and
  `[StudioBuild] result=Succeeded errors=0 size=108731496 buildSeconds=7 colorSpace=Linear`.
- **Screenshots:** player tour `shots.json` status ok, exitCode 0, 14 poses (28 PNG incl. `_rt`), Direct3D11 WARP, 1024x720, 47.0 s.
  Local `python3 studio/scripts/check_shots.py --strict <Origami-screenshots>/player` → **exit 0**, every shot `ok`;
  `boss_window` vignette 1.66 shown as `(exempt)` (ORIGAMI-058); post-vs-nopost vignette visible for desk and desk_rt.

| Item | Result |
|---|---|
| unity-compile | pass |
| unity-editmode | pass |
| unity-playmode | pass |
| unity-build | pass |
