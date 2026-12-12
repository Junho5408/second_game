# QA: SPIRITDEPTHS-051 — Sim 시간 예산(AD-69): 검사를 유지한 채 Sim 재사용·인코딩 최적화

- Agent: qa-engineer. This is test-infrastructure work, not a QA pass of a feature.
- Branch: worktree based on `claude/blissful-albattani-jbtdzm` @ 3331ae7 (044 + 045 merged). Commits:
  - e6b4d72: shared run sets, encode once, trap set;
  - 5d286e0: SPIRITDEPTHS-054 frozen-ally exemption in the AC-08 checker (coordinator's extra item);
  - f42938a: parse once;
  - fix round 1 (review R-1 + W-1): the 054 exemption widened to every rule-9 Search for (a), and SimRunCache names a
    run that throws.
- Inputs: QA 045 report §2–§3 (option (b)), DECISIONS AD-59 / AD-68 / AD-69, task file, and the SPIRITDEPTHS-054 design text
  (read-only, from the 054 worktree): FEATURE_SPECS F-025 AC-08 and CONTENT_SPECS §13.2 9번.
- **Result: all three acceptance criteria PASS.**
  - Two containers were used (§2).
  - Same container (the one the final commit ran on):
    - full `TestCategory=Sim`: 18 min 15 s → **14 min 51 s**;
    - QA 퍼즈·정책: 662.2 s → **435.1 s** (budget 480 s).
  - Container of 2026-12-07 (e6b4d72, before parse-once):
    - full Sim: 15 min 47 s → **13 min 27 s**;
    - QA 퍼즈·정책: 562.3 s → **423.0 s**.
  - No check, sample, run, seed, premise or assertion was removed.
  - Every Sim result is identical before and after (§3.1). The only additions are the 054 counters (sealed and target
    mode), which are 0 on all 900 runs, before and after fix round 1.
  - The same mutants are detected (§3.2).
- Production code: unchanged. Only `Tests/EditMode/Core/Bot/` and `Tests/EditMode/Core/Qa/` were touched.

## 1. Acceptance criteria

| Criterion | Result | Evidence |
|---|---|---|
| AC[0] full Sim ≤ 15 min, QA fuzz/policy ≤ 480 s, table before/after | PASS (thin margin on the slower container) | §2 |
| AC[1] nothing removed: same per-test sample/decision counts; same mutants detected | PASS | §3 |
| AC[2] verify_core passes; check_meta OK; no production code changed | PASS | §5; `git diff 3331ae7 --stat` touches only `Tests/EditMode/Core/{Bot,Qa}/` and this report |

## 2. Sim time per category (full runs, 4 cores)

Every run is a full `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` and passed 50/50. Wall time is
from `time`. Category sums come from the TRX per-test durations, with the QA 045 class → category map.

- Before = the tree at 3331ae7, run from a scratch copy.
- The container was replaced between 2026-12-07 and 2026-12-12. The new one is about 12–17 % slower on code this task did
  not touch (save, bot, gen and ai categories), so each container has its own before/after pair.

| Category (budget) | 12-07 before | 12-07 after (e6b4d72) | 12-12 before | 12-12 after (f42938a, final) |
|---|---|---|---|---|
| QA 퍼즈·정책 (≤ 480 s, AD-69) | 562.3 | **423.0** | 662.2 | **435.1** |
| — Qa013 LeakFuzz + BotPolicy (incl. Recorder) | 327.4 + 113.8 = 441.2 | 0.3 + 300.9 = 301.2 | 394.1 + 131.3 = 525.4 | 0.3 + 294.6 = 294.9 |
| — Guide / Qa010 / Qa011 / Qa008 / Qa007 | 58.4 / 24.0 / 20.7 / 14.6 / 3.3 | 59.0 / 24.4 / 20.9 / 14.1 / 3.4 | 65.2 / 27.6 / 24.2 / 16.3 / 3.5 | 67.8 / 27.4 / 24.3 / 16.6 / 4.0 |
| 저장 퍼즈 (≤ 360 s) | 263.4 | 268.4 | 298.3 | 311.2 |
| 봇·밸런스 (≤ 180 s) | 75.4 | 70.1 | 83.1 | 84.0 |
| 생성 (≤ 120 s) | 22.2 | 22.8 | 24.7 | 26.2 |
| AI (≤ 60 s) | 16.6 | 16.1 | 17.9 | 19.7 |
| 그 밖 (≤ 60 s) | 0.2 | 0.2 | 0.3 | 0.3 |
| Sum of test times | 940.0 | 800.5 | 1086.3 | 876.5 |
| **전체 wall (≤ 15 min)** | 15:47 | **13:27** | 18:15 | **14:51** |

- On 12-12, 5d286e0 (before parse-once) took 15:04 (QA 470.0 s) on a quiet machine. The same commit took 16:15 (QA 497.4 s)
  while other sessions ran tests on this machine (load average 13–18). That is why parse-once (f42938a) was added: one
  parse instead of six per sample took the probe from 11.89 to 10.14 ms per sample, single-threaded on 9 runs.
- **Margins on the slower 12-12 container:**
  - total: 9 s under 15 min;
  - QA: 45 s under 480 s.
  - The unchanged save category moves by ±5 % between runs (298 / 311 s), so a busy or slower machine can still cross
    15:00.
  - Going over is a report item, not a test failure (AD-59).
  - Further lossless reductions would have to come from tests this task did not change: the save fuzz (311 s) and
    Qa013GuideSim (68 s).
  - One option was tried and dropped: caching enum and Pos text in `PartyView`. It gave no measurable gain (10.14 →
    10.39 ms per sample), so it was reverted.
- Where the time went:
  - The leak probe rides on the policy play of seeds 1–100: one play instead of two.
  - The 900 runner runs are played once for BotSim and the Recorder test (Recorder 54.8 s → 0.1 s).
  - Each leak sample is encoded and parsed once instead of six times.
  - `AddHidden` uses a trap set.

## 3. Equivalence

### 3.1 Same runs, samples, decisions and results
- Scratch probe (not committed), run in two trees:
  - **Old tree (3331ae7):** computes, exactly as the old Sims did, `Qa013.Play(seed, starter)` for the 900 runs,
    `Qa013.LeakFuzz(seed, starter, 2, 100000)` for the 300 runs, and `BotRunner.Run` for the 900 runs.
  - **New trees:** read `Qa013SimRuns.Traces()`, `Qa013SimRuns.LeakReports()` and `BotSimRuns.F025.Items`.
  - Every object is dumped with every field, recursively: counters, lists, dictionaries, nullable values, the first-5
    example strings of every leak part, fingerprints.
- e6b4d72 vs old: **byte-identical**. 2,102 lines, 20,969,853 bytes, SHA-256 `56974ee6…22c0b0` for both.
  - 900 traces, 387,229 decisions.
  - 300 leak runs, 64,221 samples; the per-run sample counts are equal too.
  - 900 runner results.
- f42938a (final) vs old: identical once the new field `IceboundAllySwapSearches=0;` is removed (same SHA-256 as above). That
  field is 0 in all 900 traces.
- Encode-once premise, measured in the old tree: at every one of the 385,326 `Copy(w)` calls inside the 64,221 samples (6 per
  sample), `SaveCodec.Encode(w)` equalled the encoding taken at the start of the sample. **0 mismatches.**
- Parse-once rests on two facts:
  - `SaveCodec.Decode(text)` of a save it wrote is `WorldDecoder.Decode(JsonReader.Parse(text)["world"], db, rules)`
    (code read);
  - `JsonValue` has only read-only fields.

  The final dump above confirms it end to end.
- The full Sim runs print the same premise numbers.
  - All 152 non-timing lines are identical in both baselines (12-07 and 12-12) and in the 12-07 after run.
  - In the final run they are identical except for one appended field on the AC-08 line: "sealed Searches exempt as
    frozen-ally swaps (SPIRITDEPTHS-054) 0".
  - Fix round 1 changes only the AC-08 checker (the exemption condition) and adds the target-mode counter. The game runs
    and the probe are untouched. Its policy-class run prints the same decision, rule, segment, streak and QA 045 lines; the
    AC-08 line now ends "sealed 0, toward a target 0".
  - The lines include:
    - decisions 387,229 with the same rule counts;
    - AC-08: 25 segments in 22 runs, longest 29 turns, Search streak 3;
    - QA 045 checks 1704 / 427 / 56 / 81 / 94 / 25;
    - leak: samples 64,221, unidentified infos 7,901, hidden traps in view 9,979, vision-skipped 142; aim candidates
      127,026, lines through unseen 1,215, wilds on doors 950,475;
    - guides G01..G12 and 25 run-end premises;
    - the §13.1 balance table.

### 3.2 Same mutants detected (scratch copies; each mutant applied, built, run, restored)
Filters:
- Leak (`L*`) and production bot (`P*`) mutants, both trees: `Qa013LeakFuzzSimTests|Qa013BotPolicySimTests`.
- AC-08 / oracle mutants (`C*`, `O*`):
  - old tree: `Qa013BotPolicySimTests.EveryDecisionOf900RunsFollowsTheRuleOrder`. In the old tree LeakFuzz plays with
    `checkPolicy: false`, and the Recorder test does not use the checker.
  - new tree: `Qa013LeakFuzzSimTests|…EveryDecision…`. The shared set builds both anyway.
- Mutant definitions are the QA 045 ones (`L1`–`L5` as in the QA 045 report §3 table, `P2`–`P4`, `C1`–`C13`, `O1`–`O3`).

**Sim level (24 mutants per tree): identical.** For every mutant, both trees have the same failing tests and the same
"depends on hidden state in N runs" counts. The failure messages (first 500 characters of each, timings masked) are
identical too, including the length of the violation list.

| Mutant | Old tree 3331ae7: failing Sim test (runs / message) | New tree f42938a | Same |
|---|---|---|---|
| L1 aim sees unseen creatures | Aim 60, BUG1_ForMove 46, ThrowPath 292 runs | same | yes |
| L2 guide sees unseen piles | — (not found; the QA 045 gap) | — | yes |
| L3 inspect shows a hidden trap | Inspect 300 runs | same | yes |
| L4 bolt stops at an unseen wild | Aim 60, BUG1_ForMove 46 runs | same | yes |
| L5 door open under an unseen wild | ThrowPath 14 runs | same | yes |
| P2 bot ignores the stairs target | EveryDecision… (violation list 8,690 chars) | same | yes |
| P3 frontier tie keeps last (y, x) | — (no such tie in the 900 runs) | — | yes |
| P4 first step by shortening direction | EveryDecision… (40,297 chars) | same | yes |
| C3 (b) segment always exempt | EveryDecision… premise "segments were held to the 52-turn bound": 0 | same | yes |
| C13 no revisit reset on a goal change | EveryDecision… (2,329 chars) | same | yes |
| O1 oracle tie-break dropped | EveryDecision… (39,036 chars) | same | yes |
| C1, C2, C4–C10, C12, O2, O3 | — (the 900 runs have no case at the changed bound or path) | — | yes |

- These mutants were already Sim survivors in QA 045 and are caught by the non-Sim tests (below).
- The passed counts differ only because the new-tree C/O filter also includes the LeakFuzz class.

**Non-Sim level (`Qa045Rule9OracleTests`; the C, O and P mutants, because this task edited the checker code).**
- Every old kill is kept: for all 19 mutants, the old failing set is a subset of the new one.
- The only additional kills come from the 5 new S054 tests:

| Mutant | Old fails | New fails | Extra (S054) |
|---|---|---|---|
| P2 / P3 / C2 / C6 / C7 / C8 / C8b / C9 / C12 / C13 / O2 / O3 | 3 / 1 / 1 / 2 / 1 / 2 / 4 / 1 / 1 / 6 / 1 / 7 | same | none |
| P4 | 4 | 5 | TheCase |
| C1 (a) bound 50 | 3 | 5 | a_AStreakWithoutTheCase, a_b |
| C3 / C5 | 7 / 7 | 8 / 8 | a_b |
| C4 / C10 | 4 / 1 | 5 / 2 | c_TheRevisitCheckIsNotExempt |
| O1 | 5 | 10 | all 5 |

- Runs: 24 + 24 Sim-filter mutants, and 19 + 19 non-Sim. Each was applied in a scratch copy, built, run and restored.
- Both scratch trees were checked clean afterwards with `diff -rq`.
- The first driver job hit its 2-hour background limit after 14 of the 24 new-tree mutants. The remaining 10 ran in a
  separate job, which restored the file the stopped job had left mutated before starting.

## 4. SPIRITDEPTHS-054 exemption (coordinator's extra item)

Wording (054 worktree, read-only):
- **F-025 AC-08:**
  - (a): "꽁꽁인 동료와의 자리 바꾸기가 거부될 것이라 9번이 `Move` 대신 `Search`를 낸 결정이 연속 안에 있어도 제외";
  - (b): "…꽁꽁인 동료와의 자리 바꾸기가 거부될 것이라 `Move` 대신 `Search`를 낸 결정이 있었으면 제외".
- **CONTENT §13.2 9번 수치 한계:** the same case for both bounds, "(둘 다 6단계)" — that is, 봉인 탐색 step 6.

**Fix round 1 (review R-1, Orchestrator ruling):** the exemption follows FEATURE AC-08 (a) "9번이". (a) covers every
rule-9 Search on a normal floor, in both the target branch and sealed search. The hero-on-the-goal-spot condition applies
only to sealed search, where Search is the goal action. (b) stays sealed-only, because segments are sealed-only. (c) is not
exempted. The first version was sealed-only, and the reviewer showed it gives a false (a) report on a compliant bot.

Implementation: `Qa013.IceboundAllySwapSearch` in `Qa013Fixtures.cs`. A decision counts only when **all** of these hold:
- the decision is `Search`, and rule 9 issued it: a rule-9 plan exists and no wild is in sight (`Actual` = "R9"; a Search
  with a wild in sight is `Search-with-enemy`, rule 5's);
- the plan has a frontier or stairs target, **or** it is sealed with k ≥ 1 and the hero is not on the goal spot;
- the "한 칸 다가가기" first step exists;
- the cell it enters holds an ally (not a wild, not the hero) that is icebound;
- the hero is not icebound;
- that `Move` would really be rejected now.

Effect (`Ac08Decide`, normal floors only):
- Such a decision exempts the (a) streak it is in.
- A sealed one also exempts the (b) segment it is in (`SegExempt |= allySwap && sealedCmd`). A non-sealed decision
  closes any open segment first, as before.
- The streak flag is reset with the streak. (c) is not exempted, and nothing else changes.
- The `Trace` counts sealed (`IceboundAllySwapSearches`) and target-mode (`IceboundAllySwapTargetSearches`) cases
  separately. The policy Sim prints both: **sealed 0, toward a target 0 on the 900 runs** (fix round 1, `Qa013BotPolicySimTests`
  alone, 286 s wall). Every other premise number is unchanged (387,229 decisions, 25 segments, longest Search streak 3), so
  no (a) report could disappear.

Crafted cases (`Qa045Rule9OracleTests`, 6 S054 tests, non-Sim):
- `S054_TheCase…`: frozen ally on the sealed first step (2,2). The swap is rejected, the oracle and the reference bot both
  give `Search`, and the case is recognised.
- `S054_NotWider…`:
  - the case is **recognised** for rule 9 toward the stairs with the frozen ally on the first step (flipped by R-1);
  - it is **not** recognised for: Wait or a Move; an unfrozen ally (sealed and target mode); a frozen ally off the first
    step; an icebound hero; the hero on the sealed goal spot; a Search with a wild in sight. The control for the last one
    is the same room with the wild behind the wall, which *is* the case.
- `S054_a_TargetMode…` (new, from the reviewer's probe room: stairs (9,1), hero (6,1), ally at (7,1) on a revealed trap):
  - the **reference bot**, with every decision policy-checked, Searches while the ally is frozen (50 turns, maxTime 30);
  - target-mode cases > 5, a streak > 5, no policy violation, **no (a)**;
  - the same room with the ally not frozen and crafted Searches: no case, and exactly `(a)` is reported.
- `S054_a_b…`: Search-forever with the frozen ally on the sealed first step gives no (a) and no (b). The same run with the
  frozen ally at (2,1) gives (a) and (b).
- `S054_c…`: (c) is still reported after the case.
- `S054_a_AStreakWithoutTheCase…`: a later streak on the same floor without the case is still reported (6 Searches).

Guard mutants (scratch copies):
- First version (`Qa045Rule9OracleTests`):
  - killed: X1 exemption off → 3 fail; X3 icebound hero counts → 1; X5 (b) not exempted → 1; X6 (a) not exempted → 1;
    X7 streak flag not reset → 1; X8 a Move counts → 3;
  - survivors, all equivalent: X2 (the ally need not be frozen: under R-003 a Move onto an ally is rejected, for a hero
    who is not icebound, only if the ally is icebound); X4 (any adjacent frozen ally: the rejected first step must
    itself enter one); X9 (on-spot check dropped: on the spot there is no first step).
- Fix round 1, all applied to the current tree:
  - killed:
    - R1 back to sealed-only → 2 fail (`NotWider`, `TargetMode`);
    - R2 the wild-in-sight check dropped → 1 (`NotWider`);
    - R3 `Ac08Decide` counts sealed decisions only → 1 (`TargetMode`);
    - W1 the SimRunCache run name dropped → 1 (`ARunThatThrowsIsNamedForEveryReader`);
  - survivors, all equivalent:
    - R4: (b) exempted by any case, not only sealed ones. A segment is open only while sealed commands are issued, and
      a non-sealed one closes it first.
    - R5: the "has a target" check dropped. A plan with neither a seal nor a target has no distance field, which is
      already rejected.
    - R6: the sealed on-spot check dropped. On the spot there is no first step.

## 5. What changed (tests only)

- `Bot/SimRunCache.cs` (new): `SimRunCache<T>` is a shared, deterministic, lazily built run set.
  - It is built exactly once (`Lazy`, ExecutionAndPublication) by whichever test reads it first.
  - Runs execute on 4 threads, one index at a time. Each result is stored at its own index, so thread order does not
    matter.
  - Tests get a `ReadOnlyCollection`. The content of every run (every field, recursively) is recorded when the set is
    built and compared on **every** read, so a test that mutated shared state fails the next reader. The outcome cannot
    depend on test order.
  - A run that throws is rethrown with the cache name and run index, so every reader sees which run failed (review W-1).
- `Bot/SimRunCacheTests.cs` (new, 8 non-Sim dotnet tests) covers:
  - each index runs once, at its own index;
  - lazy build, done once;
  - the list is read-only;
  - a change to a value, list, dictionary or nullable field is caught;
  - the order must be a permutation;
  - a run that throws is named for every reader.

  Guard mutants each killed: no content check → 4 fail; results stored by start position → 1 fail; no permutation
  check → 1 fail.
- `Bot/BotSimRuns.cs` (new): the 900 F-025 runs, `BotRunner.Run(TestContent.Db, RuleSetFactory.CreateDefault(), seed,
  starter)`.
  - `BotSimTests.F025_AC01…` aggregates them. Every assertion is kept, plus a run-order check. The §11 time it prints is
    the shared build time + aggregation.
  - `Qa013BotPolicySimTests.TheRecorderEquals…` compares them field by field with the QA traces, as before, plus a
    same-run check.
- `Qa/Qa013SimRuns.cs` (new): one pass plays the 900 policy runs (`Qa013.Play`, policy checked).
  - Seeds 1–100 of each starter also carry `Qa013.LeakProbe(rep, 2, 100000)`, the unchanged LeakFuzz sampling.
  - The leak runs start first, for load balance.
- `Qa/Qa013Fixtures.cs` changes:
  - `LeakFuzz` = `Play(…, checkPolicy: false, probe: LeakProbe(…))`, as before.
  - `LeakProbe` encodes and parses once per sample and decodes the six copies from the parsed tree.
  - `AimFuzz(rep, w)` keeps its signature.
  - `AddHidden` checks pre-existing trap cells in a `HashSet<Pos>` instead of `f.TrapAt(p)`. Each cell is visited once,
    so the check is the same.
  - The 054 exemption (§4).
  - `ExpectedRule9`'s first-step search moved into `FirstStep`, with the same code and order.
- `Qa/Qa013LeakFuzzSimTests.cs`, `Qa/Qa013BotPolicySimTests.cs`: read the shared sets. All assertions are unchanged, plus
  count checks. The policy Sim also prints the two 054 counts.
- `Qa/Qa045Rule9OracleTests.cs`: the 6 S054 tests.

## 6. Verification

| Command | Result |
|---|---|
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 3289/3289 (3275 + 8 SimRunCache + 6 S054), after fix round 1 |
| `dotnet test … --filter FullyQualifiedName~Qa013BotPolicySimTests` (fix round 1) | PASS 2/2, 286 s wall; 054 cases sealed 0, target 0; all other premise lines unchanged |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` (full, f42938a) | PASS 50/50, 14 min 51 s (12-12 baseline 18 min 15 s) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-051` | OK (also `--role qa`: OK) |
| `git diff --stat 3331ae7 HEAD` | 13 files, all under `Tests/EditMode/Core/{Bot,Qa}/` (+ .meta); no production code |

## Bugs
None. All mutants were applied only in scratch copies.

## Untested areas / notes
- Unity EditMode/PlayMode were not run here; the task has no `unity-*` item.
  - The new shared-run files are `#if !UNITY_5_3_OR_NEWER` (dotnet only, like the Sims).
  - The `Qa013Fixtures` and `Qa045Rule9OracleTests` changes compiled in Unity use public Core APIs only:
    `SaveCodec`, `JsonReader`, `JsonValue`, `WorldDecoder`, `Side`, `PartyMode`, `ScenarioBuilder.Mode`.
  - They also use NUnit calls from the CODING_CONVENTION allowlist.
- Coupling:
  - The leak Sim now pays for the 900 policy runs, even when run alone with a filter, and the policy Sim pays for the leak
    probe.
  - A crash in any of the 900 runs fails both classes, with the same exception from the shared `Lazy`. Since fix round 1,
    that exception names the cache and the run index.
  - Review W-2 (dotnet-only helpers and `Parallel` in a light test): left as is; the Orchestrator records the convention
    exception.
- Mutant L2 (unseen item piles) is still not found by LeakFuzz, before and after. This is the coverage gap reported in
  QA 045, unchanged.
