# Review — SPIRITDEPTHS-040 (편집된 저장 강화: review 012 W-6..W-10, R-8c) — round 2 (re-review)

- Reviewer: code-reviewer
- Base commit: afb8537 · Reviewed HEAD: 8ad5ffc (branch worktree-agent-a29a1c5c414315c6f)
- **Result: APPROVED_WITH_WARNINGS** → status AWAITING_UNITY (verification: core-tests, review, unity-editmode; no qa)

## History
- Round 1 (HEAD fdf3892): **CHANGES_REQUESTED**. R-1 (high): the W-7 pending.item trial made decoding O(N²), so a large edited file hung ContinueRun and NewRun. R-2 (medium): AC W-8 was not met (nextCreatureId and deck counters), and only the Orchestrator could decide it. W-1..W-6 were warnings.
- Orchestrator (4068eca, main 03f3a23): narrowed AC W-8 to respawnsDone and investigateWaits. The growing counters, perm and hp moved to SPIRITDEPTHS-041 (DECISIONS row of 2026-12-06 on the main branch).
- Fix pass 1 (8ad5ffc): R-1, W-2, W-3, W-4 and W-5.

## Verification (round 2)
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-040` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3025/3025, Skipped 0) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test Games/SpiritDepths/Core.Tests --no-build --filter TestCategory=Sim` | Passed 35/35 (6 m 46 s). Save round-trip fuzz: no legal state is rejected by the new candidate-set rules. |

## Round-1 items: status
| Item | Status | Evidence |
|---|---|---|
| R-1 quadratic trial | **Resolved** | `WorldDecoder.CheckCandidateSet` (linear, before the trial) refuses a repeated candidate, a creature that is not the hero or an ally, more than `Bag.Slots` kind candidates, and a kind that is not in the bag. The trial is now ≤ party size or 16 decodes. Timing-guarded tests (< 2 s): 10000 duplicates, and about 990 distinct wild candidates (the party rule alone bounds this case). `ChoiceRef` has value equality (`IEquatable`, ordinal hash), so the HashSet duplicate check is correct. |
| R-1 legality | **OK** | `InventoryRules.Use` removes the charm and identifies its kind before `Apply`. Temper lists `PartyOrder` members (a subset of hero + AllyIds). Identify lists each bag kind once. Nothing runs between Choose and the save. The decoder checks run after the party and bag are restored (`trial` is at the end of `Read`). The Sim fuzz confirms this. |
| R-2 AC W-8 | **Resolved (Orchestrator)** | AC narrowed, with the DECISIONS row and the 041 follow-up. respawnsDone and investigateWaits have tests at the limit. |
| W-1 perm at the limit | **Deferred → 041** | Named in the DECISIONS row (perm·hp). |
| W-2 NewRun/ContinueRun gate | **Resolved** | Shared `TryResume` (ResumeProblem → FromWorld + Start in try/catch → not `Run.Ended`). NewRun records only on success. Tests: the W-9 ends-during-Start save, and `W2_NewRunDoesNotRecordASaveWhoseStartThrows`, both with `TotalRuns == 0`. `RecordAbandon(resumed.World)` is the same object as the decoded world (FromWorld wraps it), and a legal Start returns at once. |
| W-3 MaxStatBoost doc | **Resolved** (doc). The hp bound is a 041 follow-up. |
| W-4 pinning | **Resolved** | Message asserts `candidate creature #99 does not exist` (WorldDecoder.cs:386) and `unknown item 'dew_none'` (:843) now reach the intended checks. |
| W-5 fight asserts | **Resolved** | Asserts ≥ 15 accepted steps, hero and boss HP down, and the boss MaxHp > 10^6 premise. |
| W-6 contract/doc sync | **Open → W-A** | See below. |

## Checker findings: judgment
| ID | Verdict |
|---|---|
| X-1 | **Accepted → W-A (medium, Orchestrator/architect).** Confirmed: no `Docs/tech/*.md` mentions MaxResume or 040, on this branch or on main 03f3a23. DECISIONS (main) has only the W-8 narrowing row. No W-9 contract note exists, although the task description asks for one. No task owns the sync. |
| X-2 | **Accepted → W-B (low).** Confirmed: `EditedSaveHardeningTests.cs:440` uses `Assume.That(decoded.Ok, …)`. Today the premise holds (Skipped 0 in verify_core), but a future decoder change would turn the test Inconclusive (skipped, exit 0) and silently drop the coverage of NewRun's "Start throws" path. |

