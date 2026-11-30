# Review ORIGAMI-054 — v3 T12 보스 밤 연출 (round 2)

- Reviewer: code-reviewer
- Branch: worktree-wf_08a13790-30a-1, base 6d1ddfe. Round 2 reviews 56878ee (fix) and 4fc0321 (task status), after the Orchestrator scope change eb28c8f.
- **Result: APPROVED_WITH_WARNINGS.** B-1 is resolved and the new HUD inset criterion is met. Nothing blocks. The warnings that remain need Orchestrator/doc follow-up.

## Verification run by the reviewer

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-054` | `OK` |
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (Core.Tests 1166/1166; round 1 had 1165, the new test is `GameInfoTests.VersionIsV3`) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` (new `BossHudInsetTests.cs.meta`) |
| `scratchpad/r054/build.sh`: Core, Runtime, PlayMode and Render compiled against the CI player DLLs | core 0 errors, rt 0 errors, pm 0 errors, rd 0 errors |
| Glob/output sanity | The globs point at `wf_08a13790-30a-1/.../{Core,Scripts,Tests/PlayMode,Tests/PlayMode/Render}/**`. `Origami.Runtime.dll` contains `RasterPlate`, `BossInsetRect` and `BossInsetModelId`. `Origami.Tests.PlayMode.dll` contains `BossHudInsetTests` and the "3.0.0" literal. The Core DLL contains the "3.0.0" user string. |

Unity EditMode, PlayMode and build were not run here. They are left to CI (unity-* items).

## Round 1 items

- **B-1 (GameInfo.Version): resolved.**
  - `Core/GameInfo.cs` is now "3.0.0".
  - `RoomLayoutTests.GameInfo_IsVersion2` was renamed to `GameInfo_IsVersion3` and asserts "3.0.0". The file is now in scope (eb28c8f).
  - `GameInfoTests.VersionIsV3` was added.
  - `WorkshopSmokeTests:38` asserts "3.0.0".
  - No other "2.0.0" assertion remains under `Unity/Assets`.
- **W-1 (demand off-screen): addressed by the new AC (boss HUD inset).** See below.
- **W-4: resolved.**
  - `DebugFillDisplay` now calls `DebugFoldAndFinish`, which absorbs the closeBook, take and fold loop.
  - The stray blank line in `RefreshWorkshop` was removed.
  - The debug log changes slightly: the "take=ok" entry is gone and "finish:id=ok" is logged. No test or editor script parses these log entries (grep checked).
- **W-2, W-3, W-5: still open.** They do not block. See the warnings section.

## New criterion: boss HUD demand inset

- **Same outline as the window plate.**
  - `BossView.RasterPlate` rasterises `ModelCatalog.ReferenceState(id)` with the same `Fit` (no rotation) and `Grow` rim as `BuildSilhouette`: plate colour, plus moonlit rim = grown facets minus facets, 3×3 supersampled.
  - Row 0 is the bottom row, which matches the Texture2D/`GUI.DrawTexture` orientation.
  - The texture is rebuilt only when the demand id changes (`_insetTextureId`). The texture is created once and destroyed in the existing cleanup path.
- **Visible only in phase 1.**
  - `BossInsetModelId` is set only when all of these hold: `_bossHud`, `Phase == Demands`, `!IsOver`.
  - It is null under overlays because `_bossHud` is only set with no overlay. The test confirms this with S9 and S10.
  - It is null in phase 2 and in Walking/Seated.
  - It is drawn in OnGUI step 2b only when the id is non-null. On repaint the inset is added to `_hits`, so clicks on it do not reach the table.
- **Layout.**
  - Bottom-right, in the side-button column: 200 wide, about 166 high at 720 GUI height, so y 538–704.
  - The seated buttons end at 448 or higher, even with 8 buttons under a 2-row corner box.
  - The hint width already reserves the right column (`GuiLayout` line 120).
  - The test checks 10 screen sizes against the side buttons, the money block (book open and closed), the book area, and the projected paper AABB in the actual boss fold view with a sheet.
- **Tests (`Tests/PlayMode/Boss/BossHudInsetTests.cs`) are meaningful.**
  - Phase 1 shows plane. The pixels equal `RasterPlate`, and the rim has more than 200 pixels.
  - The inset follows the demand to house with a different picture.
  - It is hidden under S9 and S10.
  - Phase 2: the inset id and texture are null and `ShadowVisible` is false.
  - The inset is not shown in Walking or Seated.
  - `RasterPlate` edge cases are covered.
  - `OnGui_DrawsTheInsetInPhase1` checks the actual draw through `BossInsetDrawCount`. If OnGUI never repaints in batch mode it reports Inconclusive, the same pattern as the known 2 inconclusive tests in ORIGAMI-052 CI. QA should expect possibly one more inconclusive.
- **Diegetic silhouette unchanged.** BossView plate and silhouette code were not modified. Only the static helpers were added.

## Checklist

1. **Spec/AC.** All 5 acceptance criteria are met in code. Unity behaviour is pending CI.
2. **Architecture.** Core changes only a value. `OrigamiGui` → `Runtime.Boss` (`BossView` static helpers) stays inside Runtime, with no cycle into Gameplay.
3. **Boundaries.** OK.
4. **Null and invalid input.** Handled:
   - a null or unknown model id;
   - a `ReferenceState` exception;
   - a size of 0 or less;
   - a degenerate fit with scale 0.
