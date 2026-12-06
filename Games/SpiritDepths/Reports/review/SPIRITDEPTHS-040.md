# Review — SPIRITDEPTHS-040 (편집된 저장 강화: review 012 W-6..W-10, R-8c)

- Reviewer: code-reviewer
- Base commit: afb8537 · Reviewed HEAD: fdf3892 (branch worktree-agent-a29a1c5c414315c6f)
- **Result: CHANGES_REQUESTED**

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-040` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (3019/3019) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test Games/SpiritDepths/Core.Tests --no-build --filter TestCategory=Sim` | Passed 35/35 (7 m 15 s) |
| Probe (scratch, worktree tests + probe file): floor-1 `FromNewRun` save, `pending.item` = charm_identify with N × `{'item':'dew_heal'}` | N=100: 22 ms; N=1000: 468 ms; N=3000 (71 KB): 2334 ms. All Ok=True, and the time grows with N² |

## DS-20 principle 1: is any legal state rejected? (checked against the engine)
| New check | Verdict | Reasoning |
|---|---|---|
| `investigateWaits ≤ own next (quarters)` | legal OK | The only `++` is in `WildBrain.InvestigateTurn`, right after `AiActions.Wait`. Wait = 4 q × status cost. Content cost% is only hasted 50 and slowed 200, and `ActionClock.Spend` throws on any cost that is not a whole quarter, so one wait is ≥ 2 q. `NextTime` is written only by `Spend` (it never decreases). All resets go to 0 (recruit, AlarmRules, sight, goal change). Sim max count is 7. |
| `respawnsDone ≤ checks in (ceil(arrival), done]` | legal OK | Same formula as `RespawnPhase.IsCheckTime`. A check time t is whole, so `t ≤ done ⇔ t ≤ floor(done)`, which also holds for a fractional done or arrival. `RunTimeEvents` sets `TimeEventsDoneAt = t` after the phases. Every floor builder (FloorAttempt, BossFloors, Fallback) starts at 0 with `ArrivalTime = now`, and floors are never revisited. |
| pending.item: registered effect, ≥ 2 candidates, ApplyChoice trial | legal OK | Only `CharmEffect.Choose` makes a choice, and it always has ≥ 2 candidates. `TurnEngine.Advance` stops at once on `Pending.Item`, and `UseItem` only runs `Spend` after `Choose`, so the candidates (alive party members, unidentified bag kinds) do not change before the save. ResolveItemChoice runs the same ApplyChoice. |
| perm / override ≤ 2^20 | legal OK | Legal perm ≤ 30 HP / 6 ATK / 6 DEF (guarantees 2+2 sturdy and 3+3 temper, boss reward 1 sturdy; neither is in a random kind deck). Override values are test hooks (largest is 100000). |
| ResumeProblem: hero next ≤ now + 64 turns, forced waits ≤ 64 | legal OK | A save is made at the hero's turn, after FloorEntered (after Advance), or with a pending choice. The hero's next is always ≤ the start of its last action + one action cost ≤ 8 q × 200 % = 4 turns. Forced waits are `max(remaining, new)` (R-009), at most the content duration. Sim max: delay 8 q, forced waits 4. |
| W-9: Run.Result ≠ None → Corrupt; run ends during Start → Corrupt | legal OK | `AfterStep` deletes the save when RunEnded, and `SaveNow` does not save an ended run. A legal Start returns at once, because events up to now have already run. |
| NewRun abandon only when ResumeProblem == null | legal OK | Legal saves always pass ResumeProblem (see the row above). |

