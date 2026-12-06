# Review — SPIRITDEPTHS-013 (P11 정보 조회·자동 조준·상황 가이드·기준 봇·밸런스 시뮬)

- Reviewer: code-reviewer · Branch: `worktree-agent-a1659c68da032370f`
- Reviewed commits (task only): 65b2fee, d221877, 539c653, f641182, 2ebb838, 0b55bf0 (+ 54fb902 status). The changes merged from main in 81726f5 (040/012) are not reviewed here.
- **RESULT: CHANGES_REQUESTED**

## Verification

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-013` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 3140/3140 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test --no-build --filter TestCategory=Sim` (Core.Tests) | 38/38 passed in 7.7 min. 900 runs + aggregation took 9.7 s (budget 180 s). One run on a single thread: mean 58 ms, max 634 ms. The BalanceReport matches the developer's numbers exactly (win rate 3.6%, floor-1 death share 83.6%). |
| Probes (scratchpad, Core only): death traces, knot pickups, Wait streaks | see below |

## Key checks

1. **Bot vs CONTENT §13.2, and the 83.6% floor-1 deaths.** I checked every rule in `ReferenceBot.Decide` against §13.2 0–8 and the notes: rule order, the hp 35/60/70 and ribbon 40 thresholds, the bot score (power×S/100, non-damage 8), the spring rule, party mode, and "no Search, no Send". Apart from the knot rule (R-2) and the corridor-trap stall (W-1), the code follows the policy. My own death-trace probe (40 seeds × 3 starters) gave 112 deaths, 94 of them on floor 1. In 73 of the 94 the fatal fight began with the hero at hp% ≥ 70, 45 had more than one wild in sight, none had a healing dew in the bag, and Rest was never rejected. Typical cases: sparknut#2 takes puddlit L1 `물방울 쏘기` 13 dmg twice (20 HP hero); sparknut#3 takes 12 + 9 in one turn from two awake wilds. **Verdict: content/rules damage balance, not a bot bug.** That belongs to the tuning task (§13.3 knobs).
2. **R-023 / no information leak (InfoQuery).** OK. A hidden secret door is shown as a wall with wall name and effect. Unknown cells return Unknown with no creature, items or trap. Remembered cells show only the remembered top item. Hidden traps are not shown. An unidentified item shows only the assigned name plus "아직 무엇인지 모른다". **But** the throw preview `Targeting.ThrowPath` leaks hidden creatures (R-1). Remembered terrain shows the current tile (W-3).
3. **Determinism.** OK. The bot has no Dictionary or hash ordering. Runs are independent, and results are stored by index with `Parallel.For`. Aggregation is a sequential integer loop, and the starter order follows the input order. AC-02 compares two parallel passes run in opposite order. The Sim numbers match the developer's run on another machine.
4. **Dependencies vs ARCHITECTURE §2.1.** There is no cycle; Session/HostWiring only names Guides in a partial declaration. The table is out of date, though: Query uses Session (`Texts.ItemName`, AD-46 ④), Events and Content, and Guides uses Events and Content. See "계약 갱신 필요" 1.
5. **GuideTracker writes the profile through the host.** This matches IC-14a (an observer may `Append` GuideTriggered) and IC-15 ("GuidesSeen 추가"). The world, its time and the fingerprint are untouched (AC-05 test). Guides off means no event and no record. One edge case remains (W-2).
6. **0b55bf0 test adaptation.** It does not weaken anything. Qa012SaveFuzzTests now leaves out only `GuideTriggered`, which is host-observer output that a plain session never produces, from the event string. All simulation events are still compared. PersistenceTests now gives both hosts the same profile and adds the premise assertion `GuidesSeen` equal, so the full event lists, guides included, are still compared.

## Required fixes (CHANGES_REQUESTED)

### R-1 (medium) — the throw preview reveals creatures the party cannot see
- Where: `Core/Query/Targeting.cs:146-149` (`ThrowPath`) and `:232-237` (`BlocksFlight`).
- Problem: the path stops at any creature (`w.CreatureAt`), and a door counts as open whenever anyone stands on it. Party vision is never checked. F-026 says the cursor moves over non-visible cells (drawn red) while the path and landing preview is still shown. A path that ends early at an unseen cell therefore reveals a hidden wild. Pre-review probe: a sleeping clodpup at (4,1) behind tall grass is not visible, yet `ThrowPath((5,1))` lands at (4,1) while `InfoQuery.Inspect((4,1))` correctly returns Unknown.
- Impact: this breaks the no-info-leak principle (R-023, CONTENT §14) on a P11 query surface that the P15 UI will bind to.
- Fix: in the preview, a creature, or a door standing open because of one, counts only when its cell is in party vision. For a valid target (visible and in range) the preview then shows what the party knows. If a hidden creature on the line would make the real throw stop earlier, note that the preview intentionally differs (ask the Orchestrator to record it in DECISIONS). Add a TargetingTests case: a hidden creature behind tall grass must not cut the path, and a visible one does.

