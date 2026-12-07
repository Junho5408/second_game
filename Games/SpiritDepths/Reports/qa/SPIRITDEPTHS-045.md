# QA: SPIRITDEPTHS-045 — 밸런스 1차 (희미할 때 쉬지 않음 · lightDim 파급 · 9번 봉인 탐색) — QA pass

- Agent: qa-engineer
- Branch: worktree-agent-a6a6301254508b85f (QA base commit c315633)
- Inputs: review 045 round 2 (W-1..W-4 assigned to QA), CONTENT §13.1–§13.4 (incl. "9번 봉인 탐색 — SPIRITDEPTHS-049"), §13.2 9번 봉인 탐색, FEATURE_SPECS F-025 AC-01..AC-08, DECISIONS AD-59 / AD-68.
- **Result: all acceptance criteria PASS, no defect found in production code. W-1..W-4 closed (tests added, each shown by mutation to fail on the bug). Balance: every §13.1 metric on target in the 900-run report and in the 2,700-run probe, equal to the CONTENT §13.4 049 columns.**
- **AD-68 Sim budget: NOT met — stopped and reported (see §3).** Sampling the QA fuzz down to the 360 s category budget measurably loses real coverage (a door-leak mutant goes from 14 detecting runs to 0–2). Per the brief I did not apply a lossy cap. The over-budget is a report item under AD-59 (not a test failure); it needs an Orchestrator / architect decision.

## 1. Acceptance criteria

| Criterion | Result | Evidence |
|---|---|---|
| Task AC[0] / F-025 AC-05 (a)–(f) Core tests | PASS | `ReferenceBotTests.F025_AC05_*` read against the AC text: room, HP 12 / 7, light 150 / 151 / 0, small fruit, spring first, fruit keeps the rest — all match. (Review round 1 W-1 stands: only (a)/(d) fail without the rule; (b)(c)(e)(f) pin its edges.) |
| Task AC[1] / F-025 AC-06 900 runs, every §13.1 line OK | PASS | Re-run by QA (§4): 900/900 end, 0 rejected, `AllPass`; table = CONTENT §13.4 049 300-seed column, exactly. Asserted by `BotSimTests.F025_AC01_AC03_AC06_…` (AllPass). |
| Task AC[2] F-010 AC-10, changed tests follow ACs, verify_core + full Sim | PASS | verify_core 3275/3275; full Sim 50/50 (§5). F-010 AC-10 is in the Sim run. |
| Task AC[3] no hard-coded dim 100, label reads lightDim | PASS | Review's grep re-checked; report label "빛 ≤ 희미함 기준(150)" in the QA run; `BotRunTests.BotRunner_FillsLightDimFromTheBalanceData_AndTheLabelShowsIt` passes. |
| Task AC[4] F-025 AC-07 (a)(b)(c) | PASS | Command@time sequences in `ReferenceBotTests.F025_AC07_a/b/c` equal the AC text character for character. New: fractional-τ cases (W-1). |
| Task AC[4] F-025 AC-08 (a)(b)(c) on the 900 runs | PASS | 25 sealed segments in 22 runs (25 checked, no exemption), longest 29 turns (≤ 52), longest Search streak 3 (≤ 5), 0 sealed decisions on boss floors, 0 violations. On the 2,700-run probe: 70 segments in 63 runs, longest 31 turns, longest streak 5, 0 violations (= the 049 design measurement). The checker itself is now self-tested (W-4). |
| Task AC[4] BotSimTests asserts AllPass; LightDim from a real BotRunner.Run (150 / 120) | PASS | Code read + run. |

## 2. Review items W-1..W-4 (all closed)

All new tests are non-Sim (run by `verify_core.sh` and Unity EditMode). Mutation runs were done in scratch copies of the tree: the *new* suite on the QA branch, and the *old* suite at c315633 (filter `(Bot|Qa013)&TestCategory!=Sim`, 125 tests).

### Tests added / changed
- `Tests/EditMode/Core/Bot/ReferenceBotTests.cs`
  - **W-1** `F025_AC07_TauIsTheFloorOfTheDifference_FractionalArrival_OnS0Searches` / `…_OnS1WalksBackToS0`: the AC-07 room at now 8.5, floor arrival 0.75 (premises asserted). τ = floor(7.75) = 7 → S_0 (3,2): hero on (3,2) → `Search()`, hero on (6,2) → `Move(W)`.
  - **W-2 (1)** `Rule9_OnlyTheStairsBehindARevealedTrap_WalksTowardThem`: kept the old case and added the discriminating one (trap (7,1), hero (6,1), premise: Travel to (9,1) rejected) → `Move(E)`; a bot that ignored the stairs would be sealed and go `Move(W)` to S_0 (3,1).
