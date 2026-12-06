# Review — SPIRITDEPTHS-048 (기획 정리: 포기 기록 조건·가이드 알림 위치·GAME_DESIGN 표기)

**Result: APPROVED_WITH_WARNINGS**

- Base: `69d3209` → HEAD `90d7227` (commits `a966396`, `90d7227`)
- Changed: `Docs/design/{GAME_RULES,FEATURE_SPECS,GAME_DESIGN,CONTENT_SPECS}.md`, task file (status/notes only)

## Checks run
| Command | Result |
|---|---|
| `check_scope.py SpiritDepths SPIRITDEPTHS-048` | OK |
| `verify_core.sh SpiritDepths` | PASS (3227/3227) |
| `check_meta.py Games/SpiritDepths/Unity` | OK |

An independent checker also ran an AC-11 probe on a scratch copy (finished run edited to "victory", floor 3, Wins=1).
Continue fails with records unchanged and the save kept. New run leaves records unchanged, replaces the save and starts on floor 1.
When `NewRun` was mutated to record every decodable save, the probe and the W9 tests failed, so AC-11 is enforceable.

## Acceptance criteria
1. **GAME_RULES R-028 "포기" (item 1)**: the conditions match `GameHost.ResumeProblem` and `TryResume`
   (`Core/Session/GameHost.cs:156-209`):
   - the run has already ended;
   - the hero's next turn is more than 64 turns away;
   - the hero has more than 64 forced waits;
   - `FromWorld` or `Start` throws an exception;
   - the run ends during `Start`.

   They also match ARCHITECTURE AD-57 ②–④. A save that does not decode is deleted without a record (AD-54 ④).
   Continue records nothing, including the win or loss of an ended run (AD-57 ③).
   The "새 런 확인 시점" text explains that an edited v1 save still opens the confirm modal until a continue has been tried.
   This matches `Probe`, which does not decode (AD-54 ④), and ARCHITECTURE §9.
   After a failed continue there is no modal (AD-55). Pass.
2. **F-021 toast placement (item 2)**: the guide toast sits in the left HUD column, under the XP bar and above the log.
   The F-022 cursor hint sits below it. The F-024 HUD line and CONTENT §12 agree.
   The stated rationale is that the toast must not block input, and the top-centre spot is used by the boss bar (F-018 AC-14).
   It is consistent with the P15 layout and with review 017 R-8. Nothing in IC-18 contradicts it. AC-07 [Unity] was added. Pass.
3. **GAME_DESIGN:59 (item 3)**: the `(SPIRITDEPTHS-043)` tag now sits on the start-bag clause (review 043 W-A). Pass.
4. **Contradiction search (item 4)**: I grepped `Docs/design` for "포기".
   All remaining hits (GAME_RULES 483-484; FEATURE_SPECS 442, 450, 453, 455; GAME_DESIGN 93) agree with AD-54, AD-55 and AD-57.
   The R-004 note matches AD-58 and IC-07 `IsPartyVisible`.
   No other number or rule changed. Pass.

The next tasks can implement and test these docs without guessing. Every input has a defined result
(an undecodable save, a decodable save that `TryResume` refuses, a resumable save, and the path after a failed continue).

## Warnings (non-blocking)

### W-1 — AC-12 example differs from the merged test
- **Where:** `FEATURE_SPECS.md` F-019 AC-12 ("예: 모르는 아이템 ID").
- **Problem:** the AC-12 example is an unknown item id.
  The merged PlayMode test `ScreenFlowTests.AD55_AfterAFailedContinueAStarterStartsWithoutTheAbandonConfirm` uses an unknown **species** id (`no_such_species`).
  It also covers an edited finished run ("victory").
  Both ids are rejected by `WorldDecoder` (lines 840 and 854), and AD-55 uses the same "모르는 아이템 Id" example, so the behaviour is the same.
- **Impact:** small traceability gap only. A reader looking for the AC-12 test will not find an item-id case.
- **Fix:** in a later design cleanup, write "모르는 생물·아이템 ID".
  Optionally mention the second input (an edited finished run), as AD-55 does.

### W-2 — new criteria AC-07 (F-021) and AC-11 (F-019) have no direct test yet
- **Where:** F-021 AC-07 [Unity] and F-019 AC-11 [Core].
- **Problem (AC-07):** `InfoTests.R8_TheToastCursorHintAndTooltipBlockNoBoardInput` covers a free board area and a left click at the rig's default size.
  It does not cover 1920×1080 or 1280×720, whether the text is clipped, or right-click inspection.
  The longest guide text (G01, about 67 characters) probably fits the roughly 264×100 px text area at 1280×720, but CI has not verified that.
- **Problem (AC-11):** the existing W9 test does not assert floor 3, Recent, Wins on the continue path, or floor 1 after the new run.
  The behaviour was confirmed only by the scratch probe.
- **Impact:** a doc task correctly adds no tests, but these criteria are not covered until a test task adds them.
- **Fix:** the Orchestrator should add a test item for each, for example in SPIRITDEPTHS-047 or a new qa-engineer task:
  - an AC-11 Core test (records unchanged on both paths, save kept or replaced, new run on floor 1);
  - an AC-07 PlayMode test at both resolutions (toast rect inside the column, text not clipped, left and right board clicks unchanged while the toast is up).

## Status
Verification is `review` only → **COMPLETED**.
