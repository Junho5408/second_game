# Review — SPIRITDEPTHS-051 (Sim 시간 예산 AD-69 + 054 꽁꽁 동료 예외 오라클)

- Reviewer: code-reviewer
- Branch: worktree-agent-a306a2d68f22895b2. Base commit: 3331ae7. Reviewed `git diff 3331ae7 HEAD`, commits e6b4d72, 5d286e0, f42938a and c444820.
- Specs used:
  - FEATURE_SPECS F-025 AC-08 and CONTENT §13.2 9번 (6단계, 수치 한계), both as merged by SPIRITDEPTHS-054 (2c666c5 on claude/blissful-albattani-jbtdzm).
  - DECISIONS rows AD-69 and 122.
  - CODING_CONVENTION §2.

## Result: **CHANGES_REQUESTED**

The speed-up is sound. Runs, samples and assertions are kept, the shared sets are guarded against mutation, and there is no production change. Budgets are met: full Sim 14:51 and QA fuzz/policy 435 s, as reported.

The 054 frozen-ally exemption is the problem. For AC-08 (a) it is narrower than the FEATURE acceptance text, and a new test pins that narrower reading as required behaviour. I reproduced a false (a) violation on a spec-compliant bot (R-1). The fix is small.

## Verification run by the reviewer
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-051` | OK |
| `git diff --stat 3331ae7` | Only `Tests/EditMode/Core/{Bot,Qa}/` (+4 .meta), the QA report and the task file. No production code. |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 3287/3287 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Scratch probe (dotnet, outside the repo): `Qa013.PlaySession` with checkPolicy on a rule-9 **stairs target** whose first step is a frozen ally | R9=16, policy violations: none. `IceboundAllySwapSearches` 0. `Ac08Violations` = "(a) 15 Searches in a row from t 0 on floor 1 > 5" |

As instructed, I did not run the full Sim category.

## Required fixes

### R-1 (medium, required): the AC-08 (a) frozen-ally exemption is limited to sealed decisions, but FEATURE AC-08 (a) says "9번이"
- **Location:**
  - `Qa/Qa013Fixtures.cs` `IceboundAllySwapSearch` (`if (plan == null || !plan.Sealed || …) return false;`).
  - `Ac08Decide` (`bool allySwap = sealedCmd && normal && IceboundAllySwapSearch(w, plan, c);`).
  - Pinned by `Qa/Qa045Rule9OracleTests.cs` `S054_NotWider_OnlyThatSearchCounts`, in the "Rule 9 with a target (not sealed)" block, which asserts `IsFalse`.
- **Problem:** The 054 texts and the code disagree.
  - FEATURE F-025 AC-08 (a) (054): "꽁꽁인 동료와의 자리 바꾸기가 거부될 것이라 **9번이** `Move` 대신 `Search`를 낸 결정이 연속 안에 있어도 제외". This names rule 9 as a whole.
  - FEATURE limits (b), and only (b), to "봉인 탐색 명령(9번에서 목표가 없을 때 …)".
  - CONTENT §13.2 9번 6 says the rule-9 body's "첫 걸음이 없으면 `Search`" has the same meaning: a rejected Move counts as no first step. So rule 9 with a target issues exactly this Search. The test's own premise confirms it (`ExpectedRule9 == Search()`).
  - The (a) streak counts every normal-floor Search, whichever rule issued it.
  - The hero-icebound exemption that shares CONTENT's "(둘 다 6단계)" parenthesis is applied to every streak. Reading that parenthesis as a restriction for the ally case only is inconsistent.
  - The oracle is therefore **stricter than the acceptance criterion**: a compliant bot gets an (a) failure (probe above).
- **Impact:**
  - It cannot hide a defect.
  - A balance or content change that produces this situation, together with a streak > 5, would fail `EveryDecisionOf900RunsFollowsTheRuleOrder` for a bot that follows the spec.
  - The new test fixes the wrong reading in place.
  - The policy Sim premise line counts only sealed cases, so nobody has measured how often the target-mode case occurs in the 900 runs.
- **Fix:**
  1. Grant the (a) flag for any rule-9 Search on a normal floor: `actual == "R9"`, `plan != null`, plan sealed or with a target. Require all of these:
     - the hero is not on `plan.Goal`;
     - `FirstStep` exists and enters an icebound ally;
     - the hero is not icebound;
     - `ValidNow(Move)` is false.

     For example, relax the `!plan.Sealed` guard in `IceboundAllySwapSearch`, keep `plan.Sealed && (Spots.Count == 0 || hero on goal)` as the only sealed-specific exclusion, and compute `allySwap` without `sealedCmd`. Ac08Decide does not receive `actual`, so pass it in, or rely on `plan` being non-null only for R9 or Wait-no-enemy plus `c.Kind == Search`.
  2. Keep `ac.SegExempt |= allySwap` limited to sealed commands. (b) segments are sealed-only by the FEATURE text, and they are already, through `SegOpen`.
  3. Flip the target-mode assertion in `S054_NotWider` to `IsTrue`. Add an (a) streak test based on the probe scenario: `RoomKnown(9,1)`, revealed trap and stairs, hero (6,1), puddlit ally icebound at (7,1), `maxTime: 100`. Expect no (a) violation and `IceboundAllySwapSearches > 0`. Keep a "not wider" target-mode case with a non-frozen ally.
  4. Count target-mode cases separately in the policy Sim premise print, and update QA report §4.

  The alternative is a game-designer ruling, recorded in DECISIONS, that the exemption is sealed-search step 6 only, with FEATURE AC-08 (a) reworded from "9번이" to "9번 봉인 탐색 6단계가". That is Orchestrator/designer work outside this task's scope. Until it exists, the oracle must follow the FEATURE text.

## Warnings (no fix required in this task)

### W-1 (low): one crash in the shared run set now fails every policy, leak and Recorder test, with no run index
- **Location:** `Bot/SimRunCache.cs` Build (`Parallel.ForEach … i => items[i] = run(i)`, inside a `Lazy` with ExecutionAndPublication) and `Qa/Qa013SimRuns.cs` PlayOne (the leak probe rides on the policy Play).
- **Problem:**
  - An exception from the probe can abort the shared Play. Examples: the raw `FormatException` from `WorldDecoder.Decode`, which was "copy failed" before, or a throw in `AimFuzz`.
  - An exception from the policy oracle can do the same, for example `PlanRule9`'s InvalidOperationException.
  - The aborted Play throws an AggregateException that the `Lazy` caches. Every Qa013 policy and leak Sim test, and the Recorder test, then fails with that same exception, and none of them prints its measurements.
  - Before this change, a leak crash could not reach the policy tests, and the reverse was also true.
- **Impact:** Detection is unchanged and no test can pass wrongly. Only diagnostics and isolation get worse, and only when something is already broken. The QA report discloses the coupling.
- **Recommendation (optional, follow-up):**
  - Wrap `run(i)` in SimRunCache.Build and rethrow with the cache name and index.
  - Catch probe exceptions inside the probe delegate, record them in the `LeakReport` (stop sampling), and have a leak Sim test assert that the count is zero.

### W-2 (low): CODING_CONVENTION §2 (AD-22) deviations by dotnet-only run-set helpers
- **Location:** `Bot/SimRunCacheTests.cs` (non-Sim, run by verify_core) and `Bot/SimRunCache.cs`, `Bot/BotSimRuns.cs`, `Qa/Qa013SimRuns.cs`.
- **Problem:** Two rules are not followed.
  - §2 allows `Parallel` only in [Sim] test code. SimRunCacheTests is a light test, and it runs `Parallel.ForEach` through SimRunCache and uses `Interlocked`.
  - The `#if !UNITY_5_3_OR_NEWER` wrapper is meant for `…SimTests.cs`. Here three helper files and a light test are wrapped, so Unity never runs SimRunCacheTests.
