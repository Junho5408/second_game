# Review — SPIRITDEPTHS-012 (P10 보스·저장·기록) — round 4 (re-review of the QA BUG-1..3 fix)

- Reviewer: code-reviewer
- Base commit: 80501ca · Fix diff reviewed: 106026d..0a169c9 (branch worktree-agent-a25095f6858406528)
- Fix commits: 1d9a91f (DS-20 value-range table, IC-14b, WorldDecoder/SaveJson range checks, tests), 0a169c9 REVIEW
- **Result: CHANGES_REQUESTED**

## History
- Round 1 (HEAD 4aecf7f): CHANGES_REQUESTED — R-1..R-5, warnings W-1..W-3.
- Round 2 (HEAD b295379): CHANGES_REQUESTED — R-1..R-5, W-3 resolved; new R-6 (focus check rejected a legal dangling focus).
- Round 3 (HEAD 3479b83): APPROVED_WITH_WARNINGS — R-6 resolved. (Full round-3 report kept below.)
- QA (259c347): FIX_REQUIRED — BUG-1 level unbounded (Submit throws), BUG-2 nextCreatureId wrap, BUG-3 out-of-range values load.
- Round 4 (this report, HEAD 0a169c9): BUG-1..3 fixed as specified, but the new `investigateWaits` upper bound rejects a
  state the engine produces (R-7, same class as R-6) — a run can be lost on a normal autosave. Doc inconsistencies R-8.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-012` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2969/2969) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test … --filter TestCategory=Sim` (scratch copy of the tree) | Passed 32/32 |
| Independent probe `RvProbe.WaitsPastCapRoundTrip` (scratch copy, not committed) | FAIL as predicted: `after 3 waits: Investigating 3` → unseen burn hit + 1 Wait → `Investigating 4` → `SaveCodec.Decode(Encode(w))` = `Corrupt world.creatures[1].investigateWaits: must be 0..3 (was 4)` |

What is good: the DS-20 table is a real step forward — every numeric field has a range, a rule/code source and a stated
reason when unchecked; QA repro tests (Qa012BugRepro 18 + EveryLeaf) pass unchanged; the timeEventsDoneAt clock check
queries `ITimePhase.NextTime` without running rules; the level cap is derived from content, not hard-coded. I re-checked
the writers of `fleeUntil`, `focusUnseen` (every clear resets it to 0), `light` (only `SurvivalRules.SetAndReport`,
clamped), `bossPhase`, `exp`, `dazeImmuneFrom`, `arrivalTime`: those bounds match what the engine can produce.

## Required changes

### R-7 (high) — `investigateWaits` upper bound rejects a legal state (DS-20 principle 1 broken, same class as R-6)
- **Location:** `Core/Save/WorldDecoder.cs:630` (`IntIn(c, "investigateWaits", 0, balance.investigateWaits)`);
  `Docs/tech/DATA_STRUCTURE.md` DS-20 row `creatures[].investigateWaits`; `Docs/tech/INTERFACE_CONTRACTS.md` IC-14b
  "생물" bullet (`investigateWaits` 0..balance.investigateWaits); `Tests/EditMode/Core/Save/SaveCorruptTests.cs:374-376`
  (asserts waits+1 is Corrupt).
- **Problem:** the cap is only checked at the start of WildBrain's Investigating branch (`WildBrain.cs:68`). A hit with no
  source (burn tick, trap) calls `Perception.BecomeHunting`, which sets `LastSeen` = own cell = the current goal and keeps
  the count on purpose (F-010 AC-16). On the next turn the Hunting branch calls `StartInvestigating(LastSeen)` — same goal,
  count kept (`WildBrain.cs:207`) — then `InvestigateTurn` increments it (`WildBrain.cs:142`) without a cap check. Each such
  hit adds one wait past the cap; a burning wild standing at its goal climbs 4, 5, 6… every turn.
- **Evidence:** own probe above (the exact Qa008 `R017_UnseenSourcelessHitWhileInvestigatingAtTheGoal` setup, one more wait).
  Pre-review probes (burn status 8 turns; tall-grass re-burn with content values; per-step round trip in
  Qa008AiFuzz seed 8 floor 8 step 30) reach 4..8 and all decode Corrupt; with the check relaxed to `>= 0` the fuzz passes
  and no other range check fires.
