# Review ORIGAMI-052 (round 5): BUG-ORIGAMI-052-1 fix (door letter container position)

**Result: APPROVED_WITH_WARNINGS**

Base `881051d`. Commits reviewed this round: `25004b6` (fix: `StoryPropsView.cs`) and `c1aedaa` (task file → REVIEW).
Branch `claude/serene-fermat-4bwjlo`. Input: `Reports/qa/ORIGAMI-052.md` BUG-ORIGAMI-052-1 (CI run 46389429342, PlayMode
`StoryPropsTests.NewRun_TheDoorLetterLiesInFrontOfTheDoor_NothingElse` got `PartPosition("letter") = (0,0,0)`).
Earlier rounds 1–4 (APPROVED_WITH_WARNINGS r4) still apply to the rest of the task.

## Verification (round 5, run by the reviewer)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-052` | OK |
| `git diff d3b6b2d HEAD --stat` (since the QA FIX_REQUIRED commit) | only `Scripts/World/StoryPropsView.cs` (+5/−3) and `Tasks/ORIGAMI-052.json` (status/agent/notes). `Tests/PlayMode/World/StoryPropsTests.cs` is unchanged. |
| `bash studio/scripts/verify_core.sh Origami` | PASS, 1165/1165 |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | OK |
| Local compile of Core, Runtime and PlayMode tests against the CI player DLLs | 0 errors, 0 warnings for all three (see the note below) |

Note on the compile check: `scratchpad/c052/build.sh` as written still compiles
`/home/user/second_game/.claude/worktrees/wf_8aeee9df-5eb-1/...`, and that worktree no longer exists. The wildcard
`Compile Include` therefore matches no files, so its "0 Error(s)" for rt/pm proves nothing (the developer's note
"Local Runtime+PlayMode compile vs CI DLLs 0 errors" probably comes from this run). The reviewer copied the three projects
to `scratchpad/rv052/`, pointed them at the main tree `/home/user/second_game`, and rebuilt them. Result: 0 errors.
`Origami.Runtime.dll` contains `StoryPropsView` and `Origami.Tests.PlayMode.dll` contains `StoryPropsTests`. This is still an
approximation (Editor/TestRunner stubs, `Render/` excluded), and CI is authoritative.

## Fix check (BUG-ORIGAMI-052-1)

- `StoryPropsView.cs:248-249`: `_letter` is parented with `SetParent(transform, false)`, and then
  `localPosition = LetterCentre` (−3.0, 0.005, −2.75). `PartPosition("letter")` returns `_letter.transform.position` (:108),
  so it now equals the view root's position plus LetterCentre. In the test the view root is at the origin, which gives
  exactly the expected value. This is the same pattern as `_oil`/`OilBottom` (:269-276), which already passes CI.
- The world positions of the parts are unchanged. `RoomKit.Part` (`Systems/RoomKit.cs:62-75`) sets `localPosition` under the given
  parent, with identity local rotation, and `_letter` has identity rotation and unit scale. Before the fix: parent at 0, children at
  `LetterCentre + offset`. After the fix: parent at LetterCentre, children at `offset`. The resulting world positions are the same:
  paper = LetterCentre, fold = LetterCentre + (0, t/2+0.0005, −0.12·h), seal = LetterCentre + (0, t/2, 0). Mesh sizes,
  materials, `NoShadow`, the seal's tile/segment arguments and the visibility (`SetActive`) are unchanged. `MeshFactory.Box/Cylinder`
  get no position argument, so the UVs do not change.
- Other parts were not touched: receipt, scale and oilCard are single objects created at their own centres (they already pass CI).
- Test unchanged, as the QA report required.

## Findings

No new defects in the fix.

### Open warnings (carried from round 4, non-blocking, Orchestrator follow-ups)
- W-2: the quota emphasis keys on the "빚 " text prefix. A proper fix needs a Core GameTexts contract change.
- W-3 remainder: the Runtime-only labels ("편지", "밤손님", "영수증 · Q원") and the C-394 "등불 기름 100" wording need a doc decision.
- W-4: `Tests/EditMode/Core/Game/ShimAssert.cs` is unused. There is a stale `Core/Book/BookPage.cs` comment, and INTERFACE_CONTRACTS still has shim rows.
- W-5: `Scripts/Audio/README.md` line 11 does not mention the S1 `paper_unfold` on boot or new run.
- W-6 (new, tooling, not code): `scratchpad/c052/build.sh` points at a worktree that no longer exists and reports a false
  "0 Error(s)". QA should use a copy that points at the current tree (as in `scratchpad/rv052/`), or rely on CI.

## Resolution
APPROVED_WITH_WARNINGS, so the task moves to QA. unity-playmode has to be re-run in CI (a `unity` run with job `unity (Origami)`
whose head contains `25004b6`).
