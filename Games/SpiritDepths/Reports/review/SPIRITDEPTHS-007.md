# Review — SPIRITDEPTHS-007 (P05 전투·상태·기술)

- Reviewer: code-reviewer
- Base: 96f16ed · Head: 67a25da (branch worktree-agent-aa8501a14f150e13e)
- **RESULT: CHANGES_REQUESTED**

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-007` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS — 1371/1371 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Mutation check (scratch copy, not the worktree): StatusRules.cs:81 guard deleted + :87 `<=`→`<` + MoveUse.cs:179 `t.Hp <= 0` dropped, all three at once | still PASS 1371/1371 (confirms T-1, T-4) |

## Arithmetic checked by hand

- R-007, all six examples, computed with the code's formula `(P+ATK)·10·V·E·S / ((10+DEF)·100³)` and one floor:
  110e6/16e6=6.875→6; 121e6/16e6→7; 99e6/16e6→6; 243.75e6/15e6=16.25→16; 108.875e6/16e6=6.80→6; 24.12e6/50e6=0.48→min 1. All match `HitRules.Damage` and the `R007_DamageExamples` test cases. The long numerator cannot overflow with real stats.
- R-006: clamp(acc + 3·Δagi, 20, 100). 90+3·(6−4)=96, 90+3·(0−40)→20, 90+3·30→100, 75+3·(3−4)=72. These match the tests and F-004 AC-01/07 and F-005 AC-16. The rules path reads balance.json.
- Element ring (`ElementChart.Multiplier`, elements.json ring water,fire,ice,earth,electric): d=(a+1)%5 → 150 gives water→fire, fire→ice, ice→earth, earth→electric, electric→water. The reverse gives 67 (for example fire→water), everything else 100, and plain → 100. This matches R-007's table (물>불>얼음>땅>전기>물, 150/100/67).
- Drain (F-005 AC-11): 16 lost × 50% = 8 → HP 18. 5 lost → floor(2.5) = 2. Correct.

## What is good

Core has no UnityEngine. Combat does not reference Status. Session/Texts/RunEnded are not touched, and Run.Result/DeathCause are not written. AD-35 is implemented as specified: ApplyDamage → HpChanged → listeners → AddPendingFaint/ResolveFaint, then ResolvePendingFaints drains the list and drops the rest once the run has ended. The hero gets EndInDefeat only after TryRevive fails. Status apply order (immunity → daze window → boss halving → re-apply) matches R-009. Tick phase handles fractional t0, burn→regrowth, and expiry. The AD-27 write rule is in one place.

## Findings

### Must fix (CHANGES_REQUESTED)

**B-1 (medium, behaviour) — R-006 always-hit ignores side.** Merges pre-review contract-02 and correctness-1; I agree.
- Location: `Core/Rules/Combat/HitRules.cs` IsAlwaysHit, `return target.HasStatus(AsleepId) || target.Ai == WildAiState.Sleeping || target.HasStatus(DazedId);`
- Problem: AI "자는 중" is a wild-only state (IC-13 `/* 야생만 */`, R-017). The clause applies to any creature. Ai is saved for every creature (WorldJson) and is not reset by SetSide or by the R-015 success steps. So a sleeping wild that is later recruited (R-015 gives it +15 for exactly that state) becomes an ally that is always hit.
- Impact: once P08 lands, every attack on such an ally skips the hit d100. That breaks R-006 and shifts the progress stream.
- Fix: `(target.Side == Side.Wild && target.Ai == WildAiState.Sleeping)`. Add a test: an ally with `.Ai(Sleeping)` is not always hit, and a wild bump on it with `Roll(100, …)` misses at 90%.

**T-1 (medium, test) — R-008 ③ "no effect roll on a fainted target" is untested.** Pre-review tests-unity-01; I confirmed it with my own mutation.
- Location: rule at `Core/Rules/Combat/MoveUse.cs:179`. Wrong claim in the comment at `Tests/.../Combat/FaintTests.cs:127` (A43), and again at about :315.
- Problem: every forced-roll list runs out exactly, so an extra seed d100 cannot be seen. Dropping `t.Hp <= 0` still passes.
- Fix: add `R008_NoEffectRollOnAFaintedTarget`. Use cinder_nip on an adjacent HP=1 clodpup with `Roll(1, 100, 5)`, and assert the target fainted, `ForcedRemaining == 1` and no StatusApplied. Or add a spare value to A43 and assert it is left over.

**T-2 (medium, test) — R-008 "immune effects still roll ③" is untested.** Pre-review tests-unity-02; I agree.
- Location: `MoveUse.cs` ApplyEffects. Nothing in `Tests/.../Moves/MoveTests.cs` covers it.
- Fix: add `R008_ImmuneEffectStillRollsAndLogsImmune`. Use cinder_nip on a fire wild (foxfire) with `Roll(1, 100, 30, 5)`. Assert `ForcedRemaining == 1`, StatusResisted(burn, Immune), a "면역" log line and no burn.

**T-3 (medium, test) — R-008 target order (distance → creation/party order) is untested where distance and Id disagree.** Merges pre-review contract-04 and tests-unity-03; I agree.
- Location: `MoveUse.cs` Sort. In tests F005_AC06/AC07 and A43, distance order equals Id order or all distances are equal.
- Problem: an Id-only sort passes the whole suite. That sort changes which roll belongs to which target and the faint order.
- Fix: add `R008_TargetsAreOrderedByDistanceThenCreation`. Use crackle_ring (radius 2) with a farther wild created first, use different per-target rolls, and assert the AttackResolved order and the HP values. Add a second case: a wild ash_wave hits the hero and an ally at equal distance, and the hero comes first.

**T-4 (medium, test) — R-009 re-application rules are only partly tested.** Pre-review tests-unity-04; I confirmed it with my own mutation.
- Location: `Core/Rules/Status/StatusRules.cs:81` (action statuses: max(remaining, new)) and `:87` (equal duration → unchanged).
- Problem: deleting the action guard (a smaller count then shortens the status) and changing `<=` to `<` both pass.
- Fix: add `R009_ActionStatusReapplyKeepsTheLarger`: asleep 2 → apply 4 → ActionsLeft 4 and Restarted; apply 1 → still 4 and Weaker. Add a turns case with d′ == remaining: AppliedAt unchanged and Weaker.

**T-5 (medium, test) — R-002 ① (a) orderings are only partly tested.** Pre-review tests-unity-05; I agree.
- Location: `Core/Rules/Status/StatusTickPhase.cs` ProcessingOrder (party before wilds) and the defs loop (burn before regrowth). F006_AC12 covers only hero vs ally.
- Fix: add `R002_StatusTicksPartyBeforeWilds`: hero HP 1 and a wild HP 1, both with burn, and the run ends with the wild untouched and no StatusTicked for it. Add `R002_BurnTicksBeforeRegrowth`: an ally at HP 1 with burn and regrowth applied at the same time faints at the first tick.

**T-6 (low, test; fix it together with the reported deviation D-2) — ValidateMove's NotSupported and CanUse→NoTarget branches have no test.** Pre-review tests-unity-06; I agree.
- Fix: a boss with burrow_call (summon is not registered before P10) → `ValidateMove == NotSupported`. A fake IMoveEffect with `CanUse == false` → NoTarget, with the Fingerprint unchanged.

**T-7 (low, test) — AD-27 "unchanged" tests start from null.** Pre-review contract-10; I agree.
- Location: `Tests/.../Combat/LastTargetTests.cs:72-86`.
- Fix: first set LastHeroTargetId with a bolt. Then run a burst, a bump, a self move and spring_mend (the ally shape, which is not tested yet), and assert the Id is unchanged after each.

### Reported contract deviations — my judgement (no code change; the architect must ratify before COMPLETED)

**D-1 (medium) — AttackResolved is emitted before the HpChanged of the hit** (`MoveUse.cs` ResolveAttack; the order is pinned by FaintTests A43). Pre-review contract-01. I agree with keeping the code. The predicted `HpAfter = max(0, before − damage)` always equals the real value, because ApplyDamage subtracts min(amount, Hp). The order puts the damage line before listener consequences such as "꾸벅잠이 풀렸다", the AI "!" and the boss phase change, which ARCHITECTURE §5 playback needs. It still contradicts CODING_CONVENTION §1.8 ("상태를 바꾼 뒤 이벤트") and needs a written exception in CONV §1.8 and the IC-05 AttackResolved row. If the architect rejects the exception, move the emission after ApplyDamage and update A43.

**D-2 (low) — ValidateMove returns NotSupported for an unregistered effect type and NoTarget when `IMoveEffect.CanUse` is false.** Pre-review contract-07. This matches the IC-04 meaning of NotSupported. Document both in the IC-10a ValidateMove comment, so that P06's boss brain treats any non-None result as unusable. The test is T-6.

**D-3 (low) — IStatusBehaviour AddModifier/PercentModifier/CostPercent take `World`.** Pre-review contract-05. This is harmless and needed for statuses.json params (CONV §1.6). Update the IC-10b code block.

**D-4 (low) — self, ally and summon moves emit no AttackResolved.** Pre-review contract-08 (a). This is a sensible choice, because IC-18 would otherwise play sfx_hit for heals. IC-05 says "대상마다", so the row should say "적대 대상이 있는 공격 모양만".
- I dropped contract-08 (b), the revived hero getting no CreatureFainted. IC-10a says TryRevive true = "쓰러짐 취소", and "(모든 쓰러짐)" describes the type of the Cause field. This is consistent with the contract.

**D-5 — status edge choices.** I accept these:
- A Weaker re-application of soaked does not remove burn: it is not an application.
- Scared on a non-wild resolves as Immune with a "면역" log: R-009 says 야생 전용.
- A power-0 hit reports Effectiveness = normal, so it gets no "상성" phrase: R-007 says no damage formula applies.
- Two forced-wait statuses both tick down on one wait.
None of these contradicts the rules. The Effectiveness choice for power-0 hits should be added to the IC-05 row.

### Warnings (not blocking)

**W-1 (low) — `MakesTargetAlwaysHit` and `BlocksMove` are dead flags.** Pre-review contract-06. HitRules hard-codes "asleep" and "dazed", and Movement hard-codes "icebound", because Combat may not reference Rules/Status. Either have IC-10b state that the flags are descriptive only, or expose them through IStatusRules in a contract change.

**W-2 (low) — public `HitRules.HitMin/HitMax/AgiFactor` and the public `HitChance(int,int,int)` use fixed numbers, while the real roll uses balance.json.** Pre-review contract-09. A P06 or P11 caller could diverge from the real roll if the data changes. Make the constants internal, or add a contract change for a balance-aware public overload.

**W-3 (planning, Orchestrator) — the UseItem clause of F-006 AC-03 has no owner.** Pre-review contract-03. The `_Part` comment points to P08, but ARCHITECTURE §14.2 does not give F-006 AC-03 to P08 or P09. Add it to P08's acceptance criteria and record that in DECISIONS.

**W-4 (low, new) — StatusTickPhase.Run allocates on every call.** It allocates the processing-order list, plus `new List<string>()` for expiry per creature, at every event time, including every integer turn. This is not a correctness issue, but it creates GC churn in long auto-travel and rest loops (ARCHITECTURE §11). Allocate the `ending` list lazily, as StatusDamageListener already does.

## 계약 갱신 필요 (architect, before COMPLETED)

1. CONV §1.8 and the IC-05 `AttackResolvedEvent` row: AttackResolved is emitted just before the HpChanged of that hit, and HpAfter is the HP after the hit (D-1). It covers hostile targets of attack shapes only; self, ally and summon emit none (D-4). For a power-0 hit, Effectiveness is normal (D-5).
2. IC-10a `MoveUse.ValidateMove`: add the reject reasons NotSupported (unregistered effect type) and NoTarget (`IMoveEffect.CanUse == false`) (D-2).
3. IC-10b `IStatusBehaviour`: `AddModifier(World, Creature, StatKind)`, `PercentModifier(World, Creature, StatKind)`, `CostPercent(World, Creature, ActionKind)` (D-3). State who reads `BlocksMove` and `MakesTargetAlwaysHit`, or that they are descriptive only (W-1).
4. Public additions not in the contract:
   - `HitRules.HitMin`, `HitMax`, `AgiFactor` (W-2: prefer internal).
   - The `StatusRules(IEnumerable<IStatusBehaviour>)` constructor.
   - `StatusRules.Behaviour(string)`.
   - `StatusRules` implementing `IBehaviourCatalog` (`Has`), which is added to `RuleSet.SubCatalogs`.

## Required for re-review

B-1, T-1 through T-5 (and T-6 and T-7, which are cheap). Re-run verify_core, check_meta and check_scope. Contract items 1–4 are the Orchestrator's and architect's job and can run in parallel. D-1 must be ratified, or the code reverted to the §1.8 order, before COMPLETED.
