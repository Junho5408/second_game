# Review — SPIRITDEPTHS-012 (P10 보스·저장·기록) — round 5 (re-review of the review-4 fix R-7/R-8)

- Reviewer: code-reviewer
- Base commit: 80501ca · Fix diff reviewed: d102ef3..c1c47c2 (branch worktree-agent-a25095f6858406528)
- Fix commits: bb728e8 (orchestrator), fb99f8e (R-7/R-8 code, docs, tests), c1c47c2 REVIEW
- **Result: APPROVED_WITH_WARNINGS**

## History
- Round 1 (HEAD 4aecf7f): CHANGES_REQUESTED — R-1 decoder OOM before row check, R-2 invariant-breaking worlds load (ContinueRun threw),
  R-3 evolved-hero record untested, R-4 order/branch tests, R-5 conventions; warnings W-1..W-3.
- Round 2 (HEAD b295379): CHANGES_REQUESTED — R-1..R-5, W-3 resolved; new R-6 (focus check rejected a legal dangling focus).
- Round 3 (HEAD 3479b83): APPROVED_WITH_WARNINGS — R-6 resolved; warnings W-1, W-2, W-4, W-5.
- QA (259c347): FIX_REQUIRED — BUG-1 level unbounded, BUG-2 nextCreatureId wrap, BUG-3 out-of-range values load.
- Round 4 (HEAD 0a169c9): CHANGES_REQUESTED — BUG-1..3 fixed via DS-20 value-range table, but R-7 (`investigateWaits`
  upper bound rejects a legal state → autosave Corrupt) and R-8a/b/c doc inconsistencies; edited-save hardening W-6..W-9
  handed to the Orchestrator.
- Round 5 (this report, HEAD c1c47c2): R-7, R-8a/b/c resolved.

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-012` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2973/2973) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| `dotnet test Games/SpiritDepths/Core.Tests --no-build --filter TestCategory=Sim` | Passed 34/34 (7 m 7 s) |
| `dotnet test … --filter "FullyQualifiedName~SaveRangeFuzz\|FullyQualifiedName~SaveCorruptTests"` | Passed 152/152 (non-Sim fuzz: 0.15–0.52 s each) |

## Required items (round 4)
| Item | Status | Evidence |
|---|---|---|
| R-7 `investigateWaits` upper bound rejects a legal state | **Resolved** | `WorldDecoder.cs:629-633` now `IntAtLeast(c, "investigateWaits", 0)` with the reason in a comment. DS-20 row → "하한만 검사, 상한 검사 안 함" with the BecomeHunting / F-010 AC-16 / `WildBrain.cs:142` reasoning; IC-14b checked list says `investigateWaits ≥ 0` and the unchecked list names it. `SaveCorruptTests`: cap, cap+1 and 1000000 load, −1 Corrupt. Regressions: `SaveRangeFuzzTests.R7_BurningInvestigatorPastTheCap_SavesAndLoads` (the Qa008 R017 room, burn 8, round trip + fingerprint every step, premise asserted max > cap) and `R7_AiFuzzSeed8Floor8_EveryStepRoundTrips` (replays the QA 008 driver stream, premise asserted). Per-step round-trip fuzz was added inside this task's Save test scope (`SaveRangeFuzzSimTests`, 20 seeds × floors 1–10 × 300 steps, AI and items drivers) — no other range check fires. |
| R-8a IC-14b unchecked list incomplete | **Resolved** | IC-14b list now: `now`, `hp`, `next`, `perm`, `investigateWaits`, readyAt, status `actions`, `override`, pile `count`, DECK `weight`·`draws`·`refills`, `initialWilds`, `respawnsDone`, `diagnostics` — matches the DS-20 "검사 안 함" rows (DECK weight row reworded to "하한만 검사, 상한 검사 안 함" with reason). |
| R-8b DS-20 principle 3 too general | **Resolved** | Principle 3 restricted to the named fields (`override`, readyAt length, status `dur`/`actions`, `initialWilds`); states that saved test worlds must keep `level`/`exp`/`perm`/`dazeImmuneFrom`/`light` in rule range, and that tool enforcement is separate P04-scope work. IC-14b (3) mirrors it. |
| R-8c perm overflow known-limit wrong | **Resolved** | "알려진 한계" now names stages 4–6 `checked((int)…)` at `StatPipeline.cs:86` (denominator 1 too, with the sturdy_knot example), stage 7, and `HitRules` power+atk; leaves the bound to the edited-save follow-up (accepted option per round 4). |

Other checks: Unity compatibility of the new non-Sim fuzz test (not `#if`-guarded) — it uses `Pcg32.Seed`, `AlarmRules`,
`ScenarioBuilder`, `s.Testing.Spawn`, all public or covered by `InternalsVisibleTo("SpiritDepths.Tests.EditMode")`; same
APIs as the unguarded `Qa008AiFuzzTests`. The Sim class is `#if !UNITY_5_3_OR_NEWER` + `[Explicit]`, consistent with AD-22.
New `.meta` files present (check_meta OK). QA repro tests unchanged and passing.

