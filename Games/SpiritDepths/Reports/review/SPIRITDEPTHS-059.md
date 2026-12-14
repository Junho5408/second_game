# Review — SPIRITDEPTHS-059 (연출 WP1b: 입력 규칙 Core + Runtime)

- Reviewer: code-reviewer
- Base: 8da204e → HEAD 3bcbc8e (commits 249e0cf, 2d7fc5d, 3bcbc8e)
- **Result: APPROVED_WITH_WARNINGS** → status QA (verification has `qa`)

## Verification run
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-059` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 3398/3398 (netstandard2.1 / C# 9 build OK) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Full Sim / balance report | not re-run (14 min). The developer reports 50/50 and an identical balance report. Reasoning check: the bot uses only `Move(d)`, never Approach / ThenDescend, and rests only with no visible wild, so (가)/(나) and AwakeWild cannot change its runs. The Travel-arrival change moves only the event order and changes no state. Consistent with the claim. |
| Unity (compile / EditMode / PlayMode / build) | not available here. The developer used an out-of-repo stub harness (346 pass / 4 skip). CI decides. |

## What was checked and found correct
- **R-031 ① step pick-up** (`GameSession.Submit`/`Proceed`/`StepPickUp`/`EnteredCell`): the cell is recorded only for an entered cell (empty cell or swap, not an attack). It is judged at the hero's next command request (HeroTurn only, so a pending choice and a run end exclude it), together with (a) same cell, (b) pile, (c) no visible wild. BagFull leaves only the reject event. It is cleared per Submit/Continue. This matches R-031 ① and F-028 AC-01..08. A swap picks up (R-031 ①, AC-05) — the design wins over IC-19c 1 (doc drift, see below).
- **R-031 ② stairs click**: `IsImmediateDescend` does Descend at once even with a wild in sight (AC-11). Arrival order: `AutoStopped(Arrived)` → `AutoPickUp` → `ArrivalDescend` (no visible wild / run goes on / no choice; BagFull still descends). This matches R-031 ② 1-3, F-028 AC-09/10/12/13/24 and IC-19c 2. The adjacent-stairs case lands inside the Submit result (R15 test).
- **R-031 ③ Approach**: start order NoTarget → adjacent = Move attack path (icebound allowed) → Icebound → NoPath → Move check. Each step checks 1–6 (condition 2 excludes the target) → A TargetLost → adjacent → attack with `_auto = null` and no stop event → 7 NoStep. This matches R-031 ③ and IC-19c 3, and AC-14..18 and AC-25 are tested in Core.
- **R-010 Rest**: reject (가) awake visible wild / (나) visible wild at distance 1. Stop order 1–6 → AwakeWild → RestFull → RestLimit. Matches.
- **Save / enum compatibility**: `CommandKind.Approach` and `AutoStopReason.TargetLost = 12` / `AwakeWild = 13` are appended. Earlier values are unchanged. The automation and pick-up cell are session-only (DS-20). The run save format is unchanged (DATA_STRUCTURE sync 12).
- **Texts**: Texts.Reject EnemyInSight, the LogWriter TargetLost/AwakeWild lines, the stairs hint, the icebound-ally line and guides.json G01/G02/G05/G09/G12 all match CONTENT §12/§16.7 character for character. The ≤ 27-char check is in Core.
- **Rewritten old tests**: QaRunEndAnnouncement now asserts the new order (stop → pick-up → RunEnded last) and keeps every other assertion. BoardInputTests (stairs click now descends), KeyTests (Q now approaches; the no-target case asserts no command and an unchanged fingerprint) and InfoTests (pile moved off the walked row) assert the new rules. None were weakened.
- **Review 057 N-2 / N-3 / N-8, review 058 W-1r**: implemented (3h/SubmitRaw immediate NextTarget, state-only assertions, Notices cleared in OnSubmitted, StopAuto passes the running command → Interrupted stored, ClipTests/ScreenFadeTests fingerprint checks). The weak spots are W-6 and W-7 below.
- **HudTexts.LogText** signature `(session, lines, NoticeBoard)` (058→059 handover R-6): the only caller is HudLayer.cs:142, and no test calls it. `LastSilentReject` is kept, and the tests that use it still compile.
- **F4 ruling**: `Focus(Target.Id ?? LastHeroTargetId)` is sent at once, as the Orchestrator ruled.
- **Performance**: `Targeting.Wilds` runs once per frame (marker refresh) over the visible wilds — negligible.

## Findings

### W-1 (medium) — IC-21m Runtime tests missing for resume / target-forget rules
- Location: `Tests/PlayMode/Board/InputRuleRuntimeTests.cs` (F028_TheChosenTargetIsForgotten… :328, F028_AC22 :374, N8_* :413). `Tests/EditMode/Core/Session/InputRuleTests.cs:593` (F028_AC25).
- Problem: IC-21m (INTERFACE_CONTRACTS:4384) lists for 059 "고른 대상 잊음(층 도착·런 종료·시야 밖·동료됨)" and "이어 가기 넣기·비우기·유지 F-028 AC-22·AC-25". Several of these are not asserted:
  - the AC-25 clause "이어 가기 자리에 `Approach(흙강아지)`가 들어간다". No test reads `Resume.Pending` after an Approach. All resume tests use Travel.
  - TargetLost, NoStep and Rest stops store nothing; an Approach that ends in its attack stores nothing; a basic attack keeps the slot. The pre-review mutations of `ResumeSlot.OnResult`/`Stores` all survived (346/0).
  - the chosen target is forgotten on run end and when it becomes an ally. Only sight loss and floor arrival are tested.
  - F028_AC25 (Core) cannot check the Runtime clause, but it is not named `_Part` and does not point to the test that covers it (CODING_CONVENTION §2 C-01).
- Impact: the code (ResumeSlot.cs:52-77, AttackTarget.Refresh, OnSubmitted) is correct and generic, and the Travel tests exercise it. A regression in the Approach / non-store branches would still go unnoticed.
- Fix (QA pass may add it, Tests/ is QA scope):
  - (a) AC-25 scene via Q or a click → after the WildAdjacent stop, `Resume.Pending.Kind == Approach` and `CreatureId == pup`; then R resends it.
  - (b) After the AC-16 TargetLost, after a NoStep stop, after a Rest stop and after an Approach that ended with its attack: Pending is null. A stored Travel stays after a basic attack. A stored Travel is cleared by a run end.
  - (c) Tab → B, then B becomes an ally (Testing.ApplyAt) → `ChosenId == null`. The run ends → `ChosenId == null`.
  - (d) Rename the Core test to `…_Part` and add a pointer comment.

### W-2 (low) — stairs hint shown on a result that ended the run
- Location: `Scripts/Gameplay/InputRouter.cs` ShowNotice (`arrivedAtStairs` / `steppedOnStairs`). The step-4 RunEnded branch never clears `Notices`.
- Problem: GAME_RULES R-031 ② says "내려가지 않았고 **런이 끝나지 않았으면** 화면은 '계단에 도착' 안내를 보인다". Neither condition checks `EventKind.RunEnded`. Two results can reach this:
  - `Travel(stairs, descend)` arrives with an item and the hero dies of light-out during the pick-up advance (the same event shape as QaRunEndAnnouncementTests);
  - a key step onto the stairs and a hunting wild kills the hero in that same result.
  In both, "계단이에요. Enter 키로 내려가요." becomes the newest log line on the run-end step.
- Impact: cosmetic, rare. It breaks a stated rule. IC-21d :4102 also leaves out the exclusion, so the code follows the contract literally.
- Fix: add `&& !HasEvent(r, EventKind.RunEnded)` to both conditions (or return early on RunEnded), plus a test asserting `Notices.Current == null`. The fix is in Scripts/, outside QA's scope, so the Orchestrator should add it to a follow-up developer task (e.g. bundle with 067) or a small fix task. The IC-21d text also needs the exclusion (see below).

### W-3 (low) — "rejected resume is never quiet" test cannot fail
- Location: `InputRuleRuntimeTests.cs:476` (F028_ARejectedResumeShowsItsReasonAndEmptiesTheSlot). `InputRouter.cs` `_resumeSend` guards in Send and ShowNotice.
- Problem: the test fabricates `Travel(hero's own cell)` → NoPath. `IsSilentReject` is false for that cell anyway, so removing both `!_resumeSend` guards still passes (pre-review mutation 22/0).
- Severity lowered from the pre-review's medium. A stored Travel destination was validated as a known, non-wall cell. Memory never shrinks on a floor, a floor change empties the slot, and an Approach is never a silent reject. So in play the override is close to unreachable; the reason line itself is tested.
- Fix: store a command IsSilentReject treats as silent (e.g. `Travel((0,2))`, a wall, through the same `Resume.OnResult` setup). Then assert the reason line, IsReject, one sfx_reject and an empty slot, and check that the test fails without `_resumeSend`.

### W-4 (low) — R-031 ① (d) pending-choice half and TargetLost sub-cases untested
- Location: `InputRuleTests.cs:227` (R031_1_d covers only the run end) and `:479` (AC-16 covers only sight loss).
- Problem: IC-19f asks for each of (a)–(d) to be false. No test steps onto an item while a learn or item choice is pending. The guard in StepPickUp is redundant behind `stop == HeroTurn`, so removing both goes unnoticed. TargetLost by fainting or by becoming an ally mid-Approach is not exercised.
- Fix: two Core tests. (a) A step that leaves a learn choice pending → no ItemPickedUp, the pile stays. (b) The Approach target becomes Ally or reaches HP 0 via ApplyAt → `AutoStopped(TargetLost)` and one "노리던 정령을 놓쳐서 멈췄다." line.

### W-5 (low) — AC-07 teleport test does not separate R-031 ① (a)
- Location: `InputRuleTests.cs:201`. `GameSession.StepPickUp` `w.Hero.Pos != cell`.
- Problem: the warp lands on an empty cell, so a mutant that picks up "where the hero now stands" passes (pre-review mutation 63/0).
- Fix: also put a pile on the warp destination (or on every other floor cell) and assert it stays and the bag is empty.

### W-6 (low) — N-2 "during a playback" half conditional
- Location: `InputRuleRuntimeTests.cs:671-677`.
- Problem: `bool playing = app.IsPlaying; … if (playing) Assert…` — in Unity the playback half may silently not run.
- Fix: `Assert.IsTrue(playing, "premise: a playback runs")` and assert unconditionally.

### W-7 (low) — W-1r assert in FxKitTests never executes
- Location: `Tests/PlayMode/Systems/FxKitTests.cs:214-229`.
- Problem: `AppRig.Boot()` ends on the title with no session, so `running` is null and the guarded fingerprint assert is skipped. No FxKit test runs a session, so W-1r has nothing to apply to there, but the comment claims a check.
- Fix: attach a scenario before `AppSettings.Apply` and assert unconditionally, or remove the guarded line and comment.

### W-8 (low) — router TrySkill preferred-target path untested
- Location: `InputRouter.cs` Execute `cursor.TrySkill(slot, Target.Id)`.
- Problem: AC21_d presses `1`, which CursorWindow handles through `BeginAim(slot, PreferredTarget())`. The SubmitRaw/HUD-button path is never reached; the pre-review mutation `TrySkill(slot, null)` survived.
- Fix: after Tab → B, `Router.SubmitRaw(RawInput.OfAction(KeyAction.Skill1))` → `cursor.Cell == B's cell`.

### Pre-review findings dropped or merged
- contract-1 and tests-unity-1 → merged into W-1. Part (4) of contract-1 (distance-1 click / Q at Runtime) is not an IC-21m item, and the mapper code is a two-line `TryBetween`. I kept it only as an optional addition, not a finding.
- contract-2 and correctness-1 → merged into W-2.
- tests-unity-2 → W-3, lowered to low (reason above).
- contract-4 → no code finding; moved to the "계약 갱신 필요" section.

## 계약 갱신 필요 (architect, next contract sync)
1. **IC-19c 1**: "공격·자리 바꾸기·거부된 걸음은 들어선 칸이 없으므로 줍기도 없다" contradicts R-031 ① and F-028 AC-05. A swap enters the cell and picks up; the code follows the design.
2. **IC-19c 2 / IC-09c**: the order `AutoStopped(Arrived)` → arrival pick-up now applies to **plain** `Travel` too (before 059 the pick-up came first). Only the event order changed; state, time and Sim are unchanged. "지금 그대로" is no longer accurate.
3. **IC-21d :4097 / :4121**: `Focus` → `BeginFocus(Target.Id)` should read "F4 outside the cursor = `Focus(Target.Id ?? LastHeroTargetId)` at once" (Orchestrator ruling for 059).
4. **IC-21d :4102 stairs hint**: add "and the result has no RunEnded" (R-031 ②) — together with the W-2 code fix.
5. Public members added beyond the contract (no existing IC signature that later tasks rely on was changed — `HudTexts.LogText` is the planned R-6 handover, `CursorWindow.BeginAim(slot, int? preferredId = null)` is source-compatible):
   - `InputRouter.AutoCommand`, `InputRouter.NextTargetNow(World)`, `InputRouter.IceboundAllyLine`, `InputRouter.StairsHintText`
   - `NoticeBoard.IsReject`, `NoticeBoard.Version`
   - `MovementRules.IsIcebound(Creature)` (Core, public)
   - `Texts.RejectMaxLength` (Core, public)
   - `BoardView`: `TargetMarkerId`, `TargetMarkerGap`, `TargetMarkerCenter`, `Marker*` constants (check against P-57 naming)
   - `Command.ToString` forms `"Travel((x,y),descend)"` and `"Approach(#n)"` (IC-19a log-form list)

## Completion
Task: SPIRITDEPTHS-059   Status: QA
Result: APPROVED_WITH_WARNINGS (W-1 medium; W-2..W-8 low). No blocking defect; W-2 needs a small Scripts fix in a follow-up task.
