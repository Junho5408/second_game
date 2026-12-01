# Review — SPIRITDEPTHS-003 (P01 Core 기반 계약: Util·Json·Content·Commands·Events·AssemblyInfo)

- Reviewer: code-reviewer · Branch: `claude/blissful-albattani-jbtdzm` · Base: `e42dd66`
- Round 2 (re-review) — reviewed fix commits `c192554`, `7448e82`
- **RESULT: APPROVED**

## History
- **Round 1** (commits `a11c059`, `14331c2`): CHANGES_REQUESTED. C-01: the DS-2 starter identity and order were not validated. C-02: the DS-8 spawn deck accepted species outside the §7.1 columns. C-03: the IC-05 constructor argument order was not tested. Eight low items were recommended in the same pass (L-01 to L-08).
- **Round 2** (this report): all required and recommended items are resolved. The independent checker reported no findings (`[]`), so none were dropped.

## Verification (re-run by reviewer)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-003` | `OK` |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 503 passed, 0 failed (netstandard2.1 / C# 9 build + dotnet test) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | `OK` |
| `grep` for a raw U+FEFF in `Core/` and `Tests/` | none |

## Round 1 items: resolution

| ID | Fix (location) | Test | Status |
|---|---|---|---|
| C-01 | `ContentValidator.cs`: new `StarterIds = {sparknut, puddlit, frostbun}`. Starters in file order are compared with it, and any mismatch reports `species.json species` with the list it found. | `DS2_Species("starterIdentity")` (renamed starter), `DS2_StartersMustBeTheThreeFixedSpecies` (wrong starter, count still 3), `DS2_StarterFileOrderIsTheStarterOrder` (sparknut and puddlit swapped) | Resolved |
| C-02 | `ContentValidator.cs` `Floors()`: new `else` branch reports `floors[i].spawnDeck[j].id` "not a CONTENT §7.1 spawn column" | `DS8_Floors("spawnNotAColumnStarter" = sparknut, "spawnNotAColumnSecond" = hearthtail)` | Resolved |
| C-03 | `EventsSurfaceTests.IC05_EventClassSurface`: each argument gets a distinct value (`Distinct(type, i)`); asserts property i == argument i (lists element-wise); asserts parameter names (`time`, then camelCase of the fields in table order) | Same test, all 49 event classes. Checked: same-type field pairs (AttackResolved `Hit`/`AlwaysHit`, AiStateChanged `From`/`To`, every int/string/Pos pair) get different values, so an assignment swap fails. | Resolved |
| L-01 | `HpCause.Recruit` added at the end | Enum member list asserted in `EventsSurfaceTests` | Resolved (IC-05 already updated by SPIRITDEPTHS-018) |
| L-02 | `JsonValue.AsTenths` rejects `w > int.MaxValue/10 + 1` before multiplying. No overflow is possible after that, and the existing int range check handles the boundary. | `IC02_AsTenthsRejectsOutOfRange` (±1844674407370955162, 214748365, 20 digits) + boundary `214748364.7` | Resolved |
| L-03 | `ElementChart.Multiplier` validates both sides (ring or plain) before applying the plain rule | (wind, plain), (plain, wind), (null, plain), (plain, null) throw; (plain, plain) and (fire, plain) give 100 | Resolved |
| L-04 | — (test only) | `Command.LearnChoice(1, 2)` → `Slot == 2`, `ToString() == "LearnChoice(#1,2)"` | Resolved |
| L-05 | — (test only) | `Deck.Clone` taken after 8 draws (one refill): `RefillCount == 1`, `Size == 6`, `DrawCount == 8` | Resolved |
| L-06 | — (test only) | `DS17_DataDirectoriesUseTheirOwnFolders`: each of `ContentDir`/`ArtDir`/`AudioDir` either ends with its own folder or throws with that folder in the message | Resolved |
| L-07 | `ContentLoader.cs:175` and `ContentShapeTests.cs:83` now use `'﻿'` / `"﻿"` | `DS0_ByteOrderMarkIsRejected` still passes; no raw BOM is left in Core or Tests | Resolved |
| L-08 | — (test only) | `DS16_KnotsAndLampNeedNoItemEffect` asserts the four ids are unregistered, then 0 errors; a contrast case (`dew_cleanse` removed) gives 1 error | Resolved |

## Checklist (round 2)
1. Spec/AC: met. The "every DS rule with ≥ 1 fixture test per rule" AC now covers the starter and spawn-column rules. The IC-05 surface test checks the constructor order.
2. Conventions: the changes add no `UnityEngine`, IO, LINQ or float to Core. The new `StarterIds` table is readonly and immutable, like the other fixed tables.
3. Module boundaries: unchanged.
4. Null and invalid states: a null starter id is reported as `"null"` in the message and does not throw. `AsTenths` overflow and the `ElementChart` plain bypass are closed.
5. Performance: the new validator code is O(n) at load time only.
6. No new abstractions or duplicated code.
7. Regression risk: low. The fixture passes all new rules. The real content (P02) must follow the same §7.1 columns and starter order, which DS-2 and DS-8 already require.
8. Tests: every fix has a test that targets it. The completion note says the product fixes fail on the pre-fix Core (9 failures).

No new findings. This task has no `qa` item, so this review is the final check: → COMPLETED.

## 계약 갱신 필요 (Orchestrator → architect, INTERFACE_CONTRACTS IC-01 to IC-05)
Kept from round 1. SPIRITDEPTHS-018 (COMPLETED) synced these into IC-01 to IC-05, including `HpCause.Recruit` with "영입" in the HpChanged cause list and the L-03 behaviour of `ElementChart`.

| Item | Judgment |
|---|---|
| `ContentDb.BossMusicId` (regions.json `bossMusic`) | **Accept.** Add it to IC-03. |
| `ContentDb.TryGetElement/Move/Status/Item/Trap/Region/RoomType` | **Accept.** List them all explicitly in IC-03. |
| `ElementChart(IEnumerable<string> ring, int strong, int normal, int weak)` + `Strong`/`Normal`/`Weak` | **Accept.** Add the ctor and properties to IC-03. L-03 changed only behaviour: both sides are validated before the plain rule. |
| Public ctors on every definition class, `ContentError(file,path,message)`, `ContentException(errors)`, `BalanceDef(values)` | **Accept.** Parameter order = IC-03 field order. |
| Constants `ElementDef.PlainId`, `MoveDef.BumpId`, `FloorDef.Unchosen1/Unchosen2`, `GrowthBlock.Zero` | **Accept.** |
| `Pos` `==`/`!=`, `ChoiceRef` `==`/`!=`, `TargetRef.ToString()`/`ChoiceRef.ToString()` | **Accept.** |
| `JsonException(message, line, column)` / `(message, jsonPath)`; `JsonValue.MakeString(null)` → `ArgumentNullException` | **Accept.** |
| `Command`: fields a kind does not use are −1, plus the `ToString` format list | **Accept.** Record in IC-04. |
| Event constructors = `(GameTime time, <fields in table order>)`, exactly one public ctor, read-only list copy (null → empty) | **Accept.** Record in IC-05. The test now enforces this (C-03). |
| `SpawnReason { Respawn, Summon }`, `ResistReason { Immune, DazeImmune, Weaker }` | **Accept.** |
| `HpCause { Attack, …, Dew, Recruit }` | **Accept.** `Recruit` was added in round 2. |
| `MoveKind`, `RemoveReason`, `RemovalReason`, `PlaceReason`, `LightBand`, `RevealReason`, `AutoStopReason` | Spell out the full member lists in the contract. |