## Layering, determinism, performance of the trial
- **Dependencies**: WorldDecoder has no `using SpiritDepths.Core.Rules.*`. It calls `IItemEffect` (State) through the `RuleSet.ItemEffects` slot. The §2.1 Save row (State, Session, …) is respected, the same pattern Survival uses with the `w.Rules.*` slots.
- **Side effects**: every candidate gets its own scratch `World` from `new Reader(_db).Read(root, rules, trial:false)`, with its own RNG streams, identify table and creatures. `World.Emit` only buffers into the scratch's `_events` and has no listeners. Temper and Identify have no static state. The returned world is not touched, so the trial is deterministic and has no side effects. The IC-14b sentence "복원 중에는 규칙을 돌리지 않는다" (no rules run during restore) needs an exception (see 계약 갱신 필요).
- **Performance (legal)**: a choice has at most party-size or bag-kind candidates, so it costs a few extra decodes, only when a choice is pending. Acceptable. **Edited saves**: see R-1.

## Required changes

### R-1 (high): the W-7 trial makes decoding quadratic, so ContinueRun and NewRun hang on the title (new in this task, breaks AC W-6)
- Location: `Core/Save/WorldDecoder.cs:270-292` (`CheckItemChoice`), `:491-512` (`ReadPending`, no limit on the number of candidates and no duplicate check).
- Problem: `CheckItemChoice` runs a full scratch decode for each candidate, and each scratch decode re-reads all N candidates, so the cost is O(N × file). Probe: 3000 duplicate candidates in a 71 KB file take 2.3 s, and the pre-review measured 10000 (211 KB) at 22 s in `ContinueRun`. Nothing limits the file size, so a file of about 1 MB blocks for minutes. `NewRun` decodes the same way for the abandon record, so starting a new run hangs as well. Rejecting duplicates alone does not fix this: `Temper.ApplyChoice` accepts any existing creature (`w.Get`), so a save with N wilds and N distinct `{'creature':id}` candidates is also O(N²). Before this change both shapes loaded in linear time. This task adds a new way to make the title spin, which contradicts AC W-6 ("an edited save that would make ContinueRun spin returns Corrupt within a bounded time") and the `ContinueRun` doc ("never … spin").
- Fix (Save scope, rejects no legal state): before the trial, in `ReadPending` or `CheckItemChoice`, throw `FormatException` when (a) a candidate repeats, (b) a creature candidate is not the hero or an ally (`TemperCharmEffect.Read` only offers `PartyOrder` members), or (c) item-kind candidates are more than `Bag.Slots`. You may also require each kind to be in the bag, which is legal because the bag does not change before the save. With these checks the count is at most the party size or 16 and the trial is bounded. Add timing-guarded tests (≤ 2 s, like W-6): thousands of duplicate candidates, and many distinct wild-creature candidates. Both must be Corrupt.

### R-2 (medium, Orchestrator decision; cannot be fixed in the developer's scope): AC W-8 is not met
- Location: the task's acceptance criterion W-8; `WorldDecoder.cs:191` (`nextCreatureId ≤ 2^30`), `:464-469` (deck `draws` has no upper bound; Deck.cs `DrawCount++` is unchecked).
- Problem: AC W-8 says "each counter's decoder limit … can be played a step and saved and loaded again (test)". Only respawnsDone and investigateWaits meet it and have tests. A save at nextCreatureId = 2^30 loads, the first spawn or summon gives 2^30+1, and the re-save is Corrupt. A deck with draws near int.MaxValue (and a consistent equation) wraps on the next Draw. The task notes disclose this. A fixed decoder bound on a counter that only grows can never leave headroom, so the fix needs engine-side saturation (`World.AddCreature`, `Deck.Draw`), which is outside this scope.
- Fix: do not settle W-8 as passed. The Orchestrator must (a) open a State/Util follow-up task (AddCreature refuses or saturates at `MaxNextCreatureId`, Deck counters saturate, W-8 tests in the same shape as the respawnsDone test), or (b) have the architect narrow the AC/DS-20 ("unreachable in legal play, exempt") and record it in DECISIONS. One of the two must happen before COMPLETED. perm (W-1) belongs to the same decision.

## Warnings (non-blocking; fix in this round if convenient)

