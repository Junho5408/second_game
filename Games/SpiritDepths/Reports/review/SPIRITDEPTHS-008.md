# Review — SPIRITDEPTHS-008 (P06 AI: 야생·동료·파티 명령·행동 선택·보스 두뇌) — Round 2 (re-review)

- Reviewer: code-reviewer
- Base: 13a7dc4 · Round 1 head: 618f057 · Round 2 head: 5a2ccdc (branch worktree-agent-a638f2b02e4ba7489)
- **RESULT: APPROVED_WITH_WARNINGS** → status QA (verification has `qa`)

## History

- **Round 1 (618f057): CHANGES_REQUESTED.** Required fixes: T-1 (high; F-010 AC-04 premise and the R-017 LastSeen update were untested), B-1 (icebound wilds handled as AD-08 "no candidate"), B-2 (focus not released after recruit), T-2, T-3 and T-4 (tests). Low items: T-5 to T-8 and C-2. Warnings: W-1 to W-5.
- **Fix pass 1** (commits 55bb83d, c1130cb, 1fec29a, b595aad, 5a2ccdc): adds `StepOutcome.Frozen`. FocusPhase now releases a focus whose target is gone or is no longer a wild. The fix removes the `AdjacentPartyMember` helper and adds 25 tests in `WildBrainEdgeTests.cs`, `SupportStepBoundaryTests.cs` and `AllyBrainTests.cs`.

## Verification run (round 2)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-008` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 1914/1914 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Round-1 mutations re-run on a scratch copy (LastSeen deleted, `!t.IsWhole`→false, `Below(count)`→0, FocusPhase without the Side check, no InvestigateWaits reset on sight, Frozen branch disabled in WanderTurn, Frozen counted in InvestigateTurn, TryHealParty without the `pct > limit` gate, TryHealSelf forced false, TrySelfBuff without the `enemyNear` gate) | Every mutation is now **killed**: 1 or 2 tests fail each time |
| Checker mutations X-1 and X-2 (below) | Both **survive** (1914/1914), so both findings are confirmed |

The fix diff touches only `Core/Ai/`, `Tests/EditMode/Core/Ai/` (new files have `.meta`) and the task file (status, result, notes, retry_count). The fix changes no older test.

## Round-1 required items