5. **Performance.** Rasterising happens once per demand change: 176×144×9 samples × facets, a few ms at most, 4 times per boss night. No per-frame allocation.
6. **Duplication.** W-4 is removed.
7. **Regression.**
   - The version change touched all 3 assertions.
   - The DebugFillDisplay refactor keeps the same semantics: book closed, take, steps, finish.
   - The inset only exists in boss mode.
8. **Tests.** Sufficient for the changed behaviour.

## Warnings (non-blocking)

- **W-6 DECISIONS row missing for the inset.**
  - Where: `Scripts/UI/OrigamiGui.cs` class doc and `BossHudInsetTests` refer to DECISIONS "보스 HUD 인셋", but `Docs/DECISIONS.md` has no such row in this branch.
  - Impact: the comment points to a decision that is not recorded.
  - Fix: the Orchestrator adds the row (AC 5, review W-1 → HUD inset, phase 1 only, window silhouette stays diegetic). Record W-2 (phase 2: the plate is hidden) at the same time.
- **W-7 `Docs/tech/ARCHITECTURE.md:268` still says `Version` = "2.0.0" (§10 table).**
  - This is outside the developer's scope.
  - Fix: include it in the architect doc-sync task ORIGAMI-056.
- **W-2 (phase 2 plate hidden vs CONTENT §6.10): still open.** Same as W-6: record it in DECISIONS or align CONTENT.
- **W-3 `SoundBoard` classifies crumpled sheets by the Korean text prefix: still open.** Follow-up Core task.
- **W-5 Visual, unverified.**
  - Round 1 concerns remain: the plate/hole gap and the shutter leaves crossing the dragon body.
  - New: check the inset in a boss CI shot as well. Note that `boss_window` looks at the window, so the inset may not be in frame.

## Status

REVIEW → QA (`review=pass`).

---

# Round 3: BUG-ORIGAMI-054-1 fix (c057872)

- Branch: claude/serene-fermat-4bwjlo. This round reviews c057872, after the Orchestrator scope change 8e7bb0b that added `Tests/EditMode/Render/RenderSetupTests.cs`.
- **Result: APPROVED_WITH_WARNINGS.** The fix is correct and minimal, and it does not weaken the test. Warnings W-2, W-3, W-5, W-6 and W-7 from round 2 are still open. There is one new minor warning, W-8.

## Verification run by the reviewer

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py Origami ORIGAMI-054` | `OK` |
| `bash studio/scripts/verify_core.sh Origami` | `== Origami: PASS ==` (Core.Tests 1215/1215) |
| `python3 studio/scripts/check_meta.py Games/Origami/Unity` | `OK` |

Unity EditMode was not run here; CI decides the unity-* items. The developer's note says an extracted copy of the test passes against the CI DLLs, and the old bound reproduces the CI failure. The reviewer did not rerun that.

## Change

`Tests/EditMode/Render/RenderSetupTests.cs` changed by 5 lines (+), 1 line (-), in `ShotPoses_CoverTheFiveViews_WithValidRows`:

- **Bound.** `Is.InRange(1, 7)` → `Is.InRange(1, RuleConstants.BossDay)`.
  - The value comes from a Core constant, as the acceptance criterion prefers.
  - The Render EditMode asmdef already referenced `Origami.Core`, so no asmdef change was needed. Only `using Origami.Core.Economy;` was added.
- **New check 1.** `Day == BossDay` ⇒ the name starts with `boss_`.
- **New check 2.** The name starts with `boss_` ⇒ `Day == BossDay`. This goes further than the criterion: it pins the boss rows to the boss day in both directions.

## Assessment

- **Is the change limited to the boss day?** Yes.
  - Day 13 is now accepted only for `boss_*` rows.
  - Days 0 and below, and days 14 and above, are still rejected.
  - The upper bound also allows days 8..12 for non-boss rows. These are valid v3 work days: `RuleConstants.WorkDays = 12`, "v3 run length: 12 work days ... and the boss night on day 13". The old `7` was the v2 run length, so allowing 8..12 corrects a stale bound. It does not loosen the test.
- **Current data passes.**
  - `ShotPoses.All` has `bed` on day 2, `calendar` on day 4, all other rows on default day 1, and `boss_window` and `boss_dragon` on day 13.
  - Names are ASCII and regex-validated, so `StartsWith` without an explicit `StringComparison` is safe here.
- **Scope.** The only code file in the commit is `RenderSetupTests.cs`, which is in `file_scope`. The task file changes are limited to status and notes.
- **Regression.** None. The change is test-only, and the other assertions are unchanged.

## New warning (non-blocking)

- **W-8: duplicate boss-day constant.**
  - Where: `Scripts/Systems/ShotPoses.cs:95` has `private const int BossDay = 13;`, which duplicates `Origami.Core.Economy.RuleConstants.BossDay`.
  - Impact: if the run length changes, the two values can drift apart. The test would catch the drift (check 2 fails), so the risk is low.
  - Fix: in a later touch of `ShotPoses.cs`, use `RuleConstants.BossDay`. Runtime already references Core. This is optional and was not part of the BUG-054-1 fix.

## Status

REVIEW → QA (`review=pass`). `unity-editmode` still has to be re-verified by a CI `unity` run that includes c057872.