- **Assessment:** The wrapping is technically required, because the helpers serve only guarded Sim tests. There is precedent: the partial guard in `ApproachWildEquivalenceTests` and `SecretRoomEscapeCheck`. Results are stored by index, so there is no determinism risk. Unity compiles, because every reference to a guarded type is itself guarded. This is a convention gap, not a defect.
- **Recommendation:** Have the architect or Orchestrator record the exception in DECISIONS or CODING_CONVENTION §2: dotnet-only Sim run-set helpers and their unit tests may be wrapped and may use Parallel. Alternatively, add a sequential option to SimRunCache for its unit test.

## Checklist
1. **Spec / AC**
   - AC-1 (budgets): met per the QA table (14:51 and 435.1 s; re-measured on 12-07 at 13:27 and 423.0 s). I did not re-measure, as instructed.
   - AC-2 (no check dropped):
     - Same seeds, starters and index mapping. `LeakFirst` is only a schedule, a permutation that is checked.
     - Leak runs 1–100 are a subset of the policy 1–300. The probe receives the same `t.Decisions` index and runs before the decision.
     - checkPolicy does not change the session. The Recorder test compares the final fingerprint with `BotRunner.Run`.
     - `Decode(JsonValue)` is exactly `SaveCodec.Decode`'s success path: same JSON root, header written by Encode, immutable `JsonValue`.
     - `trapCells` is the same test as `TrapAt == null`, because each cell is visited once.
     - All assertions are kept. Only count and run-order asserts were added.
     - QA reports byte-identical dumps and the same 24 mutant kills.
   - 054 exemption: see R-1.
   - AC-3: verify_core PASS, check_meta OK, no production code.