### R-2 (medium) — the knot rule depends on the unsaved `LastResult`, and rules 2–4 can skip it
- Where: `Core/Bot/ReferenceBot.cs:122` and `:174-200` (`KnotDecision`), and the class summary. The contract is IC-16: `Decide // 결정적, 내부 상태 = 층 도착 시각만 → 저장 불필요`.
- Problem: "a knot of another kind picked up in the last step → equip it" reads only `s.LastResult`. LastResult is not saved; `ContinueRun`/`FromWorld` + `Start()` replace it, and so does any step in between. Rules 2, 3 and 4 (healing dew, rest or spring at hp% ≤ 35, fruit at light ≤ 100, sturdy dew or tempering charm) and rule 1 (a learn choice from the same step) run before the knot rule. When one of them fires right after the pickup, the new knot is never equipped, which goes against §13.2 "매듭은 주으면 주인공에게". In my probe (100 seeds × 3) all 27 different-kind pickups were equipped on the next decision, so the effect on the balance numbers is small today. The contract violation (Decide is not a function of the saved state) and the policy gap are still real.
- Fix: decide from saved world state. Either record the last picked-up knot in World (saved), or define the rule from the bag, for example "the bag holds a knot whose kind the hero does not wear and that was not unequipped by the bot". Or move the knot check ahead of rules 2–4 and still remove the LastResult dependency. Then update the summary. If you keep LastResult, the architect has to change the IC-16 comment; say so in the completion report. Tests: picking up a different-kind knot gives `Equip`; picking up a same-kind knot gives no `Equip`; picking up while hp% ≤ 35 and no dew is still equipped later.

### R-3 (medium) — the bot tests do not pin the §13.2 guards, boundaries, rule order or "nearest" choices
- Where: `Tests/EditMode/Core/Bot/ReferenceBotTests.cs`, rule tests at lines 94-330.
- Problem: the pre-review mutation runs kept all 30 tests passing with each of these changes: rule 2 without the "no wild in sight" guard, `hpPct > 60` changed to `>= 60`, `< 70` changed to `<= 70`, the tempering charm removed from rule 4, the farthest item chosen in rule 7, the farthest wild in rule 5, rule 3 placed before rule 2, the different-kind knot never equipped, and the farthest frontier in rule 8. `Rule8_ExploresTheNearestFrontierThenTheStairs` checks neither "nearest" nor "then the stairs". `Rule3_LightAbove100KeepsTheFruit` asserts only `!= "UseItem(0)"`. Lines 101 and 396 use `Assume.That`, which is not on the CODING_CONVENTION §2 W-03 allowlist and makes a broken premise Inconclusive instead of Failed.
- Impact: the next balance-tuning task relies on the bot following §13.2 exactly, and BotRunTests/BotSimTests check only reproducibility. A regression in the policy would silently skew every tuning number.
- Fix: add exact-command tests with ScenarioBuilder:
  - (a) hp% 35, a wild in sight, no dew, a remembered spring → the fight command, not Travel or Rest;
  - (b) hp% exactly 60 with an unknown dew → no use (rest);
  - (c) hp% exactly 70, no wild → no rest;
  - (d) an identified `charm_temper` → `UseItem(slot)`;
  - (e) low hp and light ≤ 100 with both a healing dew and a fruit → the dew (rule 2 before rule 3);
  - (f) wilds at distance 1 and 3 → act on the nearer one, plus a distance tie broken by hp%;
  - (g) two visible items at different Travel distances, and a (y, x) tie;
  - (h) rule 8: two frontiers at equal walking distance → the smaller (y, x); a frontier nearer in Chebyshev distance but farther to walk → the walking-nearest one; with everything remembered → `Travel(stairs)` (or rename the test);
  - (i) the knot tests from R-2;
  - (j) `Rule3_LightAbove100KeepsTheFruit` asserts the exact command;
  - (k) replace `Assume.That` with `Assert.AreEqual(..., "premise: …")` / `Assert.IsTrue`.

### R-4 (medium) — no test checks how the Recorder collects the §13.1 metric inputs
- Where: `Core/Bot/BotRunner.cs:118-200` (Recorder) and `Tests/EditMode/Core/Bot/BotRunTests.cs:87-104`.
- Problem: no real run asserts Boss1/2 entry level and allies, ReachedBoss1, Boss1Won, FloorDurations (normal floors only), LightHitZero, DimWithoutFruit, Boss2EntryLight or DeathFloor. The BalanceReport tests use hand-made `BotRunResult`s. Deleting `_boss1Won = true`, or counting the boss-floor duration, leaves every non-Sim test green.
- Impact: these values are the tuning input.
- Fix: run a victory seed (the pre-review saw seed 11 win with all three starters; check it again) and assert: ReachedBoss1, Boss1Won, both entry levels set, `FloorDurations.Count == 8`, DeathFloor null. For a defeat seed, assert DeathFloor equals the floor of death and the FloorDurations count matches the normal floors cleared. Optionally add a ScenarioBuilder or short run with light ≤ 100 and no fruit → DimWithoutFruit.

## Warnings (do not block; the Orchestrator decides)