- **W-1 (low) perm at the limit is not savable after play.** `WorldDecoder.cs:59/682-684`. perm = 2^20 loads, one `charm_temper` or `dew_sturdy` makes it 2^20+k, and the re-save is Corrupt. Only edited saves reach this (legal perm ≤ 30). Fix: accept `MaxStatBoost + (largest single boost) × (bag slots × stackMax)` as headroom, or clamp perm on decode, or saturate in Rules (follow-up). Record the choice in DS-20 under the R-2 decision.
- **W-2 (low) NewRun and ContinueRun use different gates.** `GameHost.cs:115-121` vs `:146-157`. ContinueRun also refuses a save that throws or ends during Start, but NewRun records an abandon for it (`TotalRuns+1`, a recent entry). This is the AD-55 mismatch again, and the NewRun doc's "a save ContinueRun could resume" is wrong. GameHost.cs is in scope, so fix it in this round: one shared private `TryResume(LoadResult)` (ResumeProblem → FromWorld+Start in try/catch → `Run.Ended`), with NewRun recording only when it succeeds. Test: the W9 ends-during-Start save, then NewRun, then `TotalRuns == 0`.
- **W-3 (low) hp has no upper bound, and the MaxStatBoost doc is wrong.** `WorldDecoder.cs:49-59, :650`. The doc says "GrowthRules.SetLevel's int hp × 100 … stay inside int", but hp is not bounded (DS-20 keeps it unchecked on purpose). hp = int.MaxValue followed by a level-up (`m.Hp += delta`) wraps negative, and the re-save is Corrupt. This predates the task and the W-6 tests themselves use hp 2·10^9. Now: correct the doc sentence. Follow-up: an engine-limit bound on hp (for example 2^22, provable from MaxHp ≤ stat bound) in DS-20, or saturation in Rules.
- **W-4 (low) the fixture change removed the pinning of two checks.** `SaveCorruptTests.cs:133` (`pending.item.candidates[1]` = `dew_none`) and `R2_CandidateCreatureMustExist`. With Rich() now a temper choice, the trial already rejects both inputs, so breaking the `Item()` id lookup (`:508`) or the creature existence check (`:341`) still passes every test (pre-review mutation: full suite green). Fix: make each test reach its check (an unknown kind on a charm_identify choice, a missing creature) and assert the message (`StringAssert.Contains("does not exist" / "unknown")`).
- **W-5 (low) `R8c_FightingAtThePermAndOverrideLimitNeverOverflows` asserts nothing about the fight.** `EditedSaveHardeningTests.cs:363-381`. It ignores every StepResult, and half the steps are rejected with OnCooldown. If a content change stopped the attacks, the test would still pass. Fix: assert the number of accepted steps and that HP went down (boss and hero).
- **W-6 (medium, Orchestrator/architect) the contracts and docs are out of sync.** No Docs file changed. See the section below.

## Pre-review findings: judgment
| ID | Judgment |
|---|---|
| contract-1, correctness-1 | **Accepted → R-1** (high). Also added: distinct wild candidates are quadratic too, so only a party-membership check bounds the count. |
| contract-2 | Accepted → W-1 (low) |
| contract-3, correctness-3, tests-unity-1 | Accepted → R-2. Not fixable in the developer's scope, so it is an Orchestrator decision. Graded medium, not high (disclosed, edited saves only). |
| contract-4 | Accepted → W-6 / 계약 갱신 필요 |
| contract-5, correctness-4, tests-unity-2 | Accepted → W-2 (low: edited saves only, one phantom record) |
| correctness-2 | Accepted → W-3 (low, predates the task; the doc sentence should be fixed now) |
| tests-unity-3 | Accepted → W-4 |
| tests-unity-4 | Accepted → W-5 |