## Warnings (not blocking)
- **W-10 (low, new, edited save only)** `investigateWaits` now has no upper bound, so a hand-edited save with a value near
  int.MaxValue on a Hunting wild whose LastSeen equals its aiGoal can wrap negative on the `InvestigateTurn` `++`
  (`WildBrain.cs:142`, unchecked arithmetic); the next autosave is then Corrupt (lower bound). Same class as W-8 (counter
  wrap on re-save) — fold into that follow-up (saturating increment, or an engine-limit bound such as ≤ 2^30 in DS-20).
- **W-11 (info)** The Sim category now takes ~7 min locally (SaveRangeFuzzSimTests adds 2 × 200 runs with a full round trip
  per step). Explicit-only, so CI EditMode is unaffected; note for whoever runs `--filter TestCategory=Sim` routinely.
- Carried from round 4 (Orchestrator follow-up task, edited-save hardening, scope outside this task): **W-6** ContinueRun can
  freeze on huge hp/next/actions; **W-7** `pending.item` not validated; **W-8** counters at the bound wrap on re-save;
  **W-9** a finished run loads as Ok and is never recorded.
- Carried from round 3: **W-1** Probe header-only (`ScreenFlow.StartRun` follow-up), **W-2** ProfileCodec hardcodes starter
  order, **W-4** DS-20 `floor` null condition (already moved in contract sync 7), **W-5** ally-faint variant of R-6 untested.

## Checker findings — disposition
Checker supplied no findings for this round.

## 계약 갱신 필요 (Orchestrator → architect, next contract sync)
1. IC-10h `BossRules`: also implements `IBehaviourCatalog` (`Has(BehaviourKind, string)`) and is added to `RuleSet.SubCatalogs`; `Find(string scriptId)` / `ScriptOf(Creature boss)` are `internal` — script = species `boss.script` ?? species id; no contract entry needed beyond noting they are internal.
2. IC-10h `public sealed class BossPhaseListener : IDamageListener` with `public BossPhaseListener(BossRules bosses)`; `public sealed class BossPhaseStatSource : IStatModifierSource`; `public sealed class SummonMoveEffect : IMoveEffect`. Public matches the P09 precedent (`KnotStatSource`); record signatures. `IBossScript.SpeciesId` = the registered script id.
3. IC-10h step detail: phase change = BossPhase 2, element/moves from species.json phase 2, BossPhaseChanged, then `OnPhase2` (bosses.json phase2: clearStatuses → selfStatus → forcedMove; bellcrab clears cooldowns). Defeat order (R-026) and focus release on dispel (R-016).
4. IC-14a/IC-14b: `RunPersistence.Probe` reads only the header (v1 → Resumable, other/no header → Incompatible); broken v1 body surfaces as `Corrupt` at `ContinueRun` (W-1). `ProfileCodec`: `recent` > 10 keeps the first (newest) 10; unknown non-starter `winsByStarter` ids kept after the three starters in ordinal order; any shape/range error → new Profile. `RecordKeeper`: floor = max(MaxFloorReached, Floor.Number); missing hero → starter at Lv 1; abandon allies in recruit order; `OnRunEnd` with a run not ended in victory/defeat → InvalidOperationException.
5. IC-14b decoder semantic checks (R-1/R-2/R-6): floor ≤ largest layout/boss map, rows checked before allocation; 1 ≤ floor.number ≤ floors.json count, maxFloor ≥ floor.number; creatures only with a floor, each on its own passable in-grid cell, next ≥ now, aiGoal/lastSeen in grid; run in progress on a floor has a hero; pending item creature candidates exist; waiting learn choice belongs to an existing party member; learnQueue members, lastHeroTarget and party.focus are handed-out ids (1 ≤ id < nextCreatureId) — a focus may name a gone creature until FocusPhase releases it at the next whole time. DS-20: `floor` null only when there are no creatures (W-4).
6. IC-14a `GameHost` (W-3): `ContinueRun`/`NewRun` turn any exception of decoding or of `FromWorld/Start` on a saved world into `Failure(Corrupt)` and leave `Session` unchanged.
7. Review-4 fix (R-7/R-8) was written into DS-20 / IC-14b by this task itself (value-range table, principle 3, unchecked
   list, perm known limits); no further sync needed beyond items 1–6 not yet covered by contract sync 7.
