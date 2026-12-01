# Review — SPIRITDEPTHS-005 (P03 지도·상태 모델·능력치 단계)

- Reviewer: code-reviewer
- Branch: worktree-agent-a796fc04b8ea77680, reviewed commits ec7d9e5 + fd0b1d9 (base 026395a)
- **RESULT: CHANGES_REQUESTED**

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-005` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (695/695) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Test API allowlist (CONV §2) / `UnityEngine`/`System.Linq` in Core | clean |
| Mutation runs on a scratch copy (each mutation applied alone, full suite re-run) | see the findings; sanity mutation `now -> 0` fails 2 tests, so the harness works |
| Probe test on the scratch copy | `brain after recruit=wild brainOnlyDiffEqual=True AllyIds=1 Allies=2 vis(20,1)=True piles=1` |

## Overall

The algorithms are sound. Fov is a faithful integer-exact port of Ford's symmetric shadowcasting (min/max col rounding,
`is_symmetric`, slope updates and the depth cut at isqrt(r²) are all correct). DistanceField's stop-layer semantics match IC-06.
StepPlanner implements 공통 약속 steps 1–4 and 도착 exactly. StraightLine rounds .5 away from zero. The R-005 pipeline
follows AD-15/AD-18. RuleSet's Freeze, Null slots (AD-31) and MarkInstalled behave as IC-08 says. WorldJson covers every DS-20 key
in order with the W-07 orders. Code quality is good.

Blocking problems: one state field that is outside the fingerprint and goes stale through this task's own API (R1), and the
per-field encoding test the AC requires is vacuous for several fields (R2–R3). The F-003 AC-05 / "칸 자체는 보임" vision ACs are
also not tested in the place later tasks will use them (R4–R5).

## Required fixes (CHANGES_REQUESTED)

### R1 [medium, contract/behaviour] `Creature.BrainId` is mutable, unsaved state; `World.SetSide` leaves it stale
- Where: `Core/State/Creature.cs:43,158-159,230-238`, `Core/State/World.cs:216-228`, `Core/State/WorldJson.cs:274-319`
- Problem: BrainId is set once in the constructor, has an internal setter and is not in DS-20. `World.SetSide` is the only way to
  change Side (the setter is private, a deviation from IC-07), and it never re-derives BrainId. Probe: Put clodpup Wild, then
  `SetSide(a, Ally)` gives `BrainId == "wild"`. Changing only BrainId leaves `WorldJson.Encode` unchanged (`brainOnlyDiffEqual=True`).
- Impact: P04 dispatches `RuleSet.Brains[actor.BrainId]` (ARCHITECTURE §4.2), so a recruited ally (P08) would run WildBrain and a
  released one AllyBrain. Creature.cs:158 says P10 derives the brain on load, so a reloaded world behaves differently from the live one
  while the fingerprint is equal. That breaks "같은 상태 ⇔ 같은 문자열" and the F-019 AC-01/02 determinism tests.
- Fix (preferred): make it computed, `public string BrainId => Side == Side.Hero ? "hero" : Side == Side.Ally ? "ally" : IsBoss ? "boss" : "wild";`,
  and remove the setter and `CreatureInit.BrainId` (list the removal under 계약 갱신 필요). Alternative: keep the override but
  re-derive in SetSide (`if BrainId == DefaultBrain(oldSide, IsBoss)`) and add a `"brain"` key to DS-20/WorldJson. Either way add
  a test: after `SetSide(Wild→Ally)` BrainId is "ally", after `Ally→Wild` it is "wild", and a boss stays "boss".

### R2 [high, test vs AC] The deck fields of the per-field encoding test are vacuous
- Where: `Tests/EditMode/Core/State/WorldJsonTests.cs` mutations `gen.roomDecks`, `gen.genDecks.category`, `dropDecks.category`,
  `floor.spawnDeck` (all `Deck.Draw(w.Progress)`); `Core/State/WorldJson.cs:325-336`
- Problem: Draw also advances `w.Progress`, which is encoded under `"progress"`, so the string changes whatever DeckJson writes.
  Reproduced: `card.Remaining -> card.Weight` and `refills -> 0` each still pass 695/695. No test checks any DECK value.
- Impact: the AC "필드마다 internal API로 값을 바꾸면 문자열이 바뀌는 시험" is not met for DECK. P07 (gen state) and P10 (save) depend on it.
- Fix: draw from a separate stream (e.g. `new RngStream(StreamKind.Gen, Seeds.Create(99, StreamKind.Gen))`) or assert that progress is
  unchanged. Add a refills case (draw past empty). In `DS20_ValuesUse…` assert one full DECK, e.g. floor.spawnDeck ==
  `{"cards":[["clodpup",1,1],["frostcap",2,2]],"draws":0,"refills":0}`.

### R3 [medium, test vs AC] Several leaf fields are never checked on their own
- Where: `WorldJsonTests.cs` Mutations table and `DS20_ValuesUseQuartersLowerCaseNamesAndFixedShapes`
- Problem: writing these as constants passes all tests (reproduced): creature `side` for non-hero (`c.Id==3 ? "wild"`, the
  `creature.side` mutation is masked by party.allies), floor `width` (-> 7, masked by "floor.size" replacing the whole floor),
  `pending.item.readAt` (-> 0), `traps[].trap` (-> "x"). The pre-review also reproduced log `t`/`text` and diagnostics rooms `type`.
- Fix: in the values test assert `creatures[1].side=="ally"`, `creatures[2].side=="wild"`, `floor.width==7`, `floor.height==6`,
  `pending.item.readAt==12`, `log[0].t==4` and `text=="첫 줄"`, `traps[0].trap=="trap_spike"`, `rooms[0].type=="room_empty"`.
  Where an internal setter exists, add an isolating mutation, e.g. a new ItemChoice with the same item and candidates but another ReadAt.

### R4 [medium, test vs AC] "막는 칸 자체는 보임" is only tested on axis-aligned blockers
- Where: `Tests/EditMode/Core/Map/FovTests.cs`; `Core/Map/Fov.cs:92`
- Problem: the mutation `if (blocked || symmetric)` -> `if (symmetric)` passes 695/695 (reproduced). Without the rule, oblique room
  walls are never visible or remembered.
- Fix: add e.g. `R004_RoomWallsAtObliqueAnglesAreVisible`: Room(7,3), viewer (1,2), r²=72; assert (8,0), (7,0), (8,4), (8,2) visible
  and that no cell with d² > 72 is.

### R5 [medium, test] World vision's radius comes from balance but its boundary is never tested
- Where: `Tests/EditMode/Core/State/WorldTests.cs`; `Core/State/World.cs:297`
- Problem: `SightRadiusSq => 64` passes 695/695 (reproduced). F-003 AC-05 is checked only through `Fov.Compute` with a literal 72.
  `IsPartyVisible`/`Sees`/`UpdateMemory` are what P04/P06/P10 use.
- Fix: WithRoom(21,21), hero (11,11): IsPartyVisible true at (17,17) (d²=72) and (18,15) (65); false at (18,16) (74) and (20,11) (81).

## Warnings (fix recommended in the same round; not blocking alone)

- W1 [low-medium, latent] `Party.HeroId` setter, `AddAlly` and `RemoveAlly` are internal, but `World._allies/_partyOrder` and
  `_visionVersion` are only refreshed by World methods. Probe: `w.Party.RemoveAlly(b.Id)` gives `AllyIds=1 Allies=2` and the removed
  ally still feeds party vision. IC-07 invites later tasks to use internal collection mutators, so this is a trap. The P10 decoder also
  has no direct way to restore a recruit order that differs from Id order. Fix: route through World (make the Party mutators private
  to the World path and add `internal World.RestoreParty(int heroId, IReadOnlyList<int> allyIds)`, which rebuilds and bumps vision), or compute
  Allies/PartyOrder from AllyIds on read. Change the `party.allies`/`party.hero` mutation entries accordingly. (contract-02/correctness-02)
- W2 [low] `FloorState.PutItem` (`FloorState.cs:146-156`) inserts the pile before `Push` validates its arguments. Probe: after
  `PutItem(p, "dew_heal", 0)` throws, `Piles.Count == 1` with an empty pile that is encoded as `"stacks":[]`. Validate itemId/count first.
- W3 [low, C-01] `StepPlannerTests.F010_AC18_SameGoalConvergence` covers only the pure-function part (its comment says the rest is P06),
  so the name must end in `_Part` (CODING_CONVENTION §2).
- W4 [low] `AD31_NullGrowthGiveExpThrowsAndQueueIsNoOp` runs ProcessLearnQueue on an empty queue, so a Null implementation that dequeues passes.
  Enqueue a request first and assert Count==1 and an unchanged fingerprint.
- W5 [low] `AD14_SightIsSymmetricOn100RandomMaps` counts all pairs, not mutually visible ones, so a degenerate FOV would pass. Also assert
  a lower bound on visible pairs.
- W6 [low, perf] `IdentifyState.IdentifiedIds` allocates a list on every read, and `FloorState.ShrineUsed` scans the whole grid. Neither is
  on a hot path yet. Keep them off turn-loop paths, or cache.

## Pre-review findings: disposition

| id | disposition |
|---|---|
| contract-01, correctness-01 | Confirmed by probe; merged into R1 |
| contract-02, correctness-02 | Confirmed by probe; W1 (latent; no production caller yet) |
| contract-03 | Partly agree. (c) is already specified (DS-20 "readAt > now 인 것만"), so I drop it. (a) and (b) are doc gaps → 계약 갱신 필요 |
| contract-04, correctness-04 | Agree. Doc-sync only → 계약 갱신 필요 |
| contract-05 | Superseded by R2/R3 (same gap, reproduced with mutations) |
| correctness-03 | Confirmed by probe; W2 |
| tests-unity-01 | Confirmed (remaining->weight, refills->0 pass); R2, kept high |
| tests-unity-02, -03 | Confirmed (side, width, readAt, trap pass); R3 |
| tests-unity-04 | Confirmed; R4 |
| tests-unity-05 | Confirmed; R5 |
| tests-unity-06 | Agree; W4 |
| tests-unity-07 | Agree; W3 |
| tests-unity-08 | Agree; W5 (other FOV tests catch a fully degenerate FOV) |

## 계약 갱신 필요 (for the architect via the Orchestrator)

None of these break P04/P05/P07/P10 at compile level. Later tasks must know them.

1. **IC-07 Creature.Side**: `{ get; private set; }`. Change it only through `internal World.SetSide(Creature, Side)`, which keeps party lists,
   vision and (after R1) BrainId in sync. P08 recruit/release must use it.
2. **IC-07 BrainId / CreatureInit.BrainId**: after R1, either BrainId is computed and `CreatureInit.BrainId` is removed, or a DS-20 `"brain"` key is added.
3. **IC-06/IC-07 FloorState.Remembered / RememberedTopItem**: `IReadOnlyList<bool>` / `IReadOnlyList<string>` (use `.Count`), written
   via `internal SetRemembered / SetRememberedTopItem`. Also `public bool IsRemembered(Pos)`.
4. **IC-09a**: the pipeline lives in `internal State.StatPipeline`; the public `StatCalculator` surface is unchanged.
5. **IC-08 Floors default**: `CreateBare()` slot is internal `NullFloorBuilder` (SetupRun no-op, Build throws
   `InvalidOperationException("floor builder not installed")`). Add it next to the other Null descriptions.
6. **IC-07 PendingState.LearnWaiting** `{ get; internal set; }` (DS-20 `learnWaiting`). `CurrentLearn` is non-null only while it is true. P08 sets it.
7. **DS-20/IC-07 encoding choices**: `party.hero` is `int|null` (null = no hero). `guarantees.bundle` is the **0-based index** into
   item_decks.json bundles. The GenState key is `"<0-based bundle>:<itemId>"` via `internal SetGuarantee(bundle, itemId, n)`. A floor-less world
   encodes `"floor": null`.
8. **Public additions**: `Creature.FindStatus`, `ItemPile.Top`, `StatOverride.Get`, `FloorState.IsRemembered`, `DistanceField.Width/Height`;
   `StepDecision` has only an internal constructor.
9. **Internal API that P04 ScenarioBuilder, P07 and P10 will build on**: `World.TakeEvents/PendingEvents, SetSide, SetNextCreatureId,
   UpdateMemory, OnCreatureMoved (via the Pos setter), SightBlocker`, (after W1) `RestoreParty`; `FloorState.SetRemembered/SetRememberedTopItem/AddTrap/RemoveTrap/
   PutItem/TakeTopItem`; `Bag.SetSlot`; `Creature.SetMoveSlots/SetMoveSlot/SetCooldown/ClearCooldowns/CooldownsSorted/AddStatus/RemoveStatus/
   ClearStatuses`; `PendingState.EnqueueLearn/DequeueLearn/ClearLearnQueue`; `GenState.SetRoomDeck/SetTrapDeck/SetGuarantee`;
   `ItemDeckState.SetKind`; `IdentifyState.Assign/Identify`; `RunInfo.SetFinalAllies`; `MessageLog.Add/Clear`;
   `FloorDiagnostics.AddRoom/SetDeckDraws/AddPlacement`.
10. **P10 decoder recipe** (to document in IC-14b): `SetNextCreatureId(id)` before each `AddCreature` in Id order, restore party order
    (RestoreParty, or SetSide in recruit order), set `nextCreatureId` last, and compare round-trips by `Encode` output (expired cooldowns are not saved).