2. **Architecture:** Test code only, in `Tests/EditMode/Core`. The test code that compiles in Unity uses only public Core APIs (`SaveCodec`, `JsonReader`, `WorldDecoder`).
3. **Boundaries:** All within file_scope. Scope check OK.
4. **Invalid states:**
   - `IceboundAllySwapSearch` guards against a null plan, hero or floor, k = 0, the hero on the goal, and a missing first step.
   - SimRunCache validates that the order is a permutation.
5. **Performance:**
   - Every `Items` access serializes all 900 runs by reflection. That cost is included in the measured 435 s.
   - `Qa013SimRuns.Traces()` copies into a new array on each call, which is harmless and isolates callers.
6. **Abstractions:** One generic cache, used twice. That is proportionate.
7. **Regression risk:**
   - Mutation of shared runs is detected on the next read, so results do not depend on test order.
   - `BotSimTests`' §11 print now reports build time plus aggregation, which is equivalent to the old measurement.
   - Isolation is weaker: see W-1.
8. **Tests:**
   - SimRunCache has unit tests: lazy build, every index run once, read-only list, mutation detected in value, list, dictionary and nullable fields, and the permutation check.
   - The five S054 tests cover the sealed case, the cases that are not wider, the (a)/(b) suppression, (c) staying checked, and a later streak still being reported.
   - The target-mode (a) case is tested in the wrong direction (R-1).
9. **Unity compatibility:**
   - The four new files are wrapped whole. Every reference to them is in already-wrapped Sim files (BotSimTests, Qa013BotPolicySimTests, Qa013LeakFuzzSimTests).
   - Unity EditMode still compiles, and still runs Qa013Fixtures and Qa045Rule9OracleTests, including the S054 tests.
   - What is guarded out is the Sim plumbing, which Unity never ran, plus SimRunCacheTests (W-2). That is acceptable.
   - All four `.meta` files are present, with new GUIDs. check_meta is OK.

## Pre-review findings: disposition
| Pre-review id | Disposition |
|---|---|
| contract-1, correctness-1, tests-unity-1 | Agreed, and merged into **R-1**. Re-verified by my own run of the probe: (a) reports 15 Searches > 5 on a compliant bot. I treat it as required: it is the task's stated 054 deliverable, it contradicts the AC text, a new test locks it in, and the fix is small. |
| correctness-2, tests-unity-2 | Agreed, and merged into **W-1** (low). The missing run index already existed in the old code. What is new is the cross-class coupling and the cached exception. |
| contract-2 | Agreed as **W-2** (low, convention only). The wrapping is needed and has precedent. Parallel in a non-Sim test is a real but harmless deviation. |

## 계약 갱신 필요
None for INTERFACE_CONTRACTS. All additions are `internal` test helpers in the test assembly: `SimRunCache<T>`, `BotSimRuns`, `Qa013SimRuns`, `Qa013.LeakProbe`, `Qa013.IceboundAllySwapSearch`, `Qa013.FirstStep`, and the `Trace.IceboundAllySwapSearches` counter. No Core API changed. The W-2 convention exception is for the architect (CODING_CONVENTION §2) and not for the contract.