- `Tests/EditMode/Core/Qa/Qa013Fixtures.cs` (QA 013 oracle)
  - **W-2 (2)** `PlanRule9` now also returns the non-sealed rule-9 target: the rule-9-walk-nearest frontier with (y, x) ties, else the stairs, with its rule-9 distance field (`HasTarget`, `TargetIsStairs`, `Goal`, `DistToGoal`).
  - **W-2/W-3** `ExpectedRule9` / `Rule9Mismatch`: the one command §13.2 9번 allows — "한 칸 다가가기" with the 9번 blocked cells: neighbours exactly one rule-9 step closer → smallest d² to the goal → fixed order N, NE, E, SE, S, SW, W, NW (written out in the test). That Move if it would be accepted; otherwise `Search`; `Search` rejected → `Wait`. The same check covers the sealed goal spot (it replaces the old "any shortening Move" check). `SealedMismatch` is kept as an alias. The `Play` loop now checks **every** rule-9 decision, not only sealed ones.
  - `PlaySession` (Play on a given session, optional stub `decide`), counters for the Sim premises, and the AC-08 state machine made `internal` for the self-tests. `Play(seed, starter, …)` behaves exactly as before.
- `Tests/EditMode/Core/Qa/Qa045Rule9OracleTests.cs` (new, 27 cases)
  - W-2: stairs target (only `Move(E)` fits; `Move(W)`, `Search`, `Wait` are caught), frontier target, **frontier (y, x) tie** (two frontier columns at walk distance 13 → `Move(NW)` toward (2,1), not `Move(SE)` toward the last of the tie), rejected step → `Search` (icebound), the Play loop reports a non-sealed wrong Move.
  - W-3: d² tie-break for a target (`Move(E)` over NE/SE), equal d² → direction order (`Move(NE)` over SE), sealed d² tie-break (`Move(SE)` over E toward S_0 from (1,1)).
  - W-4: crafted violations fed through the same `Play` loop the Sims use (stub bots in a sealed room without a door: A 32, k 2, P 8) and straight into the state machine: (a) 6 Searches reported / 5 not; hasted bound 10 / 11; icebound exempts (a) and (b); slowed exempts (b) only — (a) and (c) are still reported; (b) the real bot in a doorless sealed room for 100 turns → exactly one (b); boss floors 5/10 exempt, floors 4/6/9 checked; a teleport cuts a segment (0→42→90: none; uncut: one (b)); segments and streaks do not cross floors; (c) a step back onto a cell toward the same goal spot is reported; a goal change or a teleport restarts the revisit check.
- `Tests/EditMode/Core/Qa/Qa013BotPolicySimTests.cs`: prints and asserts > 0 for the new checks on the 900 runs (rule-9 target decisions 1704, target tie-breaks 427, sealed tie-breaks 56, sealed decisions toward a spot other than S_0 81, revisit-checked Moves 94, segments held to 52 turns 25).

### Mutation evidence

Production mutants (`Core/Bot/ReferenceBot.cs`, scratch copies only):

