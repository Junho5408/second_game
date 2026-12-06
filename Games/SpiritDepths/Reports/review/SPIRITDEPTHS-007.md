# Review — SPIRITDEPTHS-007 (P05 전투·상태·기술) — Round 2 (re-review)

- Reviewer: code-reviewer
- Base: 96f16ed · Head: 47d4bb7 (branch worktree-agent-aa8501a14f150e13e)
- **RESULT: APPROVED_WITH_WARNINGS** → status QA (the verification list has `qa`)

## History

- Round 1 (head 67a25da, commit 8441785): **CHANGES_REQUESTED**. The behaviour bug was B-1: R-006 always-hit applied AI "자는 중" to any side. The test gaps were T-1 to T-7: R-008 ③ on a fainted target, immune effects that still roll, target order, R-009 re-application, R-002 ① (a) ordering, ValidateMove NotSupported/NoTarget, and AD-27 "unchanged" tests that started from null. It also raised warnings W-1 to W-4 and contract deviations D-1 to D-5 for the architect.
- Fix pass 1 (3815666, 47d4bb7). See the table below.

## Verification run (round 2)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-007` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 1383/1383 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Mutation spot-check on a scratch copy (B-1 reverted, and StatusRules turns re-apply `<=`→`<`) | FAIL 2/1383, so both mutations are caught |

The independent checker also mutated a scratch copy. Each of B-1 and T-1 to T-7 makes a new test fail. The only mutation that survives is the IsBump guard in RecordHeroAim. That mutation is equivalent, because Bump never calls RecordHeroAim.

## Round-1 required items

| Item | Status | Evidence |
|---|---|---|
| B-1 sleeping-AI always-hit is wild-only | Resolved | `HitRules.IsAlwaysHit` now checks `(target.Side == Side.Wild && target.Ai == WildAiState.Sleeping)`. The test `RollRuleTests.R006_SleepingAiIsAlwaysHitOnlyForWilds` (an ally with Ai=Sleeping is bumped and a forced 100 misses) fails when the guard is reverted |
| T-1 no ③ roll on a fainted target | Resolved | `R008_NoEffectRollOnAFaintedTarget` (a spare 5 is left over). FaintTests A43 and the hero-faint test now keep a spare value and assert `ForcedRemaining == 1`. The false comment was corrected |
| T-2 immune effects still roll | Resolved | `R008_ImmuneEffectStillRollsAndLogsImmune`: foxfire, roll 30 used, Resisted(Immune), "면역" line, no burn |
| T-3 distance → creation/party order | Resolved | `R008_TargetsAreOrderedByDistanceThenCreation` uses crackle_ring with the farther wild created first and a different V per target. `R008_PartyTargetsAtEqualDistanceFollowPartyOrder` has the hero first although its Id is larger |
| T-4 R-009 re-application | Resolved | `StatusOrderTests.R009_ActionStatusReapplyKeepsTheLarger` covers 2→4 Restarted, 1 Weaker, and equal Weaker. `R009_AnEqualDurationReapplyChangesNothing` checks that d′ == remaining leaves AppliedAt unchanged |
| T-5 R-002 ① (a) ordering | Resolved | `R002_StatusTicksPartyBeforeWilds` runs both creation orders. `R002_BurnTicksBeforeRegrowth` applies regrowth first and still sees burn tick first |
| T-6 NotSupported / CanUse→NoTarget | Resolved | `R008_AnUnregisteredEffectTypeIsNotSupported` (burrow_call) and `R008_AnEffectThatCannotBeUsedRejectsWithNoTarget` (a fake IMoveEffect, through `AssertRejected`) |
| T-7 AD-27 "unchanged" tests start from a set value | Resolved | `LastTargetTests` first sets the target to the far wild, then checks burst, basic attack, self, empty aimed cell, and the new ally shape (`AD27_AnAllyMoveDoesNotChangeIt`) |
| W-1 dead flags | Resolved (documented) | The `IStatusBehaviour` doc comments now say the flags are descriptive. The contract wording is still on the architect (item 3 below) |
| W-2 public constants | Resolved | `HitMin/HitMax/AgiFactor` are now `internal`. They stay visible to `Core.Tests` and to `SpiritDepths.Tests.EditMode` (AssemblyInfo.cs; the asmdef name matches). No Scripts/ code uses them. The `HitChance(int,int,int)` doc says it uses the defaults |
| W-3 owner of the F-006 AC-03 UseItem clause | Resolved on main (Orchestrator) | Commit 3ee80b6 gives the full AC-03 to SPIRITDEPTHS-010. See W-5 |
| W-4 StatusTickPhase allocation | Resolved | `AnyDueAt` returns early. Its condition (`EndsAt <= t` or tick due) covers everything `Run` acts on, and it has no side effects. The `ending` list is now allocated lazily |
| D-1 to D-5 contract ratification | Tracked, not done | See W-6 |

