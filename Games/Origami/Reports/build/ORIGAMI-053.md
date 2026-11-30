# Build / CI verification ORIGAMI-053

## Run 46384796176 (head 0b65bbc)

- URL: https://github.com/Junho5408/second_game/actions/runs/46384796176 (event push, branch `claude/serene-fermat-4bwjlo`, head `0b65bbc36cc9230ad1832b244f3b685c8d25c9c9`), status completed, conclusion **success**.
- Coverage: `git merge-base --is-ancestor <c> 0b65bbc` is true for every ORIGAMI-053 commit: `920e466` (implementation), `9c5b96d`, `8512e43` (review), `228dba2`, `26bc5c5` (AudioSetTests v3 update) and `0b65bbc`.
- Jobs:

| Job | Id | Conclusion |
|---|---|---|
| detect | 141732311271 | success |
| unity (Origami) | 141732370235 | success |
| skipped | 141732372875 | skipped (secrets present; expected) |
| screenshots (Origami) | 141737320582 | success |

## Artifacts

| Name | Id | Size (B) |
|---|---|---|
| `Origami-test-results` | 15360084395 | 155720 |
| `Origami-windows-build` | 15360059842 | 45460986 |
| `Origami-editor-shots` | 15361165644 | 10790811 |
| `Origami-screenshots` | 15361545527 | 37120237 |

## Results (parsed from `Origami-test-results`: playmode-results.xml, editmode-results.xml)

| Suite | Result | Total | Passed | Failed | Inconclusive | Skipped |
|---|---|---|---|---|---|---|
| PlayMode | Passed | 418 | 416 | 0 | 2 | 0 |
| EditMode | Passed | 1235 | 1235 | 0 | 0 | 0 |

- The only non-passed PlayMode cases are the 2 known inconclusive ones:
  `WorkshopSmokeTests.OnGui_DrawsTheBookWithBookPanelDraw` and `WorkshopSmokeTests.OnGui_DrawsTheCentreDotWhileWalking_WithoutErrors`.
- `Origami.Tests.PlayMode.AudioSet.AudioSetTests`: 35/35 passed, including
  `ListHas17IdsAnd31Files`, `FolderHoldsExactlyTheSetWithinBudget`, `EveryFileIsCreditedAsCc0`, `LoopsAreSeamless`,
  `LoopLoadsMonoAtLeast10Seconds` x2, and `OneShotLoadsMonoInRange` x29, among them `hit_1`, `hit_2` and `lamp_out_1`.
- Windows build: produced (artifact `Origami-windows-build`, id 15360059842).

## Verdict
unity-playmode = **pass**. BUG-ORIGAMI-053-1 is verified fixed in CI.
