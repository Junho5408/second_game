# Review — SPIRITDEPTHS-021 (계약 동기화 2: P03 구현 → IC-02/06/07/08/09a/14b, DS-20)

- Reviewer: code-reviewer
- Base commit: 7953d2c · Reviewed commits: 1c4cd90 (docs), ffb8962 (task status)
- **Result: APPROVED_WITH_WARNINGS**

## Commands
| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-021` | OK |
| `git diff 7953d2c --stat` | only `Docs/tech/INTERFACE_CONTRACTS.md`, `Docs/tech/DATA_STRUCTURE.md`, task file |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS (956/956) — no code changed |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | OK |
| Script: every `public`/`internal` member name in the 24 `Core/State` IC-07 type files → present in IC-07 | 276 names checked. The only names missing are private nested types and implementation helpers (`DefaultMoves`, `SetSideInternal`, `GuaranteeKey`). These are covered by "여기 없는 internal 멤버는 구현 재량" |
| Script: every method signature in the IC-07 code block → occurs verbatim in Core | all found |
| Script: every IC-07 property accessor (`get;`/`internal set;`/`private set;`) vs code | all match (computed `=>` ↔ `{ get; }`) |

## Review 005 "계약 갱신 필요" + review 018 W-01 — recorded?
| # | Item | Where | Matches code |
|---|---|---|---|
| 1 | `Creature.Side { get; private set; }`, change only by `internal World.SetSide` (P08) | IC-07 Creature, World | yes (`Creature.cs`, `World.SetSide`; Wild→Ally appends, Ally→Wild removes, second hero → IOE) |
| 2 | `BrainId` computed, no setter, `CreatureInit.BrainId` removed, no DS-20 `"brain"` | IC-07 Creature + CreatureInit comment, DS-20 note | yes (`DefaultBrain(Side, IsBoss)`) |
| 3 | `Remembered`/`RememberedTopItem` as `IReadOnlyList`, `SetRemembered`/`SetRememberedTopItem`, `IsRemembered` | IC-07 FloorState, World | yes |
| 4 | `internal State.StatPipeline`, public `StatCalculator` unchanged | IC-09a preface, IC-08 comment | yes (3 delegating methods; `PercentFor < 0` → IOE; `LevelValue` level check only for non-boss) |
| 5 | `NullFloorBuilder` (SetupRun no-op, Build → IOE "floor builder not installed") | IC-08 `Floors` | yes. Consistent with `CreateDefault` (InstallSession installs `FallbackFloorBuilder`) |
| 6 | `PendingState.LearnWaiting { get; internal set; }`, `CurrentLearn` only while true | IC-07, DS-20 note | yes |
| 7 | `party.hero` int·null, 0-based bundle, key `"<bundle>:<itemId>"` via `SetGuarantee`, `"floor": null` | DS-20 rows/notes, IC-07 GenState, WorldJson comment | yes (`WorldJson.PartyJson`, `GuaranteesJson`, `ToJson`) |
| 8 | `FindStatus`, `ItemPile.Top`, `StatOverride.Get`, `FloorState.IsRemembered`, `DistanceField.Width/Height`, `StepDecision` internal ctor | IC-07, IC-06 | yes |
| 9 | Internal API list | IC-07 signatures + table "internal API 목록" | yes. All names in the review list are present, and `Party.Version` is described accurately (HeroId bumps only on change; Add/Remove only on actual change; World rebuilds lazily in `EnsureParty`) |
| 10 | P10 decoder recipe | IC-14b steps 1–10 + round-trip paragraph | yes (see "IC-14b" below) |
| 018 W-01 | `JsonObjectBuilder.Add`: duplicate key → `ArgumentException`, null key → `ArgumentNullException` | IC-02 | yes (`AddValue`) |

## IC-07 deep check (later tasks code against it)
- World: the semantics of `CreatureAt` (lowest Id), `Allies`/`PartyOrder` (rebuilt on `Party.Version`), `IsPartyVisible`/`SeesFromMember`/`Sees` (null → ANE, no floor/out of grid → false), `AddCreature` (Id = peek, then +1; `Hp ?? MaxHp`; second hero → IOE), `RemoveCreature` (absent → no-op), `RestoreParty` (validation list), `SetNextCreatureId` (≤ existing Id or < 1 → AOORE), `UpdateMemory`, `OnCreatureMoved`, `SightBlocker` (door blocks only when unoccupied) all match `World.cs`.
- Creature / Bag / FloorState / ItemPile / Party / PendingState / GenState / ItemDeckState / IdentifyState / RunInfo / MessageLog / FloorDiagnostics / constructors: signatures, accessors and the stated exceptions match the code (`PutItem` validates before creating a pile, `TakeTopItem` with no pile → IOE, `AddTrap` (y,x) insert, out-of-grid → AOORE, occupied → IOE, `Bag.RemoveAt` empty → IOE, bad count → AOORE, `SetMoveSlots` > 3 for non-boss → ArgumentException, etc.).
- IC-06: `TileGrid.Version { get; private set; }` (+1 per `SetTile`), `Index`/indexer/`SetTile` out of grid → AOORE, `DistanceField` indexer out of grid → `Unreachable`, `StepDecision` Arrived/NoCandidate → `To` = mover, `Dir` = N. All match.
- IC-09a: `TerrainStatSource.AddFor` condition (Agi, floor present, element "water", in-bounds Water tile → `waterAgiBonus`) matches.

## IC-14b decoder recipe — checked against the internal API
- Step 7 `SetNextCreatureId(id)` → `AddCreature`: works. `SetNextCreatureId` rejects `next ≤` any existing Id, so non-ascending or duplicate Ids → AOORE → Corrupt.
- Step 8 `RestoreParty` after all creatures: works. `AddCreature` already registered sides, and `RestoreParty` then reorders and validates.
- Step 10: last `SetNextCreatureId(nextCreatureId)`. Required, because step 7 leaves peek = last Id + 1.
- The referenced helpers exist with the cited shapes: `Pcg32(ulong state, ulong inc)` (even inc → ArgumentException), `RngStream(StreamKind, Pcg32)`, `Deck(IEnumerable<DeckCard>)` + `Restore(remaining, draws, refills)`, `ChoiceRef.Creature/ItemKind`, `TileGrid(w, h, fill)`, `LogLine(t, text, category)`.
- Restoring a pile bottom → top with `PutItem` reproduces the stacks. `PutItem` merges only into an equal top stack, and two consecutive equal stacks cannot arise (take is top-only), so no information is lost.
- "No rules during restore": `AddCreature`/`SetFloor`/`RestoreParty` do not `Emit` or `UpdateMemory`. Correct.

## No other contract semantics changed
`git diff 7953d2c` touches only IC-02 (builder comment), IC-06 (accessor/exception annotations), IC-07 (signature expansion), IC-08 (`Frozen` accessor, Null slot list, `Floors` default), IC-09a (StatPipeline note, exceptions, TerrainStatSource expansion), IC-14b (appended recipe) and DS-20 (party/floor rows + 3 notes). The one wording change of substance is `Floors` "기본 = FallbackFloorBuilder" → "CreateBare 기본 = NullFloorBuilder, InstallSession이 FallbackFloorBuilder". That is the code's behaviour and agrees with the unchanged `RuleSetFactory.CreateDefault` line (IC-08 l.1214) and ARCHITECTURE.md l.120. No rule or gameplay semantics changed.

## Findings

| ID | Severity | File / location | Problem | Impact | Recommended correction |
|---|---|---|---|---|---|
| W-01 | Low | `DATA_STRUCTURE.md` DS-20 `run` row, GEN `specialDeck`, ITEMDECKS `category`, FLOOR `diagnostics.rooms[].type` | The encoder writes `null` for these: `run.cause` in **every** mid-run save, `specialDeck`/`category` in a world whose decks are not set up (blank/ScenarioBuilder worlds), and room `type` for typeless roles. DS-20 marks `spawnDeck`, `stairsDown` etc. as `|null` but not these. | Small. The general rule "없는 값 = null" and IC-07 ("null = 아직 준비 안 됨") let P10 infer it, and a round trip on a blank world would expose a mistake at once. Still, the explicit markers are inconsistent. | Next contract sync: annotate `cause: string\|null`, `"specialDeck": DECK\|null`, ITEMDECKS `"category": DECK\|null`, rooms `"type": id\|null`. |
| W-02 | Low | `INTERFACE_CONTRACTS.md` IC-14b, line "ArgumentException(파생 포함)·KeyNotFoundException·InvalidOperationException·JsonException은 모두 FormatException으로 감싸…" | 1. The list is not the whole set of corrupt-input failures. A missing key makes `JsonValue[key]` return `null`, so the decoder throws `NullReferenceException`. Hex parsing for `progress` can throw `OverflowException`. 2. Most internal API calls do not validate content IDs. `Bag.SetSlot`, `PutItem`, `AddTrap`, `SetCooldown`, `AddStatus`, `EnqueueLearn`, `SetMoveSlots` and `FloorState` region all accept unknown IDs, and `IdentifyState.Identify` silently ignores them. Only species IDs are checked (`CreateBlank`/`AddCreature` → `KeyNotFoundException`). | The outcome is already fixed by the contract ("모양·ID 오류 → FormatException → Corrupt", IC-14b/DS-20/ARCHITECTURE), so P10 is not forced to guess. But a reader could take the list as the catch filter and conclude the internal API validates IDs. Then an unknown item or move ID would load as Ok instead of Corrupt (F-019 AC-07). | Add one line: "필수 키 없음·null·종류 다름·hex 오류는 디코더가 직접 FormatException. 아이템·기술·상태·함정·지역 ID는 디코더가 ContentDb로 확인한다 — internal API는 종 ID만 확인." P10's tests should cover one unknown item ID and one missing key. |
| I-01 | Info | IC-02 builder comment "(MakeObject와 같은 키 규칙)" | `MakeObject` throws `ArgumentException` for a null key. The builder throws `ArgumentNullException`, which is a subtype. | None. The builder's own exceptions are stated exactly. | Optional: "(중복·null 키를 거부하는 점은 MakeObject와 같음)". |
| I-02 | Info | IC-07 constructors and a few internal mutators | Some argument checks are undocumented. `CreatureInit` ctor: speciesId null → ANE, level < 1 → AOORE (bosses too). `Bag.CanAccept/Add`: itemId null → ANE, count < 0 / stackMax < 1 → AOORE. `AddTrap` with trapId null → ANE (from `TrapState`). `SetCooldown` with moveId null → ANE. `LogLine`/`LearnRequest` with null text/move → ANE. | None for callers passing valid data. The decoder wraps these as Corrupt anyway. | Optional in a later sync. |

## Implementer's open issues
1. **RunResult.Abandon not in DS-20 `run.result`** — agreed, no change needed. `Abandon` is "호스트 기록만" (IC-05 `RunEndedEvent` row, `RunEvents.cs:82`). No Core code assigns it to `World.Run.Result`, so the world JSON only ever carries none/victory/defeat. Optional: add "(abandon은 월드에 쓰지 않음)" to the row.
2. **Nullable DS-20 values** — acceptable as written, because the general rule "없는 값 = null" covers them. The missing explicit markers are W-01: fix them in the next sync, not blocking.
3. **IC-14b design choices** (order: blank → scalars → bag/identify → decks → pending → floor → creatures with per-creature `SetNextCreatureId` → `RestoreParty` → log → `nextCreatureId`; explicit `CreatureInit` fields; no rule execution; exception wrapping) — approved. I checked each step against the code above, and the order is necessary: `RestoreParty` needs all creatures, and `nextCreatureId` must come last. Exception wrapping: see W-02.

## Checklist
1. Spec/AC: both ACs met (10 items + W-01 recorded with exact signatures/semantics).
2. Conventions: doc-only change in architect-owned files.
3. Boundaries: scope OK.
4. Null/invalid states: documented for all IC-07 entry points that later tasks use. Remaining gaps are I-02.
5. Performance: n/a.
6. Duplication: the internal API table repeats names from the code block. This is intentional (index with owner tasks) and the two agree.
7. Breakage risk: none. The code is unchanged, 956 tests pass, and the docs now match the accepted code.
8. Tests: n/a (doc task).
9. Can P04/P07/P08/P10 implement without guessing? Yes. W-01/W-02 only make explicit what the general rules already define.
