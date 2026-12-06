# Review — SPIRITDEPTHS-013 (P11 정보 조회·자동 조준·상황 가이드·기준 봇·밸런스 시뮬) — re-review after fix pass 1

- Reviewer: code-reviewer · Branch: `worktree-agent-a1659c68da032370f`
- Reviewed fix commits: 442fe41 (R-1, W-4), 952e84e (R-2, R-3, W-1, W-2), 3c04fcc (R-4, W-2, W-4), 5fc01ff (status)
- **RESULT: APPROVED_WITH_WARNINGS** → next status QA (verification has `qa`)

## History

- **Round 1 (f4c0eae): CHANGES_REQUESTED.** R-1: the throw preview revealed unseen creatures. R-2: the knot rule depended on the unsaved `LastResult`. R-3: the bot's §13.2 guards, boundaries, rule order and "nearest" choices had no tests. R-4: no Recorder test on real runs. Warnings: W-1 corridor-trap stall (spec gap), W-2 guides on the run-ending step, W-3 remembered terrain, W-4 test quality.
- **Round 2 (this report): APPROVED_WITH_WARNINGS.** All required items are resolved. Two independent checker findings were confirmed by mutation and are kept as low warnings (W-5, W-6).

## Verification

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-013` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 3165/3165 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test --no-build --filter TestCategory=Sim` (Core.Tests) | 38/38 passed in 7 m 29 s. Bot rule 9 and the knot change keep determinism (AC-02). |
| Mutation runs (scratch copy, full non-Sim suite, 3165 tests) | see W-5 and W-6 |

## Round-1 items

| Item | Status | Evidence |
|---|---|---|
| R-1 throw preview leak | **Resolved** | `Targeting.cs` `SeenCreatureAt` is used for both the creature stop and the held-open door. `F022_ThrowPathIgnoresUnseenCreatures` covers a hidden creature behind grass and a seen one, and checks consistency with `Inspect`. The intended preview/real difference is recorded in DECISIONS (Orchestrator, "던지기 미리보기는 파티가 보는 칸…"). The held-open-door branch has no hidden-creature test (W-6). |
| R-2 knot rule / LastResult | **Resolved** | `KnotDecision(World, Creature)` now decides from the bag and a fixed preference order (content order, sturdy → nimble → resonance). It no longer reads `GameSession`, so the IC-16 comment `내부 상태 = 층 도착 시각만` holds. The developer's argument is correct: a memoryless "last picked-up knot" rule would swap back and forth forever. DECISIONS records the rule and that the §13.2 wording will be updated by the game-designer. Tests: preferred kind equipped with no swap back, same kind never, less-preferred kind not, most preferred of several, a pickup at low HP equipped later after another step. |
| R-3 bot §13.2 tests | **Resolved** | (a) `Rule2_LowHpWithAWildInSight_FightsInsteadOfResting` (b) `Rule6_HpExactly60…` (c) `Rule6_HpExactly70…` (d) `Rule4_IdentifiedTemperingCharmIsRead` (e) `Rule2_BeforeRule3…` (f) `Rule5_TheNearestWildIsTheTarget` and `Rule5_EqualDistance_TheLowerHpPctWild` (g) `Rule7_TheNearestItem` and `Rule7_EqualDistance_TheSmallerYXItem` (h) the three `Rule8_*` tests: (y, x) tie, walking distance against Chebyshev distance, and stairs (i) the `Knots_*` tests (j) `Rule3_LightAbove100KeepsTheFruit` asserts the exact command (k) no `Assume.` left in Bot/Query/Guides tests. The developer reports 9/9 round-1 mutations killed. |
| R-4 Recorder tests | **Resolved (required part)** | `Recorder_AVictoryRun` asserts ReachedBoss1, Boss1Won, both entry levels, Boss2EntryLight, `FloorDurations.Count == 8`, and DeathFloor null. `Recorder_ADefeatRunPastFloorOne` and `Recorder_AFloorOneDefeat` check DeathFloor and the duration count. The optional DimWithoutFruit check and the other §13.1 inputs are still untested (W-5). |
| W-1 corridor-trap stall | **Resolved** (Orchestrator decision) | Rule 9 `FallbackStep` takes one walking step that may cross revealed traps and unused springs toward the nearest frontier, or else the stairs; with no path it searches. DECISIONS records it, and the §13.2 text will be added by the game-designer. Tests: `Rule9_ARevealedTrapInACorridor…` plays 6 steps past the trap, `Rule9_OnlyTheStairsBehindARevealedTrap…`, and `Rule9_NothingToDoAndNoPath_Searches`. |
| W-2 guides on the run-ending step | **Resolved** | `GuideTracker` returns early when the run has ended or the hero has 0 HP. Covered by `F021_TheRunEndingStepTriggersNoGuide`, which checks that no event is raised and no profile record is written. |
| W-3 remembered terrain | Accepted | Recorded in DECISIONS as an accepted limitation. |
| W-4 test quality | **Resolved** | The test checks `floor1_death_gap`, `death_share:<starter>:<n>` and the Pass verdict of every metric. AD-21 comments are on the `LastHeroTargetId` setters. `G04_ABossDoesNotCount` and `G04_ASummonDoesNotCount` are now separate tests. |

## Checker findings (verified)

Both findings were reproduced by mutation runs against the full non-Sim suite, 3165 tests, in a scratch copy. Both are kept, at low severity, as warnings. The round-1 fix lines for R-1 and R-4 asked for exactly what was delivered, the gaps do not affect behaviour today, and QA (the next stage, which owns `Tests/`) can close them.

