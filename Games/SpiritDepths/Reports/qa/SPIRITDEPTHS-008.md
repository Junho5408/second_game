# QA: SPIRITDEPTHS-008 (P06 AI: 야생·동료·파티 명령·행동 선택·보스 두뇌)

**Result: PASS** → COMPLETED. The verification list is `core-tests`, `review`, `qa`. It has no `unity-*` item, so a passing QA completes the task.

Scope tested: branch `worktree-agent-a638f2b02e4ba7489` at `a2bea3a` (implementation `896a69b`…`618f057`, fix pass 1 `55bb83d`…`5a2ccdc`, review round 2 `a2bea3a`). Specs used: GAME_RULES 공통 약속, R-009, R-016, R-017, R-018, R-019, R-026; FEATURE_SPECS F-009, F-010, F-018; IC-11; DECISIONS AD-08, AD-09, AD-15, AD-42 and the 2026-12-06 C-2 ruling ("상태만 거는 기술(위력 0)은 맞는 적 수와 무관하게 800점"). Review: `Reports/review/SPIRITDEPTHS-008.md` (round 2, APPROVED_WITH_WARNINGS; W-6 and W-7 were handed to QA).

Production code was not modified. All new tests are in `Unity/Assets/Game/Tests/EditMode/Core/Qa/Qa008*.cs`. They use the real default rule set (`RuleSetFactory.CreateDefault()`), not the developer's `AiFixtures`. Where a test replaces one piece (the boss slot, or brain wrappers), `Qa008.DefaultWith` copies the default rule set's objects into a bare rule set first. I computed the expected values by hand from the rules and the content tables, not from the code.

