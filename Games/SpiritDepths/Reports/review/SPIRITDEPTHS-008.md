# Review — SPIRITDEPTHS-008 (P06 AI: 야생·동료·파티 명령·행동 선택·보스 두뇌) — Round 1

- Reviewer: code-reviewer
- Base: 13a7dc4 · Head: 618f057 (branch worktree-agent-a638f2b02e4ba7489)
- **RESULT: CHANGES_REQUESTED** → status FIX_REQUIRED

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-008` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 1889/1889 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Scratch copy + probes (icebound investigator/wanderer, long burn at the goal, focus on a recruited creature) | Reproduce B-1, B-2 and W-4 (output below) |
| Scratch mutations: delete `self.LastSeen = target.Pos;` (WildBrain.cs:127); drop `!t.IsWhole` (FocusPhase.cs:20) | Both survive, 1889/1889. Confirms T-1 and T-2 |

The diff touches only `Core/Ai/`, `Tests/EditMode/Core/Ai/` (with .meta files) and the task file. The task file change is status/result/notes, plus `base_commit`, which `task.py` sets on IN_PROGRESS. AI is installed through the existing `static partial void InstallAi` hook in `RuleSetFactory`. No earlier test file was changed, ignored or weakened, and the whole pre-existing suite still passes with the brains active.

## What is good

- The public surface matches IC-11 exactly: WildBrain, AllyBrain, BossBrain, ActionScoring.ScoreX100/Choose, ActionChoice, Perception (3), PartyCommands (3) and AlarmRules (2). All helpers are internal.
- Install: `ai` mark, the three brains, AiOnDamageListener (Order 200, `RuleOrder.AiOnDamage`), FocusPhase (Order 450, `RuleOrder.FocusCount`, skips fractional t per AD-42), and the SetPartyMode and Focus handlers (time 0).
- Determinism: no Dictionary/HashSet iteration, no LINQ, no System.Random. Iteration is Id order (`w.Creatures`) or party order. The only rolls are `Progress.Chance(wakePct)`, made only when a party member is visible (F-010 AC-13), and `Progress.Below(count)` for the wander goal, made only when count > 0. B-1 is the exception: icebound wanderers make extra Below rolls.
- O-3 (QA 007): Choose, CanReach, TryHealParty, TryHealSelf and TrySelfBuff iterate only `self.MoveSlots`. A boss's phase moves come through its slots (`R018_AWildBossChoosesOnlyFromItsOwnPhaseMoves`).
- AD-08 and AD-09 follow the decisions: MovePolicy.ForWild for wilds, ForPartyMember for allies. No-candidate waits count toward 살핌, and a wanderer drops its goal. Both C-04 tests exist.
- AllyBrain.PickTarget stops the walking-distance BFS after the layer of the Chebyshev-closest candidate + 1. Walking distance ≥ Chebyshev distance, so every candidate that could tie or beat it has been reached. The result is exact.

## Implementer's rule readings (asked by the Orchestrator)

| Reading | Verdict |
|---|---|
| 살핌 wait count: an unseen hit (쫓음 → 살핌 with the same goal) keeps the count. Only seeing a party member, an alarm or a different goal resets it | **Correct and required.** F-010 AC-16 (burn 3: ticks at t1–t3 re-hunt the wild each turn, yet "시각 4 차례에 돌아다님") is satisfied only if the count survives the re-hunt. The test exists. Record this in DECISIONS. See W-4 for the edge case with longer damage |
| Score constants 800 and drain ×12/10 are code constants, not balance.json keys | Acceptable. IC-11 spells them out literally ("상태 800, 흡수 ×1.2"). They break CONV §1.6, which says formula constants come from `Balance.Get`, but the precedent is HitRules' internal constants. See W-3 |
| The burst/beam hit-count multiplier applies only to damage moves | The more natural reading, but not the only one. See C-2 |
| Wander goal = `Tiles.IsFloorLike`, excluding doors, stairs and the wild's own cell | Acceptable. IC-01 defines IsFloorLike as the "배치 후보" floor set, which matches "바닥 칸" in R-017. Record in DECISIONS |
| Flee from the nearest party member, seen or not | Correct. R-017 도망 has no visibility qualifier |
| Ally "보이는 야생" = party vision | Correct. R-016 defines candidates as "파티 시야 안의 야생". Step 3 uses the same meaning |

## Required fixes (CHANGES_REQUESTED)

### T-1 (high): F-010 AC-04 does not test its premise, and the R-017 마지막 본 칸 update is untested
- Location: `Tests/EditMode/Core/Ai/WildBrainTests.cs:146-172` (F010_AC04). Code under test: `Core/Ai/WildBrain.cs:127`.
- Problem: AC-04 is "쫓음 중 파티원이 모두 안 보이게 됨 → 살핌(목표 = 마지막 본 칸)". The test puts grass between the hero and the wild and starts it as `.Hunting(5,1)`, so the wild never sees anyone. The goal comes from the builder, not from sight. The R-017 rule "쫓음 차례마다 대상이 보이면 그 칸으로 바꾼다" has no test at all. Deleting `self.LastSeen = target.Pos;` leaves 1889/1889 passing (I re-ran this mutation).
- Impact: the acceptance criterion is not verified. A regression would send wilds to investigate stale cells, and nothing would fail.
- Fix: rewrite F010_AC04, or add a test, so the wild first sees the hero while 쫓음 and the hero then breaks line of sight (round a wall or door corner, or by leaving the radius-72 circle). On the turn it is lost, assert `Ai == Investigating`, `AiGoal ==` the hero's cell on the wild's last seeing turn (different from any builder value), one step toward it, then three arrived waits and 돌아다님. Also assert `c.LastSeen` after a hunting turn in which the hero has moved.

### B-1 (medium): icebound wilds are treated as "no candidate" (AD-08)
- Location: `Core/Ai/AiActions.cs:47` (`if (!MovementRules.Step(...)) return StepOutcome.NoCandidate;`). Consequences at `WildBrain.cs:141` (InvestigateTurn) and `WildBrain.cs:150-156, 165-167` (WanderTurn).
- Problem: the planner found a step, but MovementRules.Step refuses it because the wild is icebound. The brains then apply AD-08 anyway. My probe output, from my own scratch copy:
  - Investigator `Room(20,1)`, wild (19,1) `Investigating(14,1)`, icebound 5: `t0 waits 1, t1 waits 2, t2 waits 3, t3 Wandering`, still at (19,1). It wanders without ever arriving. R-017 counts only waits made after arriving, and AD-08 covers only a real no-candidate result.
  - Wanderer `Wandering(15,1)`, icebound 4: the goal is dropped at t0, then `rngChanged True` at t1, t2 and t3. Each frozen turn picks a new goal with a progress-stream `Below()` and drops it again.
- Impact: the wild's state differs from R-017 and the icebound row ("야생은 이동 없이 행동"), and progress-stream consumption differs from the spec. Every later roll in the run shifts. It replays identically, but it is not the specified game.
- Fix: in `AiActions.StepToward`, check icebound (`StatusBehaviours`/`HasStatus(StatusIds.Icebound)`) before `Approach` and return a new `StepOutcome.Frozen`. This also skips a BFS that cannot be used. InvestigateTurn: wait and do not count. WanderTurn: wait, keep `AiGoal`, and do not re-pick. StepOrWait: wait, as now. Tests: an icebound investigator that has not reached its goal keeps `InvestigateWaits == 0`; an icebound wanderer keeps its goal and leaves `Progress.Core.State` unchanged. For TryFleeStep (`WildBrain.cs:285`), an icebound fleeing wild currently falls through to attacking an adjacent party member. This is reasonable under "이동 없이 행동", but state it in the doc comment.

### B-2 (medium): the focus is never released when its target stops being a wild
- Location: `Core/Ai/FocusPhase.cs:24-28`.
- Problem: R-016 defines the focus as "집중 대상(야생 하나)". FocusPhase only checks that the creature exists and is in party vision. After a recruit (P08 `World.SetSide → Ally`) the creature is always in party vision, so the focus stays forever. Probe: Focus(wild), `SetSide(Ally)`, 8 waits → `focus after recruit+8 waits: 2 unseen=0`. AllyBrain.PickTarget:77 skips a non-wild focus, so AI decisions are correct, but the HUD and party window show the focus on an ally, the save file stores it, and `FocusChanged(null)` is never emitted. IC-10e (RecruitRules) does not mention the focus, so nothing downstream would fix it.
- Fix: in FocusPhase.Run, treat `c == null || c.Side != Side.Wild` as gone and call `PartyCommands.ClearFocus(w)`. Add a test: SetSide to Ally, one whole time, then `FocusId == null` and exactly one `FocusChanged(null)`. This also makes the currently dead `c == null` branch reachable and testable (pre-review tests-unity-08 c).

### T-2 (medium): FocusPhase's fractional-time guard is untested
- Location: `FocusPhase.cs:20` (`!t.IsWhole`). Tests: `AllyBrainTests.cs` F009_AC06 and R016_FocusTargetSeenAgain...
- Problem: the task brief singles out AD-42 fractional phase times, but no test produces one. Removing the guard leaves 1889/1889 passing (I re-ran this mutation).
- Fix: add `R016_FocusUnseenCountIgnoresFractionalPhaseTimes`. Use the pre-review set-up: Room(15,9), hero (2,5), sleeping clodpup (10,5) `Next(100)`, `b.ApplyAt(1.5, hero, "guarded", 3)` and `ApplyAt(2.5, …)`, Focus, Move W, then 2 Waits. Assert `FocusUnseenTurns == 3` and the focus still set.

### T-3 (medium): the wander-goal draw is unverified
- Location: `WildBrain.cs:241`. Test: `WildBrainTests.cs:406-429` (the only wander-goal test, with one eligible cell).
- Problem: `int k = w.Progress.Below(count);` → `int k = 0;` survives. So does any wrong count or wrong (y,x) order, and so does a missing draw, which changes stream consumption. R001 determinism compares the code with itself.
- Fix: a test with several eligible cells (e.g. Room(20,1), hero (1,1), wild (15,1) Wandering with no goal and nobody visible). Compute the expected index with `Below(count)` on a copy of the progress stream (count = a literal from the layout). Assert the AiGoal is that (y,x)-order cell and the stream state after the step equals the copy after exactly one Below.

### T-4 (medium): R-016 steps 2/3 and the R-018 wild pre-checks have no negative or boundary tests, and wild self-heal has no test at all
- Location: `AiActions.cs:72-113` (TryHealParty/TryHealSelf), `WildBrain.cs:129-130`, `AllyBrain.cs:35`. Tests: F010_AC12, F009_AC07, F009_AC08.
- Problem: each of these mutations survives (pre-review, reproduced there): removing wild TryHealSelf; threshold → 100; TryHealParty without the `pct > limit` gate, so an ally heals a full-HP party instead of attacking; TrySelfBuff forced to true for wilds or allies. R-018 "회복 기술은 자신 hp% ≤ 40일 때 자신에게" has no test.
- Fix: [TestCase] boundary pairs. F010_AC12 with the hero at distance 3 → clay_shell, at 4 → approach. F009_AC08 with the wild at 3 vs 4. An ally puddlit with the hero at hp% 40 → spring_mend, at 45 → attack. A wild puddlit Lv5 `Moves(splash_shot, spring_mend)` hunting at hp% 40 → heals itself (the pre-review probe: 12/30 → 21), at 41% → attacks.

## Should fix in this pass (low; cheap test additions)

- **T-5** `WildBrainTests.cs:452-473`: the 도망 test comment claims "largest distance → largest d² → direction order", but the layout cannot tell d² from direction order. Mutation `(false && d2 > bestD2)` survives. Use a wild directly NE of the hero (N: d² 5, NE: d² 8) and assert the larger-d² cell.
- **T-6** `AllyBrain.cs:151,153` / F009_AC02: the name claims the "or adjacent to the ally" branch, but no case exercises it. Hold's `CanReach` filter is also untested; both mutations survive. Add a case with the wild at distance 5 from the hero but adjacent to the ally → attacks it. Add a Hold case where an unreachable wild is closer by walking distance → the ally attacks the reachable one.
- **T-7** `ActionScoring.cs:63`: beam × hostile count is untested (only burst). Add a beam score test with two wilds in line (literal = P×E×S/100 × 2).
- **T-8** `WildBrain.cs:128` (InvestigateWaits reset on sight) and `WildBrain.cs:293` (도망 attack prefers the nearest adjacent member): both removals survive. Add an investigator with 2 waits that sees and then loses the hero, then needs 3 fresh waits. Add a cornered fleeing wild with two adjacent party members where party order differs from nearest.
- **C-2** `ActionScoring.cs:63-72`: a status-only burst (snow_lull) always scores 800, whatever the number of hostiles it hits. The contract line "상태 800 … 퍼짐·줄기 × 맞는 수" is a flat list, and the choice is not recorded. It changes picks: frost_flick 1312 vs snow_lull 800 or 1600 with two adjacent hostiles. The Orchestrator/designer should rule (DECISIONS + IC-11 comment). Then pin it with a snow_lull-vs-two-hostiles test.

## Warnings (do not block; track)

- **W-1 Performance (ARCH §11), follow-up SPIRITDEPTHS-027.** Inside Core/Ai only two things are wasteful: B-1 (a BFS planned for a frozen step) and a fresh capturing closure per step from `MovePolicy.ForWild/ForPartyMember` (`AiActions.cs:46`, `WildBrain.cs:262`). The closure is against CONV §1.9, but it is forced by the IC-09 `Func<Pos,bool>` contract. PickWanderGoal (one full BFS + 2 grid scans per new goal) and PickTarget (exact early-stopping BFS) are fine. The budget overrun comes from `StepPlanner`'s goal-rooted BFS calling `World.CreatureAt`, a linear scan over all creatures (World.cs:111-118), for every visited cell: O(cells × creatures) per far-goal step. Assessment of the proposed fixes:
  - An O(1) creature-per-cell index in World gives identical results, so it is **sound only if every `Creature.Pos` write keeps it updated**. Today Pos is written from MovementRules (3 sites + Swap), ScenarioBuilder, etc. Swap writes `a.Pos = pb` before `b.Pos = pa`, so a naive "clear old cell" setter would erase a's entry. Route all writes through one `World.MoveCreature(c, to)` that clears the old cell only if it still points to c, and handle Swap explicitly. A simpler exact alternative is a per-`Approach` occupancy snapshot (reusable World-owned stamped int[] filled from `w.Creatures`), with generation-stamped `DistanceField` resets.
  - A **cached** StepPlanner field is unsound unless keyed on mover, goal, `TileGrid.Version` and every creature position. AD-09 counts creatures as blocked, and the blocked set excludes the mover's own cell. With a correct key it would almost never hit. A **bounded** BFS changes results: it returns NoCandidate where R-017 has a longer detour, which triggers AD-08 goal drops and extra `Below()` rolls. Do not adopt either, except a terrain-only field used purely as an admissible A* heuristic. Keep F010_AC18, both AD08 tests and AiPerfSimTests as the regression guard.
- **W-2** Allocation in non-hot paths is acceptable: `Perception.VisiblePartyMembers` (not used by brains) and `AlarmRules.Raise` (one list per alarm). `MoveUse.Targets` allocates a list per Hits/ScoreX100 call, up to 2 per slot per decision. Revisit only if 027 measures it.
- **W-3** `ActionScoring.cs:29-37` named constants 800 / 12 / 10 vs CONV §1.6 ("공식 상수는 Balance.Get"). They are fixed by the IC-11 text, so this is not a fault of this task. If the architect wants them tunable, add `aiStatusScore`/`aiDrainScorePct` keys through a content task. Otherwise state the exception in CONV.
- **W-4** Edge case of the AC-16 reading. If unseen damage re-hunts an arrived investigator on every turn (e.g. burn 6), its turn always starts in 쫓음, so the "3 waits → 돌아다님" check (only at 살핌 turn start, `WildBrain.cs:68`) never runs and the count keeps rising. My probe: `waits 1…6`, wandering only at t7. This is defensible under R-017's literal "다음 자기 차례 시작에" (the state at turn start is 쫓음), but unspecified. Have the designer confirm it. If needed, apply the ≥ investigateWaits check after `StartInvestigating` in the Hunting branch. That does not change AC-16, where the count reaches 3 only after the last tick.
- **W-5** The developer's note says the perf fix is "proposed in report", but there is no developer report in `Reports/`. The proposal is only in commit messages and notes. W-1 records the assessment.

## 계약 갱신 필요 (Orchestrator → architect)

The public surface needs no changes. These clarifications let P08 and P09 implement without guessing:
1. IC-11 / IC-10e: the focus is released when its target stops being a wild (recruit). Either FocusPhase does this at the next whole time (B-2 fix) or RecruitRules does it immediately. State which one, and that `FocusChanged(null)` is emitted once.
2. IC-11 `AlarmRules.Raise` **emits `AlarmRaisedEvent(cell, affected Ids)` itself**. The alarm trap and call charm (P09) must not emit it again. `Scare` emits nothing beyond the status events and AiStateChanged.
3. IC-11 `ScoreX100` comment: the ruling of C-2 (whether "퍼짐·줄기 × 맞는 수" applies to damage moves only).
4. IC-11 / R-017 (DECISIONS): 살핌 wait count semantics (an unseen re-hunt to the same goal keeps the count; AC-16), wander goal = `Tiles.IsFloorLike`, and icebound ≠ "후보 없음" (B-1).
5. IC-11 bullet: `AiOnDamageListener` sets 도망 for trait flee with `FleeUntil = now + traitFleeTurns` and drops the goal. The next action time is untouched.

## Pre-review findings disposition

| Finding | Disposition |
|---|---|
| contract-01 | Kept → B-2 (medium), re-probed |
| contract-02 | Kept → C-2 (low) |
| contract-05, correctness-03 | Merged → W-1 (low; outside P06 scope, follow-up 027) |
| correctness-01 | Kept → B-1 (medium), re-probed |
| correctness-04 | Merged into T-4 |
| tests-unity-01 | Kept → T-2 (mutation re-run) |
| tests-unity-02 | Kept → T-1 (high; mutation re-run) |
| tests-unity-03 | Kept → T-3 |
| tests-unity-04 | Kept → T-4 |
| tests-unity-05 / 06 / 07 | Kept → T-5 / T-6 / T-7 (low) |
| tests-unity-08 | (a)(b) → T-8. (c) is dead today; it becomes testable through the B-2 fix |
| New | W-3, W-4, W-5 |
