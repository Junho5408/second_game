# QA: SPIRITDEPTHS-059 — 연출 WP1b: 입력 규칙 변경 (Core + Runtime)

- Agent: qa-engineer. Independent pass after review APPROVED_WITH_WARNINGS (`Reports/review/SPIRITDEPTHS-059.md`).
- Branch: `worktree-agent-ae90e7f3748cade41`. Base 8da204e → HEAD eecba98 (commits 249e0cf, 2d7fc5d, 3bcbc8e, review eecba98).
- Inputs: AGENTS.md, task file, GAME_RULES R-031 / R-010, FEATURE_SPECS F-016 AC-14..17, F-027, F-028, CONTENT §16.7,
  INTERFACE_CONTRACTS IC-19c/e/f/g, IC-21d, IC-21m (059 row), `git diff 8da204e HEAD`.
- **Verdict: PASS → AWAITING_UNITY** (`qa=pass`). No acceptance criterion fails and no Critical/High bug was found.
  - Known W-2 (stairs hint on a run-ending result) is assigned to 060 and is not filed here.
  - One **Low** defect is filed: BUG-059-1, a rejected new Travel/Approach empties the resume slot. The design and the
    contract disagree on it, so it needs a ruling (§4).
- Production code: unchanged. Only `Tests/` files and this report were written.

## 1. Acceptance criteria

| # | Criterion | Result | Evidence |
|---|---|---|---|
| 1 | Every changed rule AC has a Core test failing without it | PASS | Developer tests (InputRuleTests, RegenAndRestTests, TargetingTests, CommandTravelApproachTests). QA closed the review gaps W-4/W-5 with tests that fail on their mutants (§3). |
| 2 | Save compatibility | PASS | `git diff 8da204e HEAD -- Core/Save Core/State` is empty: the run/profile codecs are unchanged. `CommandKind.Approach` and `AutoStopReason.TargetLost = 12` / `AwakeWild = 13` are appended, and neither enum is serialized (`grep CommandKind\|AutoStopReason Core/Save Core/State/WorldJson.cs` → none). The Approach target and step pick-up cell are session-only (AD72 test). All save/load tests in verify_core pass. |
| 3 | Full Sim green; balance deltas listed | PASS | `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` re-run by QA (§5). The balance table matches the base (§5). |
| 4 | F-016 AC-17 text; every RejectReason ≤ 27 chars | PASS | `Texts.cs:47` is exactly "적이 깨어 있거나 바로 옆에 있어서 쉴 수 없다.". Covered by `F016_AC17_TheRestRejectText` and `F016_AC17_EveryRejectTextFitsTheLimit`. The Runtime icebound-ally line ≤ 27 is in `F027_AC10c_AC11_IceboundLines`. |
| 5 | N-2: NextTarget from the danger tag / SubmitRaw is applied at once, never buffered | PASS | `N2_NextTargetThroughSubmitRawIsImmediateAndNeverBuffered`. The playback half is now unconditional (W-6, §2). Mutant P15 is detected. |
| 6 | N-3: F-028 AC-21..26 and P-57 asserted through state only | PASS | Router.Target / Resume / Notices / CameraRig.Looking / BoardView.TargetMarkerId in InputRuleRuntimeTests and the new QA PlayMode tests. Tag visibility is left to 067, zoom step 3 to 068. |
| 7 | N-8: Notices cleared in OnSubmitted; a 3d StopAuto stores Interrupted | PASS | `N8_TheWindowPathClearsAStaleNotice`, `N8_AnInterruptedTravelIsStored(false/true)`. Interrupted Rest/Approach are covered by the QA tests (§2). |
| 8 | 058 W-1r: 7 ClipTests, ScreenFadeTests and session-running FxKit tests end with the rules-unchanged check | PASS (after QA W-7 fix) | The 7 named ClipTests each contain AssertRulesUnchanged/Fingerprint, and ScreenFadeTests has 7 such checks. The FxKit check never ran (W-7). QA now attaches a session, so it always runs and catches mutant P14. |

Unity verification items (unity-compile / editmode / playmode / build) are pending CI. Nothing here claims Unity behaviour.
The PlayMode results below come from the out-of-repo stand-in harness, which was not committed.

## 2. Tests added / changed by QA

