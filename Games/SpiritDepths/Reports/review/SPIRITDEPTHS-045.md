# Review round 2 — SPIRITDEPTHS-045 (fix round 1: R-1, R-2, §13.2 9번 봉인 탐색, AC-07/AC-08)

- Reviewer: code-reviewer
- Branch: worktree-agent-a6a6301254508b85f
- Diff reviewed: a5f0ccf..HEAD (cb81c69, 60b0e89)
- Specs: CONTENT_SPECS §13.2 9번 (봉인 탐색 1–6, 보장, 수치 한계, 보스 층), §13.4 049. FEATURE_SPECS F-025 AC-06, AC-07, AC-08.

## Result: **APPROVED_WITH_WARNINGS**

The production code follows §13.2 9번 봉인 탐색 step by step. The pre-review cross-checked it against an independent implementation of rule 9 on 20,000 random rooms, every decision of the 14 K-1 runs, and boss floors 5/10, with 0 mismatches. R-1 and R-2 are fixed as requested. K-1 is resolved: Qa013BotPolicySimTests passes, and AC-08 (a)(b)(c) are asserted with the spec's bounds (5 / 10 hasted, 52 turns), which are not loosened.

What is left are four test-strength gaps (W-1..W-4). None of them hides a defect in the current code. All are in `Tests/`, which the QA pass may edit, so I send them to QA instead of starting another developer round. **W-1 and W-2 are required before COMPLETED.** QA adds them in its pass.

## Verification run by the reviewer

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-045` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 3246/3246 (55 s) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test --no-build --filter "TestCategory=Sim&(FullyQualifiedName~BotSimTests.F025_AC01_AC03_AC06\|FullyQualifiedName~Qa013BotPolicySimTests)"` | 3/3 pass, 3.1 min. AC-06 AllPass: win rate by starter 33.3 / 32.6 / 44.3, light 0 10.7%, dim + no fruit 28.0% (label "(150)"), boss-1 win 74.7%, boss-2 Lv 14.0, boss-2 light 204.5, frostbun floor-3 death share 22.1%. These equal the developer's numbers and the CONTENT §13.4 049 column. AC-08: 25 sealed segments in 22 runs (133 decisions, 0 on boss floors), longest segment 29 turns (≤ 52), longest Search streak 3 (≤ 5), k max 4, P max 10. |

As instructed, I did not run the full Sim category. "50/50, 17m21s" comes from the developer's note. The Sim budget belongs to the QA pass (AD-68).

## Production code (`Core/Bot/ReferenceBot.cs`)

- `FallbackDecision` (:333-364): the target search is unchanged (walk-nearest frontier, (y,x) ties, else stairs). A target with no valid step → `Search`, or `Wait` if Search is rejected. No target → `SealedSearch`. This matches the 9번 text and step 6.
- `SealedSearch` (:376-417):
  - A = the hero's cell plus every cell the rule-9 walk reaches (step 1).
  - B = cells outside A, next to A, remembered or visible, and a wall or hidden secret door (step 2).
  - The greedy cover keeps the first cell in (y,x) order on ties (`n > best`), and the spots are sorted in (y,x) order (step 3).
  - D is measured over all (A cell, spot) pairs within A, and P = D + 3 (step 4).
  - τ = `(Now − ArrivalTime).FloorTurns` is floor of the difference, and m = floor(τ/P) mod k (step 5).
  - On the spot or k = 0 → Search; else a step toward the spot, and a rejected Move → Search → Wait (step 6).
  - The bot keeps no state, and scratch fields are rebuilt on each call.
- Null safety and performance: this path runs only when rule 9 has no target. Allocation is O(W·H), and the cover is O(|A|·|B|·k). Even on a boss arena (A 223, k 8) the cost per decision is negligible.
- Core still has no `UnityEngine`, and no new dependency was added.

## Tests (fix round)

