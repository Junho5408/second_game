# Review — SPIRITDEPTHS-012 (P10 보스·저장·기록) — round 2 (re-review)

- Reviewer: code-reviewer
- Base commit: 80501ca · Reviewed HEAD: b295379 (branch worktree-agent-a25095f6858406528)
- Fix-pass commits: e18c8a8 R-1, 1aa329e R-2, 2e71705 W-3, 8111c18 R-3/R-4, 61fb4e0 R-4 boss, 1441c66 R-5, 5aa02e2 contract 1, b295379 REVIEW
- **Result: CHANGES_REQUESTED** (one medium regression introduced by the R-2 fix; everything else resolved)

## History
- Round 1 (HEAD 4aecf7f): CHANGES_REQUESTED — R-1 decoder OOM before row check, R-2 decoder accepted invariant-breaking
  worlds (ContinueRun threw), R-3 evolved-hero record untested, R-4 ordering/branch tests, R-5 conventions; warnings W-1..W-3.
- Round 2 (this report, HEAD b295379): R-1..R-5 and W-3 resolved; new R-6 (focus check too strict).

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-012` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2801/2801) |
| `dotnet test Games/SpiritDepths/Core.Tests --no-build --filter TestCategory=Sim` | Passed 28/28 (2 m 25 s) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Reviewer probe (scratch copy): checker X-1 scenario as a test | **Fails**: after hasted recruit + Release, `now 0.5 focus 2 exists False`; `SaveCodec.Decode(Encode(w))` → `Corrupt world.party.focus: no creature #2` |
| Reviewer fuzz (scratch copy): Qa008 Sim AI fuzz (300 real floors × 300 steps) with `Decode(Encode(w))` asserted Ok after every step of a run in progress | Passed, 0 save failures — the other new R-2 invariants (next ≥ now, passable/unique cells, hero, candidates, learn queue, floor number/maxFloor, size cap) hold for engine-produced worlds |

## Round-1 required items
| Item | Status | Evidence |
|---|---|---|
| R-1 OOM before row check | Resolved | `WorldDecoder.ReadFloor`: width/height capped at the largest layout/boss map, every tiles/remembered row length-checked before `new TileGrid`; `R1_HugeWidthWithAShortRowIsCorruptWithoutAllocating`, `R1_FloorLargerThanAnyContentFloorIsCorrupt` (largest loads, +1 Corrupt), `R1_RememberedRowsAreCheckedLikeTheTiles`. Host additionally guarded (W-3). |
| R-2 invariant-breaking worlds | Resolved, **but one rule over-reaches → R-6** | next ≥ now, InGrid + passable + one per cell, no creatures without floor, aiGoal/lastSeen in grid, hero required in progress, candidates exist, learnQueue ids handed out / waiting head is a party member, lastHeroTarget handed out, 1 ≤ floor.number ≤ floors, maxFloor ≥ floor — one SaveCorruptTests case per rule; host test `R2_InvariantBreakingSaveIsCorruptThroughTheHost` (next −100, x −3, floor 99 → Corrupt, no session, save kept). |
| R-3 evolved hero record | Resolved | `R3_DefeatRecordOfAnEvolvedHero`, `R3_AbandonRecordOfAnEvolvedHero` (starter sparknut, hero hearthtail Lv 14). |
| R-4 order/branch tests | Resolved | Boss defeat order indices (BossDefeated < dispel < reward < stairs < exp), bellcrab BossDefeated < RunEnded, `R016_DispelledFocusedSummonReleasesTheFocus`, `R4_AbandonAlliesFollowRecruitOrderNotIdOrder`, `R4_RunEndAlliesComeFromFinalAlliesNotTheLiveParty`, `R4_FloorReachedIsTheLargerOf…` (both sides). |
| R-5 conventions | Resolved | `StarterOrder` → `IReadOnlyList<string>` via `Array.AsReadOnly`; `Assert.IsTrue(… is RunPersistence)`; `F001_AC01_Part_…`, `F019_AC03_Part_…` with remarks naming the other tests. |
| W-3 host hardening (scope added by Orchestrator) | Resolved | `GameHost.DecodeSafely` + guarded `FromWorld/Start`; Session left unchanged on failure; `W3_*` tests incl. "only the load path is guarded". |
| Contract item 1 (Find/ScriptOf internal) | Done | `BossRules.cs:31,35`. |

## Required fixes

