# Review — SPIRITDEPTHS-051 (Sim 시간 예산 AD-69 + 054 꽁꽁 동료 예외 오라클) — re-review

- Reviewer: code-reviewer
- Branch: worktree-agent-a306a2d68f22895b2. Base commit: 3331ae7.
- Round 2 reviewed: `git diff d93fe34 HEAD`, i.e. fix commit 9e18e0d, status commit df6d944 and Orchestrator note afdb522. The round-1 diff (e6b4d72, 5d286e0, f42938a, c444820) was reviewed in round 1 and is unchanged.
- Specs used:
  - FEATURE_SPECS F-025 AC-08 (a)(b)(c), as merged by SPIRITDEPTHS-054.
  - CONTENT §13.2 9번 (6단계, 수치 한계).
  - DECISIONS AD-13, AD-69.
  - CODING_CONVENTION §2 and §[Sim] (AD-22).

## Result: **APPROVED_WITH_WARNINGS**

R-1 is resolved. The AC-08 (a) frozen-ally exemption now covers every rule-9 Search:
- the target (frontier or stairs) branch;
- sealed search, where the on-goal and k = 0 exclusions apply only to sealed plans.

The (b) segment exemption stays sealed-only, which matches the FEATURE text, and (c) is still not exempt. W-1 is implemented. Two items remain, both Orchestrator documentation work outside this task's file_scope: W-2 and checker finding X-1. They do not block.

## Verification run by the reviewer (round 2)
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-051` | OK |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS 3289/3289 (round 1: 3287, plus the new S054_a_TargetMode test and SimRunCache's ARunThatThrowsIsNamedForEveryReader) |
| `dotnet test Games/SpiritDepths/Core.Tests --no-build --filter "TestCategory=Sim&FullyQualifiedName~Qa013BotPolicySimTests"` | Passed 2/2 in 6.4 min. EveryDecisionOf900RunsFollowsTheRuleOrder took 5 m 14 s and TheRecorderEqualsQasMeasurementOnAll900Runs took 1 m 9 s. Premise lines are unchanged: 25 segments in 22 runs, 133 decisions, longest streak 3, 1704 target decisions with 427 tie-breaks. The new line reads "rule-9 Searches exempt as frozen-ally swaps: sealed 0, toward a target 0". |

I did not re-run the full Sim category. The fix touches only the oracle used by the policy test above. Round-1 budgets (14:51, 435.1 s) are unaffected: the extra work per decision is one `VisibleWilds` call, and only on rule-9 Searches.

## Round-1 required items: resolution
| Item | Required | Status | Evidence |
|---|---|---|---|
| R-1.1 | (a) flag for any rule-9 Search: target or sealed, hero not on a sealed goal, first step into an icebound ally, hero not icebound, Move invalid now | **Resolved** | `Qa013Fixtures.cs` `IceboundAllySwapSearch`: `plan.Sealed ? Spots.Count == 0 \|\| hero on Goal : !plan.HasTarget`. A new `VisibleWilds(w).Count > 0 → false` guard excludes a Search that is not rule 9's; only R9 and Wait-no-enemy get a plan, and `c.Kind == Search` is required. In `Ac08Decide`, `allySwap = normal && IceboundAllySwapSearch(...)` no longer requires `sealedCmd`. |
| R-1.2 | Keep the (b) exemption sealed-only | **Resolved** | `ac.SegExempt \|= allySwap && sealedCmd` |
| R-1.3 | Flip the target-mode assertion; add an (a) streak test from the probe room; keep a target-mode "not wider" case | **Resolved** | In `S054_NotWider`, the stairs-target case now asserts `IsTrue`. Wait is false, a thawed ally is false (premise `Move(E)`), and wild-in-sight is false with a wild-hidden control. The new `S054_a_TargetMode_…` test: the reference bot produces more than 5 target-mode cases with a streak over 5, and there are no policy or AC-08 violations. The unfrozen control with crafted Searches still reports exactly "(a)". |
| R-1.4 | Count target-mode cases separately in the Sim premise print; update QA report §4 | **Resolved** | Added the `IceboundAllySwapTargetSearches` counter. The policy Sim prints "sealed 0, toward a target 0", which I reproduced. QA report §4 and the header were updated. |
| W-1 (optional) | Name the cache and index of a run that throws | **Done** | `SimRunCache.Build` wraps `run(i)` and rethrows `InvalidOperationException("<name> run <i> threw …", e)`. Unit test `ARunThatThrowsIsNamedForEveryReader` covers two readers. The optional probe-level isolation was not done, and the warning remains in round-1 form: detection is unaffected. |
| W-2 (warning) | Record the convention exception | **Open (Orchestrator)** | Not in DECISIONS or CODING_CONVENTION. See X-1. |

## Checker findings: disposition
| Id | Verdict | Disposition |
|---|---|---|
| X-1 (low) | **Confirmed** | `grep -n 051 Docs/DECISIONS.md` finds only the AD-69 row. afdb522 touched only the task file. The task note says W-2 was "recorded by Orchestrator", but no record exists on this branch. The code comments and QA §4 cite an "Orchestrator ruling on the 051 review R-1". The only trace of that ruling is the Orchestrator's task note (afdb522, notes[2]), which instructs the FEATURE "9번이" reading. The code needs no ruling, because it follows the FEATURE AC-08 (a) text. Kept as **warning W-3** below. It is outside file_scope and does not block. |

## Warnings
### W-2 / W-3 (low, Orchestrator, before merge): the convention exception and the "ruling" cited in the code are not in DECISIONS
- **Location:**
  - `Games/SpiritDepths/Docs/DECISIONS.md`: no 051 row besides AD-69.
  - `Games/SpiritDepths/Docs/tech/CODING_CONVENTION.md` §2 (Parallel banned outside [Sim]) and the [Sim] (AD-22) paragraph (only `…SimTests.cs` are wrapped).
  - Citations: the `Qa013Fixtures.cs` `IceboundAllySwapSearch` doc and the `Ac08Decide` comment ("Orchestrator ruling on the 051 review R-1"), and `Reports/qa/SPIRITDEPTHS-051.md` §4.
- **Problem:**
  - `Bot/SimRunCache.cs`, `Bot/BotSimRuns.cs`, `Qa/Qa013SimRuns.cs` and the light test `Bot/SimRunCacheTests.cs` are wrapped in `#if !UNITY_5_3_OR_NEWER`.
  - SimRunCacheTests uses `Parallel` (through the cache) and `Interlocked` outside a [Sim] test.
  - The task note says the exception was recorded, but no record exists.
  - The code cites a ruling that exists only as a task note.