- R-1: `BotSimTests.F025_AC01_AC03_AC06_…` asserts `summary.AllPass` and lists any off-target metrics. The class doc is updated. Fixed.
- R-2: `BotRunTests.BotRunner_FillsLightDimFromTheBalanceData_AndTheLabelShowsIt` runs the real `BotRunner.Run` with lightDim 150 and with lightDim 120 (`DbWith`), and checks the label for "(120)". Fixed.
- AC-07 (a)(b)(c) are exact command@time sequences, identical to the FEATURE_SPECS text. Further tests cover the memoryless property (a new bot each decision), a rejected Move → Search (icebound), and the oracle's own plan for the AC-07 room (A 32, B 28, S_0/S_1, D 5, P 8).
- The changed tests follow the new rule and are not weakened:
  - `Rule9_NothingToDoAndNoPath_…` is now two assertions: Move(NE) toward S_0 (3,1), then Search on it.
  - The no-ally test moved the hero onto the spot.
  - Qa013Recorder frostbun#20 → #82, because the new rule rescued #20. The premise asserts are kept.
  - `maxSearch ≤ 2` was replaced by AC-08 (a) with the spec's bound 5. This is the spec's new value, not a loosening: the rule now Searches on purpose at most ⌈P/2⌉ times.

## Pre-review findings (re-checked)

### W-1 (medium, required — QA): nothing pins τ = floor of the difference with a fractional arrival time (pre-review spec-1, **agreed**)
- Location: `Tests/EditMode/Core/Bot/ReferenceBotTests.cs:179-187` (`SealedRoom`) and :242 (AC-07 c). Production line: `Core/Bot/ReferenceBot.cs:413`.
- Problem: every AC-07 scenario uses a whole arrival time (0 or 8). With a whole arrival time, floor(now − arrival) = floor(now) − arrival, so the mutant `w.Now.FloorTurns - w.Floor.ArrivalTime.FloorTurns` passes every non-Sim test. The pre-review measured 125/125 on the Bot/Qa013 filter. The 900 runs contain no fractional sealed state, and the oracle (`Qa013Fixtures.cs:697`) uses the same correct formula, so the Sim cannot catch it either. The fractional case can happen in play: GameTime counts quarter turns, and 신속 makes Search cost 1.0.
- Impact: a later refactor could break step 5 without any test failing.
- Fix: add a non-Sim case: `B().RoomKnown(13,4).Wall((9,1),(9,3),(9,4)).SecretDoor((9,2)).Stairs(12,2).Light(500).Time(8.5).Spawning(0, 0.75)` with the hero sparknut Lv1 at (3,2). Assert the premises now 8.5 and arrival 0.75. Then assert `Decide == "Search()"`: τ = floor(7.75) = 7, so S_0, which is the hero's own cell. The mutant gives τ 8 → S_1 → Move(E). Optionally add the mirror case with the hero at (6,2), expecting a Move toward (3,2). This is correct per the spec. I checked the arithmetic.

### W-2 (medium, required — QA): the stairs-target branch of rule 9 lost its only fast guard, and the oracle does not check the non-sealed rule-9 direction (pre-review oracle-1, **agreed**)
- Location: `Tests/EditMode/Core/Bot/ReferenceBotTests.cs:769` (`Rule9_OnlyTheStairsBehindARevealedTrap_WalksTowardThem`). `Tests/EditMode/Core/Qa/Qa013Fixtures.cs:422` (`Mismatch` accepts R7-9→R9 unchecked) and :636 (`PlanRule9` returns without the target).
- Problem: I confirmed by hand that if the bot ignores the stairs target, the sealed search takes over. With the trap at (3,1) and the hero at (1,1), S_0 = (3,1) lies east of the hero, so the test still sees Move(E). Before this change the same mutant fell back to Search in place, and the test failed. The oracle checks only the sealed plan. When rule 9 has a target, it accepts any Move or Search.
- Impact: a regression in the target choice of rule 9 (frontier or stairs) is caught only by accident, through AC-08 (a) streaks in the 900-run Sim.
- Fix: (1) make :769 discriminating. Put the trap at (7,1) and the hero at (6,1), and expect Move(E). By hand: the mutant's spots are S_0 = (3,1) and S_1 = (7,1), τ 0 gives the goal (3,1), so the mutant answers Move(W). (2) In the Qa013 oracle, have `PlanRule9` also return the non-sealed target (the walk-nearest frontier with (y,x) ties, else the stairs) and its distance field. Then require either a Move one rule-9 step closer, or Search/Wait only when no valid shortening Move exists. This can share code with W-3.