### W-5 (low) — some §13.1 Recorder inputs are still unasserted on real runs (checker X-1)
- Where: `Core/Bot/BotRunner.cs` Recorder (`HeroTurn` `_dimNoFruit = true`; `Observe` `_lightZero = true`; `Entered` `_boss1Allies`, `_boss2Allies`, `_boss2Level`) and `Tests/EditMode/Core/Bot/BotRunTests.cs` `Recorder_*`.
- Evidence: each of these mutants **survived** with 3165/3165 passing: `_lightZero = true` → no-op; `_dimNoFruit = true` → no-op; `_boss1Allies = _w.Allies.Count;` deleted; `_boss2Allies = …` deleted; `_boss2Level = level` → `_boss1Level`. `Assert.GreaterOrEqual(b2, b1)` cannot catch the last one.
- Impact: these values feed `light_zero_rate`, `dim_no_fruit_rate`, `boss1/2_allies_mean` and `boss2_level_median`, which the tuning task reads. The code is correct today; only regression protection is missing.
- Recommended correction (QA or a follow-up): on fixed seeds, assert LightHitZero (a run whose light reaches 0, plus false for the victory run if that holds) and DimWithoutFruit (a run or ScenarioBuilder case with light ≤ 100 and no fruit). Assert the Boss1/Boss2 ally counts against known values for the victory seed. Replace the boss-2 level check with an exact value, or with `Greater`, if the seed allows it.

### W-6 (low) — no test for the held-open door when the creature on it is unseen (checker X-2)
- Where: `Core/Query/Targeting.cs` `BlocksFlight` (`return t != Tile.Door || !SeenCreatureAt(w, p);`) and `Tests/EditMode/Core/Query/TargetingTests.cs` `F022_ThrowPathStopsBeforeAClosedDoorAndCrossesAHeldOpenOne`, which uses only a visible creature.
- Evidence: restoring the pre-fix `w.CreatureAt(p) == null` **survived** with 3165/3165 passing. Restoring the creature-stop branch is killed by `F022_ThrowPathIgnoresUnseenCreatures`.
- Impact: the old leak could come back unnoticed, letting the preview fly into the cell of a door held open by a hidden creature and so reveal it. The current code is correct.
- Recommended correction: add a TargetingTests case with a remembered door cell outside party vision, for example behind tall grass, and a wild standing on it. Premise: `IsPartyVisible(door) == false`. Expect the path to stop before the door, with landing on the cell before it.

## Code notes on the fix (no action)

- Rule 9 keeps its own BFS buffer `_walkField`, separate from `_field`, so the Travel field from rules 7 and 8 is not overwritten during the same decision. It uses `Valid(...)` like the other rules, so it only returns commands that pass validation.
- §13.2 says "Search 안 씀", but rule 9 ends with `Search`. This is covered by the DECISIONS entry for rule 9, and the game-designer will reconcile the §13.2 text.

## 계약 갱신 필요 (architect contract sync)

1. ARCHITECTURE §2.1: the Query row adds `Session (Texts.ItemName, AD-46 ④), Events, Content`; the Guides row adds `Events, Content` (and `Query`, `State` if not listed — GuideConditions already used them). Show Query → Session in the §3.1 graph.
2. IC-16 `BotRunResult`: add `int RejectedCommands`, and state that `Fingerprints` holds 16-hex FNV-1a digests of `GameSession.Fingerprint()` (or rename the field).
3. IC-16 `BalanceSummary`/`BalanceMetric`: the public members `Runs, Finished, RejectedCommands, Starters, Metrics, AllPass, Find(id), ToMarkdown()` and `BalanceMetric` (id, label, unit, ValueTenths, Min/Max, Pass, N), plus the metric id scheme (`win_rate`, `win_rate:<starter>`, `boss1_reach`, `boss1_win`, `win_time_median`, `floor_time_median`, `boss1_level_median`, `boss2_level_median`, `boss1_allies_mean`, `boss2_allies_mean`, `light_zero_rate`, `dim_no_fruit_rate`, `boss2_light_median`, `death_share:<n>`, `death_share:<starter>:<n>`, `floor1_death_gap`).
4. IC-15: the members of `StatusInfo`, `MoveInfo` and `TrapInfo` (for example Slot, CooldownTurnsLeft, Remaining, CountsActions, trap Name/Description), which the P15 info panel will bind to.
5. ~~IC-16 `ReferenceBot` comment~~ — **resolved by R-2**: the bot no longer reads `LastResult`, so `내부 상태 = 층 도착 시각만` holds. IC-15 should note that `ThrowPath` reflects only creatures the party can see (DECISIONS, R-1).
6. (design, game-designer) CONTENT §13.2: the knot preference order (sturdy → nimble → resonance, replace only with a more preferred kind) and rule 9 (walking fallback across revealed traps and unused springs, then Search). Both are already in DECISIONS.

## Checklist summary

1. Spec/AC: satisfied. The §13.2 deviations (knot order, rule 9) are recorded decisions.
2. Conventions: Core has no UnityEngine; no `Assume`.
3. Boundaries: no new module dependency from the fix (Guides already used State); no cycle.
4. Null/invalid: the GuideTracker guard handles a missing hero; KnotRank handles an unknown id.
5. Performance: Sim 38/38 in 7.5 min, the same as round 1; rule 9 runs only when rules 1–8 give nothing.
6. No duplication: rule 9 reuses `DistanceField` and `MovementRules.Approach`.
7. Regressions: the full suite and Sim pass. Two existing tests were updated from Wait to Search for rule 9, which is correct.
8. Tests: the required items are met; the remaining gaps are W-5 and W-6.