### R-6 (medium, regression) Decoder rejects a dangling focus that the engine legally produces — run lost
- Location: `Core/Save/WorldDecoder.cs` `CheckReferences` — `if (w.Party.FocusId.HasValue && w.Get(w.Party.FocusId.Value) == null) throw Bad(party, "focus", …)`; class doc "focus and creature candidates exist"; test `Tests/EditMode/Core/Save/SaveCorruptTests.cs` `R2_FocusMustExist`.
- Problem: a focus whose creature was recruited or removed is released only at the next whole time (`Ai/FocusPhase.cs:10-12, 25-26`, review 008 B-2); `RecruitRules.Release` and the ally-faint path do not clear it (only `WildFaints`, boss dispel and floor transition do). A step can therefore end at a fractional time with `FocusId` pointing at a removed creature. Reproduced (scratch copy, checker X-1 probe): hasted sparknut focuses a sleeping clodpup, recruits it with a ribbon (now 0.5, focus #2 now an ally), then `Release(2)` (time 0) is accepted → now 0.5, focus 2, creature gone. `GameHost.SaveNow` (quit/pause) writes this world; `ContinueRun` returns `Corrupt` and the title only offers delete (F-019 AC-07). Before the fix pass this save loaded and `FocusPhase` cleared the focus at the next whole time. Same for a just-recruited focused ally that faints before the next whole time.
- Impact: valid in-progress run is unrecoverable (data loss); violates F-019 (save/continue of any between-step world).
- Fix: treat focus like `lastHeroTarget` — require only a handed-out id (`1 <= focus < nextCreatureId`), FocusPhase already releases a gone/non-wild focus. Update the class doc and `CheckReferences` summary. Change `R2_FocusMustExist` → id 0 or ≥ nextCreatureId Corrupt, a removed id loads. Add a regression test from the probe scenario (hasted hero recruits the focused wild and releases it → Encode/Decode Ok; after `ContinueRun`/`Start` and the next whole time `FocusId` is null). Optionally also cover the ally-faint variant.

## Warnings (carried over, no P10 code change required)
- **W-1 Probe is header-only** (`Core/Save/RunPersistence.cs:18-22`) — unchanged; contract sync + Runtime follow-up (`ScreenFlow.StartRun` should skip the abandon modal when `ContinueFailed`).
- **W-2 ProfileCodec hardcodes the starter order** — unchanged, optional ContentDb equality test.
- **W-4 (new, info)** `SaveCorruptTests.W02_NullWhereDs20AllowsNone…`: `"floor"` was removed from the nullable-key list because a floor-less world with creatures is now Corrupt; DS-20 still lists `floor` as nullable. Consistent (`R2_CreaturesWithoutAFloorAreCorrupt` covers it) but the contract sync should state "floor null only with no creatures".

## Checker findings — disposition
| id | Disposition |
|---|---|
| X-1 | Kept as R-6 (medium): reproduced by the reviewer in a scratch copy; FocusPhase/RecruitRules code confirms the state is legal. |
None dropped.

## 계약 갱신 필요 (Orchestrator → architect, next contract sync)
1. IC-10h `BossRules`: also implements `IBehaviourCatalog` (`Has(BehaviourKind, string)`) and is added to `RuleSet.SubCatalogs`; `Find(string scriptId)` / `ScriptOf(Creature boss)` are now `internal` (fix pass) — script = species `boss.script` ?? species id; no contract entry needed beyond noting they are internal.
2. IC-10h `public sealed class BossPhaseListener : IDamageListener` with `public BossPhaseListener(BossRules bosses)`; `public sealed class BossPhaseStatSource : IStatModifierSource`; `public sealed class SummonMoveEffect : IMoveEffect`. Public matches the P09 precedent (`KnotStatSource`); record signatures. `IBossScript.SpeciesId` = the registered script id.
3. IC-10h step detail: phase change = BossPhase 2, element/moves from species.json phase 2, BossPhaseChanged, then `OnPhase2` (bosses.json phase2: clearStatuses → selfStatus → forcedMove; bellcrab clears cooldowns). Defeat order (R-026) and focus release on dispel (R-016).
4. IC-14a/IC-14b: `RunPersistence.Probe` reads only the header (v1 → Resumable, other/no header → Incompatible); broken v1 body surfaces as `Corrupt` at `ContinueRun` (W-1). `ProfileCodec`: `recent` > 10 keeps the first (newest) 10; unknown non-starter `winsByStarter` ids kept after the three starters in ordinal order; any shape/range error → new Profile. `RecordKeeper`: floor = max(MaxFloorReached, Floor.Number); missing hero → starter at Lv 1; abandon allies in recruit order; `OnRunEnd` with a run not ended in victory/defeat → InvalidOperationException.
5. IC-14b decoder semantic checks (R-1/R-2, after R-6): floor ≤ largest layout/boss map, rows checked before allocation; 1 ≤ floor.number ≤ floors.json count, maxFloor ≥ floor.number; creatures only with a floor, each on its own passable in-grid cell, next ≥ now, aiGoal/lastSeen in grid; run in progress on a floor has a hero; pending item creature candidates exist; waiting learn choice belongs to an existing party member; learnQueue members, lastHeroTarget and party.focus are handed-out ids (1 ≤ id < nextCreatureId). DS-20: `floor` null only when there are no creatures (W-4).
6. IC-14a `GameHost` (W-3): `ContinueRun`/`NewRun` turn any exception of decoding or of `FromWorld/Start` on a saved world into `Failure(Corrupt)` and leave `Session` unchanged.