### W-3 (low, QA): the oracle does not check the sealed Move's tie-break (pre-review oracle-2, **agreed**)
- Location: `Qa013Fixtures.cs:732-737` (`SealedMismatch`, Move branch).
- Problem: the oracle accepts any shortening Move. The "한 칸 다가가기" rule adds smallest d² to the target, then the fixed direction order. Only AC-07's Move(E) (not NE/SE) pins the d² case for rule 9.
- Impact: small. The bot uses the shared `MovementRules.Approach`, which has its own tests.
- Fix: in the `stepExists` loop, keep the best candidate (minimal d², then the fixed direction order from GAME_RULES) and require `c.Dir` to equal it. Apply the same check in the non-sealed check from W-2.

### W-4 (low, QA): nothing proves the AC-08 checker can report a violation (pre-review oracle-3, **agreed**)
- Location: `Qa013Fixtures.cs:785-890` (`CloseSearchStreak`, `CloseSegment`, `Ac08Decide`, `Ac08AfterStep`). `Qa013BotPolicySimTests.cs:83`.
- Problem: the real bot produces 0 violations. A checker regression that makes it lenient would pass every test: for example a bound of 50 instead of 5, `SegExempt` always true, or the revisit set cleared on every Move. I read the checker against AC-08 (normal floors only, no crossing of floors, hasted 10, icebound exempt, slowed/icebound/asleep/dazed segment exemption, a teleport cut, a revisit reset on goal change or teleport, the segment ending at the next decision or at run end) and found no leniency bug today.
- Fix: add a non-Sim self-test in the existing "the oracle itself is not vacuous" style. Feed crafted decisions or a stub bot (one that Searches in place, and one that walks back and forth to one spot) through the Ac08 state machine. Assert that (a), (b) and (c) are each reported, and that icebound or slowed suppresses (a) or (b). Optionally make the Sim assert > 0 for: segments without exemption, sealed decisions on a goal other than S_0, and revisit-checked Moves.

### Not taken from the pre-review
None. I agree with all four findings and their severities. I changed only who fixes them, because all four are in QA's file scope.

### Additional observation (info)
- Thin margins after 049: frostbun win rate is 44.3% against a 46.7% cap, and dim + no fruit is 28.0% against a 25% floor. They are inside their targets. They should be watched in the AD-68 normalisation, as in round 1 W-2.
- Round 1 W-1 (the wording of AC[0]) and W-3 (the AiStepEquivalence re-baseline was not reproduced) still stand. The Orchestrator should record them.

## 계약 갱신 필요 (architect — architect-owned files are outside 045's scope)

1. IC-16 `BotRunResult`: new public member `int LightDim { get; }`. The internal constructor has a new trailing parameter `int lightDim`.
2. IC-16 `BalanceReport.Aggregate`: runs with different `LightDim` → `ArgumentException` ("runs measured with different lightDim values").
3. IC-16 metric `dim_no_fruit_rate`: the Name is `"빛 ≤ 희미함 기준(<lightDim>) + 열매 없음 차례가 있었던 런 비율"`.
4. IC-16 ReferenceBot rule paragraph ("샘 규칙"): add the dim rule from §13.2 '희미할 때 쉬지 않음' (F-025 AC-05).
5. INTERFACE_CONTRACTS.md:588 (`LightChangedEvent`): "Dim(1~`lightDim` 100)" → 150, or "balance.lightDim".
6. DATA_STRUCTURE.md:293 (balance.json example): `"lightDim": 100` → 150.
7. **IC-16 rule 9 + 봉인 탐색 (CONTENT §13.2 9번 "계약 동기화")**:
   - Replace the rule 9 wording "…쪽 `Move`, 그것도 없으면 `Search`" with: a target with no valid first step, or a Move that would be rejected → `Search` (rejected → Wait); no target → 봉인 탐색 (A/B, greedy cover with (y,x) ties, P = D + 3, τ = floor((now − arrival)/1 turn), m = floor(τ/P) mod k).
   - Add the boss-floor handling: the sealed search is allowed in the arena, with no numeric bounds.
   - In "봇 결정성·상태", the times used are the current time and the floor arrival time, not only the arrival time.

