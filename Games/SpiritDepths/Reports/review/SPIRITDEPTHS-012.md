# Review — SPIRITDEPTHS-012 (P10 보스·저장·기록)

- Reviewer: code-reviewer
- Base commit: 80501ca · Reviewed HEAD: 4aecf7f (branch worktree-agent-a25095f6858406528)
- Commits: 15bd864 boss, bdc6224 codec+decoder, 66b8069 records, d75df23 persistence, 3c67f1f REVIEW, 4aecf7f qa (Qa008 fuzz fix)
- **Result: CHANGES_REQUESTED**

## Verification
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-012` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (2768/2768) |
| `dotnet test Games/SpiritDepths/Core.Tests --filter TestCategory=Sim` | Passed 28/28 (2 m 7 s) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Reviewer probe (scratch copy, `GameHost` + `MemorySaveStore` + `JsonEdit` on a `NewRun(11,"puddlit")` save) | `creatures[0].next=-100` → SaveStatus Resumable, `ContinueRun` **throws** InvalidOperationException ("creature #1 acts at -25 before now 0"). `floor.width=2147483647,height=1,tiles=['#'],remembered=['0']` → `ContinueRun` **and** `NewRun` **throw** OutOfMemoryException. `creatures[0].x=-3` (hero) and `floor.number=99` → load Ok |
| Reviewer mutants (scratch copy, full non-Sim suite) | `heroSpecies = w.Run.StarterId` (RecordKeeper:53) **and** `BossSteps.Defeat` steps reversed → both survive (2768 pass) |

## What is good
- Boss: phase listener (R-026 threshold `Hp*100 <= MaxHp*pct`, once, never at HP 0), common phase change → BossPhaseChanged → script; moundmother forced/priority burrow_call with cancellation (F-018 AC-10); summon effect (fixed direction order, min(max, cap − alive), next = t+1); bellcrab clear statuses + ATK 120 via StatSource 710; victory only through `World.EndInVictory` (AD-35). AC-01..10·12·15 each have a test.
- Codec: version mismatch → `Version` without touching the body (F-019 AC-04), every JSON/shape/id failure in the tested cases → `Corrupt`, review 021 W-01/W-02 (nullable values accepted, unknown item id and missing key → Corrupt, exhaustive "remove any key"/"wrong kind anywhere" sweeps). Round trip `Encode(Decode(Encode(w)))` plus W7 leaf assertions, AD-43 index valid after decode.
- Determinism: F019_AC02 compares the full fingerprint (incl. progress RNG) after each of 100 commands for 2 seeds; cosmetic streams are not saved by design (DS-20 "저장하지 않는 것").
- Host install (AD-33, W2-06 order for constructor and Attach), W3-06, profile codec per DS-21 ("읽기 실패 → 새 프로필" is the spec, not a data-loss bug).
- **Qa008 change (4aecf7f) is not a weakening**: the old check skipped every creature created during a step; the new one checks summons from their CreatureSpawned event on, and after BossPhaseChanged it *replaces* the boss slot set with the species.json phase set (independent oracle, phase-1 moves become illegal). Stricter than before.

## Required fixes

### R-1 (medium) WorldDecoder allocates the grid before validating the rows — OOM escapes, player locked out
- Location: `Core/Save/WorldDecoder.cs:307-318` (`new TileGrid(width, height, Tile.Wall)` at :313, row-length check at :316-317; FloorState likely allocates a second width×height array).
- Problem: IC-14b requires every shape error to become FormatException (→ Corrupt); a row-length mismatch is a shape error the decoder already checks, but only after allocating from the untrusted width/height. Reproduced: width 2147483647 → OutOfMemoryException from `ContinueRun` and from `GameHost.NewRun` (which decodes a Resumable save for the abandon record). The title offers "이어하기" (crash) and "새 런" (crash), and `DeleteSave` is never offered because `ContinueFailed` is set only on a returned failure → soft-brick until the file is deleted by hand. Large but legal-range values (e.g. 1e9) allocate GBs before failing.
- Fix: read and length-check every `tiles`/`remembered` row against `width` before `new TileGrid`, and/or cap `width*height` (e.g. at the largest floor floors.json / the generator can produce) with FormatException. Add a SaveCorruptTests case (huge width with one short row → Corrupt, no allocation needed).

### R-2 (medium) Decoded worlds that break engine invariants load as Ok and then throw or soft-lock
- Location: `Core/Save/WorldDecoder.cs:401-442` (`ReadCreature`: pos :405, next :418, aiGoal/lastSeen `PosOrNull(null, …)` :441-442), :156-163 (party), :283-302 (pending), :320 (floor.number). Merges pre-review contract-01, correctness-01, tests-unity-04.
- Problem: the decoder's own doc says every corrupt input is a FormatException and it InGrid-checks arrival/stairs/traps/piles, but not creatures. Reproduced: `next < now` → `ContinueRun` throws InvalidOperationException from `Session.Start` instead of returning a LoadResult (IC-14a: "디코드 실패 → … 결과 그대로"; F-019 AC-07 delete-only path never reached). Pre-review additionally reproduced: no hero on a floor → throw; hero off-grid → loads Ok, every Move Blocked / Travel NoPath / Descend NotOnStairs (run stuck for good); unknown creature id in `pending.item.candidates` → later ArgumentException; `floor.number=99` → Descend throws ArgumentOutOfRangeException. Only hand-edited/corrupted files reach this, but the decoder is the trust boundary and the host fix (catching around `Start`) is outside this task's scope (P04 `Session/`), so the decoder must reject these.
- Fix (each → FormatException, one SaveCorruptTests case per rule, plus one host test that `ContinueRun` returns `Corrupt` for `next < now`):
  - `next >= now` for every creature;
  - with a floor: creature pos InGrid and on a passable tile, no two creatures on one cell, aiGoal/lastSeen via `PosOrNull(grid, …)`; without a floor: no creatures;
  - floor present and `run.result` None → a hero is required;
  - `pending.item` creature candidates, `learnQueue` members, `party.focus` and `lastHeroTarget` must be null or existing creatures (party members where the rules require it);
  - `1 <= floor.number <= floors.json count`, `maxFloor >= floor.number`.
  - Optional hardening: status `at <= now`, hero/ally hp ≥ 1 while the run is in progress.

### R-3 (medium, tests) DS-21 `recent[].hero` (current/evolved species) is not pinned
- Location: `Core/Save/RecordKeeper.cs:53`; tests `Tests/EditMode/Core/Save/RecordKeeperTests.cs`, `RunEndRecordTests.cs`.
- Problem: every record test uses hero species == starter; mutant `heroSpecies = w.Run.StarterId` survives (reproduced). DS-21's own example (starter sparknut, hero hearthtail) is the case that matters.
- Fix: a defeat and an abandon record with `Starter("sparknut")` and hero `hearthtail` Lv 14 → assert StarterId "sparknut", HeroSpeciesId "hearthtail", HeroLevel 14.

### R-4 (low, tests) Uncovered ordering/branch choices
- `BossTests.cs:228` F018_AC04_F015_AC08: R-026 orders summons vanish → reward → stairs → exp and `BossSteps.Defeat` documents it; reversed order survives (reproduced). Assert event indexes (BossDefeated < last CreatureRemoved(SummonDispelled) < first ItemPlaced(Reward) … last Reward < TileChanged(StairsDown) < first ExpGained); for bellcrab BossDefeated < RunEnded. Add a case where `Party.FocusId` is a summon → FocusId null + one FocusChanged(null) (R-016 branch at BossSteps.cs:114-118, mutant survives per pre-review).
- `RecordKeeperTests.cs:93` / `RunEndRecordTests.cs:83`: abandon allies must be in recruit order (IC-14b step 8); fixtures have recruit order == Id order. Use `RestoreParty(hero, new[]{laterId, earlierId})` and assert that order.
- `RecordKeeper.cs:31,51`: run-end allies come from `Run.FinalAllySpeciesIds` (not the live party) and floor = max(MaxFloorReached, Floor.Number); no fixture separates either. Add an internal-API test (AD-21 reason in a comment) with FinalAllies ≠ live allies and MaxFloorReached > Floor.Number, plus the opposite side of the max.

### R-5 (low, convention)
- `Core/Save/ProfileCodec.cs:22` `private static readonly string[] StarterOrder` violates CODING_CONVENTION §1.4 ("static readonly 배열 금지"). Use `IReadOnlyList<string>` via `Array.AsReadOnly` (or const strings + helper) and replace `Array.IndexOf`.
- `Tests/EditMode/Core/Save/PersistenceTests.cs:45` `Assert.IsInstanceOf<RunPersistence>` is not on the §2 allowlist → `Assert.IsTrue(h.Persistence is RunPersistence, …)`.
- `PersistenceTests.cs:104,195`: partial-AC tests need `_Part` + a comment naming where the rest is tested (C-01): `F001_AC01_Part_NewRunIsSavedOnArrival`, `F019_AC03_Part_LoadingKeepsTheSave`.

## Warnings (no P10 code change required)
- **W-1 Probe is header-only** (`Core/Save/RunPersistence.cs:18-22`): a v1 save with a broken body shows Resumable; DS-20 "버전" says Corrupt should be shown as "이어할 수 없는 저장". `Probe(string)` (IC-14a) has no ContentDb, so P10 cannot fully settle it; GameHost.NewRun correctly records no abandon (R-028 "이어할 수 없는 저장은 기록 없이 지워진다"). But Runtime `ScreenFlow.StartRun` (ScreenFlow.cs:135) still opens the abandon-confirm modal for such a save even after `ContinueFailed`. → contract sync (state Probe = header-only, ContinueFailed is the corrupt path) and a Runtime follow-up to skip the modal when `ContinueFailed`.
- **W-2 ProfileCodec hardcodes the starter order** (sparknut, puddlit, frostbun). Matches DS-21 literally and the IC-14a signature has no ContentDb; acceptable, but it can drift from species.json `starterOrder` — a ContentDb test asserting equality would guard it (optional, any task).
- **W-3 Host hardening** (P04 `Core/Session/GameHost.cs`, out of scope): `ContinueRun`/`NewRun` let non-FormatException failures escape. A defensive catch around Decode/`FromWorld`/`Start` returning `Corrupt` would make R-1/R-2-type gaps non-fatal in the future.

## Pre-review findings — disposition
| id | Disposition |
|---|---|
| contract-01, correctness-01, tests-unity-04 | Kept, merged into R-2 (medium): next<now throw reproduced by reviewer. |
| correctness-02 | Kept as R-1 (medium): OOM in ContinueRun and NewRun reproduced by reviewer. |
| tests-unity-02 | Kept as R-3: mutant reproduced. |
| contract-03, contract-04, tests-unity-01, tests-unity-03 | Kept, R-4 (low); Defeat-order mutant reproduced. |
| contract-02 | Kept as W-1 (contract/Runtime gap, not a P10 defect). |
| tests-unity-06, -07, -08 | Kept, R-5 (low). |
None dropped.

## 계약 갱신 필요 (Orchestrator → architect, next contract sync)
1. IC-10h `BossRules`: also implements `IBehaviourCatalog` (`Has(BehaviourKind, string)`) and is added to `RuleSet.SubCatalogs`; public `IBossScript Find(string scriptId)` and `IBossScript ScriptOf(Creature boss)` (script = species `boss.script` ?? species id). Both are only used inside `Rules.Boss` (tests have InternalsVisibleTo) — recommend making them `internal` (CONV: minimal public surface); otherwise list them.
2. IC-10h `public sealed class BossPhaseListener : IDamageListener` with `public BossPhaseListener(BossRules bosses)`; `public sealed class BossPhaseStatSource : IStatModifierSource`; `public sealed class SummonMoveEffect : IMoveEffect`. Public matches the P09 precedent (`KnotStatSource`); record signatures. `IBossScript.SpeciesId` = the registered script id.
3. IC-10h step detail: phase change = BossPhase 2, element/moves from species.json phase 2, BossPhaseChanged, then `OnPhase2` (bosses.json phase2: clearStatuses → selfStatus → forcedMove; bellcrab clears cooldowns). Defeat order (R-026) and focus release on dispel (R-016).
4. IC-14a/IC-14b: `RunPersistence.Probe` reads only the header (v1 → Resumable, other/no header → Incompatible); broken v1 body surfaces as `Corrupt` at `ContinueRun` (W-1). `ProfileCodec`: `recent` > 10 keeps the first (newest) 10; unknown non-starter `winsByStarter` ids kept after the three starters in ordinal order; any shape/range error → new Profile. `RecordKeeper`: floor = max(MaxFloorReached, Floor.Number); missing hero → starter at Lv 1; abandon allies in recruit order; `OnRunEnd` with a run not ended in victory/defeat → InvalidOperationException.
5. IC-14b decoder semantic checks added by R-2 (once implemented): list them in the "모양 검사" paragraph.
