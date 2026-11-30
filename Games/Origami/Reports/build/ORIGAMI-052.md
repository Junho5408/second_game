# Build / CI verification ORIGAMI-052

## Run 46389429342 (head 8ed1c18)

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