| Item | Status | Evidence |
|---|---|---|
| T-1 (high) AC-04 premise / LastSeen | **Resolved** | `F010_AC04_HunterLosesTheHeroItSaw...`: the wild sees the hero, loses it by distance, investigates (12,1) and not the builder's (30,1), steps there, makes 3 waits and then wanders. `R017_LastSeenFollowsTheTargetEveryHuntingTurn`. The LastSeen deletion mutation kills 2 tests |
| B-1 icebound ≠ AD-08 | **Resolved** | `AiActions.StepToward` checks icebound before `Approach`, so no BFS runs. It returns Arrived (matching StepPlanner's arrival rule) or `Frozen`. InvestigateTurn does not count Frozen. WanderTurn keeps the goal and makes no new draw. TryFleeStep's doc comment now states the icebound fall-through. Tests: `AD08_IceboundInvestigatorWaitsWithoutCountingUntilItCanMove`, `AD08_IceboundWandererKeepsItsGoalAndDrawsNothing` and `R017_IceboundFleeingWildCannotStepAway_...`. Two sub-paths have no test (W-6 and W-7) |
| B-2 focus release on recruit/gone | **Resolved** | `FocusPhase.cs:26` sets `wild = c != null && c.Side == Side.Wild`. Tests check `FocusId == null` and exactly one `FocusChanged(null)` for both SetSide(Ally) and RemoveCreature |
| T-2 fractional-time guard | **Resolved** | `R016_FocusUnseenCountIgnoresFractionalPhaseTimes` (phases at 1.5 and 2.5, count 3). The mutation is killed |
| T-3 wander-goal draw | **Resolved** | `R017_WanderGoalIsAUniformDrawOverTheReachableFloorCellsInYXOrder`: the expected index comes from a cloned stream with `NextBelow(19)`. It asserts the (y,x) cell and that exactly one draw consumed the stream |
| T-4 R-016 steps 2/3, R-018 pre-checks, wild self-heal | **Resolved** | `SupportStepBoundaryTests`: buff distance 3/4 for wild and ally, ally heal at 40%/45%/full HP, wild self-heal at 40%/43%. All four round-1 mutations are killed |
| T-5 flee d² tie-break | Resolved | `R017_FleeingPrefersTheLargerSquaredDistanceAmongEqualDistances` (NE, d² 8, beats N and E, d² 5) |
| T-6 follow "adjacent to ally" / Hold reach filter | Resolved | `F009_AC02_FollowTargetsAWildAdjacentToTheAlly...`, `F009_AC04_HoldTargetsOnlyReachableWilds...` |
| T-7 beam × hit count | Resolved | `R018_Score_BeamTimesTheHostilesHit` (literal 1842) |
| T-8 reset on sight / flee attacks nearest | Resolved | `R017_SeeingAPartyMemberRestartsTheInvestigateCount`. The flee half no longer needs a test: `AdjacentPartyMember` was removed. `Perception.NearestPartyMember` returns the Chebyshev minimum (ties go by party order), so if any member is adjacent, `from` is adjacent. The two versions behave the same |
| C-2 status-only burst score | Pinned, ruling still open | `R018_Score_StatusOnlyBurstIs800WhateverTheHostilesHit` (1 and 3 hostiles → 800) pins the current reading. DECISIONS.md does not record a ruling yet. The test comment says "(DECISIONS)" but no entry exists. This stays under "계약 갱신 필요" item 3 for the Orchestrator |

## Warnings (do not block; QA should take W-6 and W-7)

- **W-6 (medium; checker X-1, confirmed): the new-goal icebound path of B-1 has no test.**
  - Location: `Core/Ai/WildBrain.cs:171-173`, `if (first != StepOutcome.Frozen) self.AiGoal = null;`.
  - Problem: `AD08_IceboundWandererKeepsItsGoalAndDrawsNothing` starts with a goal, so it covers only the existing-goal branch. Mutation `self.AiGoal = null;` (unconditional) passes 1914/1914. With that mutation, a goal-less icebound wanderer draws a new goal on every frozen turn with `Progress.Below()` and then drops it. That is the round-1 B-1 symptom.
  - Impact: a regression would shift the progress stream with no failing test.
  - Correction: add a test with Room(20,1), hero (1,1), a wild at (19,1) `Ai(WildAiState.Wandering)` with no goal, and `Status("icebound", 4)`. After the first Wait, copy `Progress.Core.State` and `AiGoal` (non-null). After 2 more Waits, assert that the state is unchanged, that AiGoal is the same cell and that the wild is still at (19,1).
- **W-7 (low; checker X-2, confirmed): no test for the arrival check of an icebound wild.**
  - Location: `Core/Ai/AiActions.cs:49` and `IsArrived` (`:58-65`).
  - Problem: mutation `return StepOutcome.Frozen;` (unconditional) passes 1914/1914. An icebound investigator standing on its goal would never count its arrived waits, which R-017 requires.
  - Impact: the wild would stay in 살핌 too long, and no test catches it.
  - Correction: add a test with a wild at (19,1) `Investigating(19,1)` and icebound 5. Assert `InvestigateWaits` 1, 2, 3 and then `Wandering`, the same as a non-icebound wild. Add a second case: the wild stands next to a goal held by a sleeping wild.
- **W-8 (low): the arrival rule now exists in two places.**
  - Location: `AiActions.IsArrived` (`AiActions.cs:58-65`) restates the arrival rule of `StepPlanner.Next:29-30` and `MovementRules.Approach:118-119`.
  - Problem: the two copies agree today. If "도착" changes, they can drift apart.
  - Correction (optional, owner of Map/Movement): expose one `MovementRules.IsArrived(w, c, goal, policy)` and use it in both places. Do not change it in this task, because Movement is outside P06's scope.
- **Carried from round 1 (unchanged; see history):**
  - W-1: performance. Follow-up is SPIRITDEPTHS-027. Use a creature-per-cell index or an occupancy snapshot. Do not use a cached or bounded StepPlanner field.
  - W-2: allocations outside hot paths.
  - W-3: the scoring constants 800, 12 and 10 versus CONV §1.6.
  - W-4: under repeated unseen damage, the AC-16 wait count can rise past 3 before the wild wanders. The designer should confirm this; the task note says it is with the designer.
  - W-5: there is no developer perf report in `Reports/`.

## 계약 갱신 필요 (Orchestrator → architect)

The public surface needs no changes. These clarifications let P08 and P09 implement without guessing:
1. IC-11 / IC-10e: the focus is released when its target stops being a wild (recruit). **Implemented as FocusPhase at the next whole time** (B-2 fix), and `FocusChanged(null)` is emitted once. Record this so that RecruitRules (P08) does not release the focus a second time.
2. IC-11: `AlarmRules.Raise` **emits `AlarmRaisedEvent(cell, affected Ids)` itself**. The alarm trap and the call charm (P09) must not emit it again. `Scare` emits only the status events and AiStateChanged.
3. IC-11 `ScoreX100` comment and DECISIONS: rule on C-2. The code and the test `R018_Score_StatusOnlyBurstIs800...` use this reading: "퍼짐·줄기 × 맞는 수" applies to damage moves only, and a status-only move scores a flat 800. Record it, or open a fix task if the designer rules otherwise.
4. IC-11 / R-017 (DECISIONS): three points.
   - The 살핌 wait count survives an unseen re-hunt to the same goal (AC-16).
   - The wander goal is `Tiles.IsFloorLike`.
   - Icebound is not "후보 없음" (B-1): it is `Frozen`. The wild waits without counting, keeps its goal and draws nothing. An icebound wild already at its goal still counts its arrived waits. An icebound fleeing wild attacks an adjacent party member.
5. IC-11 bullet: `AiOnDamageListener` sets 도망 for trait flee with `FleeUntil = now + traitFleeTurns` and drops the goal. It does not change the next action time.

## Checker findings disposition

| Finding | Disposition |
|---|---|
| X-1 | Confirmed with a scratch mutation (survives at 1914/1914) → W-6 (medium test gap; the code is correct) |
| X-2 | Confirmed with a scratch mutation (survives at 1914/1914) → W-7 (low) |
| Own | W-8. An equivalent mutant was noted: dropping the icebound check in `TryFleeStep` changes nothing, because `MovementRules.Step` refuses an icebound move. It needs no test |

## Rationale for the result

Every round-1 required item is fixed and pinned by a test that kills the mutation. The production changes are small and stay in scope, and they match R-009, R-016, R-017 and AD-08. W-6 and W-7 are missing regression tests for code that is correct. This task goes on to a `qa` pass, and the qa-engineer may add tests under `Tests/`, so these two are handed to QA rather than sent back for another developer round.