New files:
- `Tests/EditMode/Core/Qa/Qa059InputRuleTests.cs` (+ .meta) — 7 Core cases:
  - `R031_1_d_NoPickUpWhileALearnChoiceIsPending` (W-4): the step itself leaves a learn choice pending (session rules + real
    PickUp handler + growth fake + an enter listener). Result: no pick-up, no reject, the pile stays, hero NextTime 1.0. A
    control without the choice does pick up.
  - `F028_AC16_TargetLostWhenTheTargetFaintsOrBecomesAnAllyMidApproach("fainted"|"hp0"|"ally")` (W-4): one AutoStopped
    (TargetLost) and the CONTENT §16.7 line once. No step, no time, and the new ally is neither attacked nor swapped.
  - `F028_AC16_TargetKnockedOutByAnAllyIsTargetLost`: the same condition A played by the rules. A Fight-mode ally knocks the
    target out after the hero's first step.
  - `F028_AC07_a_TheWarpLandsOnAnotherPileAndStillNothingIsPickedUp` (W-5): dew on every floor cell, so the warp always lands
    on a pile. Nothing is picked up.
  - `F028_StairsClickSwapsWithAnAllyOnTheStairsAndDescends`: F-028 edge "동료가 계단 위(자리 바꾸고 내려감)".
- `Tests/PlayMode/Board/Qa059InputRuleRuntimeTests.cs` (+ .meta) — 13 PlayMode cases:
  - `F028_AC25_AnApproachStoppedByCondition2IsStoredAndRResendsIt` (W-1 a): click → Approach. After the WildAdjacent stop,
    `Resume.Pending` is the same `Approach(clodpup)`. R resends it (stored again at (3,2)). The next R ends with the attack and
    stores nothing.
  - `F028_ATargetLostApproachStoresNothing` (W-1 b): a scared staticfluff flees out of sight → TargetLost → slot empty.
  - `F028_ANoStepTravelStoresNothing` (W-1 b): icebound ally in a corridor → NoStep → slot empty.
  - `F028_ARestNeitherStoresNorClearsTheSlot` (W-1 b): an interrupted Rest (Interrupted is resumable for Travel) and a finished
    Rest both keep the stored Travel.
  - `F028_AStoredTravelSurvivesABasicAttack` (W-1 b).
  - `F028_AStoredTravelIsClearedByAFloorArrival` (W-1 b): the AC-22 Travel stops on stairs at (5,2), then Enter.
  - `F028_ARunEndClearsTheStoredTravelAndForgetsTheChosenTarget` (W-1 b, c): the hero (HP 1) is knocked out by a spawned hunter.
  - `F028_TheChosenTargetIsForgottenWhenItBecomesAnAlly` (W-1 c): Tab → B, then the ribbon from the bag window (Roll 1)
    recruits B → `ChosenId == null`, `Id ==` A.
  - `F028_ARejectedResumeIsNeverQuietEvenForAWallTravel` (W-3): `Travel((0,2))` (a known wall) is stored through
    `Resume.OnResult` with a real Interrupted result. Premise: `IsSilentReject` is true for that rejection. R still shows the
    reason line (IsReject), plays one sfx_reject, empties the slot, and changes no state.
    - In play a stored Travel cannot become a silent reject: its destination was a known non-wall cell, memory never
      shrinks, and a floor change empties the slot. That is why the stored command is injected.
  - `F028_AC21_d_TheRouterSkillPathAimsAtTheAttackTarget(action|button, tab)` (W-8): `SubmitRaw(Skill1)` and
    `SubmitRaw(OfButton("hud-move-1"))` open the aim on the chosen B, or on A with no Tab.
  - `F028_ADistance1WildClickAndQGiveMoveWithPickUp` (optional W-1 item): a diagonal distance-1 wild → `Move(NE, pickup)` for a
    click and for Q.

Changed:
- `Tests/PlayMode/Board/InputRuleRuntimeTests.cs` `N2_…` (W-6): asserts `IsPlaying` and `!InputReady` first. The "never buffered"
  assert is now unconditional.
- `Tests/PlayMode/Systems/FxKitTests.cs` `IC21e_AppSettingsApplyReachesEveryService` (W-7): attaches a run before
  `AppSettings.Apply`. The fingerprint check is now unconditional.
- `Tests/EditMode/Core/Session/InputRuleTests.cs` (W-1 d): renamed `F028_AC25_…` → `F028_AC25_Part_…`, with a pointer comment
  to the PlayMode test that covers the Runtime clause (C-01).

## 3. Break-the-fix evidence (each mutant applied alone to production code, then reverted; `git status` clean of production files afterwards)

Core (`dotnet test Core.Tests --filter "Qa059|InputRuleTests"`, 37 tests):

