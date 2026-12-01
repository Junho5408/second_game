# Review — SPIRITDEPTHS-003 (P01 Core 기반 계약: Util·Json·Content·Commands·Events·AssemblyInfo)

- Reviewer: code-reviewer · Branch: `claude/blissful-albattani-jbtdzm` · Base: `e42dd66` · Reviewed commits: `a11c059`, `14331c2`
- **RESULT: CHANGES_REQUESTED**

## Verification (re-run by reviewer)

| Command | Result |
|---|---|
| `python3 studio/scripts/check_scope.py SpiritDepths SPIRITDEPTHS-003` | `OK` |
| `bash studio/scripts/verify_core.sh SpiritDepths` | PASS: 492 passed, 0 failed (netstandard2.1 / C# 9 build + dotnet test) |
| `python3 studio/scripts/check_meta.py Games/SpiritDepths/Unity` | `OK` |
| PCG32 vector, checked against an independent Python PCG32/SplitMix64 | `Seeds.Create(1, Progress)` first 5 = 4287295518, 2615265064, 2056376942, 3340756421, 198121774. Matches `Pcg32Tests` |
| Scratch probe: ContentLoader on mutated `ContentFixture` | see C-01 and C-02 (0 errors where the DS rules require an error) |

Overall the work is good. The public surface matches IC-01 to IC-05 (reflection: no exported types beyond the contract). Core has no `UnityEngine`, LINQ, IO or float outside the allowed exceptions. The JSON reader is strict RFC 8259 and reports line and column. The loader and validator cover almost every DS rule, with 257 rule and value test cases. The tests use only the NUnit allow-list (W-03). Three gaps remain: the acceptance criterion "ValidateData reports every DS rule, with ≥ 1 fixture test per rule" is not fully met (C-01, C-02), and the IC-05 constructor-order contract is not actually tested (C-03). This task has no `qa` item, so this review is the last check before COMPLETED. These gaps must be fixed here.

## Required fixes (CHANGES_REQUESTED)

### C-01 (medium) The DS-2 starter identity and order are not validated. Pre-review contract-01, confirmed.
- **Location**: `Core/Content/ContentValidator.cs:430-434` and `:477` (`Species()`). Related: `ContentLoader.cs` `ReadSpecies` (`StarterOrder` = file order).
- **Problem**: The DS-2 `starter` rule reads "정확히 3종, 모두 first. **파일 안 순서 = 스타터 순서(sparknut, puddlit, frostbun — @unchosen1/2 해석 순서)**". The validator checks only the count and the stage. The validator already uses fixed tables for statuses, items, traps, rooms, name pools and spawn columns, but has none for the starters.
- **Evidence**: probe with `species[0].starter=false, species[6].starter=true` → `errors=0`, and `Starters = puddlit, frostbun, clodpup`. Renaming `sparknut` also gives 0 errors.
- **Impact**: `@unchosen1/2` would resolve to the wrong species (clodpup is already a normal spawn-deck species) and nothing reports it. The AC is not met.
- **Fix**: Add `StarterIds = { "sparknut", "puddlit", "frostbun" }`. Report `species.json species` (or the offending `species[i].starter`) when the starters in file order differ from this list. Add DS2 rule test cases for (a) a wrong starter (`species[0].starter=false` + `species[6].starter=true`) and (b) a renamed starter.

### C-02 (medium, **new — not in the pre-review**) The DS-8 spawn deck accepts species outside the §7.1 column list
- **Location**: `Core/Content/ContentValidator.cs:743-753` (`Floors()`, the `column >= 0` branch has no `else`).
- **Problem**: DS-8 says "`spawnDeck`: §7.1 표의 가중치 > 0인 **열만**, 표의 열 순서 (frostcap, …, stormjelly, @unchosen1, @unchosen2)". The validator checks only that an id is a known non-boss species. The column-order check runs only for ids that are in `SpawnColumnOrder`, and any other species is accepted without error.
- **Evidence**: probe `floors[0].spawnDeck[0].id = 'sparknut'` → `errors=0`; `= 'hearthtail'` → `errors=0`.
- **Impact**: A starter could appear directly in the spawn deck, duplicating the `@unchosen` resolution and putting the chosen starter in the wild. A second-stage species could also appear. The AC "every DS rule" is not met. The pre-review fuzz did not catch this because it mutated single values only.
- **Fix**: When `ContentLists.IndexOf(SpawnColumnOrder, w.Id) < 0`, report `floors[i].spawnDeck[j].id` with "not a CONTENT §7.1 spawn column". Add a rule test case `spawnNotAColumn` (`floors[0].spawnDeck[0].id = 'sparknut'`).

### C-03 (medium) IC-05 constructor argument order is not tested. Pre-review tests-unity-01, confirmed.
- **Location**: `Tests/EditMode/Core/Util/EventsSurfaceTests.cs:104-113` (`IC05_EventClassSurface`).
- **Problem**: The test finds the constructor by its type list and calls it with `Activator` defaults or null. It checks only `Time` and `Kind`, so it never ties a constructor argument to the property it fills. INTERFACE_CONTRACTS:462 makes the argument order ("생성자 인자 = 표의 필드 순서") part of the contract. Fields of the same type can be swapped (HpChanged Delta/HpAfter/MaxHp, the From/To pairs, KnotChanged New/Old, AttackResolved Damage/Effectiveness/HpAfter, RecruitAttempted, …) and the test still passes. The pre-review's mutation run (swap in `HpChangedEvent`) passed 492/492. The shipped constructors are correct today; only the test is weak.
- **Impact**: This is the acceptance test of a contract point that every later task (P04 to P11) uses positionally. A regression would go unnoticed.
- **Fix**: Give each argument a distinct value: ints 101, 102, …; strings "s1", "s2", …; distinct `Pos`; enum value `i % count`; nullable types with a value; one-element lists. Assert `t.GetProperty(names[i-1]).GetValue(ev)` equals `args[i]` (compare list elements). Also assert that `ctor.GetParameters()[i].Name` equals the camelCase of the field name.

## Recommended fixes (low — fix in the same pass, they are small)

| ID | Location | Problem / impact | Fix |
|---|---|---|---|
| L-01 (contract-02) | `Core/Events/HpCause.cs:6-19` | R-015 success step 3 changes a recruited creature's max and current HP. IC-05 says HpChanged covers every HP change, but HpCause has no fitting value, so P08 (which does not own Events/) would have to misuse `LevelUp` or skip the event. The IC-05 cause list itself also leaves out recruit, so the implementer followed the contract. | Add `Recruit` at the end (events are not saved, so this is harmless). Contract update below. |
| L-02 (correctness-01) | `Core/Json/JsonValue.cs:109-114` `AsTenths` | `w * 10` runs unchecked. `"1844674407370955162"` → returns 4 (confirmed by probe) instead of `JsonException("number out of range")`. Reached via species growth. | Reject whole parts with more than 10 digits, or use `checked(...)` and rethrow as `JsonException`. Add a `JsonValueTests` case. |
| L-03 (correctness-02) | `Core/Content/ElementChart.cs:39` | The plain short-circuit runs before argument validation, so `Multiplier("wind","plain")` and `("plain","wind")` and `(null,"plain")` return 100. This contradicts its own doc ("neither ring nor plain → ArgumentException"). Impact is limited because the validator checks content element ids. | Validate both arguments (ring or plain) first, then apply the plain rule. Add test cases (unknown, plain) and (plain, unknown). |
| L-04 (tests-unity-02) | `Tests/…/Util/CommandsSurfaceTests.cs:101-104, 134` | LearnChoice is tested only with slot `LearnSkip` (0). A factory that drops `slotOrSkip` still passes (mutation passed 492/492). | Add `Command.LearnChoice(1, 2)` → `Slot == 2` and `ToString() == "LearnChoice(#1,2)"`. |
| L-05 (tests-unity-03) | `Tests/…/Util/DeckTests.cs:73-91` | The clone is taken while `RefillCount == 0`, and the test never compares `RefillCount` or `Size`. A Clone that dropped the saved counter would pass. | Draw ≥ 7 cards before `Clone()`. Assert `RefillCount` (1) and `Size` are equal. |
| L-06 (tests-unity-04) | `Tests/…/Content/TestContentTests.cs:48-53` (pre-review cited 146-152; corrected) | `DS17_ContentArtAudioFolderNames` only re-asserts the constants. No test calls `ContentDir`/`ArtDir`/`AudioDir`/`Read*`/`DiskSource`, so a mix-up such as `ArtDir => FindGameFolder(AudioFolder)` would pass. | For each of the three properties: either the returned path contains the matching folder, or the `DirectoryNotFoundException` message contains the matching folder constant (this works before and after P02/P13). |
| L-07 (tests-unity-05, extended) | `Tests/…/Content/ContentShapeTests.cs:83` **and production `Core/Content/ContentLoader.cs:175`** | A raw, invisible U+FEFF sits inside a string or char literal. An editor or normaliser could strip it silently and change the meaning; in the loader that would disable the DS-0 BOM check. The pre-review flagged only the test; the loader has the same issue. | Write the escapes `"﻿"` and `'﻿'`. |
| L-08 (tests-unity-06) | `Tests/…/Content/BehaviourValidationTests.cs:59-64` (pre-review cited 179-183; corrected) | `Full().Remove(ItemEffect, "sturdy_knot")` is a no-op because `Full()` never adds it. The test repeats `DS16_AllBehaviourIdsRegistered`. | Remove the no-op call. Assert `!c.Has(ItemEffect, id)` for sturdy_knot, nimble_knot, resonance_knot and revival_lamp, then assert 0 errors. Optionally add a contrast case: removing `dew_cleanse` must give 1 error. |

## Pre-review findings: disposition
All 10 verified findings were re-checked against the code. All are kept: contract-01 → C-01, tests-unity-01 → C-03, the rest → L-01 to L-08. Two locations were corrected (L-06, L-08). L-07 was extended to production code. I found one new finding (C-02). I dropped none: each one reproduces and has a concrete, cheap fix.

## Checklist
1. Spec/AC: met except C-01/C-02 (the "every DS rule + one test per rule" AC) and C-03 (IC-05 surface test). The PCG vector, Seeds, Deck immediate refill, DrawCount, forced RngStream values (d100/V range only), JSON (duplicate keys, comments, trailing commas, line/col, AsDouble invariant/NaN/Infinity, canonical write round-trip, Make* factories), the ElementChart 25 cells + plain, the command factories, the event classes, InternalsVisibleTo + internal-use test and TestContent's two layouts plus the tried-paths exception are all present and tested.
2. Conventions: no `UnityEngine`/IO/LINQ in Core; `double` only in `GameTime.FromDouble/AsDouble` and `JsonValue.AsDouble` (allowed); static state is readonly and immutable; one public type per file (Events grouped by topic, as allowed); English messages.
3. Module boundaries: Events → Util and Commands only; Content → Util and Json. OK.
4. Null and invalid states: the loader degrades to a partial DB with errors and never throws on bad content. Factories reject nulls. Gaps: L-02, L-03.
5. Performance: Deck.Draw and RngStream allocate nothing. The validator uses lambdas, but it runs only at load time. OK.
6. No duplicated or unneeded abstractions.
7. No existing functionality is affected; only new folders were added.
8. Tests: broad. Gaps: C-01, C-02, C-03, L-04 to L-06, L-08.

## 계약 갱신 필요 (Orchestrator → architect, INTERFACE_CONTRACTS IC-01 to IC-05)
I judged each public addition beyond the contract. All are acceptable; record them in the contract:

| Item | Judgment |
|---|---|
| `ContentDb.BossMusicId` (regions.json `bossMusic`) | **Accept.** DS-9 defines the key and IC-03 had no member. Add it to IC-03. |
| `ContentDb.TryGetElement/Move/Status/Item/Trap/Region/RoomType` | **Accept.** IC-03 already says "(Move·Item 등도 같은 TryGet 형태)". List them all explicitly. |
| `ElementChart(IEnumerable<string> ring, int strong, int normal, int weak)` + `Strong`/`Normal`/`Weak` | **Accept.** Needed for the F-004 AC-13 fixture-ring tests. Add the ctor and properties to IC-03 (L-03 changes only behaviour, not the signature). |
| Public ctors on every definition class (`SpeciesDef`, `MoveDef`, `FloorDef`, `BossDef`, …), `ContentError(file,path,message)`, `ContentException(errors)`, `BalanceDef(values)` | **Accept.** IC-03 already says "불변(생성자 + 읽기 전용 프로퍼티)". Note that the parameter order = the IC-03 field order. |
| Constants `ElementDef.PlainId`, `MoveDef.BumpId`, `FloorDef.Unchosen1/Unchosen2`, `GrowthBlock.Zero` | **Accept.** They replace string literals in later tasks. |
| `Pos` `==`/`!=`, `ChoiceRef` `==`/`!=`, `TargetRef.ToString()`/`ChoiceRef.ToString()` | **Accept.** Standard for IEquatable value types; used by the `Command.ToString` format. |
| `JsonException(message, line, column)` / `(message, jsonPath)`; `JsonValue.MakeString(null)` → `ArgumentNullException` | **Accept.** Record it (use `MakeNull` for JSON null). |
| `Command`: fields a kind does not use are −1 (`Slot`, `BagSlot`, `CreatureId`), plus the `ToString` format list | **Accept.** Record it in IC-04 so P04 and the Runtime do not guess. |
| Event constructors = `(GameTime time, <fields in table order>)`, exactly one public ctor, list fields copied read-only (null → empty) | **Accept.** This is how the implementer read IC-05:462. Write it into IC-05. |
| `SpawnReason { Respawn, Summon }` | **Accept.** Matches "재출현·소환". |
| `ResistReason { Immune, DazeImmune, Weaker }` | **Accept.** Matches the IC-05 row. |
| `HpCause { Attack, Burn, Regrowth, Trap, Light, NaturalRegen, Heal, Drain, LevelUp, Evolve, Revive, Shrine, Dew }` | **Accept with change.** Add `Recruit` (L-01, R-015 step 3) and add "영입" to the IC-05 HpChanged cause list. |
| `MoveKind`, `RemoveReason`, `RemovalReason`, `PlaceReason`, `LightBand`, `RevealReason`, `AutoStopReason` | These match the values named in IC-05. Spell out the full member lists in the contract. |