- **Impact:** None on behaviour. A future reviewer or architect cannot find the basis for the exception or for the (a) reading, and the convention text contradicts the merged code.
- **Fix (Orchestrator):** Add a DECISIONS row covering two points:
  1. Dotnet-only Sim run-set helpers and their unit tests may be wrapped in `#if !UNITY_5_3_OR_NEWER` and may use Parallel. Alternatively, have the architect amend CODING_CONVENTION §2 and AD-22.
  2. Optionally: the AC-08 (a) frozen-ally exemption covers every rule-9 Search, following FEATURE "9번이", and (b) covers sealed Searches only.

### W-1 (low, carried over, partly addressed): one crash in the shared run set fails every reader
The run index and cache name are now reported. Probe and oracle exceptions still abort the shared Play, so they fail every Qa013 policy, leak and Recorder test together. This affects diagnostics only. Optional follow-up.

## Checklist (round 2 delta)
1. **Spec / AC:**
   - The exemption matches FEATURE AC-08: (a) applies to rule 9, (b) to sealed search only, and (c) is not exempt.
   - The hero-icebound exclusion is kept.
   - The AC-1 and AC-2 equivalence evidence from round 1 is unaffected. The policy Sim premise counts are identical, and the only addition is the new counter.
2. **Architecture and boundaries:** Test code only, within file_scope. No production change. Scope check OK.
3. **Invalid states:** The new guard handles `plan.DistToGoal == null`. The plan is non-null only for R9 and Wait-no-enemy, and the Search kind is required.
4. **Performance:** Negligible. `VisibleWilds` runs only after the cheap guards pass.
5. **Tests:** Both directions are now pinned:
   - target mode is the case;
   - thawed ally, Wait, wild in sight, on-spot and k = 0 are not;
   - an end-to-end streak runs on the reference bot;
   - the control still reports (a).
6. **Unity compatibility:**
   - `AllyRoom` and `StairsAllyRoom` use the existing ScenarioBuilder API.
   - The new assertions (`Greater`, `AreEqual`, `CollectionAssert`, `Assert.Catch`) are on the allow-list except `Assert.Catch`. That one is used only in SimRunCacheTests, which is dotnet-only.

## Round 1 history (summary)
- Result: **CHANGES_REQUESTED** (d93fe34).
- The speed-up itself was sound:
  - runs, samples and assertions were kept;
  - shared sets were guarded against mutation;
  - budgets were met (Sim 14:51, QA fuzz/policy 435 s);
  - verify_core PASS 3287/3287; check_meta and scope check OK.
- R-1 (medium, required): the AC-08 (a) frozen-ally exemption was limited to sealed decisions, against FEATURE "9번이". A reviewer probe on the stairs-target room showed a compliant bot failing "(a) 15 Searches in a row". `S054_NotWider` pinned the narrow reading.
- W-1 (low): a shared-run crash fails all readers, with no index.
- W-2 (low): convention deviation by the dotnet-only run-set helpers and a light test using Parallel.

## 계약 갱신 필요
None for INTERFACE_CONTRACTS. All additions are `internal` test helpers in the test assembly:
- `SimRunCache<T>`, `BotSimRuns`, `Qa013SimRuns`;
- `Qa013.LeakProbe`, `Qa013.IceboundAllySwapSearch`, `Qa013.FirstStep`;
- the `Trace.IceboundAllySwapSearches` and `Trace.IceboundAllySwapTargetSearches` counters.

No Core API changed. The W-2 convention exception belongs to the architect or Orchestrator (CODING_CONVENTION §2 / DECISIONS), not to the contract.