- **W-1 (medium, spec gap → Orchestrator/game-designer)** — `ReferenceBot.cs:345-356` (`TravelPassable`), `:272-309`. A revealed trap in a one-cell-wide corridor cuts off the only way to the unexplored area. Travel (R-019) never crosses a revealed trap, so no frontier can be reached. If the stairs are not remembered, the 500-turn rule cannot help either, and the bot waits until light 0 and death. I reproduced it: sparknut, puddlit and frostbun #37 waited 282, 424 and 469 turns in a row on floor 2 with no wild in sight, then died at light 0. The pre-review found 6 of 300 runs. The code follows §13.2 literally, so this is a spec gap, but it biases `light_zero_rate` and the death shares by about 2% of runs. Action: game-designer adds a §13.2 fallback line, for example "no reachable frontier or stairs → `Move` one step along the shortest walking path, which may step onto a revealed trap (R-025 allows that Move)", and DECISIONS records it. The developer then implements it and adds a test with a corridor trap and unknown stairs that expects a Move, not a Wait. Best done before the tuning task reads the numbers.
- **W-2 (low)** — `Guides/GuideTracker.cs:24` evaluates the guides on the step that ends the run as well. A hero who faints at hp 0 fires G12 ("R로 쉬어…"), and G04 if a weak wild is in sight. They are then marked seen and used up on the result screen. Suggestion: return early when `s.World.Run.Ended` is true or the hero's Hp ≤ 0, and add a GuideTests case for it.
- **W-3 (low, pre-existing model)** — `Query/InfoQuery.cs:41`: a remembered cell shows the current tile, while R-004 says the remembered terrain. Unseen tall grass trampled into short grass therefore shows up. FloorState has no remembered-terrain array. Either add one or have the architect record in DECISIONS that this leak is accepted, the same way the renderer handles it.
- **W-4 (low, test quality)**:
  - `BotRunTests.BalanceReport_ComputesTheSection13Metrics` never asserts `floor1_death_gap` (500 and Pass=false with the sample data) or any `death_share:<starter>:<n>`, and checks Pass for only two metrics.
  - `TargetingTests.cs:63,67,79,110` set `LastHeroTargetId` through the internal setter without the AD-21 reason comment. A real `UseMove` can build that state.
  - `GuideTests.G04_ABossOrSummonDoesNotCount` covers only the summon. Add a boss case or rename the test.

Pre-review findings: I re-checked all 15 and keep them, with these mappings. contract-02 and correctness-5 are merged into R-2. contract-03, tests-unity-01, -02 and -03 are merged into R-3. tests-unity-04 is R-4. correctness-4 is R-1. correctness-1 is W-1, kept at medium as a spec gap. correctness-3 is W-2, correctness-6 is W-3, tests-unity-05/06/07 are W-4, and contract-04/05 are below.

## 계약 갱신 필요 (architect contract sync)

1. ARCHITECTURE §2.1: the Query row adds `Session (Texts.ItemName, AD-46 ④), Events, Content`; the Guides row adds `Events, Content`. Show Query → Session in the §3.1 graph.
2. IC-16 `BotRunResult`: add `int RejectedCommands`, and state that `Fingerprints` holds 16-hex FNV-1a digests of `GameSession.Fingerprint()` (or rename the field).
3. IC-16 `BalanceSummary`/`BalanceMetric`: the public members `Runs, Finished, RejectedCommands, Starters, Metrics, AllPass, Find(id), ToMarkdown()` and `BalanceMetric` (id, label, unit, ValueTenths, Min/Max, Pass, N), plus the metric id scheme (`win_rate`, `win_rate:<starter>`, `boss1_reach`, `boss1_win`, `win_time_median`, `floor_time_median`, `boss1_level_median`, `boss2_level_median`, `boss1_allies_mean`, `boss2_allies_mean`, `light_zero_rate`, `dim_no_fruit_rate`, `boss2_light_median`, `death_share:<n>`, `death_share:<starter>:<n>`, `floor1_death_gap`). The tuning task and QA read these ids, so fix them in the contract.
4. IC-15: the members of `StatusInfo`, `MoveInfo` and `TrapInfo` (for example Slot, CooldownTurnsLeft, Remaining, CountsActions, trap Name/Description), which the P15 info panel will bind to.
5. IC-16 `ReferenceBot`: the comment `내부 상태 = 층 도착 시각만` holds only once R-2 is fixed. If the LastResult dependency stays, change the comment.

## Checklist summary

1. Spec/AC: the IC-15/16 surface and the F-020/021/022/025 ACs are covered. F-025 AC-03 is reported as a measurement. The §13.2 fidelity gaps are R-2 and W-1. The no-leak gap is R-1.
2. Conventions: Core has no UnityEngine and uses integer arithmetic. `Assume.That` is not on the W-03 allowlist (R-3).
3. Boundaries: no cycle; the §2.1 table needs a sync.
4. Null/invalid: argument checks are present; Decide on an ended run throws.
5. Performance: well inside the §11 budgets.
6. No duplicated implementation found: the bot reuses Targeting, ActionScoring and MovementRules.
7. Regressions: the full suite and Sim pass. The guides observer changes host event lists, and 0b55bf0 adapts the affected tests correctly.
8. Tests: insufficient for the bot policy and the Recorder (R-3, R-4).
