# Review — SPIRITDEPTHS-012 (P10 보스·저장·기록) — round 3 (re-review)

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