- **Impact:** GameHost autosaves on floor arrival and SaveNow; such a save is then refused by ContinueRun — the run is lost
  in normal play. Exactly what DS-20 principle 1 forbids.
- **Fix:** `cr.InvestigateWaits = IntAtLeast(c, "investigateWaits", 0);` DS-20 row → "하한만 검사. 상한 검사 안 함" with the
  reason (BecomeHunting keeps goal and count, F-010 AC-16; the Hunting→Investigating turn adds a wait without the cap check;
  the brain only compares with `>=`). IC-14b: drop it from the checked list, add it to the unchecked-upper list.
  SaveCorruptTests:374-376 → assert waits+1 and a large value load. Add a save round-trip regression test (burn ≥ 4 ticks or
  manual unseen hit at the goal after 3 waits → Encode → Decode Ok, fingerprint equal). Recommended: a per-step round trip in
  an existing AI fuzz/Sim test (out of this task's test scope if in `Qa/` — then note it for QA).

### R-8 (low, doc-only, required because the contract must not contradict itself)
- **R-8a** `INTERFACE_CONTRACTS.md` IC-14b "상한을 검사하지 않는 필드" list omits `now`, DECK `draws`/`refills` and DECK
  weight, which DS-20 marks unchecked above (and, after R-7, `investigateWaits`). Add them so the two lists agree.
- **R-8b** `DATA_STRUCTURE.md` DS-20 principle 3 is worded generally ("fields where test tools put arbitrary values get no
  content upper bound"), but `level`, `exp`, `perm`, `dazeImmuneFrom` and `light` — all settable to arbitrary values via
  `PutSpec`/`ScenarioBuilder.Light` — are content/now-bounded (probe: `Exp(15)@Lv1`, `Light(600)`, Lv25, `Perm(-1)`,
  `DazeImmuneFrom(3)` at t0 all decode Corrupt). No gameplay impact (no runtime path saves such worlds), but the rule as
  written contradicts the table. Fix: restrict principle 3 to the fields it names (override, cooldown length, status
  dur/actions, initialWilds) and state that test tools must keep level/exp/perm/dazeImmuneFrom/light inside the rule range
  for a world that is to be saved. (Making PutSpec/ScenarioBuilder enforce it is a separate P04-scope task — not required.)
- **R-8c** DS-20 "알려진 한계" says a perm overflow throw needs a stage-7 multiplier status. Wrong: stages 4–6 are summed as
  long and `StatPipeline.cs:86` `checked((int)…)` throws with denominator 1 too (probe: ally perm def 2147483637 + sturdy_knot
  → OverflowException on the first attack), and `HitRules` power+atk is checked as well. Correct the bullet (or bound perm
  by an engine-limit headroom such as ≤ 2^30, like status `dur` — architect's choice; either is acceptable).

## Warnings (not required in this pass — edited-save hardening; Orchestrator: open a follow-up task, scope needs Session/Rules)
All four need a hand-edited save; none is reachable from engine-produced worlds. They are the next layer of the same
"edited save" class, and most fixes need files outside this task's scope (TurnEngine/GameSession, Rules/Items, World), so I
do not block on them. QA should treat them as known/handed-over rather than re-open this task for them.
- **W-6 (medium) ContinueRun can freeze** — `WorldDecoder.cs:584/594/651` (no upper bound on hp, creature `next`, status
  `actions`) + `TurnEngine.Advance` has no step budget. Hero hp ≈ int.Max together with next far ahead or dazed actions huge
  → `GameHost.ContinueRun` → `Start()` runs millions of turns (probe: next=4·10^5 → 5.2 s; ≥ 4·10^6 → > 25 s). Breaks IC-14b
  "타이틀은 나쁜 파일 때문에 멈추지 않는다". Fix: game-time/iteration budget for Start inside ContinueRun → Failure(Corrupt),
  or engine-limit bounds on next/actions/hp.
- **W-7 (medium) `pending.item` not validated** — `WorldDecoder.cs:440-461`, `CheckReferences`. Any item id / candidate kind
  / count loads; the forced `ChooseItemTarget` then throws from `GameHost.Submit` (dew/ribbon/map: InvalidOperationException;
  temper+items, identify+creatures: ArgumentException) or, with 0 candidates or knot/lamp, every command is rejected forever.
  Fix: the item must be one whose effect makes a choice, ≥ 2 candidates of the kind it takes (ask the effect via a query-only
  member, like `ITimePhase.NextTime`); add DS-20/IC-14b rule.
- **W-8 (low) counters at the bound wrap on re-save** — `nextCreatureId` = 2^30 loads, first summon writes 2^30+1, next save
  Corrupt; `respawnsDone` / deck `draws`/`refills` at int.Max wrap negative on `++`. Fix: saturate/cap in the engine
  (AddCreature, Deck, RespawnPhase) or bound load well below the re-save limit.
- **W-9 (low) a finished run loads as Ok** — `WorldDecoder.cs:162-164` accepts `run.result` victory/defeat with a floor, and
  `GameHost.ContinueRun` never routes Start's StepResult through `AfterStep`, so a run that is over at load (or ends inside
  Start) is never recorded and the save never deleted (F-019 AC-03). Fix in ContinueRun: an ended run after Start →
  Failure(Corrupt) or route through AfterStep. (Rejecting it in the decoder would affect WorldJson fingerprint round trips —
  prefer the host.)
- Carried: W-1, W-2, W-4, W-5 from round 3 (unchanged).

## Checker findings — disposition
| Id | Disposition |
|---|---|
| legal-1 | Accepted → R-7 (independently reproduced). |
| spec-1 | Duplicate of legal-1 → merged into R-7. |
| spec-2 | Accepted → R-8b (doc fix required; tool enforcement optional follow-up). |
| spec-3 | Accepted → R-8a. |
| residual-1-continue-hang | Accepted as W-6 (edited save only; fix needs Session/TurnEngine scope). |
| residual-2-pending-item-kind | Accepted as W-7 (edited save only; clean fix needs an IItemEffect query, Rules/Items scope). |
| residual-4-counter-wrap-resave | Accepted as W-8. |
| residual-5-perm-additive-overflow | Accepted: doc correction required as R-8c; bound optional. |
| residual-6-run-ends-inside-continue | Accepted as W-9. |

---

# Round 3 report (kept for history)


- Reviewer: code-reviewer
- Base commit: 80501ca · Reviewed HEAD: 3479b83 (branch worktree-agent-a25095f6858406528)
- Fix-pass-2 commits: 5ff7cee R-6, 3479b83 REVIEW
- **Result: APPROVED_WITH_WARNINGS**

## History
- Round 1 (HEAD 4aecf7f): CHANGES_REQUESTED — R-1 decoder OOM before row check, R-2 decoder accepted invariant-breaking
  worlds (ContinueRun threw), R-3 evolved-hero record untested, R-4 ordering/branch tests, R-5 conventions; warnings W-1..W-3.
- Round 2 (HEAD b295379): CHANGES_REQUESTED — R-1..R-5 and W-3 resolved; new R-6 (R-2 focus check too strict: a legal
  dangling focus between whole times made the save Corrupt). Fuzz probe confirmed all other R-2 invariants hold for
  engine-produced worlds.
- Round 3 (this report, HEAD 3479b83): R-6 resolved.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-012` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2802/2802) |
| `dotnet test Games/SpiritDepths/Core.Tests --no-build --filter TestCategory=Sim` | Passed 28/28 |
| `dotnet test … --filter FullyQualifiedName~R6_` | Passed 2/2 |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |

## Required items (rounds 1–2)
| Item | Status | Evidence |
|---|---|---|
| R-1 OOM before row check | Resolved (round 2) | `WorldDecoder.ReadFloor` size cap + row checks before `new TileGrid`; R1_* tests. |
| R-2 invariant-breaking worlds | Resolved (round 2), focus rule corrected by R-6 | One SaveCorruptTests case per rule; host test `R2_InvariantBreakingSaveIsCorruptThroughTheHost`. |
| R-3 evolved hero record | Resolved (round 2) | `R3_DefeatRecordOfAnEvolvedHero`, `R3_AbandonRecordOfAnEvolvedHero`. |
| R-4 order/branch tests | Resolved (round 2) | Boss defeat order, R-016 focus release, abandon ally order, final allies, floor max. |
| R-5 conventions | Resolved (round 2) | read-only StarterOrder, allowlisted asserts, `_Part_` names. |
| W-3 host hardening | Resolved (round 2) | `GameHost.DecodeSafely`, guarded FromWorld/Start, W3_* tests. |
| **R-6 dangling focus rejected** | **Resolved** | `WorldDecoder.CheckReferences`: focus now needs only `1 <= id < nextCreatureId` (same rule as lastHeroTarget); class doc and method summary updated with the reason (FocusPhase releases at the next whole time; Release / ally faint do not clear it). `SaveCorruptTests.R6_FocusMustBeAHandedOutId`: 0 and 5 (= nextCreatureId) Corrupt, existing #2 loads, removed #3 loads with focus kept. Regression `PersistenceTests.R6_DanglingFocusBetweenWholeTimesSavesAndContinues` reproduces the round-2 probe (hasted recruit + release at 0.5): direct Decode Ok, host SaveNow → ContinueRun Ok with identical fingerprint, lock-step Waits keep fingerprints equal, focus null after the next whole time. Candidates / waiting learn member keep the exists rule — justified (pending choice stops the step and only the matching command is accepted). |

## Warnings (no P10 code change required)
- **W-1 Probe is header-only** (`Core/Save/RunPersistence.cs:18-22`) — unchanged; contract sync + Runtime follow-up
  (`ScreenFlow.StartRun` should skip the abandon modal when `ContinueFailed`).
- **W-2 ProfileCodec hardcodes the starter order** — unchanged, optional ContentDb equality test.
- **W-4 (info)** DS-20 still lists `floor` as nullable without the "only with no creatures" condition — contract sync (item 5 below).
- **W-5 (info, new)** The ally-faint variant of R-6 (focused wild recruited, then faints before the next whole time) is not a
  separate test; it reaches the same decoder rule as the covered Release path, so the risk is low.
- **Carried from task notes (out of scope):** `Qa008AiFuzzTests` Sim fuzz snapshotting issue noted by the developer is now
  passing in this tree (Sim 28/28); no action unless it recurs in Unity CI.

## Checker findings — disposition
Checker supplied no findings for this round.

## 계약 갱신 필요 (Orchestrator → architect, next contract sync)
1. IC-10h `BossRules`: also implements `IBehaviourCatalog` (`Has(BehaviourKind, string)`) and is added to `RuleSet.SubCatalogs`; `Find(string scriptId)` / `ScriptOf(Creature boss)` are `internal` — script = species `boss.script` ?? species id; no contract entry needed beyond noting they are internal.
2. IC-10h `public sealed class BossPhaseListener : IDamageListener` with `public BossPhaseListener(BossRules bosses)`; `public sealed class BossPhaseStatSource : IStatModifierSource`; `public sealed class SummonMoveEffect : IMoveEffect`. Public matches the P09 precedent (`KnotStatSource`); record signatures. `IBossScript.SpeciesId` = the registered script id.
3. IC-10h step detail: phase change = BossPhase 2, element/moves from species.json phase 2, BossPhaseChanged, then `OnPhase2` (bosses.json phase2: clearStatuses → selfStatus → forcedMove; bellcrab clears cooldowns). Defeat order (R-026) and focus release on dispel (R-016).
4. IC-14a/IC-14b: `RunPersistence.Probe` reads only the header (v1 → Resumable, other/no header → Incompatible); broken v1 body surfaces as `Corrupt` at `ContinueRun` (W-1). `ProfileCodec`: `recent` > 10 keeps the first (newest) 10; unknown non-starter `winsByStarter` ids kept after the three starters in ordinal order; any shape/range error → new Profile. `RecordKeeper`: floor = max(MaxFloorReached, Floor.Number); missing hero → starter at Lv 1; abandon allies in recruit order; `OnRunEnd` with a run not ended in victory/defeat → InvalidOperationException.
5. IC-14b decoder semantic checks (R-1/R-2/R-6): floor ≤ largest layout/boss map, rows checked before allocation; 1 ≤ floor.number ≤ floors.json count, maxFloor ≥ floor.number; creatures only with a floor, each on its own passable in-grid cell, next ≥ now, aiGoal/lastSeen in grid; run in progress on a floor has a hero; pending item creature candidates exist; waiting learn choice belongs to an existing party member; learnQueue members, lastHeroTarget and party.focus are handed-out ids (1 ≤ id < nextCreatureId) — a focus may name a gone creature until FocusPhase releases it at the next whole time. DS-20: `floor` null only when there are no creatures (W-4).
6. IC-14a `GameHost` (W-3): `ContinueRun`/`NewRun` turn any exception of decoding or of `FromWorld/Start` on a saved world into `Failure(Corrupt)` and leave `Session` unchanged.