---

# Review — SPIRITDEPTHS-045 (밸런스 1차: 봇 '희미할 때 쉬지 않음' + lightDim 파급 + 시험 갱신 + 재측정)

- Reviewer: code-reviewer
- Branch: worktree-agent-a6a6301254508b85f
- Base commit: 9ed1e23 (task file). Reviewed commits: 6c5d8a5, 253fa89. The 044 data on this branch was reviewed separately (APPROVED_WITH_WARNINGS).
- Specs: CONTENT_SPECS §13.2 '희미할 때 쉬지 않음', §13.3 lightDim 150, §13.4. FEATURE_SPECS F-025 AC-05/AC-06, F-010 AC-10, F-015 AC-01/02.

## Result: **CHANGES_REQUESTED**

The bot rule and the lightDim ripple are correct and match the spec. The re-pinned and re-valued tests are justified, and I found no weakened assertion. Two reasons stop approval:
1. Task AC[2] says "the full Sim filter passes". It does not: Qa013BotPolicySimTests fails ('no Search loop', 14/900 runs). This is the known §13.2 rule 9 gap for sealed secret rooms. SPIRITDEPTHS-049 fixes the spec, and 045 then needs a fix round to implement it.
2. Two gaps owned by 045 leave the task's own central criteria without a test: F-025 AC-06 is never asserted (R-1), and the runner path of the new `BotRunResult.LightDim` is not tested (R-2). Both are small and inside 045's file_scope. Do them in the same fix round as the 049 change.

## Verification run by the reviewer

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-045` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS, 3238/3238 (59 s) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test --filter "TestCategory=Sim&FullyQualifiedName~BotSimTests.F025_AC01"` | 900 runs, 103.7 s on 4 threads. Every §13.1 line OK: win rate 35.8%; starters 33.6 / 31.3 / 42.6; boss-5 reach 76.3%; boss-1 win 74.9%; light 0 12.1%; dim + no fruit 28.8%; boss-2 light 207; frostbun floor-3 death share 22.0% (172 deaths). Label reads '빛 ≤ 희미함 기준(150)'. These equal the developer's numbers and CONTENT §13.4. |
| `dotnet test --filter "TestCategory=Sim&(GenSimTests.F010_AC10\|GenSimTests.F015_AC02)"` | 2/2 pass. Asleep: floor 1 72.15%, floors 2–4 59.57%, floors 6–9 29.43%. Floor-6 sturdy mean 0.478, floor-1 ribbon mean 0.543. |
| grep for a hard-coded dim 100 in Core/ and Scripts/ | no hit (task AC[3]) |

I did not run the full Sim category (18 min), as instructed. The Qa013BotPolicySimTests failure and the 18m25s run time come from the developer's task note and the orchestrator brief.

## Production code

- `Core/Bot/ReferenceBot.cs:378-404`: `RestOrSpring` first tries a Travel to a remembered unused spring, which is §13.2 "샘이 먼저". If no spring is usable, it returns `null` when light ≤ `balance.lightDim` and the bag holds no `small_glow_fruit` or `glow_fruit`. Both callers (rule 2 at :121, rule 6 at :140) fall through on `null`, so rule 2 → 3…9 and rule 6 → 7…9, as §13.2 and AC-05 (a)/(d) require. The threshold is read from the balance data. No null risk: `DimWithoutFruit` reads only World/Content, and a null floor reaches the same check.
- `BotRunner.cs:137/200`, `BotRunResult.cs`, `BalanceReport.cs`: the dim threshold travels with each result, and the report label is built from it. Rejecting mixed lightDim runs is reasonable, because the `dim_no_fruit` flag means something different under each threshold.
- `HudTexts.DefaultLightDim` is now 150 (a fallback only; the real value still comes from balance.json). The LightBand, GuideConditions, HudLayer and UiPalette changes are comments only.
- Core has no UnityEngine, there is no new dependency, and the performance cost is negligible (one balance lookup and two bag scans per rest decision).

