# Build / CI verification ORIGAMI-051 (round 3, after fix 1)

Earlier run 46376441262 (FIX_REQUIRED, PlayMode 411/415) is documented in `Reports/build/ORIGAMI-047-051.md`.

## Run 46382134669 (head af44563)

- URL: https://github.com/Junho5408/second_game/actions/runs/46382134669 (event push, branch `claude/serene-fermat-4bwjlo`, head `af445635c2503f94eaacbd6012423f192bb19c6b`), conclusion **success**.
- Coverage: `git merge-base --is-ancestor <c> af44563` is true for the fix commit `a2d76f0`, the implementer status commit `ced9ec0`, the QA r2 commit `43903b6` and the merge `19e5a87`. The head contains all ORIGAMI-051 work.
- Jobs:

| Job | Id | Conclusion |
|---|---|---|
| detect | 141723519049 | success |
| unity (Origami) | 141723573067 | success |
| skipped | 141723574741 | skipped (secrets present; expected) |
| Origami Unity Test Results | 141727356955 | neutral (check run; reflects the 2 known inconclusive) |
| screenshots (Origami) | 141728587967 | success |

- Licensing: `Successfully activated the entitlement license` (job log line 318), returned at line 16216. No environment failure.

## Artifacts

| Name | Id | Size (B) |
|---|---|---|
| `Origami-test-results` | 15358864610 | 155388 |
| `Origami-windows-build` | 15360106149 | 45449252 |
| `Origami-editor-shots` | 15359457078 | 10789340 |
| `Origami-screenshots` | 15360410342 | 37103538 |

## Results (parsed from `Origami-test-results`: editmode-results.xml, playmode-results.xml, logs)

| Item | Result | Evidence |
|---|---|---|
| unity-compile | **pass** | 0 `error CS` and 0 `warning CS0618` in `editmode.log` / `playmode.log` and the job log. All 5 test assemblies ran. |
| unity-editmode | **pass** | 1235/1235 passed, 0 failed, 0 inconclusive (208.5 s). `Origami.Tests.EditMode` 1172/1172, `EditMode.ArtImport` 56/56, `EditMode.Render` 7/7. |
| unity-playmode | **pass** | 415 total: 413 passed, 0 failed, 2 inconclusive, 0 skipped (52.6 s); result `Passed`. `Origami.Tests.PlayMode` 414 (412 passed, 2 inconclusive), `PlayMode.Render` 1/1. |
| unity-build (not a 051 item) | success | Job log: `Build Finished, Result: Success.` / `Build succeeded`; artifact `Origami-windows-build` (id 15360106149). |

Only non-passing PlayMode tests (both the allowed known exception, §15.10):
- `Origami.Tests.PlayMode.Workshop.WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` — Inconclusive
- `Origami.Tests.PlayMode.Workshop.WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` — Inconclusive

Previously failing tests now pass:
- `WorkshopArtTests.Window_EveningBandFades_WithTheSheetsUsedToday` (BUG-051-1) — Passed
- `WorldPropsTests.F013_AC03_Calendar_EveryDay1To13_FromRunSetup_XFrameAndPaidCount` (BUG-051-2) — Passed
- `Render/EditorShotTourTests` (PlayMode.Render 1/1) — Passed

## Screenshots job

`check_shots.py shots/player shots/editor ...` runs in this workflow **report-only** (no `--strict` flag in the step), and the job succeeded.
- Player tour (D3D11 / WARP): status `ok`, exitCode 0; every player shot (bed, calendar, counter, desk*, door*, fireplace, seated*, walk_start, and `_rt` copies) is `ok`; vignette visible in post vs nopost.
- Editor tour (OpenGLCore / llvmpipe): status `ok`, exitCode 0; 0.0 % magenta everywhere. 8 of 12 `_rt` shots warn "mean 0.02x–0.057 outside 0.06-0.35" (dark editor renderer). This is a report-only lighting/mood observation, not an ORIGAMI-051 verification item and not a code failure.

## Verdict

ORIGAMI-051: unity-compile pass, unity-editmode pass, unity-playmode pass → **COMPLETED**.