| Mutant | Detected by |
|---|---|
| M1b: step pick-up also runs at a learn/item-choice stop and the Pending guard is removed (`GameSession.Proceed`/`StepPickUp`) | `R031_1_d_NoPickUpWhileALearnChoiceIsPending` (only this test — the developer's tests miss it) |
| M1: plain removal of `stop == HeroTurn` + Pending guard | the QA test and `R031_1_d_NoPickUpWhenTheStepEndsTheRun` |
| M2: `ApproachTarget` drops `Side != Wild` | `F028_AC16_…("ally")`, `F028_AC18_b` |
| M3: `ApproachTarget` drops `Hp <= 0` | `F028_AC16_…("hp0")` only |
| M4: `StepPickUp` drops `w.Hero.Pos != cell` (picks up where the hero stands) | `F028_AC07_a_TheWarpLandsOnAnotherPile…` only (the review's 63/0 survivor) |

PlayMode (stand-in harness, filter `Qa059` = 13 tests, unless noted):

| Mutant | Detected by |
|---|---|
| P1 `ResumeSlot.OnResult` stores Travel only (Approach never) | `F028_AC25_…` |
| P2 stores also when there is no stop event | `F028_AC25_…`, `F028_ATargetLost…`, `F028_ARejectedResume…` |
| P3 `Stores(TargetLost)` true | `F028_ATargetLostApproachStoresNothing` |
| P4 `Stores(NoStep)` true | `F028_ANoStepTravelStoresNothing` |
| P5 Rest also stored | `F028_ARestNeitherStoresNorClearsTheSlot` |
| P6 any accepted Move clears (basic attack too) | `F028_AStoredTravelSurvivesABasicAttack` |
| P7 FloorEntered does not clear | `F028_AStoredTravelIsClearedByAFloorArrival` |
| P8a RunEnded not cleared in `OnResult` only | not detected — by design `OnStepFinished` also calls `Resume.Clear()` (two paths) |
| P8b RunEnded clear removed from both `OnResult` and `OnStepFinished` | `F028_ARunEndClears…` |
| P9 run end does not forget the target (`OnSubmitted` + `OnStepFinished`) | `F028_ARunEndClears…` |
| P10 `AttackTarget.Refresh` forgets only a creature that left the floor | `F028_TheChosenTargetIsForgottenWhenItBecomesAnAlly` |
| P11 both `!_resumeSend` guards removed (W-3, the review's 22/0 survivor) | `F028_ARejectedResumeIsNeverQuietEvenForAWallTravel` |
| P12 `cursor.TrySkill(slot, null)` (W-8) | `F028_AC21_d_TheRouterSkillPath…(action,True)` and `(button,True)` |
| P13a distance-1 wild click → Approach | `F028_ADistance1Wild…` |
| P13b Q at distance 1 → `Move(d)` without pick-up | `F028_ADistance1Wild…` |
| P14 `AppSettings.Apply` submits a Wait (filter `IC21e_`) | `FxKitTests.IC21e_AppSettingsApplyReachesEveryService` |
| P15 SubmitRaw(NextTarget) only at input-ready, else buffered (filter `N2_`) | `InputRuleRuntimeTests.N2_…` |

## 4. Bugs

### BUG-059-1 (Low) — a rejected new Travel / Approach empties the resume slot
- Feature: F-028 "이어 가기" (Runtime `ResumeSlot.OnIssued`, called from `InputRouter.Send` before `Host.Submit`).
- Preconditions: a Travel is stored in the resume slot (e.g. AC-22: it stopped by condition 1 at (5,2)). The hero is icebound
  (e.g. hit by a frostcap's ice move — here applied with `Testing.ApplyAt(0, hero, "icebound", 3)` + one wait).
- Steps:
  1. Press Q (attack target at distance ≥ 2), or click a far floor cell such as (10,2).
  2. Observe the result: `Approach(#2)` / `Travel((10,2))` is rejected (Icebound, reason line "꽁꽁 얼어서 움직일 수 없다.").
  3. Press R.
- Expected:
  - IC-21d `ResumeSlot` says "그대로: … 거부된 명령(R 제외)". The class's own summary says "Kept: … rejected commands".
  - F-028 empties the slot only for "주인공 칸을 바꾸는 새 이동 명령". A rejected command changes no cell.
  - So the stored Travel should stay and R should resend it, as it does after a rejected D (Move).
- Actual: `Resume.Pending` is null after the rejected Q / click, so R does nothing. After a rejected D it is kept.
- Evidence: a stand-in harness probe (not committed; `QaProbe059.Probe_RejectedNewCommandAndTheSlot`):
  ```
  D:     issued=Move(E,pickup)  accepted=False reject=Icebound notice=꽁꽁 얼어서 움직일 수 없다. pending=Travel((15,2))
  Q:     issued=Approach(#2)    accepted=False reject=Icebound notice=꽁꽁 얼어서 움직일 수 없다. pending=
  click: issued=Travel((10,2))  accepted=False reject=Icebound notice=꽁꽁 얼어서 움직일 수 없다. pending=
  ```
- Reproducibility: 3/3, deterministic.
- Cause: `OnIssued` empties the slot for any Travel/Approach before Core judges it.
  - IC-21d's `OnIssued` line ("명령을 Core에 내기 직전: 새 Travel…·Approach → 비움") does say that.
  - IC-21d's "그대로" line and F-028 say the opposite. The contract contradicts itself, and the code follows one of its lines.
- Why it does not block 059:
  - Low impact: only a rejected Travel/Approach (icebound, NoPath, NoTarget) loses the slot, and the player can click the
    destination again.
  - No 059 acceptance criterion depends on it.
- Suggested fix (needs an architect ruling on IC-21d first): empty the slot for a new Travel/Approach only when it is accepted.
  For example, move the clear into `OnResult` (`issued` is Travel/Approach and `r.Accepted`). R's own resend still empties
  the slot. This could be bundled with W-2 in 060.

Known, not filed: W-2 (the stairs hint on a result that ended the run), assigned to 060.

## 5. Regression and balance

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 3405/3405 (3398 + 7 QA), netstandard2.1 / C# 9 build OK |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | PASS — 50/50, wall 15 min 6.6 s (test time 15 min 3 s). This is about 7 s over the 15-minute target, the same thin margin AD-69 notes; the developer measured 14 min 19 s. The difference is machine load, and QA added no Sim test. Recorded as an observation, not as a 059 failure |
| Balance (BotSimTests, detailed log) vs the base 8da204e output | PASS — 3/3. All 67 table rows (`^\|`) are identical to the developer's base run `botsim_base.txt` at 8da204e. 900/900 runs, 0 rejected bot commands, every check OK. **Balance deltas: none.** |
| PlayMode stand-in harness (out of repo, never committed), whole suite | 359 pass / 0 fail / 4 skip (346 + 13 QA; same 4 skips as 058/059) |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-059 --role qa` | OK |

## 6. Independent checks of the specs (no defect beyond §4)

- Approach:
  - icebound and adjacent → attack (AC-18 e, both cases);
  - icebound and far → Icebound;
  - another wild next to the hero from the start → condition 2 after the first step;
  - the target next to the hero and another wild adjacent → condition 2 wins (1–6 before A);
  - the attack in `Continue` skips the Move check. That is safe because a Move into a wild's cell never returns a reject
    (`ValidateHeroMove`: wild → None; no diagonal corner rule).
- Travel-then-descend:
  - with a pickup (AC-24, BagFull too);
  - with an ally on the stairs (QA test);
  - an adjacent stairs click inside the Submit result (R15);
  - a non-stairs cell (AC-13);
  - already on the stairs with a wild in sight (AC-11).
- Rest:
  - (가) awake / drowsy hunter → reject;
  - (나) asleep next to the hero → reject;
  - asleep at distance 2 → rest to full;
  - AwakeWild before RestFull (AC-15 b);
  - the bot never reaches AwakeWild first: its rests start with no visible wild, so any wild seen during them is condition 1
    first.
- Notice texts:
  - TargetLost / AwakeWild / EnemyInSight / icebound-ally / stairs-hint lines match CONTENT §16.7;
  - the key placeholders are formatted (W9 test).
- Old saves: see AC 2. No codec change, and the new enum values are not saved.

## 7. Not tested / limits

- Real Unity results (compile, EditMode, PlayMode, Windows build): CI decides. The stand-in harness fakes UnityEngine.
- Tags and their clicks (067), zoom step 3 of P-57 AC-02 (068), the visual feel of the target marker: out of 059 or need a
  playtest.
- The step pick-up under a pending **item** choice: no Core path makes a step open an item choice (item choices come only
  from using a charm). The (d) guard is the same expression, and M1b removes both guards.
- Approach target becoming an ally mid-Approach cannot happen in play (recruiting needs the hero's own ribbon command). It
  is tested with `World.SetSide` only.