## Warnings (non-blocking)

### W-A (medium) the contract docs still do not describe the 040 behaviour (round-1 W-6, still open)
- Location: `Docs/tech/INTERFACE_CONTRACTS.md` (IC-14a NewRun/ContinueRun, IC-14b restore procedure and pending.item rules), `Docs/tech/DATA_STRUCTURE.md` (DS-20 value ranges and the unchecked-field list), `Docs/tech/ARCHITECTURE.md`, `Docs/DECISIONS.md`.
- Problem: the code contract changed (see 계약 갱신 필요), but no document describes it. The developer's scope does not include Docs, so this is not a developer finding.
- Impact: the next implementer of save or GameHost code works from a contract that says "NewRun records every decodable save", "no rules run during restore", and that lists perm, override, investigateWaits and respawnsDone as unchecked. That causes guessing, or a regression that reverts the hardening.
- Fix (Orchestrator): before 040 is COMPLETED, either open an architect contract-sync task that owns every item in 계약 갱신 필요, or record in DECISIONS that the sync is deferred to a named task. Also add the DECISIONS entry for the W-9 rule: a finished-run save is Corrupt, nothing is recorded, and the save is deleted only by NewRun.

### W-B (low) the W-2 premise uses Assume instead of Assert
- Location: `Tests/EditMode/Core/Save/EditedSaveHardeningTests.cs:440` (`W2_NewRunDoesNotRecordASaveWhoseStartThrows`).
- Problem and impact: if the premise breaks, the test is reported as skipped and does not fail. The other premises in this file use Assert.
- Fix: use `Assert.IsTrue(decoded.Ok, …)`. Do this in 041 or in the contract-sync follow-up, since it is a one-line test change.

### Carried to SPIRITDEPTHS-041 (no action here)
- nextCreatureId and deck counters, perm at the limit (W-1), and the hp upper bound and Heal/SetLevel overflow (W-3).

## 계약 갱신 필요 (Orchestrator → architect contract sync)
- **IC-14a `GameHost.NewRun`**: RecordAbandon only when `TryResume` succeeds (decode, ResumeProblem == null, FromWorld + Start without an exception, run not ended). Any other Resumable save is only deleted.
- **IC-14a `GameHost.ContinueRun`**: new Corrupt refusals, with nothing recorded: a finished run (W-9), hero next > now + 64 turns, > 64 forced waits (W-6), an exception in Start, and a run that ends during Start.
- **New internal contract values** (no public surface): `GameHost.ResumeProblem(World)`, `GameHost.TryResume`, `MaxResumeDelayTurns = 64`, `MaxResumeForcedWaits = 64`, `WorldDecoder.MaxStatBoost = 2^20`.
- **IC-14b restore procedure**: an exception to "복원 중에는 규칙을 돌리지 않는다" (no rules run during restore). The pending.item check runs `IItemEffect.ApplyChoice` on a scratch decode per candidate, and the returned world is untouched.
- **IC-14b pending.item rules**: a registered effect; ≥ 2 candidates; no candidate twice; a creature candidate is the hero or an ally; kind candidates ≤ Bag.Slots and each in the bag; every candidate passes the ApplyChoice trial.
- **IC-14b 값 범위 / DS-20 rows** (DATA_STRUCTURE.md, around lines 450, 458, 464 and 466, and the "알려진 한계" paragraph around 477-484): perm and override ≤ 2^20; investigateWaits ≤ own next (quarters); respawnsDone ≤ the time-relative check count. Remove these from the unchecked list.
- **ARCHITECTURE**: an AD for the W-6/W-9 resume rules, a §14 row for SPIRITDEPTHS-040, and a DECISIONS entry for W-9 (the R-2/W-8 row already exists on main).

## Checklist summary
1. Spec/AC: W-6, W-7, W-9 and W-10 are met. W-8 is met as narrowed. The Sim fuzz passes and no legal state is rejected.
2. Conventions: Core is engine-free, comments are in English, namespaces are correct.
3. Boundaries: Save uses the RuleSet slot only. GameHost stays in Session.
4. Invalid states: the edited-save shapes are refused in linear time.
5. Performance: the trial is bounded (≤ 16 decodes). The legal path costs a few decodes only when a choice is pending.
6. Duplication: ResumeProblemSafely was removed, and one TryResume serves both paths.
7. Regression: verify 3025/3025, Sim 35/35.
8. Tests: R-1 timing tests, W-2 NewRun tests, and pinned messages. Minor: W-B.