## Checker findings

- **X-1 is confirmed and becomes W-5.** It is low severity.
- **X-2 is confirmed and becomes W-6.** It is a process gate. It is not a code defect.

## Warnings (non-blocking)

**W-5 (low, test comment). The `_Part` comment names no owner, but 3ee80b6 has since assigned one.**
- Location: `Games/SpiritDepths/Unity/Assets/Game/Tests/EditMode/Core/Rules/Status/StatusEffectTests.cs:70-71`. The comment reads "ARCHITECTURE §14.2 gives that clause to no task yet — the Orchestrator assigns it (review 007 W-3)".
- Problem: on main, 3ee80b6 gives the whole of F-006 AC-03, including the UseItem clause, to SPIRITDEPTHS-010 (P08). This branch was cut before that commit.
- Impact: once merged, the comment is wrong about the owner. Test behaviour is unaffected.
- Fix: change the comment to "tested in full by P08 (SPIRITDEPTHS-010)". P08 can do this when it replaces the `_Part` test, since it owns that AC. Otherwise make a one-line follow-up in a task whose scope covers Tests/EditMode/Core/Rules/Status/.

**W-6 (medium, process). D-1 to D-5 are not yet in the contract docs.**
- Location: `Games/SpiritDepths/Docs/tech/INTERFACE_CONTRACTS.md` (the IC-05 AttackResolvedEvent row still says "대상마다(빗나감 포함)"), CODING_CONVENTION §1.8, IC-10a and IC-10b. This branch has no Docs commits since 96f16ed.
- Problem: round 1 required D-1 (AttackResolved is emitted before the HpChanged of the hit) to be ratified before COMPLETED.
- Mitigation: on main, SPIRITDEPTHS-026 (3ee80b6) is assigned to record D-1 to D-4 as approved contract. It states "구현이 정답", so the decision to keep the code is made and owned. I therefore no longer treat this as a code-review blocker.
- Scheduling conflict: SPIRITDEPTHS-026 lists SPIRITDEPTHS-007 as a dependency. "Do not complete 007 until 026 is done" would therefore deadlock.
- Recommended correction (Orchestrator): record the D-1 to D-5 decision now in `Docs/DECISIONS.md`. Then run 026 straight after 007 merges and before any task that relies on the IC-05 emission-order text, P06 or P11 for example.

## 계약 갱신 필요 (architect, SPIRITDEPTHS-026)

1. **CONV §1.8 and the IC-05 `AttackResolvedEvent` row (D-1, D-4, D-5).**
   - AttackResolved is emitted just before the HpChanged of that hit. HpAfter is the HP after the hit.
   - It covers only the hostile targets of attack shapes. Self, ally and summon moves emit none.
   - For a power-0 hit, Effectiveness is normal.
2. **IC-10a `MoveUse.ValidateMove` (D-2).** Add two reject reasons: NotSupported for an unregistered effect type, and NoTarget when `IMoveEffect.CanUse == false`. P06's boss brain should treat any result other than None as "unusable".
3. **IC-10b `IStatusBehaviour` (D-3, W-1).** The signatures are `AddModifier(World, Creature, StatKind)`, `PercentModifier(World, Creature, StatKind)` and `CostPercent(World, Creature, ActionKind)`. `BlocksMove` and `MakesTargetAlwaysHit` are descriptive only: Movement and HitRules check the IDs themselves.
4. **Additions not in the contract.**
   - `HitRules.HitMin`, `HitMax` and `AgiFactor` are now internal and no longer public surface.
   - The `StatusRules(IEnumerable<IStatusBehaviour>)` constructor.
   - `StatusRules.Behaviour(string)`.
   - `StatusRules` implementing `IBehaviourCatalog` (`Has`), which is added to `RuleSet.SubCatalogs`.
   - R-006 "자는 중" always-hit applies to wilds only (B-1). The IC-10a HitRules comment should say so.

## Decision

Every code and test item from round 1 is resolved and verified. The remaining items are a stale test comment (W-5) and contract ratification already assigned to SPIRITDEPTHS-026 (W-6). Neither affects runtime behaviour. Next stage: QA.