| Mutant | Old suite (125 non-Sim) | New suite (non-Sim) | 900-run policy Sim, old / new oracle |
|---|---|---|---|
| P1 τ = `Now.FloorTurns − Arrival.FloorTurns` (W-1) | **0 fail** | 2 fail (both W-1 tests) | — |
| P1b τ = round(now − arrival) | **0 fail** | 2 fail (both W-1 tests) | — |
| P2 rule 9 ignores the stairs target (W-2) | **0 fail** | 4 fail (`Rule9_OnlyTheStairs…`, `W2_Stairs…`, `W2_ThePlayLoop…`, `W2_W3_…SmallestD²`) | fail / fail |
| P3 frontier tie keeps the last (y, x) (W-2) | **0 fail** | 1 fail (`W2_FrontierTie_…`) | pass / pass (no such tie with different first steps in the 900 runs) |
| P4 first step = first shortening direction, no d² (W-3) | 5 fail (AC-07 only) | 12 fail (incl. W-3 tests and the real runs frostbun#110, puddlit#196 through the Play oracle) | **pass** / fail |

Checker / oracle mutants (`Qa013Fixtures.cs`): every one is killed by the new tests; the 12 checker mutants that also apply to the old file all **pass the old Qa013 non-Sim suite** (33 tests).

| Mutant | Killed by |
|---|---|
| C1 (a) bound 5 → 50 | `W4_a_SixSearches…`, `W4_a_AStreakDoesNotCrossAFloor`, `W4_b_Slowed_ExemptsOnlyTheSegment…` |
| C2 hasted bound 10 → 100 | `W4_a_Hasted_TheBoundIsTen` |
| C3 segment always exempt | 7 tests (`W4_RealBot…`, `W4_NormalFloors…`(4/6/9), teleport, floor, slowed) |
| C4 revisit set cleared on every Move | 4 tests (`W4_c_*`) |
| C5 (b) limit 52 → 100 | 7 tests |
| C6 no teleport cut | `W4_b_ATeleportCutsTheSegment(True,0)`, `W4_c_ATeleportRestarts…` |
| C7 segment crosses floors | `W4_b_ASegmentDoesNotCrossAFloor…` |
| C8 boss floors not exempt / C8b normal floors exempt | `W4_BossFloors_AreExempt(5,10)` / `W4_NormalFloors…(4,6,9)`, `(10)` |
| C9 slowed exempts the Search streak | `W4_b_Slowed_ExemptsOnlyTheSegment…` |
| C10 revisit check skipped when the segment is exempt | `W4_c_Slowed_DoesNotExemptTheRevisitCheck` |
| C12 streak crosses floors | `W4_a_AStreakDoesNotCrossAFloor` |
| C13 no revisit reset on a goal change | 6 tests (incl. `W4_c_AGoalChange…`) |
| O1 oracle tie-break dropped | 8 tests (incl. frostbun#110, puddlit#196 in the Play oracle) |
| O2 Play checks sealed rule-9 decisions only | `W2_ThePlayLoopChecksANonSealedRule9Move` |
| O3 non-sealed target not checked | 7 tests (`W2_*`) |

## 3. AD-68 Sim budget — stopped and reported

### Baseline (QA run on c315633, this container, 4 cores)
Full `--filter TestCategory=Sim`: **17 min 03 s**, 50/50 pass, sum of test times 1017.5 s.

| Category (AD-59 budget) | Time | Largest |
|---|---|---|
| QA 퍼즈·정책 (≤ 360 s) | **622.4 s — over** | Qa013LeakFuzzSim 369.1, Qa013BotPolicySim 120.5, Qa013GuideSim 66.6, Qa010Fuzz 25.3, Qa011FuzzSim 22.3, Qa008AiFuzz 15.2, Qa007FightFuzz 3.4 |
| 저장 퍼즈 (≤ 360 s) | 277.1 s | SaveRangeFuzz 150.1, Qa012SaveFuzz 125.2 |
| 봇·밸런스 (≤ 180 s) | 76.5 s | BotSim |
| 생성 (≤ 120 s) | 24.5 s | |
| AI (≤ 60 s) | 16.9 s | |
| 그 밖 (≤ 60 s) | 0.3 s | |

### What can be capped
- Only `Qa013LeakFuzzSimTests` has a per-run sample count: every 2nd decision of 300 runs (seeds 1–100 × 3 starters) = **64,221 samples** (128,301 decisions; per run min 8 / median 174 / max 406; floors 1–4: 8–9.3k each, 6–9: 6.1–6.8k each, boss 5: 2.4k, boss 10: 1.0k). Cost per sample (single thread): real view 0.9 ms, stripped copy + view 2.0 ms, padded copy + `AddHidden` + view 4.5 ms, `AimFuzz` (4 save-codec copies) 4.7 ms.
- `Qa013BotPolicySim` checks **every** decision of the 900 F-025 runs plus a runner re-run of the same 900 (Recorder = QA measurement); `Qa013GuideSim` checks every step of 900 hosted runs ("fires exactly on the first step its condition holds"). Neither has a sample to cap without dropping the premise.
- So the 360 s QA budget requires LeakFuzz ≤ ~107 s (622 − 369 + x ≤ 360, no margin): about **1/6–1/8 of today's samples**.

### Coverage check of a wider stride (scratch probe, not committed)
I logged every stride-2 sample (decision index, floor, which view parts differed) on the 300 runs, for the real code and for five Query-leak mutants of the BUG-1 class, and replayed every candidate scheme on the log (a stride is a subset of stride 2):

| Leak mutant (`Core/Query` …) | stride 2 (now) | 8 + 1st decision per floor | 12 + 1st/floor | 16 + 1st/floor |
|---|---|---|---|---|
| L1 line/door blockers see unseen creatures (`SeenCreatureAt` ignores vision) | 292 runs | 291–292 | 290–291 | 289–290 |
| L3 `InfoQuery` shows hidden traps | 300 | 300 | 300 | 300 |
| L4 bolt stops at an unseen creature (ForMove/Aim — the BUG-1 shape) | 60 runs (70 samples) | 17–20 | 10–16 | 8–10 |
| **L5 door counts as open under an unseen creature (ThrowPath)** | **14 runs (14 samples)** | **2–4** | **1–4** | **0–2** |
| L2 guide G-xx sees unseen item piles | 0 (LeakFuzz never varies unseen piles — see untested areas) | 0 | 0 | 0 |

(Ranges = two stride offsets.) Samples: 64,221 → 17.5k / 12.3k / 9.7k. Estimated full-run LeakFuzz time ≈ 120 s / 90 s / 75 s → QA ≈ 375 / 345 / 330 s.

- The rare states (an unseen wild standing on a door or on a bolt line near the hero) occur in single decisions, so any stride loses them roughly in proportion; the result also depends on the stride offset. **L5 drops from 14 detecting runs to 0–2 at every stride that fits the budget.** This is the same kind of state that found QA 013 BUG-1 (8 of 300 runs at the time). The dedicated non-Sim regressions (`Qa013TargetingLeakTests` BUG1_Beam / W6_*) still kill L4 and L5, but the Sim would no longer find a new defect of that kind on real floors.
- A gate such as "sample every 2nd decision when an unseen door is within 9" does not help: that holds in 57k of the 64k samples.
- Lossless reductions exist but are not enough. Estimates: encode the world once per sample (save 5 × 0.45 ms of 12.2 ms ≈ 18 %); a trap-cell set in `AddHidden` (≈ 7 %); reuse the 900 `BotSim` runner results in the Recorder test (−57 s, but that changes the developer's `BotSimTests`); let LeakFuzz ride on the policy traces of seeds 1–100 (−25 s). Together that is ≈ −165 s: total ≈ 14.2 min (under 15), but QA ≈ 455 s (still over 360).

**Decision needed (Orchestrator / architect, AD-59 table owner):** (a) accept the coverage loss and use stride 16 + first decision per floor (QA ≈ 330 s, total ≈ 12 min). I prototyped this and reverted it; it is ready to apply. Or (b) apply the lossless changes and raise the QA 퍼즈·정책 budget to about 8 min. Or (c) keep stride 2 and raise both budgets (now 17 min / 10.4 min). QA recommends (b): it keeps the only real-floor check of the rare leak states and still brings the total under 15 minutes. As the brief requires, nothing lossy was committed, and the Sim files are unchanged except for the added premise checks.

## 4. Balance QA (independent of the developer)

QA ran `BotRunner` + `BalanceReport.Aggregate` and, separately, QA's own `Qa013.Play` traces on the same seeds. From the traces it computed every §13.1 rate itself, ran the oracle on every decision, and checked AC-08 on every run. Runner vs trace mismatches: **0** (900 and 2,700 runs).

| Metric | Target | QA 900 runs (seeds 1–300) | §13.4 049 300-seed | QA 2,700-run probe (seeds 1–900) | §13.4 049 900-seed |
|---|---|---|---|---|---|
| 승률(전체) | 20–40% | 36.7% | 36.7% | 36.9% | 36.9% |
| 불씨톨 / 퐁당이 / 서리토 | ±10%p | 33.3 / 32.6 / 44.3% | same | 31.8 / 34.1 / 44.7% | same |
| 5층 보스 도달률 | ≥ 75% | 77.3% | 77.3% | 77.2% | 77.2% |
| 보스1 승리율 | ≥ 70% | 74.7% | 74.7% | 76.3% | 76.3% |
| 승리 시각 / 일반 층 시각 (중앙값) | 2400–3600 / 180–400 | 2507 / 277 | same | 2519 / 277 | same |
| 보스1 / 보스2 입장 Lv, 동료 | §13.1 | 7 / 14, 1.3 / 1.7 | same | 7 / 14, 1.3 / 1.7 | same |
| 빛 0 | ≤ 15% | 10.7% | 10.7% | 9.7% | 9.7% |
| 열매 없이 희미함(≤ 150) | 25–60% | 28.0% | 28.0% | 28.1% | 28.1% |
| 보스2 입장 빛 | 100–350 | 204.5 | 204.5 | 206.5 | 206.5 |
| 1층 사망 비율 / 스타터 간 차이 | ≤ 25% / ≤ 10%p | 4.5% / 5.8%p | same | 3.8% / 7.1%p | same |
| 서리토 3층 사망 비율 | ≤ 25% | 22.1% (37/167) | same | **24.7% (123/497)** | 24.7% (123/497) |
| 끝남 / 거부 명령 | all / 0 | 900/900, 0 | same | 2,700/2,700, 0 | same |
| 최장 연속 Search (AC-08 a) | ≤ 5 | 3 | 3 | **5** | 5 |
| AllPass | — | yes | — | yes (every line OK) | — |

- **No metric is out of target**, and both columns equal CONTENT §13.4 049 exactly. The developer's 900-run numbers are reproduced too.
- Boundary metrics (2,700 runs):
  - frostbun floor-3 death share: 24.7% against a 25% cap, a margin of 0.3pp. Two more frostbun floor-3 deaths out of 497 would cross the cap: 125/497 = 25.2%.
  - dim + no fruit: 28.1% against a 25% floor, a margin of 3.1pp.
  - boss-5 reach: 77.2% against a 75% floor, a margin of 2.2pp.
  - frostbun win rate: 44.7% against a cap of overall + 10 = 46.9%, a margin of 2.2pp.
  - boss-2 entry Lv median: 14, exactly at the upper bound.
  - The longest Search streak, 5, also equals the AC-08 (a) bound.
  - All of these are inside their targets. Any data or bot change should re-check them on 900 seeds, as §13.4 says.
- Info (no defect): `BalanceReport` rates are floored to 0.1 % (IC-16 "비율 = floor(수 × 1000 / 전체)"). For cap metrics this lets an actual value up to 0.1pp over the cap pass (e.g. 25.08 % → 25.0 % OK). This is the contract, and it does not matter at today's margins. QA's own rounded values differ only in the last digit, for example win 36.8 % (331/900) shown as 36.7 %.
- F-025 AC-05..AC-08 spot check against the spec text: AC-05 (a)–(f) setups and expected commands match; AC-07 (a)(b)(c) sequences match exactly; the AC-08 checker implements normal floors only, no floor crossing, bound 5 / 10 hasted / icebound exempt, segment ≤ 52 with the slowed/icebound/asleep/dazed exemption and teleport cut, and the revisit reset on a goal change or teleport. All are now pinned by W-4. AC-06 is asserted (`AllPass`).

## 5. Final verification (QA branch, after the QA tests)

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 3275/3275 (3246 + 29 new) |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | PASS 50/50, **16 min 01 s** (sum of test times 955.5 s). Policy Sim prints: AC-08 25 segments / 22 runs, longest 29 t, Search streak 3; QA 045 checks 1704 / 427 / 56 / 81 / 94 / 25 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-045 --role qa` | OK |

Per-category Sim time (final run; LeakFuzz code unchanged from the baseline, so the 17:03 → 16:01 difference is machine noise, about 6 %):

| Category (AD-59 budget) | Final run | Baseline | Within budget |
|---|---|---|---|
| QA 퍼즈·정책 (≤ 360 s) | 574.8 s (LeakFuzz 339.6, BotPolicy 113.2, Guide 58.5, Qa010 24.6, Qa011 21.3, Qa008 14.3, Qa007 3.3) | 622.4 s | **no** (§3) |
| 저장 퍼즈 (≤ 360 s) | 267.2 s | 277.1 s | yes |
| 봇·밸런스 (≤ 180 s) | 74.7 s | 76.5 s | yes |
| 생성 (≤ 120 s) | 22.3 s | 24.5 s | yes |
| AI (≤ 60 s) | 16.3 s | 16.9 s | yes |
| 그 밖 (≤ 60 s) | 0.2 s | 0.3 s | yes |
| **전체 (≤ 15 min)** | **16 min 01 s** | 17 min 03 s | **no** (§3) |

The new rule-9 oracle checks add no measurable time: the policy Sim took 113.2 s here and 120.5 s at the baseline.

## Bugs
None found. No production defect was found; every mutant above was introduced only in scratch copies.

## Untested areas / notes
- Unity EditMode / PlayMode: not run here. The task still has `unity-editmode` and `unity-playmode`, which the Orchestrator settles through CI. The new tests use only the CODING_CONVENTION allowlist and internal Core members already used by other EditMode tests (`World.SetNow`, `FloorState.SetRemembered`, `Creature.Pos` setter, all under `InternalsVisibleTo("SpiritDepths.Tests.EditMode")`).
- P3 (frontier tie order) is caught only by the new non-Sim test. The 900 runs contain no rule-9 frontier tie whose candidates lead to different first steps.
- LeakFuzz never varies unseen **item piles** (`StripHidden` / `AddHidden` change creatures, traps and secret doors only). So a guide or view that read unseen piles (mutant L2) would pass the leak Sim. `Qa013GuideSim` checks guide timing, not leaks. This is a coverage gap of the QA 013 fuzz, not a product defect; it is outside this task.
- Review round 1 W-1 (AC[0] wording) and W-3 (AiStepEquivalence re-baseline not reproduced) still stand for the Orchestrator's record.
