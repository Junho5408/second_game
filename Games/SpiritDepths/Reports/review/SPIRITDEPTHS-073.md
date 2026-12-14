# Review: SPIRITDEPTHS-073: 063 후속 시험 보강 (클립 세트 완비·클립 색 규칙·전 종 투어 장면·대체 경로 시험 전제) + 리뷰 062 W-9

- Reviewer: code-reviewer (round 2, re-review after fix round 1)
- Base: 3132a1b → HEAD 6ec9d34 (impl fba260c, fix 14a2c9b)
- **Result: APPROVED_WITH_WARNINGS**. F-1 is resolved. W-1 to W-3 (contract and design sync, outside 073's scope) are still open, and there is one new low-severity warning (W-4).

## 이력
- **Round 1 (0a3d7c4): CHANGES_REQUESTED.** F-1 (medium): `P15_AC05_TheGeneratedSquash` measured the shipped clip-less clodpup, whose opaque span is 13 to 14 rows, with a ±1 ap tolerance. Squashes of 70, 75 and 80 % all passed. W-1 to W-3 were contract and design sync items. Every other item (1)–(5), the ShotTour `HoldsClips` fix and the W-9 defeat-banner fix passed. The details are in git history (`git show 0a3d7c4:Games/SpiritDepths/Reports/review/SPIRITDEPTHS-073.md`).
- **Round 2 (this report):** this review checks the fix commit 14a2c9b.

## 검증 (round 2)

| 명령 | 결과 |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-073` | OK |
| `verify_core.sh SpiritDepths` | PASS 3515/3515 |
| `check_meta.py Games/SpiritDepths/Unity` | OK (no new files) |
| `git diff 0a3d7c4 HEAD --stat` | 4 files changed: `ClipTests.cs`, `FxRig.cs`, `HpBarFaintTests.cs` and the task file. All of them are in `Tests/PlayMode/Board/` scope. |
| Arithmetic replay of `SpriteBank.Squash` (`nh = Round(h·p/100)`, same canvas, bottom fixed) on a 16-row picture whose rows are all opaque | 75 % → 12, 50 % → 8. The mutants give 70 % → 11, 80 % → 13, 45 % → 7 and 55 % → 9, so every mutant misses the exact assertion (delta 0). |
| Name-clash scan (type names declared in more than one namespace imported by `FxRig.cs`, `HpBarFaintTests.cs` or `ClipTests.cs`) | none. `FxRig` reaches `UnityEngine.Resources` and `TextAsset` by their full names, and `Core.Json` types do not clash with `UnityEngine`. |
| Unity | not available here. PlayMode results come from the `unity-*` CI items. |

## Round 1 required item: status

| Item | Required fix | Status |
|---|---|---|
| F-1 `HpBarFaintTests.P15_AC05_TheGeneratedSquash` | Run the test on a synthetic full-height clip-less picture and assert exact heights of 12 and 8 ap, or compare pixel-exactly. Add break-the-fix evidence. | **Resolved.** `FullHeightClodpupArt` replaces `creature_clodpup` with two 16×16 frames whose rows are all opaque (outline `k`, body `n` or `N`). All three characters are in the `creatures.json` palette, and the sprite has the same `id/w/h/frames` shape as the shipped entry, with no `fps`/`seq` and no `_faint`. New premises check: a 2-frame picture, `Height == 16`, no faint clip, the clodpup is the creature that faints, and `DrawnHeightAp == 16` at the start of the faint. The test then asserts exact literals: `12` at 0.15 s and `8` at 0.25 s, with no tolerance. The white flash windows make pixels white, not transparent, so they do not change the opaque-row span. The task note reports these mutations as failing: 75→70/80, 50→45/55, no squash, and both premises. My arithmetic replay agrees. `AssertRulesUnchanged` is still in place. |

The fix also extracts the duplicated art-library rewrite into `FxRig.ClipLessArtWith(db, edit)` and `FxRig.BootWithArt(art)`, and `FxRig.Start` gains an `art:` parameter. `ClipTests.DefaultIdleArt` and `BootDefaultIdle` now use these helpers and behave as before: they drop the DS-33 ids and strip `fps`/`seq` from creature pictures. The helpers throw `ArgumentNullException` on null arguments, and an edit callback that returns null drops that sprite.

## Checker findings: disposition
- **"W-1..W-3 (carried over)"**: confirmed. `Docs/` did not change in the fix, and those files are outside 073's `file_scope`. The task note "fix round 1" routes them to the next contract and design sync. They are kept as warnings and do not block this task.

## Findings (warnings)

### W-1 (low, contract sync, architect): public additions beyond IC-18. Unchanged from round 1.
- `ShotPose.HoldsClips` (ShotPose.cs:22), `public static string ShotTour.PreparePose(GameApp, ShotPose)` (ShotTour.cs:163) and 062's `KeepsStage` are not listed in IC-18. IC-21j does not state the rule for scene authors. ARCHITECTURE §14.4 has no row for 073.

### W-2 (low, design and contract sync): the `creature_clips_all` scene is missing from PRESENTATION §0.4 and IC-21j. Unchanged.
- `BoardPoses.cs:28,47`. The code is correct. The screenshot eye check has no design row to compare against.

### W-3 (low, design gap → game-designer + DECISIONS): the defeat start ends a boss banner with no fade. Unchanged.
- `TransitionDirector.cs:577-580` follows the task AC. P-22 rule 1, the P-23 0.00 row, IC-21i and AD-85 do not state the rule yet. PRESENTATION line 695 (the 0.20 s fade of the old banner) can be read as contradicting it.

### W-4 (low, new, test-helper duplication): `FxRig.ClipLessArtWith` duplicates `ShippedArt.ClipLess`
- **Location:** `Tests/PlayMode/Board/FxRig.cs` (`ClipLessArtWith`) and `Tests/PlayMode/Systems/ShippedArt.cs:19-69` (`ClipLess`, `Without`, `BootClipLess`).
- **Problem:** `ClipLessArtWith(db, s => s)` builds the same library as `ShippedArt.ClipLess(db)`, and `BootWithArt` repeats the steps of `BootClipLess`. `ShippedArt.cs` is outside 073's scope, so the developer could not fold the two together.
- **Impact:** If the rule for dropping DS-33 ids changes, both copies must be updated or the clip-less tests will drift apart. Nothing breaks today.
- **Fix:** In a later test task that owns `Tests/PlayMode/Systems/`, make `ShippedArt.ClipLess` delegate to one shared helper, or move the helper to `ShippedArt` and use it from `FxRig`.

## 계약 갱신 필요 (Orchestrator → architect / game-designer)
1. **IC-18 `ShotPose`:** add `public bool KeepsStage` (062) and `public bool HoldsClips` (073), with their tour semantics. `HoldsClips` means: no `FinishAll` after Prepare, the fader still settles, the app clock runs, and the Prepare must call FinishAll itself before it holds clips.
2. **IC-18 `ShotTour`:** add `public static string PreparePose(GameApp app, ShotPose pose)`. The order is Prepare, then fade settle (≤ `SettleFrames`) unless KeepsStage, then one `InputFrame.Empty` frame, then FinishAll unless KeepsStage or HoldsClips, then `Ui.Refresh`, and it returns `DescribeState`. It throws `InvalidOperationException` when app or Services is null and `ArgumentNullException` when pose is null. Update the `Begin` text to match.
3. **IC-21j:** add the `creature_clips_all` row (073, `Scripts/Gameplay/BoardPoses.cs`) and the scene-author rule from item 1. **PRESENTATION §0.4:** add a `creature_clips_all` row: 13×13 known room, Z = 2, 17 pictures, attack frame 1 in the top half and faint last frame in the bottom half, facing right (P-17 AC-05 / 063 AC-2, task 073).
4. **P-22 rule 1 / P-23 0.00 row (game-designer):** at the defeat start, a leftover boss banner (shown or queued) ends on that frame with no fade, and small notifies stay until the result screen. Then sync IC-21i (defeat bullet), the IC `Banner.EndNow` comment ("also at the P-23 defeat start, 073") and AD-85, and record the rule in DECISIONS.
5. **ARCHITECTURE §14.4:** add a SPIRITDEPTHS-073 row.
6. **Test-helper cleanup:** handle W-4 in the next task that owns `Tests/PlayMode/Systems/`.

## Next
The task has `unity-compile/editmode/playmode/build` items and no `qa`, so it goes to **AWAITING_UNITY**. The CI screenshots job must render the `creature_clips_all` pose, which is task AC-2.