## Implementer open issues: judgment
- nextCreatureId / deck counter wrap → R-2 (follow-up or AC narrowing, Orchestrator).
- TurnEngine step budget → **not needed now.** ResumeProblem bounds the Start catch-up to ≤ 64 turns + 64 waits, and play after a load uses legal content. Optional follow-up.
- hp heal/level-up overflow → W-3 (follow-up with the DS-20 hp bound).
- NewRun abandon of a save that ends during Start → W-2 (GameHost is in scope, so fix it in this round).

## Fixture changes (do they weaken earlier coverage?)
- Rich() pending candidates changed from `[#1, dew_heal]` (a mix that is illegal for temper) to `[#1, #2]`: needed, because the new trial rejects the mix. Item-kind candidates are still covered by `IC14b_W7_ItemKindCandidatesOfTheDecodedWorld` and by the field-difference table (`pending.item.item` → identify over two kinds). Loss: W-4 only.
- `Rich().RespawnsDone` changed from 1 to 0: needed (no check has run at turn 3). The non-default value is still covered by `ShiftClock` in WorldDecoderTests.
- The `investigateWaits 1000000 Ok` assertion was replaced with 12 Ok / 13 Corrupt / int.Max Corrupt, which matches the new bound. The R-7 legal coverage (waits+1 Ok) is kept.
- `respawnsDone 100000 Ok` was deleted, and the time-relative bound is now tested by `Range_RespawnBeforeTheFirstCheckTime` and W8. OK.

## 계약 갱신 필요 (Orchestrator → architect contract sync)
- **IC-14a `GameHost.NewRun`**: "RecordAbandon whenever the decode succeeds" is now "decode + ResumeProblem == null" (after W-2: the full resume check).
- **IC-14a `GameHost.ContinueRun`**: new Corrupt refusals: finished run (W-9), hero next > now + 64 turns, > 64 forced waits (W-6), and a run that ends during Start. Nothing is recorded.
- **New internal members** (not public, but contract values): `GameHost.ResumeProblem(World)`, `GameHost.MaxResumeDelayTurns = 64`, `GameHost.MaxResumeForcedWaits = 64`, `WorldDecoder.MaxStatBoost = 2^20`. No public surface was added.
- **IC-14b restore procedure**: an exception to "복원 중에는 규칙을 돌리지 않는다" (no rules run during restore). The pending.item check runs `IItemEffect.ApplyChoice` on a scratch decode, and the returned world is untouched.
- **IC-14b pending.item rules**: a registered effect, ≥ 2 candidates, every candidate passes ApplyChoice, plus the R-1 rules (no duplicates, creatures are party members, kinds ≤ Bag.Slots).
- **IC-14b "값 범위" / "상한을 검사하지 않는 필드" and DS-20 rows (DATA_STRUCTURE.md around lines 450, 458, 464, 466 and the "알려진 한계" paragraph around 477-484)**: perm and override ≤ 2^20, investigateWaits ≤ own next (quarters), respawnsDone ≤ the time-relative check count. Remove these from the unchecked list.
- **ARCHITECTURE**: add an AD for the W-6/W-9 resume rules, a §14 row for SPIRITDEPTHS-040, and a DECISIONS entry (the task asked for an architect note if the contract changed). Also the R-2 decision.

## Checklist summary
1. Spec/AC: W-7, W-9 and W-10 are met. W-6 is broken by the new R-1 path. W-8 is partly met (R-2). The Sim round-trip fuzz passes and no legal state is rejected.
2. Conventions: Core is engine-free, the comments are in English, and the namespaces are correct. OK.
3. Module boundaries: OK (RuleSet slot only).
4. Invalid states: the targets are handled, except R-1.
5. Performance: R-1.
6. Abstractions/duplication: ResumeProblemSafely and DecodeSafely follow the same pattern. W-2 suggests sharing the resume check.
7. Regression risk: legal play is unaffected (verified by Sim 35/35 and verify 3019/3019).
8. Tests: good coverage overall. Missing: the R-1 timing test, W-4 and W-5.
