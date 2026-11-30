# Build / CI verification ORIGAMI-052

## Run 46392863716 (head 5f800b4), final

- URL: https://github.com/Junho5408/second_game/actions/runs/46392863716 (event push, branch `claude/serene-fermat-4bwjlo`, head `5f800b4d35c3cec5a90b5b42799aeadbd911db87`), status completed, conclusion **success**.
- Coverage: `git merge-base --is-ancestor` is true for the fix `25004b6` and for every commit whose message contains `ORIGAMI-052` (from `6e7f2e0` through `5f800b4`). The job list includes `unity (Origami)`.
- Jobs:

| Job | Id | Conclusion |
|---|---|---|
| detect | 141759387803 | success |
| unity (Origami) | 141759447871 | success (steps: Unity tests (EditMode + PlayMode) success, Windows build success, uploads success) |
| skipped | 141759449978 | skipped (secrets present; expected) |
| Origami Unity Test Results | 141764397666 | neutral (report job) |
| screenshots (Origami) | 141765945476 | success (Player shot tour D3D11/WARP success, Check shots (report-only) success) |

### Artifacts

| Name | Id | Size (B) |
|---|---|---|
| `Origami-windows-build` | 15363849837 | 45463756 |
| `Origami-test-results` | 15365173820 | 157023 |
| `Origami-editor-shots` | 15365093806 | 10792526 |
| `Origami-screenshots` | 15365219169 | 37114333 |

### Results (parsed from `Origami-test-results`: editmode-results.xml, playmode-results.xml)

| Suite | Result | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---|---|---|
| EditMode | Passed | 1228 | 1228 | 0 | 0 | 0 |
| PlayMode | Passed | 436 | 434 | 0 | 2 | 0 |

- Compile: 0 `error CS` in editmode.log, playmode.log and COMBINE_RESULTS.log. Both suites ran, so **unity-compile passed**.
- Inconclusive: only the 2 known cases, `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` and `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors` (OnGUI is not called in batch mode).
- `StoryPropsTests` 6/6 passed, including `NewRun_TheDoorLetterLiesInFrontOfTheDoor_NothingElse` (the BUG-ORIGAMI-052-1 test that failed in run 46389429342). `QaStoryScreens052Tests` 2/2 passed.

### Verdict
unity-compile = **pass**, unity-editmode = **pass** (1228/1228), unity-playmode = **pass** (434 passed, 0 failed, 2 known inconclusive). The Windows build was produced. There are no environment failures.

## Earlier run (history)

### Run 46389429342 (head 8ed1c18)

- URL: https://github.com/Junho5408/second_game/actions/runs/46389429342 (branch `claude/serene-fermat-4bwjlo`, head `8ed1c184995b14f34713bcb2637d06bbc4eea62c`), status completed, conclusion **failure**.
- Coverage: `8ed1c18` is the Orchestrator merge of ORIGAMI-052. `git merge-base --is-ancestor` is true for every 052 commit, including the implementation `6e7f2e0`, fix r1 `5ad84b9`, review r4 `8c0efe4` and QA `d8ab0fa`. The job list includes `unity (Origami)`.
- Jobs:

| Job | Id | Conclusion | Failing step |
|---|---|---|---|
| detect | 141747879762 | success | - |
| unity (Origami) | 141747933501 | **failure** | `Unity tests (EditMode + PlayMode)`: `##[error]Test(s) Failed!` |
| skipped | 141747935533 | skipped (secrets present; expected) | - |
| Origami Unity Test Results | 141752798967 | neutral | - |
| screenshots (Origami) | 141752837164 | failure (downstream) | `download-artifact`: `Artifact not found for name: Origami-windows-build`. No build was produced because the test step failed. |

## Artifacts

| Name | Id | Size (B) |
|---|---|---|
| `Origami-test-results` | 15362083761 | 157202 |
| `Origami-editor-shots` | 15362806720 | 10793073 |
| `Origami-windows-build` | - | not produced |

## Results (parsed from `Origami-test-results`: editmode-results.xml, playmode-results.xml)

| Suite | Result | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---|---|---|
| EditMode | Passed | 1228 | 1228 | 0 | 0 | 0 |
| PlayMode | Failed(Child) | 436 | 433 | **1** | 2 | 0 |

- Compile: the job log and the editmode/playmode logs contain no `error CS`. Both suites loaded and ran, so **unity-compile passed**.
- EditMode went from 1235 to 1228 tests. This is expected: 052 deletes `V3ShimTests.cs` together with the shims.
- The only inconclusive cases are the 2 known ones (`WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw`, `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`), reason "OnGUI was not called in this environment (batch mode without repaint)".
- Failure (code, not environment):

```
Origami.Tests.PlayMode.WorldTests.StoryPropsTests.NewRun_TheDoorLetterLiesInFrontOfTheDoor_NothingElse  Failed
  door letter (−3.0, 0.005, −2.75) x
  Expected: -3.0d +/- 9.9999997473787516E-05d
  But was:  0.0d
at StoryPropsTests.AssertAt (...) Tests/PlayMode/World/StoryPropsTests.cs:47
at StoryPropsTests.NewRun_TheDoorLetterLiesInFrontOfTheDoor_NothingElse () Tests/PlayMode/World/StoryPropsTests.cs:59
```

- Other 052 PlayMode suites passed: StoryPropsTests 5/6, QaStoryScreens052Tests 2/2, WorkshopScreensTests 10/10, SoundBoard* 27/27.

## Verdict
unity-compile = **pass**, unity-editmode = **pass**, unity-playmode = **fail** (BUG-ORIGAMI-052-1, see `Reports/qa/ORIGAMI-052.md`). There are no environment failures.