## Test changes (changes.txt cross-checked)

Spot-checked against the specs: ReferenceBotTests AC-04/AC-05 (HP 12/7/18 → hp% 50/29/75, premises asserted), the Rule2/Rule6 boundary tests (now `Stats(20,…)`, so the 35/60/65/70% boundaries stay exact), DewTests F-013 AC-05 (Lv5 → max HP 40, as AC-05 writes), Qa011RuleTests (light bands 150/151; lamp faints at 5/65/125 with floor(24×50/100) = 12 and −1 per 5 turns; drops: 280 = 20 cycles of the 14-card deck, fruit 20 = 15/5), GenSimTests (F-010 AC-10 now checked per floor group; F-015 AC-02 checks floor-6 sturdy and floor-1 ribbon, exactly as the spec text says), Qa013Fixtures oracle (`RestAllowed` mirrors the spring-first and dim rule independently; the `KnownWalk` visible-wild exclusion matches §13.2 "Travel 거리"), and the Qa013Recorder/BotPolicy/LeakFuzz/Guide, AiInstall, SaveRangeFuzz and QaGenDeterminism re-pins. Every re-chosen seed keeps its premise assert with the same threshold, every mutation listed in the Recorder doc is still killed by at least one seed, and the QaGenDeterminism and Qa011Fuzz changes touch only setup. I found no weakened assertion.

The AiStepEquivalenceSimTests SimMixed re-baseline (9 seeds) follows the file's own re-baseline rule. I did not reproduce the developer's evidence that the current code on pre-044 content reproduces the c59a1cd golden values. I accept it as documented in the code comment.

## Findings

### Required fixes owned by 045

**R-1 (medium): F-025 AC-06 is not asserted by any test.** Location: `Tests/EditMode/Core/Bot/BotSimTests.cs:44-67` (`F025_AC01_AC03_900RunsEndAndAreReported`) and the class doc at :17.
- Problem: AC-06 [Sim] asks for AC-01 together with AC-03 (every §13.1 metric inside its target). The test asserts only Runs, Finished, unfinished and rejected. `summary.AllPass` or a metric's `Pass` is asserted only in hand-built BotRunTests. The class doc still says "measured and printed — tuning is a later task", but 045 is that tuning task.
- Impact: the metrics pass today (my run above), but nothing guards them. A data or bot change that pushes a metric out of range still passes the Sim. The margins are thin: dim_no_fruit is 3.8pp above its lower bound, frostbun floor 3 is at 22.0% against a 25% cap, boss-5 reach is 76.3% against 75%, and boss-2 entry Lv is 14 at the upper bound.
- Fix: after the Finished assert, add `Assert.IsTrue(summary.AllPass, <ids of metrics with !Pass, with ValueText/TargetText>)`. Rename the test to `…AC01_AC03_AC06…` and update the class doc: §13.1 is now the completion criterion. The bot is deterministic, so the test will not be flaky.

**R-2 (medium): the runner path of `BotRunResult.LightDim` has no test.** Location: `Core/Bot/BotRunner.cs:200` (`rejected, _dim`); tests `BotRunTests.cs:251` and `:329`.
- Problem: both label tests build BotRunResult by hand (`lightDim: 150/120`). No test reads `.LightDim` from a real `BotRunner.Run`. The pre-review mutated `_dim` into the constant `100`, and the non-Sim suite still passed 3238/3238.
- Impact: task AC[3] ("label reads the lightDim value") has no test on the path it is about. The report label could show a different threshold from the one `DimWithoutFruit` was measured with.
- Fix: in BotRunTests, add a non-Sim test. Run one short run on the real data and assert `r.LightDim == db.Balance.Get("lightDim")` (150). Run again with `GenFixtures.DbWith("balance", "values.lightDim", "120")` and assert `r.LightDim == 120` and that `BalanceReport.Aggregate(new[]{r}).Find("dim_no_fruit_rate").Name` contains "(120)". One seed with a small `maxTime` is enough.