## Verification

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 1993/1993 (1914 before QA + 79 QA tests) |
| `dotnet test Games/SpiritDepths/Core.Tests --filter "TestCategory=Sim"` | PASS, 24/24 (the 23 earlier Sim tests + `AiFuzz_Sim_300RealFloors_300Steps_WithReplay`), 1 min 20 s |
| `dotnet test … --filter "TestCategory=Sim&FullyQualifiedName~Qa008"` | PASS, 52 s. Totals are in the fuzz section below |
| `dotnet test … --filter "TestCategory=Sim&FullyQualifiedName~AiPerf"` | Measured only (no assertion). The numbers are in the perf section below |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK (new `.meta` files from `gen_meta.py`) |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-008 --role qa` | OK |
| Mutation probe on a scratch copy outside the repo (not committed), `Qa008*` tests only | 9/9 mutations killed (table below) |

### Mutation probe

| Mutation | Killed by |
|---|---|
| X-1 / W-6: `WildBrain` new-goal branch, `self.AiGoal = null;` unconditional | `AD08_IceboundWandererWithoutAGoalDrawsOnceAndKeepsIt` |
| X-2 / W-7: `AiActions.StepToward`, icebound always `Frozen` | `AD08_IceboundInvestigatorAlreadyArrived_…` (on the goal, and next to an occupied goal) |
| `ActionScoring.Choose` picks from every move in the content, not from the user's slots | 7 tests, including the fuzz (`… used X outside its slots`) and `O3_BrainsOnlyUseTheirOwnSlots` |
| `BossBrain` without the `TryScriptedAction` call | both R-026 hook tests |
| `AlarmRules.Raise` keeps the 살핌 count | `R017_AlarmOnAnInvestigatorWithWaitsCounted_GoalAndCountReset` |
| `AiOnDamageListener` re-hunts wilds that are already 쫓음 (last seen cell overwritten) | 2 rows of the stimulus matrix |
| Wander goal drawn with an unseeded `System.Random` | the fuzz replay check plus 2 goal-draw tests |
| 도망 attacks a party member that is not adjacent | `R017_FleeingWildInADeadEndThatIsNotAdjacent_Waits` |
| Boss with a stored 도망 state waits instead of hunting | `R017_BossWithAStoredStateOtherThanSleepingOrHunting_ActsAsHunting(Fleeing)` |

## Review hand-over items

| Item | Status | Evidence |
|---|---|---|
| W-6 (medium): an icebound wanderer with no goal | **Covered** | `AD08_IceboundWandererWithoutAGoalDrawsOnceAndKeepsIt`. The first frozen turn draws a goal (the progress state changes) and keeps it. Two more frozen turns leave the progress state, the goal and the cell (19,1) unchanged, with one wait per turn. Kills X-1 |
| W-7 (low): the arrival count of an icebound investigator | **Covered** | `AD08_IceboundInvestigatorAlreadyArrived_CountsThreeWaitsThenWanders`, 4 cases: icebound or not × on the goal (19,1), or at (18,1) next to a goal held by a sleeping wild. Each case counts 1, 2, 3 in place, then 돌아다님. `AD08_IceboundInvestigatorTwoCellsFromAnOccupiedGoal_IsNotArrived_DoesNotCount` is the negative case. Kills X-2 |
| C-2 ruling (DECISIONS 2026-12-06) | Consistent | The developer's `R018_Score_StatusOnlyBurstIs800WhateverTheHostilesHit` matches the ruling. QA's `R018_StatusOnlyBeatsAWeakDamageMove_…` checks that the status-only burst scores 800 |

## Acceptance criteria

"Dev" means a developer test that I read against the spec and that passes in the 1993/1993 run. "QA" means a new independent test.

| AC | Result | Evidence |
|---|---|---|
| IC-11 surface, install marker `ai` | PASS | Dev `AiInstallTests`. The QA tests run on the real default rule set, so the brains, the damage listener (Order 200), the FocusPhase and both party-order handlers really are installed |
| AD-08 (C-04), AD-09 (C-05), and the two C-04 tests | PASS | Dev `AD08_InvestigatorBlockedInAOneCellCorridor…` and `AD08_WandererWithAnUnreachableGoal…`. QA W-6/W-7 tests (icebound is not "후보 없음") |
| M1: F-001 AC-05 (_Part), F-002 AC-01, F-004 AC-09 | PASS | Dev `WildBrainTests` M1 group |
| F-010 AC-01–04, 06, 08, 13, 18 | PASS | Dev tests. QA adds: the stimulus matrix (5 states × 4 stimuli, with the next action time kept), `R017_InvestigatorThatSeesAnAdjacentHero_HuntsAndAttacksInTheSameTurn`, `R017_WandererStandingOnItsGoal_…` (one draw, step in the same turn), `R017_TraitFleeOutlastsAShorterScare_…` (AC-06: trait flee until t8 even after scared ends at t2; 도망 → 쫓음 → 살핌 in the same turn; no second trait flee), and both 도망 edge cases |
| F-023 AC-03, AC-10 | PASS | Dev `TravelWithAiTests` |
| M2: F-009 AC-01–11, 13, 14, AC-12 first sentence (_Part) | PASS | Dev tests. QA adds: the 따라와 boundary (a wild at distance 4 from the hero is ignored), step 5 for each mode (따라와 and 싸워 close in on the hero at distance 3 and wait at 2; 기다려 waits at 6), 싸워 ignores a wild outside party vision, a dazed ally waits (step 1), the focus lifecycle (rejected for the hero, an ally, an unknown Id and an unseen wild, with the fingerprint unchanged; a new focus replaces the old one and resets the count; mode changes keep the focus and still emit `PartyModeChanged` when the mode is unchanged; orders take no time; 4 unseen whole times keep the focus, the 5th releases it with exactly one `FocusChanged(null)`; 기다려 with the focus out of sight falls back to the 기다려 candidates) |
| F-010 AC-05, 12, 15, 16, 17 | PASS | Dev tests. QA: the unseen-hit rows of the matrix (② attacker's cell, ③ own cell), `R017_UnseenHitWhileWandering_…`, the count surviving a sourceless unseen hit, and the count restarting on a hit from elsewhere |
| M4 (brains only): F-010 AC-11, F-018 AC-11, AC-13 | PASS | Dev `BossBrainTests`. QA: the boss stimulus matrix (damage → 쫓음 at once with ②/③; alarm leaves the affected list empty; scare is resisted with one `StatusResisted`; a hunting boss keeps its last seen cell when hit), a boss with a stored 돌아다님/살핌/도망 hunts on its turn, and the R-026 hook: called first on every 쫓음 turn, also when the boss sees nobody; not called on the waking turn; when it acts it replaces R-018 (no attack, exactly its 1.0); when it declines, R-018 runs |
| R-018 scoring edges | PASS | QA `Qa008ScoringTests`: drain is floored once at the end (904, not 903); status-only 800 > frost_flick 586 > basic attack 400; an asleep target makes it frost_flick; a cooling-down move is no candidate; snow_lull on an immune boss scores 0, so the basic attack is used; frost_flick range edge 2/3 (no candidate → one step); self/ally/summon shapes score 0; an ally's burst counts only the hostiles it hits (2500; the hero inside it is not counted); a wild has no action against another wild |
| QA 007 O-3: brains use known moves only | PASS | QA `O3_BrainsOnlyUseTheirOwnSlots`, and the fuzz invariant (every `MoveUsed`/`AttackResolved` of a wild or ally uses a move in its slots, or the basic attack) |

## AI fuzz (real generation + AI + combat)

`Qa008AiFuzzTests`: `AiFuzz_Smoke_TenRealFloors_120Steps_WithReplay` runs in the normal suite (about 2 s). `AiFuzz_Sim_300RealFloors_300Steps_WithReplay` is `[Category("Sim"), Explicit]`.

Setup per seed 1..300: `ScenarioBuilder.FromNewRun(seed, starter, floor = 1 + (seed−1) % 10)` with the default rules. Each floor gets 0–2 allies next to the hero, 0–3 extra wilds in random AI states and a boss near the party in 1 of 5 seeds; the hero is tough in 2 of 3 seeds. The driver issues random wait, move, approach, UseMove, SetPartyMode and Focus commands. Between steps it adds random out-of-turn stimuli: `AlarmRules.Raise`, `AlarmRules.Scare`, and R-009 `Status.Apply` for any of the 11 statuses. Every brain is wrapped by `Qa008CheckingBrain`.

Invariants (all held):
- no exception from the setup, the stimuli or `Submit`;
- one creature per cell, every creature on a passable in-bounds cell, and `CreatureAt` consistent;
- HP within [0, max], and no creature at 0 HP while the run goes on;
- no next action time in the past;
- a boss is only ever 자는 중 or 쫓음, and a 살핌 wild always has a goal;
- every brain turn spends time and moves at most one cell;
- a non-boss 도망 wild is scared or has a trait flee time;
- an ally never steps onto a revealed trap;
- no wild or ally uses a move outside its slots;
- a wild never attacks a wild, and the party never attacks the party;
- the replay of every floor gives identical per-step signatures (positions, HP, AI fields, statuses, times, event kinds, progress state) and an identical final `Fingerprint()`.

Totals (300 floors): 62 420 steps (38 766 accepted), 296 258 brain turns (wild 261 090, ally 24 445, boss 10 723), 17 770 wild moves, 1 928 ally moves, 17 237 wild attack resolutions, 1 231 alarms, 1 183 scares, 3 105 status applications, 148 runs ended in defeat. Every R-017 transition kind was exercised, for example 살핌→돌아다님 5 851, 쫓음→살핌 1 630, 도망→쫓음 1 278, 자는 중→쫓음 100.

## Performance observations (P06 is over the ARCH §11 budget; SPIRITDEPTHS-027 owns the fix)

Debug build, dotnet 8, 4 cores, single thread. These are measurements only and are not asserted.

| Measurement | ms per step |
|---|---|
| Fuzz, all floors (random commands, up to ~11 wilds + 2 allies + boss) | avg **0.310**, max single step 12.1 |
| Fuzz by floor: 1 / 2 / 3 / 4 | 0.209 / 0.237 / 0.276 / 0.400 |
| Fuzz by floor: 6 / 7 / 8 / 9 | 0.362 / 0.464 / 0.455 / **0.579** |
| Fuzz by floor: boss floors 5 / 10 (boss and party far apart, few creatures) | 0.023 / 0.029 |
| Developer `AiPerfSimTests`, Wait step, 10 wilds + 2 allies: 6/10 asleep | 0.091 – 0.148 |
| Same, all awake | 0.261 – **0.637** |
| Same, open 78×38 room, 10 wanderers | **1.230** |

The budget is ≤ 0.2 ms (Wait, 10 wilds + 2 allies). Only the mostly-asleep start meets it. Deeper floors (more wilds, more of them awake after alarms) cost 2 to 3 times the budget, and the open-room worst case costs about 6 times. These numbers agree with the developer's note and with review W-1 (far-goal BFS per wanderer/investigator step, plus the full-grid wander-goal scan). The fuzz found no correctness problem related to this. Recommendation for SPIRITDEPTHS-027: re-run `AiFuzz_Sim_…` after the optimisation. Its per-step replay signatures make a behaviour change from a cache or an occupancy index visible at once.

## Bugs

None. No failing acceptance criterion and no reproducible defect.

## Observations (not bugs; for the Orchestrator and designer)

- **O-1 (= review W-4, confirmed by the fuzz):** the 살핌 count can exceed `investigateWaits` (3). In the fuzz it peaked at 6. Mechanism: the count is 3 and the wild is at its goal. An unseen sourceless hit (a burn tick) makes it 쫓음 at the whole time before its turn. On its turn it goes 쫓음 → 살핌 with the same goal, so the count is kept and the arrived wait makes it 4. While the ticks continue, each turn adds one more. Only when a turn starts in 살핌 does it go to 돌아다님. This follows the literal "차례 시작에 전환" reading, and the designer still has to confirm it (W-4). No test pins it either way.
- **O-2:** a dazed or asleep (status) wild's turn is the turn engine's forced wait, so the brain does not run and no turn-start transition or roll happens (QA `R009_AsleepStatusOnASleepingWild…`: no wake roll is consumed). R-009 "다음 n번 행동이 기다리기로 소비" supports this. R-017 does not say whether a 돌아다님 wild that is dazed should still switch to 쫓음 when it sees a party member. If the designer wants that, it is a rule change, not a P06 defect.
- **O-3:** the task brief lists "ally commands follow/attack/flee/hold". R-016 has only 따라와 / 싸워 / 기다려 + 집중, and `PartyMode` matches. There is no flee order to test.

## Tests added

`Unity/Assets/Game/Tests/EditMode/Core/Qa/` (+ `.meta`):
- `Qa008Fixtures.cs`: the default-rules builder, `DefaultWith` (copies the default rule set with overrides), and the boss-script fake `Qa008BossScript`.
- `Qa008WildStateTests.cs` (48 cases): the stimulus matrices (wild 20, boss 7), turns after unseen hits, alarm reset, turn-start transitions, trait flee vs scare, 도망 edges, dazed/asleep/icebound, W-6, W-7.
- `Qa008AllyBossTests.cs` (18 cases): 따라와 boundary, step 5 per mode, vision filter, dazed ally, the focus lifecycle, boss stored states, the R-026 hook, a hunting boss being hit.
- `Qa008ScoringTests.cs` (12 cases): R-018 edges and O-3.
- `Qa008AiFuzzTests.cs`: the smoke fuzz (normal suite) and the 300-floor Sim fuzz (`[Category("Sim"), Explicit]`), with `Qa008CheckingBrain`.

## Untested areas

- The real callers from later tasks: the alarm trap, call charm and dread charm (P09) calling `AlarmRules`, the recruit (P08) releasing the focus, and the boss scripts (P10) through `IBossRules.TryScriptedAction`. Here they are only direct calls or fakes. F-009 AC-12, second sentence (a hidden trap triggered by an ally), is P09.
- F-009 AC-15 (keys and party window), Unity. F-010 AC-10 (sleeping ratio, Sim) is P07's.
- Boss floors in the fuzz have the boss and the party far apart. Boss-brain coverage comes from the spawned bosses (10 723 boss turns) and the targeted tests, not from real boss-floor fights. Phases and summons are P10.
- Performance is measured but not asserted (see above).
