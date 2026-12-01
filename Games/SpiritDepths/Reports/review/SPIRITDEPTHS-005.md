# Review — SPIRITDEPTHS-005 (P03 지도·상태 모델·능력치 단계) — re-review

- Reviewer: code-reviewer
- Branch: worktree-agent-a796fc04b8ea77680, reviewed fix commits 48e7b21 + 54a288e (round 1 reviewed ec7d9e5 + fd0b1d9, base 026395a)
- **RESULT: APPROVED_WITH_WARNINGS**

## History

| Round | Commits | Result | Summary |
|---|---|---|---|
| 1 | ec7d9e5, fd0b1d9 | CHANGES_REQUESTED | R1 BrainId stale via SetSide, not saved. R2 deck mutations masked by `progress`. R3 leaf values never checked on their own. R4 oblique "막는 칸 자체는 보임" untested. R5 World vision radius untested. W1–W6 warnings. |
| 2 | 48e7b21, 54a288e | APPROVED_WITH_WARNINGS | R1–R5 and W1–W6 resolved; checker finding X-01 (more leaf-level encoder gaps) confirmed and kept as warning W7 |

## Verification run

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-005` | OK |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (733/733) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Mutation runs on a scratch copy (one mutation at a time, full suite each time) | Harness sanity: creature `x -> 0` fails 1 test. X-01 mutations reproduced (see W7) |

## Round-1 required items

| Item | Status | Evidence |
|---|---|---|
| R1 BrainId stale/unsaved | Resolved | `Creature.BrainId => DefaultBrain(Side, IsBoss)` (computed). `CreatureInit.BrainId` removed. Test `IC07_BrainIdFollowsSideAndBossFlag` covers Wild→Ally→Wild, a boss, and IsBoss toggled. The checker's stale-cache mutation fails 1 test. |
| R2 deck mutations vacuous | Resolved | The mutation harness now diffs parsed trees and requires a change under a named path. It also asserts `progress.state` is unchanged. Draws use `OwnStream()`, and `Tweak` changes a single counter. The full spawnDeck DECK value is asserted, and `DS20_DiffHarnessDetectsDeckLeafValues` guards the harness itself. These mutations now fail tests: remaining→weight, refills→0, draws→0. |
| R3 leaf values | Resolved for every leaf the round-1 report named | Value asserts cover side ally/wild, width 7, height 6, readAt 12, log t/text, trap id, room type/w/h. There are isolating mutations for readAt, log t/c/text, room x/y/w/h/type/role, placement item/source/x, trap x, pile item, learnQueue member/move, and pending item. The checker's const mutations for these now fail. See W7 for the leaves that remain open. |
| R4 oblique blocker reveal | Resolved | `FovTests.R004_RoomWallsAtObliqueAnglesAreVisible`. The `if (symmetric)` mutation now fails it. |
| R5 World radius boundary | Resolved | `WorldTests.F003_AC05_WorldPartyVisionRadiusBoundary` checks d² 64/72/65 as visible and 74/81 as not visible, and also covers `Sees` and `UpdateMemory`. The radius-64 mutation fails it. |
| W1 Party sync / RestoreParty | Resolved | `Party.Version` is bumped by every mutator. `World.EnsureParty` rebuilds the lists lazily and bumps vision. `internal World.RestoreParty(heroId, allyIds)` validates the hero side, existence, ally side, duplicates and completeness. Both cases are tested. |
| W2 PutItem validation order | Resolved | Validation runs before the pile is created; tested by `IC07_PutItemValidatesBeforeCreatingAPile` |
| W3 `_Part` suffix | Resolved | `F010_AC18_SameGoalConvergence_Part`, with the P06 remainder listed |
| W4 Null growth queue | Resolved | A request is enqueued first. The test asserts Count==1 and LearnWaiting false. |
| W5 symmetry lower bound | Resolved | `mutualPairs > 150000` (measured 305,385) |
| W6 allocations | Resolved | The IdentifiedIds view is cached and invalidated only when Identify really adds an id (tested with AreSame). ShrineUsed is cached per `TileGrid.Version`. |

## Checker findings: disposition

| id | disposition |
|---|---|
| X-01 | **Confirmed** (reproduced on my own scratch copy). Each of these still passes 733/733: PosJson y→const 1, traps y→const 4, progress inc→"0", identified ids→"x", finalAllies ids→"x", candidate creature→const 1, override Atk/Def swapped. Downgraded to warning W7. Rationale: the encoder code is correct as written (I read every listed line). The gap is only in how well the tests guard these leaves against regression. Every top-level DS-20 field does change the string when mutated, and every leaf the round-1 report named is fixed. The remaining items are the second-coordinate/id-value class that round 1 did not list. |

## Warnings

### W7 [medium, test strength; carry into P10] Some DS-20 leaves are only checked through container or length changes
- Where: `Tests/EditMode/Core/State/WorldJsonTests.cs`. The gaps are in the Mutations table (`floor.arrival`, `floor.traps`, `floor.piles`,
  `floor.diagnostics.placements`, `identify.identified`, `run.finalAllies`, `pending.item.candidates`, `creature.override`, `creature.aiGoal`/`lastSeen`)
  and in `DS20_ValuesUseQuartersLowerCaseNamesAndFixedShapes`. Encoder: `Core/State/WorldJson.cs` PosJson, the traps/piles/placements `y`, `progress.inc`,
  the override array order, the identified/finalAllies ids, and ChoiceJson.
- Problem: an encoder that writes a constant (or the wrong order) for these leaves still passes the suite. Reproduced: PosJson y, traps y, inc,
  identified ids, finalAllies ids, candidate creature id, override slot order. The checker also reproduced this for piles y and placements y.
- Impact: there is no current bug. If one of these encoder lines regresses later, nothing catches it. A P10 round trip that compares by `Encode`
  output would not catch it either (constant out, constant in, same string), and P10 save/load relies on these leaves.
- Fix (small, test-only), either as a follow-up under this task's test scope or as explicit ACs of the P10 task:
  - Add y-only mutations: `floor.arrival` → (1,2). Creature aiGoal (2,2) → (2,3). Move the trap with RemoveTrap and AddTrap at (4,3). Move the pile with TakeTopItem and PutItem at (2,2). Set the placement to (2,4) through `Diagnostics(...)`.
  - Give Rich() `Override = new StatOverride(11,22,33,44)` on a creature and assert `override == [11,22,33,44]`.
  - Assert `identify.identified == ["charm_map"]`. Give Rich() one final ally and add a same-length replacement mutation at `run.finalAllies[0]`.
  - Add a candidate mutation that changes only the creature id: `Creature(1)` → `Creature(2)`, with the second candidate unchanged.
  - Assert `progress.inc` equals the hex of `Seeds.Create(7, StreamKind.Progress).Inc` (or the equivalent fixture stream).

### Note (no action)
- `World.Allies`/`PartyOrder` getters now rebuild lazily and bump `_visionVersion` on a Party version change. This is a cheap, read-triggered
  cache refresh. It does not change the encoding (`DS20_SameStateSameString` covers reads), so it is fine.

## 계약 갱신 필요 (for the architect via the Orchestrator)

None of these break P04/P05/P07/P10 at compile level. Later tasks must know them. Updated for round 2.

1. **IC-07 Creature.Side**: `{ get; private set; }`. Change it only through `internal World.SetSide(Creature, Side)`, which keeps party lists and
   vision in sync. P08 recruit/release must use it.
2. **IC-07 BrainId**: now a computed `public string BrainId` ("hero"/"ally"/"wild"/"boss" from Side and IsBoss). It has no setter.
   `CreatureInit.BrainId` is **removed**, and there is no DS-20 `"brain"` key.
3. **IC-06/IC-07 FloorState.Remembered / RememberedTopItem**: these are `IReadOnlyList<bool>` / `IReadOnlyList<string>` (use `.Count`). They are written
   through `internal SetRemembered / SetRememberedTopItem`. Also `public bool IsRemembered(Pos)`.
4. **IC-09a**: the pipeline lives in `internal State.StatPipeline`; the public `StatCalculator` surface is unchanged.
5. **IC-08 Floors default**: the `CreateBare()` slot is internal `NullFloorBuilder`. SetupRun is a no-op, and Build throws
   `InvalidOperationException("floor builder not installed")`. Add it next to the other Null descriptions.
6. **IC-07 PendingState.LearnWaiting** `{ get; internal set; }` (DS-20 `learnWaiting`). `CurrentLearn` is non-null only while it is true. P08 sets it.
7. **DS-20/IC-07 encoding choices**: `party.hero` is `int|null` (null = no hero). `guarantees.bundle` is the **0-based index** into
   item_decks.json bundles. The GenState key is `"<0-based bundle>:<itemId>"`, set through `internal SetGuarantee(bundle, itemId, n)`. A world with no floor
   encodes `"floor": null`.
8. **Public additions**: `Creature.FindStatus`, `ItemPile.Top`, `StatOverride.Get`, `FloorState.IsRemembered`, `DistanceField.Width/Height`.
   `StepDecision` has only an internal constructor.
9. **Internal API that P04 ScenarioBuilder, P07 and P10 will build on**: `World.TakeEvents/PendingEvents, SetSide, SetNextCreatureId,
   UpdateMemory, OnCreatureMoved (via the Pos setter), SightBlocker, RestoreParty(heroId, allyIds)`; `Party.Version` (internal; the mutators
   `HeroId` set/`AddAlly`/`RemoveAlly`/`ClearAllies` stay safe, because World rebuilds lazily); `FloorState.SetRemembered/SetRememberedTopItem/AddTrap/RemoveTrap/
   PutItem/TakeTopItem`; `Bag.SetSlot`; `Creature.SetMoveSlots/SetMoveSlot/SetCooldown/ClearCooldowns/CooldownsSorted/AddStatus/RemoveStatus/
   ClearStatuses`; `PendingState.EnqueueLearn/DequeueLearn/ClearLearnQueue`; `GenState.SetRoomDeck/SetTrapDeck/SetGuarantee`;
   `ItemDeckState.SetKind`; `IdentifyState.Assign/Identify`; `RunInfo.SetFinalAllies`; `MessageLog.Add/Clear`;
   `FloorDiagnostics.AddRoom/SetDeckDraws/AddPlacement`.
10. **P10 decoder recipe** (to document in IC-14b):
    - Call `SetNextCreatureId(id)` before each `AddCreature`, in Id order.
    - Then call `RestoreParty(hero, allies)` with the saved recruit order. It throws unless the hero is the hero-side creature and every ally-side creature is listed exactly once.
    - Set `nextCreatureId` last.
    - Compare round trips by `Encode` output (expired cooldowns are not saved), **plus value checks on the W7 leaves**, because an `Encode`-only round trip cannot see a constant-writing encoder.