### Blocked by other tasks (known and planned; not counted as 045 code defects)

**K-1: `Qa013BotPolicySimTests.EveryDecisionOf900Runs` fails 'no Search loop' (max 508) in 14/900 runs.** An unidentified charm or a trap teleports the hero into a sealed secret room, and §13.2 rule 9 searches in place until light 0. The spec has no rule for this case. SPIRITDEPTHS-049 (game-designer) fixes §13.2. In 045's fix round, implement the 049 rule and re-run the full Sim filter (task AC[2]).

**K-2: the Sim category takes 18m25s, over the 15-min AD-59 budget** (QA fuzz/policy 652 s > 360 s). AD-68 assigns sample normalisation to the 045 QA pass.

### Warnings (no code change)

**W-1 (low): task AC[0]'s wording "each fails without the new rule" cannot hold for AC-05 (b), (c), (e), (f).** Location: `Tasks/SPIRITDEPTHS-045.json` acceptance_criteria[0] vs `ReferenceBotTests.cs:90-172`.
- By AC-05's own wording, (b) light 151, (c) rule 3 before rule 6, (e) spring first and (f) fruit keeps the rest all give the same command with or without the rule. Only (a), (d), `F025_AC05_TheThresholdIsReadFromTheBalanceData` and `Oracle_DimWithoutFruit_ExpectsNoRest_AndARestIsCaught` fail without it. The pre-review's mutation found 8 failing tests, including the Qa013 Recorder W5 tests and ASparknutVictory.
- The tests are correct and catch every plausible wrong implementation: `<` instead of `≤` → (a)/(b); a missing fruit exemption → (f) and the glow-fruit test; dim checked before the spring → (e); the rule applied only to rule 6 → (d); a hard-coded threshold → the lightDim-120 test. The comment at :91-93 says this openly.
- Recommendation: the Orchestrator records AC[0] as "(a)/(d) fail without the rule; (b)/(c)/(e)/(f) pin its edges", so that QA does not flag it.

**W-2 (low): thin margins in the measured values.** F-010 AC-10 floor 1 asleep is 72.15% against a 73% cap. Boss-2 entry Lv is 14 at its upper bound. Boss-5 reach is 76.3% against 75%. Frostbun floor-3 death share is 22.0% against 25%. All are inside their targets today, but expect them to move in the AD-68 sample normalisation (the 2,700-run noise check).

**W-3 (info): I did not reproduce the AiStepEquivalenceSimTests re-baseline evidence** (see the test changes section).

## 계약 갱신 필요 (architect — architect-owned files are outside 045's scope; 045 has no code change for these)

1. IC-16 `BotRunResult`: new public member `int LightDim { get; }`, the balance.lightDim that `DimWithoutFruit` was measured with. The internal constructor has a new trailing parameter `int lightDim`.
2. IC-16 `BalanceReport.Aggregate`: new exception. Runs with different `LightDim` values → `ArgumentException` ("runs measured with different lightDim values"). The contract currently lists only null → ArgumentNullException and empty / null element → ArgumentException.
3. IC-16 metric `dim_no_fruit_rate`: the Name is now `"빛 ≤ 희미함 기준(<lightDim>) + 열매 없음 차례가 있었던 런 비율"`, built from the runs' lightDim.
4. IC-16 ReferenceBot rule paragraph (INTERFACE_CONTRACTS.md:2582, "샘 규칙"): add the dim rule. "2·6이 쉴 때 샘 Travel이 안 되고 빛 ≤ lightDim이고 가방에 열매(빛열매·작은 빛열매)가 없으면 쉬지 않고 다음 규칙 (§13.2 '희미할 때 쉬지 않음', F-025 AC-05)."
5. INTERFACE_CONTRACTS.md:588 (`LightChangedEvent`): "Dim(1~`lightDim` 100)" → 150, or "balance.lightDim".
6. DATA_STRUCTURE.md:293 (balance.json example): `"lightDim": 100` → 150.
