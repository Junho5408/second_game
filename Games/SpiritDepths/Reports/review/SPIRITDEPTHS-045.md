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
